namespace TinyTailsCafe.Assets.Scripts.Domain.Characters
{
    /// <summary>Dữ liệu chủng loài đã được convert từ Resource sang Domain.</summary>
    public sealed record SpeciesSpec(Species Species, double BaseAppearanceWeight, decimal SpeciesMultiplier, int WaitingTimeSeconds, int AvailableDay, OrderPattern OrderPattern);
}
