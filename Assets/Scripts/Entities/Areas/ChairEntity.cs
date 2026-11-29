using Godot;
using TinyTailsCafe.Assets.Scripts.Entities;

namespace TinyTailsCafe.Assets.Scripts.Entities.Areas
{
    public partial class ChairEntity : GameEntity
    {
        [Export] 
        public int SeatIndex { get; set; }

        public string? OccupyingCustomerId { get; private set; }
        public bool IsOccupied => OccupyingCustomerId is not null;

        public bool TryOccupy(string customerId)
        {
            if (string.IsNullOrWhiteSpace(customerId) || IsOccupied)
            {
                return false;
            }

            OccupyingCustomerId = customerId;
            return true;
        }

        /// <summary>Chỉ khách đang ngồi mới được rời ghế này — tránh lệch quan hệ 2 chiều.</summary>
        public void Vacate(string customerId)
        {
            if (OccupyingCustomerId == customerId)
            {
                OccupyingCustomerId = null;
            }
        }
    }
}
