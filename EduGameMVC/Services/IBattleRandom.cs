namespace EduGameMVC.Services;

// Wraps Random so unit tests can replace it with a fake that returns fixed numbers.
public interface IBattleRandom
{
    int Next(int minInclusive, int maxExclusive);
}

public class SystemBattleRandom : IBattleRandom
{
    public int Next(int minInclusive, int maxExclusive)
    {
        return Random.Shared.Next(minInclusive, maxExclusive);
    }
}
