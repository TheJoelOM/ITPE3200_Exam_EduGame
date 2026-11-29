using EduGameMVC.Data;
using EduGameMVC.Models;
using Microsoft.EntityFrameworkCore;

namespace EduGameMVC.Repositories;

public class QuestionRepository : IQuestionRepository
{
    private readonly ApplicationDbContext _context;
    public QuestionRepository(ApplicationDbContext context) => _context = context;

    public async Task<List<Question>> SearchAsync(string ownerId, bool isAdmin, string? searchText, int? subjectId, string? difficulty)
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
    }

    public Task<Question?> GetByIdAsync(int id) =>
        _context.Questions.Include(q => q.Subject).FirstOrDefaultAsync(q => q.Id == id);

    public async Task<Question?> GetRandomForAdventureAsync(int adventureId, string? ownerId, bool isAdmin)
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
    }

    public async Task AddAsync(Question question)
    {
        _context.Questions.Add(question);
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
        if (question == null) return;
        _context.Questions.Remove(question);
        await _context.SaveChangesAsync();
    }
}
