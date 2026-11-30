using System.Text.Json;
using EduGameMVC.Models;
using EduGameMVC.DAL;
using EduGameMVC.Services;
using EduGameMVC.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace EduGameMVC.Controllers
{
    /// <summary>
    /// Runs the turn-based battle. The game state is stored as JSON in the session,
    /// and every action is a POST followed by a redirect back to Index (Post/Redirect/Get),
    /// so refreshing the page never repeats an attack.
    /// </summary>
    public class GameController : Controller
    {
        private readonly BattleService _battleService;
        private readonly IQuestionRepository _questionRepository;
        private readonly IAdventureRepository _adventureRepository;
        private readonly IAdventureBestRecordRepository _bestRecordRepository;
        private readonly ILogger<GameController> _logger;
        private const string GameSessionKey = "CurrentGame";
        private const string GuestRecordCookie = "EduGameGuestRecord";

        public GameController(BattleService battleService, IQuestionRepository questionRepository,
            IAdventureRepository adventureRepository, IAdventureBestRecordRepository bestRecordRepository,
            ILogger<GameController> logger)
        {
            _battleService = battleService;
            _questionRepository = questionRepository;
            _adventureRepository = adventureRepository;
            _bestRecordRepository = bestRecordRepository;
            _logger = logger;
        }

        /// <summary>
        /// Shows the battle screen. Loads (or creates) the game and picks a new question if needed.
        /// </summary>
        public async Task<IActionResult> Index()
        {
            var game = LoadGame();

            if (game == null)
            {
                game = _battleService.StartBattle();
                SaveGame(game);
            }

            // No adventure chosen yet: fall back to the shared standard adventure.
            if (game.AdventureId == 0)
            {
                var standard = await _adventureRepository.GetStandardAsync();
                if (standard == null)
                {
                    _logger.LogError("The shared Datasikkerhet adventure is not initialized.");
                    return NotFound("The shared Datasikkerhet adventure is not initialized.");
                }
                game.AdventureId = standard.Id;
                SaveGame(game);
            }

            // Pick a random question from the adventure's subjects at the start of each turn.
            if (game.CurrentQuestionId == null && !game.GameOver && !game.EnemyTurnPending)
            {
                var question = await _questionRepository.GetRandomForAdventureAsync(game.AdventureId,
                    User.FindFirstValue(ClaimTypes.NameIdentifier));
                game.CurrentQuestionId = question?.Id;
                game.QuestionAnswered = question == null;
                SaveGame(game);
            }

            var currentQuestion = game.CurrentQuestionId is int questionId
                ? await _questionRepository.GetByIdAsync(questionId)
                : null;
            var adventure = await _adventureRepository.GetAccessibleByIdAsync(game.AdventureId,
                User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty);
            if (adventure == null)
            {
                _logger.LogWarning("User {UserId} tried to open inaccessible adventure {AdventureId}.",
                    User.FindFirstValue(ClaimTypes.NameIdentifier), game.AdventureId);
                return Forbid();
            }
            // The question no longer belongs to the adventure (e.g. a subject was removed), so pick a new one.
            if (currentQuestion != null && !adventure.AdventureSubjects.Any(link => link.SubjectId == currentQuestion.SubjectId))
            {
                game.CurrentQuestionId = null;
                game.QuestionAnswered = false;
                SaveGame(game);
                return RedirectToAction(nameof(Index));
            }
            var playerKey = GetRecordPlayerKey();
            // Only read the record here. It is saved when the player levels up or is defeated.
            var bestLevel = await _bestRecordRepository.GetHighestLevelAsync(game.AdventureId, playerKey);
            var monster = _battleService.GetMonsterForLevel(game.Level);
            return View(new BattleViewModel
            {
                Game = game,
                CurrentQuestion = currentQuestion,
                AdventureName = adventure.Name,
                MonsterName = monster.Name,
                MonsterImagePath = monster.ImagePath,
                BestLevel = bestLevel
            });
        }

        /// <summary>
        /// Starts a new battle in one of the user's own adventures.
        /// </summary>
        [Authorize]
        public async Task<IActionResult> Start(int id)
        {
            var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var adventure = await _adventureRepository.GetAccessibleByIdAsync(id, ownerId);
            if (adventure == null || adventure.AdventureSubjects.Count == 0) return NotFound();
            var game = _battleService.StartBattle();
            game.AdventureId = adventure.Id;
            SaveGame(game);
            _logger.LogInformation("User {UserId} started adventure {AdventureId}.", ownerId, adventure.Id);
            return RedirectToAction(nameof(Index));
        }

        /// <summary>
        /// Starts a new battle in the shared standard adventure (no login needed).
        /// </summary>
        [AllowAnonymous]
        public async Task<IActionResult> StartDatasikkerhet()
        {
            var standard = await _adventureRepository.GetStandardAsync();
            if (standard == null) return NotFound();
            var game = _battleService.StartBattle();
            game.AdventureId = standard.Id;
            SaveGame(game);
            _logger.LogInformation("A player started the shared Datasikkerhet adventure.");
            return RedirectToAction(nameof(Index));
        }

        /// <summary>
        /// Checks the player's answer. A correct answer gives special points (SP) used for stronger moves.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Answer(string option)
        {
            var game = LoadGame();
            // Ignore answers that come at the wrong time (e.g. double submit or an old browser tab).
            if (game == null || game.GameOver || game.EnemyTurnPending || game.QuestionAnswered || game.CurrentQuestionId == null)
                return RedirectToAction(nameof(Index));

            var question = await _questionRepository.GetByIdAsync(game.CurrentQuestionId.Value);
            var adventure = await _adventureRepository.GetAccessibleByIdAsync(game.AdventureId,
                User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty);
            if (question == null || adventure == null || !adventure.AdventureSubjects.Any(link => link.SubjectId == question.SubjectId))
                return RedirectToAction(nameof(Index));

            var outcome = _battleService.SubmitAnswer(game, option, question.CorrectOption, question.Difficulty);
            game.BattleMessage = outcome.IsCorrect
                ? $"Correct! You earned {outcome.Reward} SP ({question.Difficulty}). Choose a move."
                : "Incorrect. You earned 0 SP, but can still choose a move.";
            SaveGame(game);
            return RedirectToAction(nameof(Index));
        }

        /// <summary>
        /// Uses the chosen move. Then either the next monster comes, or it is the enemy's turn.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Attack(string move)
        {
            var game = LoadGame();

            if (game == null)
                return RedirectToAction(nameof(Index));

            if (game.GameOver || game.EnemyTurnPending || game.EnemyAttackPending || !game.QuestionAnswered)
                return RedirectToAction(nameof(Index));

            game.PreviousEnemyHealth = game.EnemyHealth;

            if (!_battleService.UseMove(game, move))
            {
                SaveGame(game);
                return RedirectToAction(nameof(Index));
            }

            game.BattleMessage = move switch
            {
                "Light" => "You used Light Attack!",
                "Heavy" => "You used Heavy Attack!",
                "Block" => "You brace for the monster's next attack!",
                "Heal" => "You restored your health!",
                "Fireball" => "You cast Fireball!",
                "Poison" => "The monster is poisoned!",
                _ => "You used a move!"
            };

            if (game.EnemyHealth <= 0)
            {
                _battleService.AdvanceToNextMonster(game);
                await _bestRecordRepository.RecordIfHigherAsync(game.AdventureId, GetRecordPlayerKey(), game.Level);
            }
            else
            {
                game.EnemyTurnPending = true;
            }

            SaveGame(game);
            return RedirectToAction(nameof(Index));
        }

        /// <summary>
        /// Step 1 of the enemy turn: only shows "The monster attacks!".
        /// The view posts this form automatically after the health bar animation.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EnemyTurn()
        {
            var game = LoadGame();

            if (game == null)
                return RedirectToAction(nameof(Index));

            if (game.GameOver || !game.EnemyTurnPending || game.EnemyAttackPending)
                return RedirectToAction(nameof(Index));

            // The player's damage animation has completed. Use current health
            // as the next page's starting point so the bar cannot jump backward.
            game.PreviousEnemyHealth = game.EnemyHealth;

            game.BattleMessage = "The monster attacks!";
            game.EnemyAttackPending = true;

            SaveGame(game);
            return RedirectToAction(nameof(Index));
        }

        /// <summary>
        /// Step 2 of the enemy turn: the monster deals damage, poison ticks,
        /// and the game checks for defeat or a new turn.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResolveEnemyAttack()
        {
            var game = LoadGame();

            if (game == null)
                return RedirectToAction(nameof(Index));

            if (game.GameOver || !game.EnemyTurnPending || !game.EnemyAttackPending)
                return RedirectToAction(nameof(Index));

            game.PreviousPlayerHealth = game.PlayerHealth;
            game.PreviousEnemyHealth = game.EnemyHealth;

            _battleService.EnemyAttack(game);

            if (!game.GameOver)
                _battleService.ApplyPoisonTick(game);

            game.EnemyAttackPending = false;
            game.EnemyTurnPending = false;
            if (game.PlayerHealth <= 0)
            {
                game.BattleMessage = "Defeat!";
                _logger.LogInformation("Player was defeated on level {Level} in adventure {AdventureId}.",
                    game.Level, game.AdventureId);
                await _bestRecordRepository.RecordIfHigherAsync(game.AdventureId, GetRecordPlayerKey(), game.Level);
            }
            else if (game.EnemyHealth <= 0)
            {
                _battleService.AdvanceToNextMonster(game);
                await _bestRecordRepository.RecordIfHigherAsync(game.AdventureId, GetRecordPlayerKey(), game.Level);
            }
            else
            {
                game.CurrentQuestionId = null;
                game.QuestionAnswered = false;
                game.LastAnswerWasCorrect = false;
                game.BattleMessage = "Choose a move!";
            }

            SaveGame(game);
            return RedirectToAction(nameof(Index));
        }

        /// <summary>
        /// Starts the same adventure again from level 1.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Restart()
        {
            var currentGame = LoadGame();
            var game = _battleService.StartBattle();
            if (currentGame != null) game.AdventureId = currentGame.AdventureId;
            SaveGame(game);
            _logger.LogInformation("A battle was restarted for adventure {AdventureId}.", game.AdventureId);

            return RedirectToAction(nameof(Index));
        }

        /// <summary>
        /// Reads the current game from the session (null if no game is started).
        /// </summary>
        private GameState? LoadGame()
        {
            var json = HttpContext.Session.GetString(GameSessionKey);

            if (string.IsNullOrEmpty(json))
                return null;

            return JsonSerializer.Deserialize<GameState>(json);
        }

        /// <summary>
        /// Stores the game in the session as JSON.
        /// </summary>
        private void SaveGame(GameState game)
        {
            HttpContext.Session.SetString(
                GameSessionKey,
                JsonSerializer.Serialize(game));
        }

        /// <summary>
        /// Key used to save the best level. Signed-in users use their user id.
        /// Guests get a random id in a cookie so their record is also remembered.
        /// </summary>
        private string GetRecordPlayerKey()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!string.IsNullOrWhiteSpace(userId))
                return $"user:{userId}";

            var guestKey = Request.Cookies[GuestRecordCookie];
            if (string.IsNullOrWhiteSpace(guestKey))
            {
                guestKey = Guid.NewGuid().ToString("N");
                Response.Cookies.Append(GuestRecordCookie, guestKey, new CookieOptions
                {
                    HttpOnly = true,
                    Secure = Request.IsHttps,
                    SameSite = SameSiteMode.Lax,
                    IsEssential = true,
                    MaxAge = TimeSpan.FromDays(365)
                });
            }

            return $"guest:{guestKey}";
        }

    }
}
