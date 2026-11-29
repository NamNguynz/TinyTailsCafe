namespace TinyTailsCafe.Assets.Scripts.Interfaces
{
    public interface ISeatable
    {
        string SeatableId { get; }
        int UsableSeatCount { get; }
        bool TrySeat(string customerId, int seatIndex);
        void Vacate(int seatIndex);
    }
}
