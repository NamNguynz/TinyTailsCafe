using Godot;
using TinyTailsCafe.Assets.Scripts.Domain.Session;
using TinyTailsCafe.Assets.Scripts.Domain.Common;

namespace TinyTailsCafe.Assets.Scripts.Definitions
{
    [GlobalClass]
    public partial class AreaDefinition : Resource
    {
        [Export] 
        public string AreaId { get; set; } = "";
        [Export] 
        public double RevenueMultiplier { get; set; } = 1.0;
        [Export] 
        public int UnlockDay { get; set; } = 1;
        [Export] 
        public string? PrerequisiteAreaId { get; set; }
        [Export] 
        public int UnlockPrice { get; set; }
        [Export] 
        public int MaxFurniture { get; set; } = 4;
        [Export] 
        public int TableCount { get; set; }
        [Export] public bool UnlockedAtStart { get; set; }

        public UnlockCondition ToUnlockCondition() =>  new(Math.Max(1, UnlockDay), PrerequisiteAreaId, Money.FromConfig(UnlockPrice));
    }
}
