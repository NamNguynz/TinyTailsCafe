namespace TinyTailsCafe.Assets.Scripts.Domain.Session
{
    public enum GameOutcome
    {
        Undecided,
        Win,
        Lose
    }

    public sealed record StageResult(StageTarget Stage, decimal ActualRevenue, bool Passed, decimal CumulativeRevenue);
}
