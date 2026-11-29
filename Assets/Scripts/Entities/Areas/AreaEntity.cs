using Godot;
using TinyTailsCafe.Assets.Scripts.Definitions;
using TinyTailsCafe.Assets.Scripts.Domain.Common;
using TinyTailsCafe.Assets.Scripts.Entities;
using TinyTailsCafe.Assets.Scripts.Interfaces;

namespace TinyTailsCafe.Assets.Scripts.Entities.Areas
{
    /// <summary>Đối tượng Area trên Node Tree. Mọi hệ số lấy từ Resource, không gõ tay trong scene.</summary>
    public partial class AreaEntity : GameEntity, IAreaView
    {
        [Export] 
        public AreaDefinition? Definition { get; set; }

        public string AreaId => Definition?.AreaId ?? string.Empty;
        public decimal RevenueMultiplier => Definition is null ? 1m : Money.FromConfig(Definition.RevenueMultiplier);
        public decimal DecorationMultiplier { get; private set; } = 1m;
        public int PurchasedFurnitureCount { get; private set; }
        public bool IsUnlocked { get; private set; }

        public override void _Ready()
        {
            base._Ready();
            IsUnlocked = Definition?.UnlockedAtStart ?? true;
            RecalculateDecoration();
        }

        public bool Unlock()
        {
            if (IsUnlocked)
            {
                return false;
            }

            IsUnlocked = true;
            return true;
        }

        public void RecalculateDecoration()
        {
            decimal multiplier = 1m;
            int count = 0;
            foreach (Node child in GetChildren())
            {
                if (child is not FurnitureEntity furniture || !furniture.IsPurchased)
                {
                    continue;
                }

                multiplier *= Money.FromConfig(furniture.DecorationMultiplier);
                count++;
            }

            DecorationMultiplier = multiplier;
            PurchasedFurnitureCount = count;
            int limit = Definition?.MaxFurniture ?? 4;
            if (count > limit)
            {
                GD.PushWarning($"Area '{AreaId}' has {count} purchased furniture, limit is {limit}.");
            }
        }

        public FurnitureEntity? FindFurniture(string furnitureId) => GetChildren().OfType<FurnitureEntity>().FirstOrDefault(item => item.FurnitureId == furnitureId);
    }
}
