using Godot;
using TinyTailsCafe.Assets.Scripts.Domain.Common;
using TinyTailsCafe.Assets.Scripts.Entities;
using TinyTailsCafe.Assets.Scripts.Interfaces;

namespace TinyTailsCafe.Assets.Scripts.Entities.Areas
{
    public partial class TableEntity : GameEntity, ISeatable, IDirtyable, IHasRevenueMultiplier
    {
        private const int DefaultChairCount = 2;
        private const int UpgradedChairCount = 4;
        private readonly List<ChairEntity> _chairs = new();

        [Export] 
        public string TableId { get; set; } = "";
        [Export] 
        public string AreaId { get; set; } = "";
        [Export] 
        private PackedScene? _chairScene;

        public string SeatableId => string.IsNullOrWhiteSpace(TableId) ? EntityId : TableId;
        public bool IsUpgraded { get; private set; }
        public bool IsDirty { get; private set; }
        public int UsableChairCount => IsUpgraded ? UpgradedChairCount : DefaultChairCount;
        public int UsableSeatCount => UsableChairCount;
        public IReadOnlyList<ChairEntity> Chairs => _chairs;
        public IAreaView? Area { get; private set; }
        public decimal Multiplier => Area?.RevenueMultiplier ?? 1m;

        [Signal] 
        public delegate void DirtyChangedEventHandler(bool dirty);
        [Signal] 
        public delegate void UpgradeChangedEventHandler(bool upgraded);

        public override void _Ready()
        {
            base._Ready();
            _chairs.AddRange(GetChildren().OfType<ChairEntity>());
            if (_chairs.Select(chair => chair.SeatIndex).Distinct().Count() != _chairs.Count)
            {
                GD.PushWarning($"Table '{TableId}' has duplicate SeatIndex values.");
            }

            EnsureChairs(UsableChairCount);
        }

        public void BindArea(IAreaView area) => Area = area;

        public void SetUpgraded(bool upgraded)
        {
            if (IsUpgraded == upgraded)
            {
                return;
            }

            IsUpgraded = upgraded;
            EnsureChairs(UsableChairCount);
            EmitSignal(SignalName.UpgradeChanged, upgraded);
        }

        public bool TrySeat(string customerId, int seatIndex)
        {
            ChairEntity? chair = _chairs.FirstOrDefault(item =>
                item.SeatIndex == seatIndex && seatIndex < UsableChairCount);
            return chair is not null && chair.TryOccupy(customerId);
        }

        public void Vacate(int seatIndex)
        {
            ChairEntity? chair = _chairs.FirstOrDefault(item => item.SeatIndex == seatIndex);
            if (chair?.OccupyingCustomerId is not null)
            {
                chair.Vacate(chair.OccupyingCustomerId);
            }
        }

        public void MakeDirty()
        {
            if (IsDirty)
            {
                return;
            }

            IsDirty = true;
            EmitSignal(SignalName.DirtyChanged, true);
        }

        public void Clean()
        {
            if (!IsDirty)
            {
                return;
            }

            IsDirty = false;
            EmitSignal(SignalName.DirtyChanged, false);
        }

        private void EnsureChairs(int desiredCount)
        {
            if (_chairScene is null)
            {
                if (_chairs.Count < desiredCount)
                {
                    GD.PushWarning($"Table '{TableId}' needs {desiredCount} chairs but has no ChairScene assigned.");
                }

                return;
            }

            for (int index = _chairs.Count; index < desiredCount; index++)
            {
                if (_chairScene.Instantiate() is not ChairEntity chair)
                {
                    GD.PushWarning($"ChairScene of table '{TableId}' is not a ChairEntity.");
                    return;
                }

                chair.SeatIndex = index;
                AddChild(chair);
                _chairs.Add(chair);
            }
        }
    }
}
