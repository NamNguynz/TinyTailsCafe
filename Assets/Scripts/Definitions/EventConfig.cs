using Godot;
using TinyTailsCafe.Assets.Scripts.Domain.Common;
using TinyTailsCafe.Assets.Scripts.Domain.Session;

namespace TinyTailsCafe.Assets.Scripts.Definitions
{
    [GlobalClass]
    public partial class EventConfig : Resource
    {
        [Export] 
        public double DirtyBaseProbability { get; set; } = 0.05;
        [Export] 
        public double DirtyCheckIntervalSeconds { get; set; } = 1.0;
        [Export] 
        public double DirtyCooldownSeconds { get; set; } = 10.0;
        [Export] 
        public int MaxDirtyTables { get; set; } = 1;

        [Export] 
        public double ThiefBaseProbability { get; set; } = 0.03;
        [Export] 
        public double ThiefCheckIntervalSeconds { get; set; } = 1.0;
        [Export] 
        public double ThiefCooldownSeconds { get; set; } = 5.0;
        [Export] 
        public int MaxThievesPerDay { get; set; } = 2;
        [Export] 
        public int BaseThiefHp { get; set; } = 2;
        [Export] 
        public double StealRate { get; set; } = 0.1;
        [Export] 
        public double ThiefBaseSpeed { get; set; } = 150.0;

        public ProbabilityGate CreateDirtyGate() => new(checkInterval: Math.Max(0.1, DirtyCheckIntervalSeconds), cooldown: Math.Max(0.0, DirtyCooldownSeconds));

        public ProbabilityGate CreateThiefGate() => new(checkInterval: Math.Max(0.1, ThiefCheckIntervalSeconds), cooldown: Math.Max(0.0, ThiefCooldownSeconds));

        public ThiefRules ToThiefRules() => new(Math.Max(1, BaseThiefHp), Money.FromConfig(StealRate), Money.FromConfig(ThiefBaseSpeed));
    }
}
