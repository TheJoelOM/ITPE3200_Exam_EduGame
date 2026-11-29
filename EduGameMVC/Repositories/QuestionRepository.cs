using EduGameMVC.Data;
using EduGameMVC.Models;
using Microsoft.EntityFrameworkCore;

namespace EduGameMVC.Repositories;

public class QuestionRepository : IQuestionRepository
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<QuestionRepository> _logger;

    public QuestionRepository(ApplicationDbContext context, ILogger<QuestionRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public Task<List<Question>> SearchAsync(string ownerId, bool isAdmin, string? searchText, int? subjectId, string? difficulty) =>
        RepositoryErrorHandling.ReadAsync(_logger, nameof(QuestionRepository), "search questions", async () =>
        {
            var query = _context.Questions.Include(q => q.Subject).AsQueryable();
            // Shared questions are used by the public adventure, but regular users
            // do not browse shared questions through the management screens.
            query = isAdmin
                ? query.Where(q => q.Subject.IsShared || q.Subject.OwnerId == ownerId)
                : query.Where(q => !q.Subject.IsShared && q.Subject.OwnerId == ownerId);

            if (!string.IsNullOrWhiteSpace(searchText))
            {
                var term = searchText.Trim();
                query = query.Where(q => q.QuestionText.Contains(term));
            }
            if (subjectId.HasValue) query = query.Where(q => q.SubjectId == subjectId.Value);
            if (!string.IsNullOrWhiteSpace(difficulty)) query = query.Where(q => q.Difficulty == difficulty);

            return await query.OrderBy(q => q.Subject.Name).ThenBy(q => q.QuestionText).ToListAsync();
        });

    public Task<Question?> GetByIdAsync(int id) =>
        RepositoryErrorHandling.ReadAsync(_logger, nameof(QuestionRepository), "load question by id", () =>
            _context.Questions.Include(q => q.Subject).FirstOrDefaultAsync(q => q.Id == id));

    public Task<Question?> GetRandomForAdventureAsync(int adventureId, string? ownerId, bool isAdmin) =>
        RepositoryErrorHandling.ReadAsync(_logger, nameof(QuestionRepository), "load a question for an adventure", async () =>
        {
            var questions = await _context.Questions
                .Include(q => q.Subject)
                .Where(q => q.Subject.AdventureSubjects.Any(link =>
                    link.AdventureId == adventureId &&
                    ((link.Adventure.IsShared && q.Subject.IsShared) ||
                     (!link.Adventure.IsShared && link.Adventure.OwnerId == ownerId &&
                      !q.Subject.IsShared && q.Subject.OwnerId == ownerId))))
                .ToListAsync();

            return questions.Count == 0 ? null : questions[Random.Shared.Next(questions.Count)];
        });

    public Task<bool> AddAsync(Question question) =>
        RepositoryErrorHandling.WriteAsync(_logger, nameof(QuestionRepository), "add question", async () =>
        {
            _context.Questions.Add(question);
            await _context.SaveChangesAsync();
        });

    public Task<bool> UpdateAsync(Question question) =>
        RepositoryErrorHandling.WriteAsync(_logger, nameof(QuestionRepository), "update question", async () =>
        {
            _context.Questions.Update(question);
            await _context.SaveChangesAsync();
        });

    public async Task<bool> DeleteAsync(int id)
    {
        var question = await RepositoryErrorHandling.ReadAsync(_logger, nameof(QuestionRepository), "load question for deletion", () =>
            _context.Questions.FindAsync(id).AsTask());
        if (question == null) return false;

        return await RepositoryErrorHandling.WriteAsync(_logger, nameof(QuestionRepository), "delete question", async () =>
        {
            _context.Questions.Remove(question);
            await _context.SaveChangesAsync();
        });
    }
}
