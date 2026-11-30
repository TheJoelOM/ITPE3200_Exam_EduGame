using EduGameAPI.Data;
using EduGameAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace EduGameAPI.Repositories
{
    /// <summary>
    /// Reads and writes questions with Entity Framework (async). Errors are logged and re-thrown.
    /// </summary>
    public class QuestionRepository : IQuestionRepository
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<QuestionRepository> _logger;

        public QuestionRepository(ApplicationDbContext context, ILogger<QuestionRepository> logger)
        {
            _context = context;
            _logger = logger;
        }

        /// <summary>
        /// Search with up to three optional filters: text, subject and difficulty (not case sensitive).
        /// </summary>
        public async Task<List<Question>> SearchAsync(string? text, string? subject, string? difficulty)
        {
            try
            {
                var query = _context.Questions.AsNoTracking();

                if (!string.IsNullOrWhiteSpace(text))
                {
                    var term = text.Trim().ToLower();
                    query = query.Where(q => q.QuestionText.ToLower().Contains(term));
                }

                if (!string.IsNullOrWhiteSpace(subject))
                {
                    var name = subject.Trim().ToLower();
                    query = query.Where(q => q.Subject.ToLower() == name);
                }

                if (!string.IsNullOrWhiteSpace(difficulty))
                    query = query.Where(q => q.Difficulty == difficulty);

                return await query.OrderBy(q => q.Id).ToListAsync();
            }
            catch (Exception e)
            {
                _logger.LogError(e, "[QuestionRepository] Question search failed");
                throw;
            }
        }

        /// <summary>
        /// Picks a random question the player is allowed to get in this battle.
        /// </summary>
        public async Task<Question?> GetRandomForBattleAsync(string? ownerId, IReadOnlyCollection<string> subjects)
        {
            try
            {
                var questions = await _context.Questions
                    .AsNoTracking()
                    .Where(q => q.OwnerId == ownerId)
                    .ToListAsync();

                var playable = questions.Where(q => IsPlayable(q, ownerId, subjects)).ToList();
                if (playable.Count == 0)
                    return null;

                return playable[Random.Shared.Next(playable.Count)];
            }
            catch (Exception e)
            {
                _logger.LogError(e, "[QuestionRepository] Could not pick a battle question for user {OwnerId}", ownerId);
                throw;
            }
        }

        /// <summary>
        /// A standard game (ownerId == null) uses the shared questions.
        /// A custom adventure uses the owner's questions whose subject is in the adventure.
        /// </summary>
        public static bool IsPlayable(Question question, string? ownerId, IReadOnlyCollection<string> subjects) =>
            question.OwnerId == ownerId &&
            (ownerId is null || subjects.Contains(question.Subject.Trim(), StringComparer.OrdinalIgnoreCase));

        /// <summary>
        /// Gets one question, or null if it does not exist.
        /// </summary>
        public async Task<Question?> GetByIdAsync(int id)
        {
            try
            {
                return await _context.Questions.FindAsync(id);
            }
            catch (Exception e)
            {
                _logger.LogError(e, "[QuestionRepository] Could not load question {QuestionId}", id);
                throw;
            }
        }

        /// <summary>
        /// Saves a new question.
        /// </summary>
        public async Task AddAsync(Question question)
        {
            try
            {
                _context.Questions.Add(question);
                await _context.SaveChangesAsync();
            }
            catch (Exception e)
            {
                _logger.LogError(e, "[QuestionRepository] Could not add question");
                throw;
            }
        }

        /// <summary>
        /// Saves changes to a question.
        /// </summary>
        public async Task UpdateAsync(Question question)
        {
            try
            {
                _context.Questions.Update(question);
                await _context.SaveChangesAsync();
            }
            catch (Exception e)
            {
                _logger.LogError(e, "[QuestionRepository] Could not update question {QuestionId}", question.Id);
                throw;
            }
        }

        /// <summary>
        /// Deletes a question if it exists.
        /// </summary>
        public async Task DeleteAsync(int id)
        {
            try
            {
                var question = await _context.Questions.FindAsync(id);
                if (question == null)
                    return;

                _context.Questions.Remove(question);
                await _context.SaveChangesAsync();
            }
            catch (Exception e)
            {
                _logger.LogError(e, "[QuestionRepository] Could not delete question {QuestionId}", id);
                throw;
            }
        }
    }
}
