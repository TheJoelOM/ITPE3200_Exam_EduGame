namespace EduGameMVC.Services;

/// <summary>
/// Wraps Random so unit tests can replace it with a fake that returns fixed numbers.
/// </summary>
public interface IBattleRandom
{
    int Next(int minInclusive, int maxExclusive);
}

/// <summary>
/// The real implementation used when the app runs.
/// </summary>
public class SystemBattleRandom : IBattleRandom
{
    public int Next(int minInclusive, int maxExclusive)
    {
        return Random.Shared.Next(minInclusive, maxExclusive);
    }
}
