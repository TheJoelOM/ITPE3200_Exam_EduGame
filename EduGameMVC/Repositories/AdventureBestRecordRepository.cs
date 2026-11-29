using EduGameMVC.Data;
using EduGameMVC.Models;
using Microsoft.EntityFrameworkCore;

namespace EduGameMVC.Repositories;

public class AdventureBestRecordRepository : IAdventureBestRecordRepository
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<AdventureBestRecordRepository> _logger;

    public AdventureBestRecordRepository(ApplicationDbContext context, ILogger<AdventureBestRecordRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public Task<int> GetHighestLevelAsync(int adventureId, string playerKey) =>
        RepositoryErrorHandling.ReadAsync(_logger, nameof(AdventureBestRecordRepository), "load adventure record", async () =>
            await _context.AdventureBestRecords
                .Where(record => record.AdventureId == adventureId && record.PlayerKey == playerKey)
                .Select(record => (int?)record.HighestLevel)
                .SingleOrDefaultAsync() ?? 1);

    public async Task<int> RecordIfHigherAsync(int adventureId, string playerKey, int level)
    {
        try
        {
            var record = await _context.AdventureBestRecords
                .SingleOrDefaultAsync(item => item.AdventureId == adventureId && item.PlayerKey == playerKey);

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
                return record.HighestLevel;
            }

            await _context.SaveChangesAsync();
            return record.HighestLevel;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogError(exception,
                "[{Repository}] Failed to record best level for adventure {AdventureId}.",
                nameof(AdventureBestRecordRepository), adventureId);
            throw;
        }
    }
}
