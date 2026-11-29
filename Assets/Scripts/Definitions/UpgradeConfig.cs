using Godot;
using TinyTailsCafe.Assets.Scripts.Domain.Common;
using TinyTailsCafe.Assets.Scripts.Domain.Session;

namespace TinyTailsCafe.Assets.Scripts.Definitions
{
    [GlobalClass]
    public partial class UpgradeConfig : Resource
    {
        [Export] 
        public int MaxTableUpgrades { get; set; } = 2;
        [Export] 
        public int MaxSpeedUpgrades { get; set; } = 3;
        [Export] 
        public double TableUpgradePrice { get; set; }
        [Export] 
        public double SpeedUpgradePrice { get; set; }
        [Export] 
        public double SpeedStep { get; set; } = 0.1;

        public UpgradePolicy ToPolicy() => new(Math.Max(0, MaxTableUpgrades), Math.Max(0, MaxSpeedUpgrades), Money.FromConfig(TableUpgradePrice), Money.FromConfig(SpeedUpgradePrice), Money.FromConfig(SpeedStep));
    }
}
