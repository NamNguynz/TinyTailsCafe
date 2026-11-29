namespace TinyTailsCafe.Assets.Scripts.Domain.Kitchen
{
    /// <summary>Định nghĩa món đã convert từ Resource, dùng trong Domain.</summary>
    public sealed record DishSpec(string DishId, decimal BaseProfit, double EatingTime, DishCategory Category);
}
