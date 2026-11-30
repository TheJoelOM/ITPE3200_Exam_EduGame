namespace EduGameMVC.DAL;

/// <summary>
/// Data access for each player's best level in an adventure.
/// </summary>
public interface IAdventureBestRecordRepository
{
    Task<int> GetHighestLevelAsync(int adventureId, string playerKey);
    Task<int> RecordIfHigherAsync(int adventureId, string playerKey, int level);
}
