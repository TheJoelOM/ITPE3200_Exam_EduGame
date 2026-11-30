using EduGameAPI.Data;
using EduGameAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace EduGameAPI.Repositories;

/// <summary>
/// Reads and writes adventures with Entity Framework (async). Errors are logged and re-thrown.
/// </summary>
public class AdventureRepository : IAdventureRepository
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<AdventureRepository> _logger;

    public AdventureRepository(ApplicationDbContext context, ILogger<AdventureRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// All adventures owned by the user, with their subjects.
    /// </summary>
    public async Task<List<Adventure>> GetAllForOwnerAsync(string ownerId)
    {
        try
        {
            return await _context.Adventures
                .AsNoTracking()
                .Include(a => a.Subjects)
                .Where(a => a.OwnerId == ownerId)
                .OrderBy(a => a.Name)
                .ToListAsync();
        }
        catch (Exception e)
        {
            _logger.LogError(e, "[AdventureRepository] Could not load adventures for user {OwnerId}", ownerId);
            throw;
        }
    }

    /// <summary>
    /// One adventure with its subjects, only if the user owns it.
    /// </summary>
    public async Task<Adventure?> GetByIdAsync(int id, string ownerId)
    {
        try
        {
            return await _context.Adventures
                .Include(a => a.Subjects)
                .FirstOrDefaultAsync(a => a.Id == id && a.OwnerId == ownerId);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "[AdventureRepository] Could not load adventure {AdventureId}", id);
            throw;
        }
    }

    /// <summary>
    /// Saves a new adventure.
    /// </summary>
    public async Task AddAsync(Adventure adventure)
    {
        try
        {
            _context.Adventures.Add(adventure);
            await _context.SaveChangesAsync();
        }
        catch (Exception e)
        {
            _logger.LogError(e, "[AdventureRepository] Could not add adventure {AdventureName}", adventure.Name);
            throw;
        }
    }

    /// <summary>
    /// Saves changes to an adventure (name and subjects).
    /// </summary>
    public async Task UpdateAsync(Adventure adventure)
    {
        try
        {
            // The adventure is already tracked (loaded with GetByIdAsync), so saving is enough.
            await _context.SaveChangesAsync();
        }
        catch (Exception e)
        {
            _logger.LogError(e, "[AdventureRepository] Could not update adventure {AdventureId}", adventure.Id);
            throw;
        }
    }

    /// <summary>
    /// Deletes an adventure. The links to its subjects are removed too.
    /// </summary>
    public async Task DeleteAsync(Adventure adventure)
    {
        try
        {
            _context.Adventures.Remove(adventure);
            await _context.SaveChangesAsync();
        }
        catch (Exception e)
        {
            _logger.LogError(e, "[AdventureRepository] Could not delete adventure {AdventureId}", adventure.Id);
            throw;
        }
    }
}
