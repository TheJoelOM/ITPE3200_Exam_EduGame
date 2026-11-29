namespace EduGameMVC.Services;

public interface IBattleRandom
{
    int Next(int minInclusive, int maxExclusive);
}

public sealed class SystemBattleRandom : IBattleRandom
{
    public int Next(int minInclusive, int maxExclusive)
    {
        return Random.Shared.Next(minInclusive, maxExclusive);
    }
}
