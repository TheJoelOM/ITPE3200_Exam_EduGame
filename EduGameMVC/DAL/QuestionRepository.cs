using EduGameMVC.Models;
using Microsoft.EntityFrameworkCore;

namespace EduGameMVC.DAL;

/// <summary>
/// Reads and writes questions with Entity Framework (async).
/// Read errors are logged and re-thrown. Write errors are logged and return false.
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
    /// Search with up to three optional filters: question text, subject and difficulty.
    /// </summary>
    public async Task<List<Question>> SearchAsync(string ownerId, bool isAdmin, string? searchText, int? subjectId, string? difficulty)
    {
        try
        {
            var query = _context.Questions.Include(q => q.Subject).AsQueryable();

            // Admins see shared questions and their own. Regular users only see their own.
            if (isAdmin)
                query = query.Where(q => q.Subject.IsShared || q.Subject.OwnerId == ownerId);
            else
                query = query.Where(q => !q.Subject.IsShared && q.Subject.OwnerId == ownerId);

            if (!string.IsNullOrWhiteSpace(searchText))
            {
                var term = searchText.Trim();
                query = query.Where(q => q.QuestionText.Contains(term));
            }

            if (subjectId.HasValue)
                query = query.Where(q => q.SubjectId == subjectId.Value);

            if (!string.IsNullOrWhiteSpace(difficulty))
                query = query.Where(q => q.Difficulty == difficulty);

            return await query.OrderBy(q => q.Subject.Name).ThenBy(q => q.QuestionText).ToListAsync();
        }
        catch (Exception e)
        {
            _logger.LogError(e, "[QuestionRepository] Search failed for user {OwnerId}", ownerId);
            throw;
        }
    }

    /// <summary>
    /// Gets one question with its subject, or null if it does not exist.
    /// </summary>
    public async Task<Question?> GetByIdAsync(int id)
    {
        try
        {
            return await _context.Questions.Include(q => q.Subject).FirstOrDefaultAsync(q => q.Id == id);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "[QuestionRepository] Could not load question {QuestionId}", id);
            throw;
        }
    }

    /// <summary>
    /// Picks a random question from the subjects in the adventure.
    /// Shared adventures use shared subjects, private adventures use the owner's subjects.
    /// </summary>
    public async Task<Question?> GetRandomForAdventureAsync(int adventureId, string? ownerId)
    {
        try
        {
            var query = _context.Questions
                .Include(q => q.Subject)
                .Where(q => q.Subject.AdventureSubjects.Any(link =>
                    link.AdventureId == adventureId &&
                    ((link.Adventure.IsShared && q.Subject.IsShared) ||
                     (!link.Adventure.IsShared && link.Adventure.OwnerId == ownerId &&
                      !q.Subject.IsShared && q.Subject.OwnerId == ownerId))));

            // Count the matching questions in the database, then fetch only one random question.
            var count = await query.CountAsync();
            if (count == 0)
                return null;

            return await query
                .OrderBy(q => q.Id)
                .Skip(Random.Shared.Next(count))
                .FirstOrDefaultAsync();
        }
        catch (Exception e)
        {
            _logger.LogError(e, "[QuestionRepository] Could not load a question for adventure {AdventureId}", adventureId);
            throw;
        }
    }

    /// <summary>
    /// Saves a new question. Returns false if saving failed.
    /// </summary>
    public async Task<bool> AddAsync(Question question)
    {
        try
        {
            _context.Questions.Add(question);
            await _context.SaveChangesAsync();
            return true;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "[QuestionRepository] Could not add question");
            return false;
        }
    }

    /// <summary>
    /// Updates an existing question. Returns false if it was not found or saving failed.
    /// </summary>
    public async Task<bool> UpdateAsync(Question question)
    {
        try
        {
            // Load the question that is already tracked and copy the new values onto it.
            var existing = await _context.Questions.FindAsync(question.Id);
            if (existing == null)
                return false;

            existing.QuestionText = question.QuestionText;
            existing.OptionA = question.OptionA;
            existing.OptionB = question.OptionB;
            existing.OptionC = question.OptionC;
            existing.OptionD = question.OptionD;
            existing.CorrectOption = question.CorrectOption;
            existing.Difficulty = question.Difficulty;
            existing.SubjectId = question.SubjectId;

            await _context.SaveChangesAsync();
            return true;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "[QuestionRepository] Could not update question {QuestionId}", question.Id);
            return false;
        }
    }

    /// <summary>
    /// Deletes a question. Returns false if it was not found or deleting failed.
    /// </summary>
    public async Task<bool> DeleteAsync(int id)
    {
        try
        {
            var question = await _context.Questions.FindAsync(id);
            if (question == null)
                return false;

            _context.Questions.Remove(question);
            await _context.SaveChangesAsync();
            return true;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "[QuestionRepository] Could not delete question {QuestionId}", id);
            return false;
        }
    }
}
