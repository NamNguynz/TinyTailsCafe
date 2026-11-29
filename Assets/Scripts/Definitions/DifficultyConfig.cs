using Godot;
using TinyTailsCafe.Assets.Scripts.Domain.Common;
using TinyTailsCafe.Assets.Scripts.Domain.Session;

namespace TinyTailsCafe.Assets.Scripts.Definitions
{
    /// <summary>Độ khó + các thông số chung của một lượt chơi.</summary>
    [GlobalClass]
    public partial class DifficultyConfig : Resource
    {
        [Export] 
        public string DifficultyName { get; set; } = "Busy Paw";
        [Export] 
        public double DiffMultiplier { get; set; } = 1.0;
        [Export] 
        public int InitialCapital { get; set; } = 1000;
        [Export] 
        public double StageBaseMin { get; set; } = 100.0;
        [Export] 
        public double StageBaseMax { get; set; } = 150.0;
        [Export] 
        public double FinalTargetMin { get; set; } = 1.03;
        [Export] 
        public double FinalTargetMax { get; set; } = 1.10;
        [Export] 
        public int TotalDays { get; set; } = 30;
        [Export] 
        public int DaysPerStage { get; set; } = 3;
        [Export] 
        public double DayLengthSeconds { get; set; } = 300.0;
        [Export] 
        public double DirtyProfitMultiplier { get; set; } = 0.8;
        [Export] 
        public double TipMultiplier { get; set; } = 1.2;
        [Export] 
        public double TipTimeRatio { get; set; } = 0.75;

        public RunSettings ToRunSettings(DayMultiplierConfig dayConfig) => new(
            Money.FromConfig(DiffMultiplier),
            InitialCapital,
            dayConfig.ToDayMultipliers(),
            Money.FromConfig(StageBaseMin),
            Money.FromConfig(StageBaseMax),
            Money.FromConfig(FinalTargetMin),
            Money.FromConfig(FinalTargetMax),
            Math.Max(1, TotalDays),
            Math.Max(1, DaysPerStage),
            Math.Max(1.0, DayLengthSeconds),
            Money.FromConfig(DirtyProfitMultiplier),
            Money.FromConfig(TipMultiplier),
            Math.Clamp(TipTimeRatio, 0.0, 1.0));
    }
}
