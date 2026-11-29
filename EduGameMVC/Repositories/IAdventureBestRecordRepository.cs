namespace EduGameMVC.Repositories;

public interface IAdventureBestRecordRepository
{
    Task<int> GetHighestLevelAsync(int adventureId, string playerKey);
    Task<int> RecordIfHigherAsync(int adventureId, string playerKey, int level);
}
