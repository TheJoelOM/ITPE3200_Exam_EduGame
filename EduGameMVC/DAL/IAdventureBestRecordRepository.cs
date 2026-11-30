namespace EduGameMVC.DAL;

public interface IAdventureBestRecordRepository
{
    Task<int> GetHighestLevelAsync(int adventureId, string playerKey);
    Task<int> RecordIfHigherAsync(int adventureId, string playerKey, int level);
}
