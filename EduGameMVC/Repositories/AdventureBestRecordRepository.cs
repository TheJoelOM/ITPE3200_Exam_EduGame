using EduGameMVC.Data;
using EduGameMVC.Models;
using Microsoft.EntityFrameworkCore;

namespace EduGameMVC.Repositories;

public class AdventureBestRecordRepository : IAdventureBestRecordRepository
{
    private readonly ApplicationDbContext _context;

    public AdventureBestRecordRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<int> GetHighestLevelAsync(int adventureId, string playerKey)
    {
        return await _context.AdventureBestRecords
            .Where(record => record.AdventureId == adventureId && record.PlayerKey == playerKey)
            .Select(record => (int?)record.HighestLevel)
            .SingleOrDefaultAsync() ?? 1;
    }

    public async Task<int> RecordIfHigherAsync(int adventureId, string playerKey, int level)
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
}
