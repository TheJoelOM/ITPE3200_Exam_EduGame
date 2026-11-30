using EduGameMVC.Models;
using Microsoft.EntityFrameworkCore;

namespace EduGameMVC.DAL;

public class SubjectRepository : ISubjectRepository
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<SubjectRepository> _logger;

    public SubjectRepository(ApplicationDbContext context, ILogger<SubjectRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    // Shared subjects plus the subjects the user owns.
    public async Task<List<Subject>> GetAccessibleAsync(string ownerId, bool isAdmin)
    {
        try
        {
            return await _context.Subjects
                .Include(s => s.Questions)
                .Where(s => s.IsShared || s.OwnerId == ownerId)
                .OrderBy(s => s.Name)
                .ToListAsync();
        }
        catch (Exception e)
        {
            _logger.LogError(e, "[SubjectRepository] Could not load subjects for user {OwnerId}", ownerId);
            throw;
        }
    }

    public async Task<List<Subject>> GetOwnedAsync(string ownerId)
    {
        try
        {
            return await _context.Subjects
                .Where(s => !s.IsShared && s.OwnerId == ownerId)
                .OrderBy(s => s.Name)
                .ToListAsync();
        }
        catch (Exception e)
        {
            _logger.LogError(e, "[SubjectRepository] Could not load owned subjects for user {OwnerId}", ownerId);
            throw;
        }
    }

    public async Task<Subject?> GetByIdAsync(int id)
    {
        try
        {
            return await _context.Subjects
                .Include(s => s.Questions)
                .Include(s => s.AdventureSubjects)
                .FirstOrDefaultAsync(s => s.Id == id);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "[SubjectRepository] Could not load subject {SubjectId}", id);
            throw;
        }
    }

    public async Task<bool> AddAsync(Subject subject)
    {
        try
        {
            _context.Subjects.Add(subject);
            await _context.SaveChangesAsync();
            return true;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "[SubjectRepository] Could not add subject {SubjectName}", subject.Name);
            return false;
        }
    }

    public async Task<bool> UpdateAsync(Subject subject)
    {
        try
        {
            _context.Subjects.Update(subject);
            await _context.SaveChangesAsync();
            return true;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "[SubjectRepository] Could not update subject {SubjectId}", subject.Id);
            return false;
        }
    }

    // Domain rule: a subject that still has questions or is used by an adventure cannot be deleted.
    public async Task<SubjectDeleteResult> DeleteAsync(int id)
    {
        try
        {
            var subject = await _context.Subjects
                .Include(s => s.Questions)
                .Include(s => s.AdventureSubjects)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (subject == null)
                return SubjectDeleteResult.NotFound;

            if (subject.Questions.Count > 0 || subject.AdventureSubjects.Count > 0)
                return SubjectDeleteResult.InUse;

            _context.Subjects.Remove(subject);
            await _context.SaveChangesAsync();
            return SubjectDeleteResult.Deleted;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "[SubjectRepository] Could not delete subject {SubjectId}", id);
            return SubjectDeleteResult.Failed;
        }
    }
}
