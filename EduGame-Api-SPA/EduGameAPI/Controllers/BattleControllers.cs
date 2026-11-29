using System.Text.Json;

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

    private readonly BattleService _battle;

    private readonly IQuestionRepository _questions;

 

    public BattleController(BattleService battle,

        IQuestionRepository questions)

    {

        _battle = battle;

        _questions = questions;

    }

 

    private GameState? LoadGame()

    {

        var json = HttpContext.Session.GetString(SessionKey);

        return string.IsNullOrEmpty(json)

            ? null : JsonSerializer.Deserialize<GameState>(json);

    }

 

    private void SaveGame(GameState game) =>

        HttpContext.Session.SetString(SessionKey,

            JsonSerializer.Serialize(game));

 

    private async Task<BattleStateDto> GetState(GameState game)

    {

        if (game.CurrentQuestionId == null &&

            !game.QuestionAnswered && !game.GameOver &&

            !game.EnemyTurnPending)

        {

            var next = await _questions.GetRandomForAdventureAsync(

                "Datasikkerhet", null, true);

 

            if (next == null)

            {

                game.QuestionAnswered = true;

                game.BattleMessage = "No questions available.";

            }

            else

                game.CurrentQuestionId = next.Id;

 

            SaveGame(game);

        }

 

        Question? q = game.CurrentQuestionId is int id

            ? await _questions.GetByIdAsync(id) : null;

        QuestionForPlayerDto? visible = q == null ? null : new(

            q.Id, q.QuestionText, q.OptionA, q.OptionB,

            q.OptionC, q.OptionD, q.Difficulty, q.Subject);

 

        return new BattleStateDto(

            game.PlayerHealth, game.EnemyHealth,

            game.SpecialPoints, game.QuestionAnswered,

            game.GameOver, game.EnemyTurnPending,

            game.EnemyAttackPending,

            game.EnemyPoisonTurnsRemaining,

            game.BattleMessage, visible);

    }

 

    [HttpPost("start")]

    public async Task<ActionResult<BattleStateDto>> Start()

    {

        var game = _battle.StartBattle();

        game.AdventureMode = "Datasikkerhet";

        game.AdventureSubject = "Datasikkerhet";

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

        if (question == null || question.OwnerId != null ||

            question.Subject != "Datasikkerhet")

            return BadRequest(new { message = "Question unavailable." });

 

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

    public Task<ActionResult<BattleStateDto>> Restart() => Start();

}