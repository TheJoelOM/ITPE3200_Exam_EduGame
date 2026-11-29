using EduGameMVC.Models;
using EduGameMVC.Services;
using NSubstitute;

namespace EduGameMVC.Tests.Services;

public class BattleServiceTests
{
    private readonly IBattleRandom _random = Substitute.For<IBattleRandom>();
    private readonly BattleService _battleService;

    public BattleServiceTests()
    {
        _random.Next(6, 13).Returns(6);
        _random.Next(12, 19).Returns(12);
        _random.Next(5, 11).Returns(5);
        _battleService = new BattleService(_random);
    }

    [Fact]
    public void SubmitAnswer_CorrectEasyAnswer_AwardsFourSp()
    {
        var game = new GameState();

        var outcome = _battleService.SubmitAnswer(game, "A", "A", "Easy");

        Assert.True(outcome.IsCorrect);
        Assert.Equal(4, outcome.Reward);
        Assert.Equal(4, game.SpecialPoints);
        Assert.Equal(1, game.EasyQuestionsAnswered);
        Assert.Equal(1, game.CorrectAnswerStreak);
    }

    [Fact]
    public void SubmitAnswer_CorrectMediumAnswer_AwardsSixSp()
    {
        var game = new GameState();

        var outcome = _battleService.SubmitAnswer(game, "B", "b", "Medium");

        Assert.True(outcome.IsCorrect);
        Assert.Equal(6, outcome.Reward);
        Assert.Equal(6, game.SpecialPoints);
        Assert.Equal(1, game.MediumQuestionsAnswered);
        Assert.Equal(1, game.CorrectAnswerStreak);
    }

    [Fact]
    public void SubmitAnswer_CorrectHardAnswer_AwardsEightSp()
    {
        var game = new GameState();

        var outcome = _battleService.SubmitAnswer(game, "D", "D", "Hard");

        Assert.True(outcome.IsCorrect);
        Assert.Equal(8, outcome.Reward);
        Assert.Equal(8, game.SpecialPoints);
        Assert.Equal(1, game.HardQuestionsAnswered);
        Assert.Equal(1, game.CorrectAnswerStreak);
    }

    [Fact]
    public void UseMove_HeavyAttackWithEnoughSp_DealsDamageAndSpendsPoints()
    {
        var game = new GameState { SpecialPoints = 3 };

        var moveSucceeded = _battleService.UseMove(game, "Heavy");

        Assert.True(moveSucceeded);
        Assert.Equal(0, game.SpecialPoints);
        Assert.Equal(68, game.EnemyHealth);
    }

    [Fact]
    public void AdvanceToNextMonster_LevelTwoHasOneHundredHpAndTwoMoreDamage()
    {
        var game = _battleService.StartBattle();
        game.EnemyHealth = 0;

        _battleService.AdvanceToNextMonster(game);
        _battleService.EnemyAttack(game);

        Assert.Equal(80, _battleService.StartBattle().EnemyHealth);
        Assert.Equal(2, game.Level);
        Assert.Equal(100, game.EnemyMaxHealth);
        Assert.Equal(100, game.EnemyHealth);
        Assert.Equal(93, game.PlayerHealth);
    }

    [Fact]
    public void GetMonsterForLevel_LevelFiveCyclesBackToFirstMonster()
    {
        var firstMonster = _battleService.GetMonsterForLevel(1);
        var levelFiveMonster = _battleService.GetMonsterForLevel(5);
        var firstFour = Enumerable.Range(1, 4)
            .Select(level => _battleService.GetMonsterForLevel(level).ImagePath)
            .Distinct()
            .Count();

        Assert.Equal(firstMonster, levelFiveMonster);
        Assert.Equal(4, firstFour);
    }

    [Fact]
    public void SubmitAnswer_WrongAnswer_AwardsNoSp()
    {
        var game = new GameState { SpecialPoints = 7 };

        var outcome = _battleService.SubmitAnswer(game, "B", "A", "Easy");

        Assert.False(outcome.IsCorrect);
        Assert.Equal(0, outcome.Reward);
        Assert.Equal(7, game.SpecialPoints);
    }

    [Fact]
    public void SubmitAnswer_WrongAnswer_ResetsCorrectAnswerStreak()
    {
        var game = new GameState { CorrectAnswerStreak = 4 };

        _battleService.SubmitAnswer(game, "B", "A", "Medium");

        Assert.Equal(0, game.CorrectAnswerStreak);
    }

    [Fact]
    public void SubmitAnswer_WrongAnswer_StillAllowsPlayerToChooseMove()
    {
        var game = new GameState();
        _battleService.SubmitAnswer(game, "B", "A", "Easy");

        var moveSucceeded = _battleService.UseMove(game, "Block");

        Assert.True(game.QuestionAnswered);
        Assert.True(moveSucceeded);
        Assert.True(game.BlockNextAttack);
    }

    [Fact]
    public void UseMove_HeavyAttackWithoutEnoughSp_FailsWithoutChangingState()
    {
        var game = new GameState { SpecialPoints = 2 };

        var moveSucceeded = _battleService.UseMove(game, "Heavy");

        Assert.False(moveSucceeded);
        Assert.Equal(2, game.SpecialPoints);
        Assert.Equal(80, game.EnemyHealth);
    }

    [Fact]
    public void UseMove_HealAtFullHealth_IsRejectedWithoutSpendingPoints()
    {
        var game = new GameState { SpecialPoints = 12, PlayerHealth = 100 };

        var moveSucceeded = _battleService.UseMove(game, "Heal");

        Assert.False(moveSucceeded);
        Assert.Equal(12, game.SpecialPoints);
        Assert.Equal(100, game.PlayerHealth);
    }

    [Fact]
    public void UseMove_PoisonTwice_DurationDoesNotExceedFiveTurns()
    {
        var game = new GameState { SpecialPoints = 16 };

        Assert.True(_battleService.UseMove(game, "Poison"));
        Assert.True(_battleService.UseMove(game, "Poison"));

        Assert.Equal(5, game.EnemyPoisonTurnsRemaining);
        Assert.Equal(0, game.SpecialPoints);
    }
}
