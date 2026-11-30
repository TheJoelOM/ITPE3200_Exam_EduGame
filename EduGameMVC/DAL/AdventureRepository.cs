using EduGameMVC.Models;
using Microsoft.EntityFrameworkCore;

namespace EduGameMVC.DAL;

public class AdventureRepository : IAdventureRepository
{
    private const string StandardAdventureName = "Datasikkerhet";

    private readonly ApplicationDbContext _context;
    private readonly ILogger<AdventureRepository> _logger;

    public AdventureRepository(ApplicationDbContext context, ILogger<AdventureRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<List<Adventure>> GetAccessibleAsync(string ownerId, bool isAdmin)
    {
        try
        {
            return await _context.Adventures
                .Include(a => a.AdventureSubjects).ThenInclude(link => link.Subject)
                .Where(a => a.IsShared || a.OwnerId == ownerId)
                .OrderBy(a => a.Name)
                .ToListAsync();
        }
        catch (Exception e)
        {
            _logger.LogError(e, "[AdventureRepository] Could not load adventures for user {OwnerId}", ownerId);
            throw;
        }
    }

    public async Task<Adventure?> GetByIdAsync(int id)
    {
        try
        {
            return await _context.Adventures
                .Include(a => a.AdventureSubjects).ThenInclude(link => link.Subject)
                .FirstOrDefaultAsync(a => a.Id == id);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "[AdventureRepository] Could not load adventure {AdventureId}", id);
            throw;
        }
    }

    // Returns the adventure only if it is shared or owned by the user.
    public async Task<Adventure?> GetAccessibleByIdAsync(int id, string ownerId, bool isAdmin)
    {
        try
        {
            return await _context.Adventures
                .Include(a => a.AdventureSubjects).ThenInclude(link => link.Subject)
                .FirstOrDefaultAsync(a => a.Id == id && (a.IsShared || a.OwnerId == ownerId));
        }
        catch (Exception e)
        {
            _logger.LogError(e, "[AdventureRepository] Could not load adventure {AdventureId} for user {OwnerId}", id, ownerId);
            throw;
        }
    }

    public async Task<Adventure?> GetStandardAsync()
    {
        try
        {
            return await _context.Adventures
                .Include(a => a.AdventureSubjects).ThenInclude(link => link.Subject)
                .FirstOrDefaultAsync(a => a.IsShared && a.Name == StandardAdventureName);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "[AdventureRepository] Could not load the standard adventure");
            throw;
        }
    }

    // Creates a new adventure, or updates the name and subject list of an existing one.
    public async Task<bool> SaveAsync(Adventure adventure, IReadOnlyCollection<int> subjectIds)
    {
        try
        {
            var wantedIds = subjectIds.Distinct().ToList();

            if (adventure.Id == 0)
            {
                foreach (var subjectId in wantedIds)
                    adventure.AdventureSubjects.Add(new AdventureSubject { SubjectId = subjectId });

                _context.Adventures.Add(adventure);
            }
            else
            {
                var existing = await _context.Adventures
                    .Include(a => a.AdventureSubjects)
                    .FirstOrDefaultAsync(a => a.Id == adventure.Id);

                if (existing == null)
                    return false;

                existing.Name = adventure.Name;

                // Remove links to subjects that are no longer selected.
                var linksToRemove = existing.AdventureSubjects
                    .Where(link => !wantedIds.Contains(link.SubjectId))
                    .ToList();
                foreach (var link in linksToRemove)
                    existing.AdventureSubjects.Remove(link);

                // Add links to newly selected subjects.
                foreach (var subjectId in wantedIds)
                {
                    if (!existing.AdventureSubjects.Any(link => link.SubjectId == subjectId))
                        existing.AdventureSubjects.Add(new AdventureSubject { AdventureId = existing.Id, SubjectId = subjectId });
                }
            }

            await _context.SaveChangesAsync();
            return true;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "[AdventureRepository] Could not save adventure {AdventureName}", adventure.Name);
            return false;
        }
    }

    public async Task<bool> DeleteAsync(int id)
    {
        try
        {
            var adventure = await _context.Adventures.FindAsync(id);
            if (adventure == null)
                return false;

            _context.Adventures.Remove(adventure);
            await _context.SaveChangesAsync();
            return true;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "[AdventureRepository] Could not delete adventure {AdventureId}", id);
            return false;
        }
    }
}
