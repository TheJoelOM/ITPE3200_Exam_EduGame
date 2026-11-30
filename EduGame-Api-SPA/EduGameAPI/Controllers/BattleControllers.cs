using System.Security.Claims;
using System.Text.Json;
using EduGameAPI.Dtos;
using EduGameAPI.Models;
using EduGameAPI.Repositories;
using EduGameAPI.Services;
using Microsoft.AspNetCore.Mvc;

namespace EduGameAPI.Controllers;

/// <summary>
/// REST API for the battle (/api/battle). The game state is kept in the server session,
/// and every endpoint returns a BattleStateDto that the React app draws.
/// </summary>
[ApiController]
[Route("api/battle")]
public class BattleController : ControllerBase
{
    private const string SessionKey = "CurrentGame";

    private readonly BattleService _battle;
    private readonly IQuestionRepository _questions;
    private readonly IAdventureRepository _adventures;
    private readonly ILogger<BattleController> _logger;

    public BattleController(BattleService battle, IQuestionRepository questions,
        IAdventureRepository adventures, ILogger<BattleController> logger)
    {
        _battle = battle;
        _questions = questions;
        _adventures = adventures;
        _logger = logger;
    }

    private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

    /// <summary>
    /// Reads the game from the session (null if no game is started).
    /// </summary>
    private GameState? LoadGame()
    {
        var json = HttpContext.Session.GetString(SessionKey);
        if (string.IsNullOrEmpty(json))
            return null;

        var game = JsonSerializer.Deserialize<GameState>(json);

        // Only return the game if it belongs to the user who is asking.
        if (game?.AdventureOwnerId != CurrentUserId)
            return null;

        return game;
    }

    /// <summary>
    /// Stores the game in the session as JSON.
    /// </summary>
    private void SaveGame(GameState game)
    {
        HttpContext.Session.SetString(SessionKey, JsonSerializer.Serialize(game));
    }

    /// <summary>
    /// Builds the DTO sent to the React app, and picks a new question if needed.
    /// </summary>
    private async Task<BattleStateDto> GetState(GameState game)
    {
        var questionOwner = game.AdventureId is null ? null : game.AdventureOwnerId;

        Question? question = null;
        if (game.CurrentQuestionId is int id)
            question = await _questions.GetByIdAsync(id);

        if (question != null && !QuestionRepository.IsPlayable(question, questionOwner, game.AdventureSubjects))
            question = null;

        if (question == null && !game.QuestionAnswered && !game.GameOver && !game.EnemyTurnPending)
        {
            question = await _questions.GetRandomForBattleAsync(questionOwner, game.AdventureSubjects);
            game.CurrentQuestionId = question?.Id;

            if (question == null)
            {
                _logger.LogWarning("No playable questions left for adventure {AdventureId}", game.AdventureId);
                game.GameOver = true;
                game.BattleMessage = "No matching questions remain. Add a matching question before playing again.";
            }

            SaveGame(game);
        }

        QuestionForPlayerDto? visibleQuestion = null;
        if (question != null)
        {
            visibleQuestion = new QuestionForPlayerDto(
                question.Id, question.QuestionText, question.OptionA, question.OptionB,
                question.OptionC, question.OptionD, question.Difficulty, question.Subject);
        }

        return new BattleStateDto(
            game.PlayerHealth, game.EnemyHealth, game.SpecialPoints, game.QuestionAnswered,
            game.GameOver, game.EnemyTurnPending, game.EnemyAttackPending,
            game.EnemyPoisonTurnsRemaining, game.BattleMessage, visibleQuestion);
    }

    /// <summary>
    /// POST /api/battle/start - starts the standard game, or a custom adventure if adventureId is given.
    /// </summary>
    [HttpPost("start")]
    public async Task<ActionResult<BattleStateDto>> Start([FromQuery] int? adventureId = null)
    {
        var game = _battle.StartBattle();
        game.AdventureOwnerId = CurrentUserId;
        game.AdventureId = adventureId;

        // A custom adventure needs a signed-in owner and at least one subject.
        if (adventureId is int id)
        {
            var userId = CurrentUserId;
            if (userId == null)
            {
                _logger.LogWarning("Anonymous user tried to start adventure {AdventureId}", id);
                return Unauthorized(new { message = "Sign in to play your adventure." });
            }

            var adventure = await _adventures.GetByIdAsync(id, userId);
            if (adventure == null)
            {
                _logger.LogWarning("User {UserId} tried to start missing adventure {AdventureId}", userId, id);
                return NotFound(new { message = "That adventure is no longer available." });
            }

            game.AdventureSubjects = adventure.Subjects.Select(s => s.Name.Trim()).ToArray();
            if (game.AdventureSubjects.Length == 0)
                return BadRequest(new { message = "Choose at least one subject in this adventure." });
        }

        var questionOwner = adventureId is null ? null : game.AdventureOwnerId;
        var firstQuestion = await _questions.GetRandomForBattleAsync(questionOwner, game.AdventureSubjects);

        if (firstQuestion == null)
        {
            _logger.LogWarning("Battle could not start: no questions for adventure {AdventureId}", adventureId);
            var message = adventureId is null
                ? "No standard questions are available."
                : "Add a question whose subject matches one of this adventure's subjects.";
            return BadRequest(new { message });
        }

        game.CurrentQuestionId = firstQuestion.Id;
        SaveGame(game);
        _logger.LogInformation("Battle started for adventure {AdventureId} by user {UserId}", adventureId, CurrentUserId);
        return Ok(await GetState(game));
    }

    /// <summary>
    /// GET /api/battle - the current game state.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<BattleStateDto>> Get()
    {
        var game = LoadGame();
        if (game == null)
            return NotFound(new { message = "Start a battle first." });

        return Ok(await GetState(game));
    }

    /// <summary>
    /// POST /api/battle/answer - checks the answer. A correct answer gives SP.
    /// </summary>
    [HttpPost("answer")]
    public async Task<ActionResult<BattleStateDto>> Answer([FromBody] AnswerRequest request)
    {
        var game = LoadGame();
        if (game == null)
            return NotFound();

        if (game.GameOver || game.EnemyTurnPending || game.QuestionAnswered || game.CurrentQuestionId == null)
        {
            _logger.LogWarning("Answer sent at the wrong time in the battle");
            return BadRequest(new { message = "Not ready for an answer." });
        }

        var option = request.Option?.Trim().ToUpper();
        if (option != "A" && option != "B" && option != "C" && option != "D")
            return BadRequest(new { message = "Choose A, B, C or D." });

        var question = await _questions.GetByIdAsync(game.CurrentQuestionId.Value);
        var questionOwner = game.AdventureId is null ? null : game.AdventureOwnerId;
        if (question == null || !QuestionRepository.IsPlayable(question, questionOwner, game.AdventureSubjects))
        {
            // The question was deleted or changed during the battle, so pick a new one.
            game.CurrentQuestionId = null;
            return Ok(await GetState(game));
        }

        game.LastAnswerWasCorrect = option == question.CorrectOption;
        var reward = 0;
        if (game.LastAnswerWasCorrect)
            reward = _battle.AwardCorrectAnswer(game, question.Difficulty);

        game.QuestionAnswered = true;
        game.BattleMessage = game.LastAnswerWasCorrect
            ? $"Correct! You earned {reward} SP. Choose a move."
            : "Incorrect. You earned 0 SP. Choose a move.";

        SaveGame(game);
        _logger.LogInformation("Question {QuestionId} answered. Correct: {Correct}", question.Id, game.LastAnswerWasCorrect);
        return Ok(await GetState(game));
    }

    /// <summary>
    /// POST /api/battle/attack - uses a move. After this it is the enemy's turn.
    /// </summary>
    [HttpPost("attack")]
    public async Task<ActionResult<BattleStateDto>> Attack([FromBody] AttackRequest request)
    {
        var game = LoadGame();
        if (game == null)
            return NotFound();

        if (game.GameOver || !game.QuestionAnswered || game.EnemyTurnPending || game.EnemyAttackPending)
        {
            _logger.LogWarning("Move sent at the wrong time in the battle");
            return BadRequest(new { message = "Not ready for a move." });
        }

        game.PreviousEnemyHealth = game.EnemyHealth;
        if (!_battle.UseMove(game, request.Move ?? ""))
        {
            _logger.LogWarning("Move {Move} was rejected (unknown move or not enough SP)", request.Move);
            return BadRequest(new { message = "Invalid move or not enough SP." });
        }

        game.BattleMessage = request.Move switch
        {
            "Light" => "You used Light Attack!",
            "Heavy" => "You used Heavy Attack!",
            "Block" => "You blocked the next attack!",
            "Heal" => "You healed!",
            "Fireball" => "You used Fireball!",
            "Poison" => "The monster is poisoned!",
            _ => "You used a move!"
        };

        if (game.GameOver)
        {
            game.BattleMessage = "Victory!";
            _logger.LogInformation("Player won the battle in adventure {AdventureId}", game.AdventureId);
        }
        else
        {
            game.EnemyTurnPending = true;
        }

        SaveGame(game);
        return Ok(await GetState(game));
    }

    /// <summary>
    /// POST /api/battle/enemy-turn - step 1 of the enemy turn (only changes the message).
    /// </summary>
    [HttpPost("enemy-turn")]
    public async Task<ActionResult<BattleStateDto>> EnemyTurn()
    {
        var game = LoadGame();
        if (game == null)
            return NotFound();

        if (game.GameOver || !game.EnemyTurnPending || game.EnemyAttackPending)
            return BadRequest(new { message = "Enemy cannot attack yet." });

        game.PreviousEnemyHealth = game.EnemyHealth;
        game.EnemyAttackPending = true;
        game.BattleMessage = "The monster attacks!";

        SaveGame(game);
        return Ok(await GetState(game));
    }

    /// <summary>
    /// POST /api/battle/resolve-enemy-attack - step 2: the monster attacks and poison ticks.
    /// </summary>
    [HttpPost("resolve-enemy-attack")]
    public async Task<ActionResult<BattleStateDto>> ResolveEnemyAttack()
    {
        var game = LoadGame();
        if (game == null)
            return NotFound();

        if (game.GameOver || !game.EnemyTurnPending || !game.EnemyAttackPending)
            return BadRequest(new { message = "No attack to resolve." });

        game.PreviousPlayerHealth = game.PlayerHealth;
        game.PreviousEnemyHealth = game.EnemyHealth;

        _battle.EnemyAttack(game);
        if (!game.GameOver)
            _battle.ApplyPoisonTick(game);

        game.EnemyTurnPending = false;
        game.EnemyAttackPending = false;
        game.CurrentQuestionId = null;
        game.QuestionAnswered = false;
        game.LastAnswerWasCorrect = false;

        if (game.PlayerHealth <= 0)
        {
            game.BattleMessage = "Defeat!";
            _logger.LogInformation("Player was defeated in adventure {AdventureId}", game.AdventureId);
        }
        else if (game.EnemyHealth <= 0)
        {
            game.BattleMessage = "Victory!";
            _logger.LogInformation("Player won the battle in adventure {AdventureId}", game.AdventureId);
        }
        else
        {
            game.BattleMessage = "Answer the next question.";
        }

        SaveGame(game);
        return Ok(await GetState(game));
    }

    /// <summary>
    /// POST /api/battle/restart - starts the same adventure again.
    /// </summary>
    [HttpPost("restart")]
    public Task<ActionResult<BattleStateDto>> Restart([FromQuery] int? adventureId = null)
    {
        _logger.LogInformation("Battle restarted");
        return Start(adventureId ?? LoadGame()?.AdventureId);
    }
}
