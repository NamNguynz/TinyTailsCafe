using TinyTailsCafe.Assets.Scripts.Domain.Common;

namespace TinyTailsCafe.Assets.Scripts.Domain.Session
{
    /// <summary>Giới hạn toàn lượt chơi: 2 bàn nâng cấp ghế, 3 lần nâng tốc độ.</summary>
    public sealed class UpgradePolicy
    {
        private readonly HashSet<string> _upgradedTables = new(StringComparer.Ordinal);
        private int _speedUpgrades;
        public int MaxTableUpgrades { get; }
        public int MaxSpeedUpgrades { get; }
        public decimal TableUpgradePrice { get; }
        public decimal SpeedUpgradePrice { get; }
        public decimal SpeedStep { get; }
        public int TableUpgradesUsed => _upgradedTables.Count;
        public int SpeedUpgradesUsed => _speedUpgrades;
        public decimal SpeedMultiplier => 1m + SpeedStep * _speedUpgrades;
        public bool IsTableUpgraded(string tableId) => _upgradedTables.Contains(tableId);

        public UpgradePolicy(int maxTableUpgrades = 2, int maxSpeedUpgrades = 3, decimal tableUpgradePrice = 0m, decimal speedUpgradePrice = 0m, decimal speedStep = 0.1m)
        {
            MaxTableUpgrades = maxTableUpgrades;
            MaxSpeedUpgrades = maxSpeedUpgrades;
            TableUpgradePrice = tableUpgradePrice;
            SpeedUpgradePrice = speedUpgradePrice;
            SpeedStep = speedStep;
        }

        public Result CanUpgradeTable(string tableId)
        {
            if (IsTableUpgraded(tableId))
            {
                return Result.Failure("ALREADY_UPGRADED");
            }

            return TableUpgradesUsed >= MaxTableUpgrades ? Result.Failure("UPGRADE_LIMIT_REACHED") : Result.Success();
        }

        public Result CanUpgradeSpeed() => _speedUpgrades >= MaxSpeedUpgrades ? Result.Failure("UPGRADE_LIMIT_REACHED") : Result.Success();

        public void RegisterTableUpgrade(string tableId) => _upgradedTables.Add(tableId);

        public void RegisterSpeedUpgrade() => _speedUpgrades++;
    }
}
