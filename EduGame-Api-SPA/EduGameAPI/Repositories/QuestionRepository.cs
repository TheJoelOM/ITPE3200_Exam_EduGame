using EduGameAPI.Data;
using EduGameAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace EduGameAPI.Repositories
{
    public class QuestionRepository : IQuestionRepository
    {
        private readonly ApplicationDbContext _context;

        public QuestionRepository(ApplicationDbContext context)
        {
            _context = context;
        }
        public Task<List<Question>> SearchAsync(string? text, string? subject, string? difficulty)
{
    var query = _context.Questions.AsNoTracking();

    if (!string.IsNullOrWhiteSpace(text))
    {
        var term = text.Trim().ToLowerInvariant();
        query = query.Where(q => q.QuestionText.ToLower().Contains(term));
    }

    if (!string.IsNullOrWhiteSpace(subject))
    {
        var name = subject.Trim().ToLowerInvariant();
        query = query.Where(q => q.Subject.ToLower() == name);
    }

    if (!string.IsNullOrWhiteSpace(difficulty))
        query = query.Where(q => q.Difficulty == difficulty);

    return query.OrderBy(q => q.Id).ToListAsync();
}

        public async Task<Question?> GetRandomForBattleAsync(string? ownerId, IReadOnlyCollection<string> subjects)
        {
            var questions = await _context.Questions.AsNoTracking()
                .Where(question => question.OwnerId == ownerId)
                .ToListAsync();
            var playable = questions.Where(question => IsPlayable(question, ownerId, subjects)).ToList();

            return playable.Count == 0 ? null : playable[Random.Shared.Next(playable.Count)];
        }

        public static bool IsPlayable(Question question, string? ownerId, IReadOnlyCollection<string> subjects) =>
            question.OwnerId == ownerId &&
            (ownerId is null || subjects.Contains(question.Subject.Trim(), StringComparer.OrdinalIgnoreCase));

        public async Task<List<Question>> GetAllAsync()
        {
            return await _context.Questions.ToListAsync();
        }

        public async Task<Question?> GetByIdAsync(int id)
        {
            return await _context.Questions.FindAsync(id);
        }

        public async Task<Question?> GetRandomForAdventureAsync(string subject, string? ownerId, bool shared)
        {
            var query = _context.Questions.Where(q => q.Subject == subject);
            query = shared ? query.Where(q => q.OwnerId == null) : query.Where(q => q.OwnerId == ownerId);
            var questions = await query.ToListAsync();
            return questions.Count == 0 ? null : questions[Random.Shared.Next(questions.Count)];
        }

        public Task<List<string>> GetSubjectsForOwnerAsync(string ownerId) =>
            _context.Questions.Where(q => q.OwnerId == ownerId).Select(q => q.Subject).Distinct().OrderBy(s => s).ToListAsync();

        public async Task AddAsync(Question question)
        {
            await _context.Questions.AddAsync(question);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(Question question)
        {
            _context.Questions.Update(question);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var question = await _context.Questions.FindAsync(id);

            if (question == null)
            {
                return;
            }

            _context.Questions.Remove(question);
            await _context.SaveChangesAsync();
        }
    }
}
