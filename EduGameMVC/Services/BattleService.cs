using EduGameMVC.Models;

namespace EduGameMVC.Services
{
    /// <summary>
    /// Result of answering a question: was it correct, and how many SP were earned.
    /// </summary>
    public class AnswerOutcome
    {
        public bool IsCorrect { get; set; }
        public int Reward { get; set; }
    }

    /// <summary>
    /// Game rules for the battle: moves, damage, special points (SP), poison and levels.
    /// It does not use the database, which makes it easy to unit test.
    /// </summary>
    public class BattleService
    {
        private const int MaxHealth = 100;
        private const int BaseEnemyHealth = 80;
        private const int EnemyHealthPerLevel = 20;
        private const int EnemyDamagePerLevel = 2;
        private const int PoisonDamagePerTurn = 6;
        private const int PoisonDuration = 5;

        // The monsters cycle in this order: level 1, 2, 3, 4, then back to the first one.
        private static readonly (string Name, string ImagePath)[] Monsters =
        [
            ("Sunflower", "/images/game/Enemy1.png"),
            ("Phone Monster", "/images/game/Phone_Monster.png"),
            ("Robot Monster", "/images/game/robot_monster.png"),
            ("Snake Monster", "/images/game/Snake_Monster.png")
        ];

        private readonly IBattleRandom _random;

        public BattleService(IBattleRandom random)
        {
            _random = random;
        }

        /// <summary>
        /// Creates a new game at level 1 with full health.
        /// </summary>
        public GameState StartBattle()
        {
            return new GameState();
        }

        /// <summary>
        /// Returns the monster for a level. The % makes the list repeat after the last monster.
        /// </summary>
        public (string Name, string ImagePath) GetMonsterForLevel(int level)
        {
            var index = (Math.Max(1, level) - 1) % Monsters.Length;
            return Monsters[index];
        }

        /// <summary>
        /// Goes to the next level. Each level the monster gets 20 more HP and hits 2 harder.
        /// </summary>
        public void AdvanceToNextMonster(GameState game)
        {
            game.Level++;
            game.EnemyMaxHealth = BaseEnemyHealth + EnemyHealthPerLevel * (game.Level - 1);
            game.EnemyHealth = game.EnemyMaxHealth;
            game.PreviousEnemyHealth = 0;
            game.EnemyPoisonTurnsRemaining = 0;
            game.EnemyTurnPending = false;
            game.EnemyAttackPending = false;
            game.CurrentQuestionId = null;
            game.QuestionAnswered = false;
            game.LastAnswerWasCorrect = false;
            game.GameOver = false;
            game.BattleMessage = $"Monster defeated! Level {game.Level} begins.";
        }

        /// <summary>
        /// Uses a move. Returns false if the move is unknown or the player does not have enough SP.
        /// </summary>
        public bool UseMove(GameState game, string move)
        {
            if (!CanPlayerAct(game))
                return false;

            switch (move)
            {
                case "Light":
                    DamageEnemy(game, _random.Next(6, 13));
                    break;

                case "Heavy":
                    if (!SpendSpecialPoints(game, 3))
                        return false;

                    DamageEnemy(game, _random.Next(12, 19));
                    break;

                case "Block":
                    game.BlockNextAttack = true;
                    break;

                case "Heal":
                    if (game.PlayerHealth >= MaxHealth ||
                        !SpendSpecialPoints(game, 12))
                    {
                        return false;
                    }

                    game.PlayerHealth = Math.Min(
                        MaxHealth,
                        game.PlayerHealth + (int)(MaxHealth * 0.40));
                    break;

                case "Fireball":
                    if (!SpendSpecialPoints(game, 10))
                        return false;

                    DamageEnemy(game, 30);
                    break;

                case "Poison":
                    if (!SpendSpecialPoints(game, 8))
                        return false;

                    // Reapplying Poison refreshes its duration without stacking damage.
                    game.EnemyPoisonTurnsRemaining = PoisonDuration;
                    break;

                default:
                    return false;
            }

            return true;
        }

        /// <summary>
        /// The monster attacks. Damage is halved (rounded up) if the player used Block.
        /// </summary>
        public void EnemyAttack(GameState game)
        {
            if (game.GameOver)
                return;

            int damage = _random.Next(5, 11) + EnemyDamagePerLevel * (game.Level - 1);

            if (game.BlockNextAttack)
            {
                damage = (damage + 1) / 2;
                game.BlockNextAttack = false;
            }

            game.PlayerHealth -= damage;
            CheckGameOver(game);
        }

        /// <summary>
        /// Poison deals 6 damage per enemy turn for up to 5 turns.
        /// </summary>
        public void ApplyPoisonTick(GameState game)
        {
            if (game.GameOver || game.EnemyPoisonTurnsRemaining <= 0)
                return;

            game.EnemyHealth -= PoisonDamagePerTurn;
            game.EnemyPoisonTurnsRemaining--;

            CheckGameOver(game);
        }

        /// <summary>
        /// Adds SP to the player (not after the game is over).
        /// </summary>
        public void AwardSpecialPoints(GameState game, int amount)
        {
            if (game.GameOver || amount <= 0)
                return;

            game.SpecialPoints += amount;
        }

        /// <summary>
        /// Harder questions give more SP: Easy 4, Medium 6, Hard 8.
        /// </summary>
        public int AwardCorrectAnswer(GameState game, string difficulty)
        {
            var reward = difficulty switch
            {
                "Easy" => 4,
                "Medium" => 6,
                "Hard" => 8,
                _ => 0
            };
            AwardSpecialPoints(game, reward);
            return reward;
        }

        /// <summary>
        /// Checks an answer, gives SP and updates the streak and the answer statistics.
        /// </summary>
        public AnswerOutcome SubmitAnswer(GameState game, string selectedOption, string correctOption, string difficulty)
        {
            var isCorrect = string.Equals(selectedOption, correctOption, StringComparison.OrdinalIgnoreCase);
            var reward = 0;
            game.LastAnswerWasCorrect = isCorrect;

            if (isCorrect)
            {
                reward = AwardCorrectAnswer(game, difficulty);
                game.CorrectAnswerStreak++;
            }
            else
            {
                game.CorrectAnswerStreak = 0;
            }

            switch (difficulty.Trim().ToLowerInvariant())
            {
                case "easy": game.EasyQuestionsAnswered++; break;
                case "medium": game.MediumQuestionsAnswered++; break;
                case "hard": game.HardQuestionsAnswered++; break;
            }

            game.QuestionAnswered = true;
            return new AnswerOutcome { IsCorrect = isCorrect, Reward = reward };
        }

        /// <summary>
        /// The player can only act when the game is running and both are alive.
        /// </summary>
        private static bool CanPlayerAct(GameState game)
        {
            return !game.GameOver
                && game.PlayerTurn
                && game.PlayerHealth > 0
                && game.EnemyHealth > 0;
        }

        /// <summary>
        /// Removes SP if the player has enough. Returns false otherwise.
        /// </summary>
        private static bool SpendSpecialPoints(GameState game, int cost)
        {
            if (game.SpecialPoints < cost)
                return false;

            game.SpecialPoints -= cost;
            return true;
        }

        private static void DamageEnemy(GameState game, int damage)
        {
            game.EnemyHealth -= damage;
            CheckGameOver(game);
        }

        /// <summary>
        /// Ends the game when the player or the monster reaches 0 HP.
        /// </summary>
        private static void CheckGameOver(GameState game)
        {
            if (game.PlayerHealth <= 0)
            {
                game.PlayerHealth = 0;
                game.GameOver = true;
            }
            else if (game.EnemyHealth <= 0)
            {
                game.EnemyHealth = 0;
                game.GameOver = true;
            }
        }
    }
}

