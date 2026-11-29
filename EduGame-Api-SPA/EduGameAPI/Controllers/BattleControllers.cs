using System.Text.Json;
using System.Security.Claims;

using EduGameAPI.Dtos;

using EduGameAPI.Models;

using EduGameAPI.Repositories;

using EduGameAPI.Services;

using Microsoft.AspNetCore.Mvc;

 

namespace EduGameAPI.Controllers;

 

[ApiController]

[Route("api/battle")]

public class BattleController : ControllerBase

{

    private const string SessionKey = "CurrentGame";

    private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

    private readonly BattleService _battle;

    private readonly IQuestionRepository _questions;
    private readonly StudyRepository _study;

 

    public BattleController(BattleService battle,

        IQuestionRepository questions, StudyRepository study)

    {

        _battle = battle;

        _questions = questions;
        _study = study;

    }

 

    private GameState? LoadGame()

    {

        var json = HttpContext.Session.GetString(SessionKey);

        var game = string.IsNullOrEmpty(json)

            ? null : JsonSerializer.Deserialize<GameState>(json);

        return game?.AdventureOwnerId == CurrentUserId ? game : null;

    }

 

    private void SaveGame(GameState game) =>

        HttpContext.Session.SetString(SessionKey,

            JsonSerializer.Serialize(game));

 

    private async Task<BattleStateDto> GetState(GameState game)
    {
        var questionOwner = game.AdventureId is null ? null : game.AdventureOwnerId;
        Question? question = game.CurrentQuestionId is int id
            ? await _questions.GetByIdAsync(id)
            : null;

        if (question is not null &&
            !QuestionRepository.IsPlayable(question, questionOwner, game.AdventureSubjects))
        {
            question = null;
        }

        if (question is null && !game.QuestionAnswered && !game.GameOver && !game.EnemyTurnPending)
        {
            question = await _questions.GetRandomForBattleAsync(questionOwner, game.AdventureSubjects);
            game.CurrentQuestionId = question?.Id;

            if (question is null)
            {
                game.GameOver = true;
                game.BattleMessage = "No matching questions remain. Add a matching question before playing again.";
            }

            SaveGame(game);
        }

        QuestionForPlayerDto? visible = question is null ? null : new(
            question.Id, question.QuestionText, question.OptionA, question.OptionB,
            question.OptionC, question.OptionD, question.Difficulty, question.Subject);

        return new BattleStateDto(
            game.PlayerHealth, game.EnemyHealth,
            game.SpecialPoints, game.QuestionAnswered,
            game.GameOver, game.EnemyTurnPending,
            game.EnemyAttackPending,
            game.EnemyPoisonTurnsRemaining,
            game.BattleMessage, visible);
    }

    [HttpPost("start")]
    public async Task<ActionResult<BattleStateDto>> Start([FromQuery] int? adventureId = null)
    {
        var game = _battle.StartBattle();
        game.AdventureOwnerId = CurrentUserId;
        game.AdventureId = adventureId;

        if (adventureId is int id)
        {
            if (CurrentUserId is not string ownerId)
                return Unauthorized(new { message = "Sign in to play your adventure." });

            var adventure = await _study.FindAdventure(id, ownerId);
            if (adventure is null)
                return NotFound(new { message = "That adventure is no longer available." });

            game.AdventureSubjects = adventure.Subjects.Select(subject => subject.Name.Trim()).ToArray();
            if (game.AdventureSubjects.Length == 0)
                return BadRequest(new { message = "Choose at least one subject in this adventure." });
        }

        var questionOwner = adventureId is null ? null : game.AdventureOwnerId;
        var first = await _questions.GetRandomForBattleAsync(questionOwner, game.AdventureSubjects);

        if (first is null)
        {
            return BadRequest(new
            {
                message = adventureId is null
                    ? "No standard questions are available."
                    : "Add a question whose subject matches one of this adventure's subjects."
            });
        }

        game.CurrentQuestionId = first.Id;
        SaveGame(game);
        return Ok(await GetState(game));
    }

    [HttpGet]

    public async Task<ActionResult<BattleStateDto>> Get()

    {

        var game = LoadGame();

        if (game == null)

            return NotFound(new { message = "Start a battle first." });

        return Ok(await GetState(game));

    }

 

    [HttpPost("answer")]

    public async Task<ActionResult<BattleStateDto>> Answer(

        [FromBody] AnswerRequest request)

    {

        var game = LoadGame();

        if (game == null) return NotFound();

        if (game.GameOver || game.EnemyTurnPending ||

            game.QuestionAnswered || game.CurrentQuestionId == null)

            return BadRequest(new { message = "Not ready for an answer." });

 

        var option = request.Option?.Trim().ToUpperInvariant();

        if (option is not ("A" or "B" or "C" or "D"))

            return BadRequest(new { message = "Choose A, B, C or D." });

 

        var question = await _questions.GetByIdAsync(

            game.CurrentQuestionId.Value);

        var questionOwner = game.AdventureId is null ? null : game.AdventureOwnerId;
        if (question is null || !QuestionRepository.IsPlayable(question, questionOwner, game.AdventureSubjects))
        {
            game.CurrentQuestionId = null;
            return Ok(await GetState(game));
        }

 

        game.LastAnswerWasCorrect = option == question.CorrectOption;

        var reward = game.LastAnswerWasCorrect

            ? _battle.AwardCorrectAnswer(game, question.Difficulty)

            : 0;

        game.QuestionAnswered = true;

        game.BattleMessage = game.LastAnswerWasCorrect

            ? $"Correct! You earned {reward} SP. Choose a move."

            : "Incorrect. You earned 0 SP. Choose a move.";

        SaveGame(game);

        return Ok(await GetState(game));

    }

 

    [HttpPost("attack")]

    public async Task<ActionResult<BattleStateDto>> Attack(

        [FromBody] AttackRequest request)

    {

        var game = LoadGame();

        if (game == null) return NotFound();

        if (game.GameOver || !game.QuestionAnswered ||

            game.EnemyTurnPending || game.EnemyAttackPending)

            return BadRequest(new { message = "Not ready for a move." });

 

        game.PreviousEnemyHealth = game.EnemyHealth;

        if (!_battle.UseMove(game, request.Move ?? ""))

            return BadRequest(new { message = "Invalid move or not enough SP." });

 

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

            game.BattleMessage = "Victory!";

        else

            game.EnemyTurnPending = true;

 

        SaveGame(game);

        return Ok(await GetState(game));

    }

 

    [HttpPost("enemy-turn")]

    public async Task<ActionResult<BattleStateDto>> EnemyTurn()

    {

        var game = LoadGame();

        if (game == null) return NotFound();

        if (game.GameOver || !game.EnemyTurnPending ||

            game.EnemyAttackPending)

            return BadRequest(new { message = "Enemy cannot attack yet." });

 

        game.PreviousEnemyHealth = game.EnemyHealth;

        game.EnemyAttackPending = true;

        game.BattleMessage = "The monster attacks!";

        SaveGame(game);

        return Ok(await GetState(game));

    }

 

    [HttpPost("resolve-enemy-attack")]

    public async Task<ActionResult<BattleStateDto>> ResolveEnemyAttack()

    {

        var game = LoadGame();

        if (game == null) return NotFound();

        if (game.GameOver || !game.EnemyTurnPending ||

            !game.EnemyAttackPending)

            return BadRequest(new { message = "No attack to resolve." });

 

        game.PreviousPlayerHealth = game.PlayerHealth;

        game.PreviousEnemyHealth = game.EnemyHealth;

        _battle.EnemyAttack(game);

        if (!game.GameOver) _battle.ApplyPoisonTick(game);

 

        game.EnemyTurnPending = false;

        game.EnemyAttackPending = false;

        game.CurrentQuestionId = null;

        game.QuestionAnswered = false;

        game.LastAnswerWasCorrect = false;

        game.BattleMessage = game.PlayerHealth <= 0 ? "Defeat!"

            : game.EnemyHealth <= 0 ? "Victory!"

            : "Answer the next question.";

 

        SaveGame(game);

        return Ok(await GetState(game));

    }

 

    [HttpPost("restart")]

    public Task<ActionResult<BattleStateDto>> Restart([FromQuery] int? adventureId = null) =>
        Start(adventureId ?? LoadGame()?.AdventureId);

}
