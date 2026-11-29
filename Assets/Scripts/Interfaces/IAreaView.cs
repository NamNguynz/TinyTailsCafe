namespace TinyTailsCafe.Assets.Scripts.Interfaces
{
    public interface IAreaView
    {
        string AreaId { get; }
        decimal RevenueMultiplier { get; }
        decimal DecorationMultiplier { get; }
        int PurchasedFurnitureCount { get; }
    }
}
