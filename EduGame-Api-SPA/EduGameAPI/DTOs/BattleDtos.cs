namespace EduGameAPI.Dtos;

 

public record AnswerRequest(string Option);

public record AttackRequest(string Move);

 

public record QuestionForPlayerDto(

    int Id,

    string QuestionText,

    string OptionA,

    string OptionB,

    string OptionC,

    string OptionD,

    string Difficulty,

    string Subject);

 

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