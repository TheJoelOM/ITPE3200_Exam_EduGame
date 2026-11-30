using EduGameMVC.Models;
using Microsoft.EntityFrameworkCore;

namespace EduGameMVC.DAL;

/// <summary>
/// Stores the highest level each player has reached in each adventure.
/// </summary>
public class AdventureBestRecordRepository : IAdventureBestRecordRepository
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<AdventureBestRecordRepository> _logger;

    public AdventureBestRecordRepository(ApplicationDbContext context, ILogger<AdventureBestRecordRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Returns the player's best level, or 1 if the player has no record yet.
    /// </summary>
    public async Task<int> GetHighestLevelAsync(int adventureId, string playerKey)
    {
        try
        {
            var record = await _context.AdventureBestRecords
                .FirstOrDefaultAsync(r => r.AdventureId == adventureId && r.PlayerKey == playerKey);

            if (record == null)
                return 1;

            return record.HighestLevel;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "[AdventureBestRecordRepository] Could not load best level for adventure {AdventureId}", adventureId);
            throw;
        }
    }

    /// <summary>
    /// Saves the level if it is higher than the player's previous best. Returns the best level.
    /// </summary>
    public async Task<int> RecordIfHigherAsync(int adventureId, string playerKey, int level)
    {
        try
        {
            var record = await _context.AdventureBestRecords
                .FirstOrDefaultAsync(r => r.AdventureId == adventureId && r.PlayerKey == playerKey);

            if (record == null)
            {
                record = new AdventureBestRecord
                {
                    AdventureId = adventureId,
                    PlayerKey = playerKey,
                    HighestLevel = Math.Max(1, level),
                    UpdatedAtUtc = DateTime.UtcNow
                };
                _context.AdventureBestRecords.Add(record);
            }
            else if (level > record.HighestLevel)
            {
                record.HighestLevel = level;
                record.UpdatedAtUtc = DateTime.UtcNow;
            }
            else
            {
                // Nothing to save, the old record is still the best.
                return record.HighestLevel;
            }

            await _context.SaveChangesAsync();
            return record.HighestLevel;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "[AdventureBestRecordRepository] Could not save best level for adventure {AdventureId}", adventureId);
            throw;
        }
    }
}
