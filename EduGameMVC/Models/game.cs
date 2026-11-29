namespace EduGameMVC.Models
{
    public class GameState
    {
        public int PlayerHealth { get; set; } = 100;
        public int EnemyHealth { get; set; } = 100;
        public int EnemyMaxHealth { get; set; } = 100;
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
        public bool EnemyTurnPending { get; set; } = false;
        public bool EnemyAttackPending { get; set; } = false;

        public bool BlockNextAttack { get; set; } = false;
        public int EnemyPoisonTurnsRemaining { get; set; } = 0;

        public int PreviousPlayerHealth { get; set; } = 100;
        public int PreviousEnemyHealth { get; set; } = 100;

        public string BattleMessage { get; set; } = "Choose a move!";
    }
}
