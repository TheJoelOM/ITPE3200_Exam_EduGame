using EduGameMVC.Models;
using EduGameMVC.Services;
using NSubstitute;

namespace EduGameMVC.Tests.Services;

/// <summary>
/// Unit tests for the game rules in BattleService.
/// IBattleRandom is replaced with a NSubstitute fake, so the "dice rolls" always give the lowest value
/// and the expected damage is always the same.
/// </summary>
public class BattleServiceTests
{
    private readonly IBattleRandom _random = Substitute.For<IBattleRandom>();
    private readonly BattleService _battleService;

    public BattleServiceTests()
    {
        // Light attack = 6, heavy attack = 12, enemy attack = 5.
        _random.Next(6, 13).Returns(6);
        _random.Next(12, 19).Returns(12);
        _random.Next(5, 11).Returns(5);
        _battleService = new BattleService(_random);
    }

    // ---------- Positive tests ----------

    // Test: a correct Easy answer gives 4 SP and increases the streak.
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

    // Test: a correct Medium answer gives 6 SP (the answer check ignores upper/lower case).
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

    // Test: a correct Hard answer gives 8 SP.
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

    // Test: Heavy attack costs 3 SP and deals 12 damage (80 - 12 = 68).
    [Fact]
    public void UseMove_HeavyAttackWithEnoughSp_DealsDamageAndSpendsPoints()
    {
        var game = new GameState { SpecialPoints = 3 };

        var moveSucceeded = _battleService.UseMove(game, "Heavy");

        Assert.True(moveSucceeded);
        Assert.Equal(0, game.SpecialPoints);
        Assert.Equal(68, game.EnemyHealth);
    }

    // Test: level 2 monster has 100 HP and hits 2 harder (5 + 2 = 7, so 100 - 7 = 93).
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

    // Test: there are 4 different monsters, and level 5 starts over with the first one.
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

    // ---------- Negative tests ----------

    // Test: a wrong answer gives no SP.
    [Fact]
    public void SubmitAnswer_WrongAnswer_AwardsNoSp()
    {
        var game = new GameState { SpecialPoints = 7 };

        var outcome = _battleService.SubmitAnswer(game, "B", "A", "Easy");

        Assert.False(outcome.IsCorrect);
        Assert.Equal(0, outcome.Reward);
        Assert.Equal(7, game.SpecialPoints);
    }

    // Test: a wrong answer resets the streak to 0.
    [Fact]
    public void SubmitAnswer_WrongAnswer_ResetsCorrectAnswerStreak()
    {
        var game = new GameState { CorrectAnswerStreak = 4 };

        _battleService.SubmitAnswer(game, "B", "A", "Medium");

        Assert.Equal(0, game.CorrectAnswerStreak);
    }

    // Test: Heavy attack is rejected with too little SP, and nothing changes.
    [Fact]
    public void UseMove_HeavyAttackWithoutEnoughSp_FailsWithoutChangingState()
    {
        var game = new GameState { SpecialPoints = 2 };

        var moveSucceeded = _battleService.UseMove(game, "Heavy");

        Assert.False(moveSucceeded);
        Assert.Equal(2, game.SpecialPoints);
        Assert.Equal(80, game.EnemyHealth);
    }

    // Test: Heal is rejected at full health, so no SP is wasted.
    [Fact]
    public void UseMove_HealAtFullHealth_IsRejectedWithoutSpendingPoints()
    {
        var game = new GameState { SpecialPoints = 12, PlayerHealth = 100 };

        var moveSucceeded = _battleService.UseMove(game, "Heal");

        Assert.False(moveSucceeded);
        Assert.Equal(12, game.SpecialPoints);
        Assert.Equal(100, game.PlayerHealth);
    }
}
