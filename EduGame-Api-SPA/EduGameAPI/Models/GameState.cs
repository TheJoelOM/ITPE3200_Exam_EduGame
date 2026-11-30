namespace EduGameAPI.Models
{
    /// <summary>
    /// Everything about the current battle. Stored in the session as JSON, not in the database.
    /// </summary>
    public class GameState
    {
        public int PlayerHealth { get; set; } = 100;
        public int EnemyHealth { get; set; } = 100;
        public int SpecialPoints { get; set; } = 0;
        public int? CurrentQuestionId { get; set; }
        public bool QuestionAnswered { get; set; }
        public bool LastAnswerWasCorrect { get; set; }
        public int? AdventureId { get; set; }
        // Subject names in the adventure. Empty for the standard game.
        public string[] AdventureSubjects { get; set; } = [];
        public string? AdventureOwnerId { get; set; }

        public bool PlayerTurn { get; set; } = true;
        public bool GameOver { get; set; } = false;
        // The enemy turn has two steps (enemy-turn and resolve-enemy-attack).
        public bool EnemyTurnPending { get; set; } = false;
        public bool EnemyAttackPending { get; set; } = false;

        public bool BlockNextAttack { get; set; } = false;
        public int EnemyPoisonTurnsRemaining { get; set; } = 0;

        public int PreviousPlayerHealth { get; set; } = 100;
        public int PreviousEnemyHealth { get; set; } = 100;

        public string BattleMessage { get; set; } = "Choose a move!";
    }
}
