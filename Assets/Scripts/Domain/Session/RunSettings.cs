namespace TinyTailsCafe.Assets.Scripts.Domain.Session
{
    /// <summary>Toàn bộ luật của một lượt chơi sau khi convert từ Resource/DifficultyConfig.</summary>
    public sealed record RunSettings(decimal DifficultyMultiplier, int InitialCapital, IReadOnlyDictionary<int, decimal> DayMultipliers, decimal StageBaseMin = 100m,
        decimal StageBaseMax = 150m, decimal FinalTargetMin = 1.03m, decimal FinalTargetMax = 1.10m, int TotalDays = 30, int DaysPerStage = 3, double DayLengthSeconds = 300.0,
        decimal DirtyProfitMultiplier = 0.8m, decimal TipMultiplier = 1.2m, double TipTimeRatio = 0.75);
}
