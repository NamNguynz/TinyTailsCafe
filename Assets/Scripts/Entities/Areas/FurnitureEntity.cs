using Godot;
using TinyTailsCafe.Assets.Scripts.Domain.Common;
using TinyTailsCafe.Assets.Scripts.Entities;

namespace TinyTailsCafe.Assets.Scripts.Entities.Areas
{
    public partial class FurnitureEntity : GameEntity
    {
        [Export] 
        public string FurnitureId { get; set; } = "";
        [Export] 
        public double PurchasePrice { get; set; }
        [Export] 
        public double DecorationMultiplier { get; set; } = 1.1;

        public bool IsPurchased { get; private set; }
        public decimal Price => Money.FromConfig(PurchasePrice);

        /// <summary>Chỉ đổi trạng thái. Tiền được trừ bởi GameSession.TryPurchaseFurniture.</summary>
        public bool Purchase()
        {
            if (IsPurchased)
            {
                return false;
            }

            IsPurchased = true;
            return true;
        }
    }
}
