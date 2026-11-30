namespace EduGameMVC.Models
{
    /// <summary>
    /// Everything about the current battle. Stored in the session as JSON, not in the database.
    /// </summary>
    public class GameState
    {
        public int PlayerHealth { get; set; } = 100;
        public int EnemyHealth { get; set; } = 80;
        public int EnemyMaxHealth { get; set; } = 80;
        public int Level { get; set; } = 1;
        public int SpecialPoints { get; set; } = 0;
        public int CorrectAnswerStreak { get; set; } = 0;
        public int EasyQuestionsAnswered { get; set; } = 0;
        public int MediumQuestionsAnswered { get; set; } = 0;
        public int HardQuestionsAnswered { get; set; } = 0;
        public int? CurrentQuestionId { get; set; }
        public bool QuestionAnswered { get; set; }
        public bool LastAnswerWasCorrect { get; set; }
        public int AdventureId { get; set; }

        public bool PlayerTurn { get; set; } = true;
        public bool GameOver { get; set; } = false;
        // The enemy turn has two steps so the view can animate between them.
        public bool EnemyTurnPending { get; set; } = false;
        public bool EnemyAttackPending { get; set; } = false;

        public bool BlockNextAttack { get; set; } = false;
        public int EnemyPoisonTurnsRemaining { get; set; } = 0;

        // Health before the last action, used to animate the health bars.
        public int PreviousPlayerHealth { get; set; } = 100;
        public int PreviousEnemyHealth { get; set; } = 80;

        public string BattleMessage { get; set; } = "Choose a move!";
    }
}
