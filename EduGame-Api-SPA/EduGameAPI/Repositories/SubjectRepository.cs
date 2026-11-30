using EduGameAPI.Data;
using EduGameAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace EduGameAPI.Repositories;

/// <summary>
/// Reads and writes subjects with Entity Framework (async). Errors are logged and re-thrown.
/// </summary>
public class SubjectRepository : ISubjectRepository
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<SubjectRepository> _logger;

    public SubjectRepository(ApplicationDbContext context, ILogger<SubjectRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// All subjects owned by the user, sorted by name.
    /// </summary>
    public async Task<List<Subject>> GetAllForOwnerAsync(string ownerId)
    {
        try
        {
            return await _context.Subjects
                .AsNoTracking()
                .Where(s => s.OwnerId == ownerId)
                .OrderBy(s => s.Name)
                .ToListAsync();
        }
        catch (Exception e)
        {
            _logger.LogError(e, "[SubjectRepository] Could not load subjects for user {OwnerId}", ownerId);
            throw;
        }
    }

    /// <summary>
    /// One subject, only if the user owns it.
    /// </summary>
    public async Task<Subject?> GetByIdAsync(int id, string ownerId)
    {
        try
        {
            return await _context.Subjects.FirstOrDefaultAsync(s => s.Id == id && s.OwnerId == ownerId);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "[SubjectRepository] Could not load subject {SubjectId}", id);
            throw;
        }
    }

    /// <summary>
    /// Only returns subjects the user owns, so a user can't add someone else's subject to an adventure.
    /// </summary>
    public async Task<List<Subject>> GetByIdsAsync(int[] ids, string ownerId)
    {
        try
        {
            return await _context.Subjects
                .Where(s => s.OwnerId == ownerId && ids.Contains(s.Id))
                .ToListAsync();
        }
        catch (Exception e)
        {
            _logger.LogError(e, "[SubjectRepository] Could not load the selected subjects for user {OwnerId}", ownerId);
            throw;
        }
    }

    /// <summary>
    /// Saves a new subject.
    /// </summary>
    public async Task AddAsync(Subject subject)
    {
        try
        {
            _context.Subjects.Add(subject);
            await _context.SaveChangesAsync();
        }
        catch (Exception e)
        {
            _logger.LogError(e, "[SubjectRepository] Could not add subject {SubjectName}", subject.Name);
            throw;
        }
    }

    /// <summary>
    /// Saves changes to a subject.
    /// </summary>
    public async Task UpdateAsync(Subject subject)
    {
        try
        {
            _context.Subjects.Update(subject);
            await _context.SaveChangesAsync();
        }
        catch (Exception e)
        {
            _logger.LogError(e, "[SubjectRepository] Could not update subject {SubjectId}", subject.Id);
            throw;
        }
    }

    /// <summary>
    /// Deletes a subject.
    /// </summary>
    public async Task DeleteAsync(Subject subject)
    {
        try
        {
            _context.Subjects.Remove(subject);
            await _context.SaveChangesAsync();
        }
        catch (Exception e)
        {
            _logger.LogError(e, "[SubjectRepository] Could not delete subject {SubjectId}", subject.Id);
            throw;
        }
    }
}
