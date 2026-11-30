namespace EduGameAPI.Dtos;

// Request bodies for the battle endpoints.
public record AnswerRequest(string Option);

public record AttackRequest(string Move);

// The question as the player sees it. CorrectOption is left out on purpose.
public record QuestionForPlayerDto(
    int Id,
    string QuestionText,
    string OptionA,
    string OptionB,
    string OptionC,
    string OptionD,
    string Difficulty,
    string Subject);

// The game state sent to the React app after every battle action.
public record BattleStateDto(
    int PlayerHealth,
    int EnemyHealth,
    int SpecialPoints,
    bool QuestionAnswered,
    bool GameOver,
    bool EnemyTurnPending,
    bool EnemyAttackPending,
    int EnemyPoisonTurnsRemaining,
    string BattleMessage,
    QuestionForPlayerDto? CurrentQuestion);
