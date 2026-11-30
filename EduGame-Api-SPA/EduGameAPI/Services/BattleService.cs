using EduGameAPI.Models;

namespace EduGameAPI.Services
{
    /// <summary>
    /// Game rules for the battle: moves, damage, special points (SP) and poison. No database access.
    /// </summary>
    public class BattleService
    {
        private const int MaxHealth = 100;
        private const int PoisonDamagePerTurn = 6;
        private const int PoisonDuration = 5;

        /// <summary>
        /// Creates a new game with full health.
        /// </summary>
        public GameState StartBattle()
        {
            return new GameState();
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
                    DamageEnemy(game, Random.Shared.Next(6, 13));
                    break;

                case "Heavy":
                    if (!SpendSpecialPoints(game, 3))
                        return false;

                    DamageEnemy(game, Random.Shared.Next(12, 19));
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

            int damage = Random.Shared.Next(5, 11);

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

