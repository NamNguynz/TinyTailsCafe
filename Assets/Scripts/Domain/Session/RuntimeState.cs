namespace TinyTailsCafe.Assets.Scripts.Domain.Session
{
    /// <summary>Trạng thái runtime của bàn</summary>
    public sealed class TableState
    {
        private readonly int _defaultChairs;
        private readonly int _upgradedChairs;
        private readonly HashSet<int> _occupiedSeats = new();

        public TableState(string id, string areaId, int defaultChairs = 2, int upgradedChairs = 4)
        {
            Id = id;
            AreaId = areaId;
            _defaultChairs = defaultChairs;
            _upgradedChairs = upgradedChairs;
        }

        public string Id { get; }
        public string AreaId { get; }
        public bool IsDirty { get; private set; }
        public bool IsUpgraded { get; private set; }
        public int UsableChairCount => IsUpgraded ? _upgradedChairs : _defaultChairs;
        public IReadOnlyCollection<int> OccupiedSeats => _occupiedSeats;

        public bool TrySeat(int seatIndex)
        {
            if (seatIndex < 0 || seatIndex >= UsableChairCount || _occupiedSeats.Contains(seatIndex))
            {
                return false;
            }

            _occupiedSeats.Add(seatIndex);
            return true;
        }

        public void Vacate(int seatIndex) => _occupiedSeats.Remove(seatIndex);

        public void Upgrade() => IsUpgraded = true;

        public void MakeDirty() => IsDirty = true;

        public void Clean() => IsDirty = false;
    }

    /// <summary>Trạng thái runtime của khu vực</summary>
    public sealed class AreaState
    {
        private readonly HashSet<string> _purchasedFurniture = new(StringComparer.Ordinal);

        public AreaState(string id, int maxFurniture = 4, bool unlockedAtStart = false, decimal revenueMultiplier = 1m, decimal decorationMultiplier = 1m)
        {
            Id = id;
            MaxFurniture = maxFurniture;
            IsUnlocked = unlockedAtStart;
            RevenueMultiplier = revenueMultiplier > 0m ? revenueMultiplier : 1m;
            DecorationMultiplier = decorationMultiplier > 0m ? decorationMultiplier : 1m;
        }

        public string Id { get; }
        public int MaxFurniture { get; }
        public bool IsUnlocked { get; private set; }
        public decimal RevenueMultiplier { get; }
        public decimal DecorationMultiplier { get; private set; }
        public IReadOnlyCollection<string> PurchasedFurniture => _purchasedFurniture;

        public void Unlock() => IsUnlocked = true;

        public void SetDecorationMultiplier(decimal multiplier) =>
            DecorationMultiplier = multiplier > 0m ? multiplier : 1m;

        public bool CanPurchase(string furnitureId) => !_purchasedFurniture.Contains(furnitureId) && _purchasedFurniture.Count < MaxFurniture;

        public void Purchase(string furnitureId) => _purchasedFurniture.Add(furnitureId);
    }
}
