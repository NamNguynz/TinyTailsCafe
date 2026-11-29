namespace TinyTailsCafe.Assets.Scripts.Domain.Session
{
    /// <summary>Điều kiện mở khóa tổng quát: ngày + khu vực tiên quyết + giá.</summary>
    public sealed record UnlockCondition(int MinimumDay, string? PrerequisiteAreaId, decimal Price)
    {
        public static UnlockCondition Default => new(1, null, 0m);

        public bool IsSatisfiedBy(int day, IEnumerable<string> unlockedAreaIds, decimal balance)
        {
            if (day < MinimumDay || balance < Price || Price < 0m)
            {
                return false;
            }

            return string.IsNullOrWhiteSpace(PrerequisiteAreaId) || unlockedAreaIds.Contains(PrerequisiteAreaId, StringComparer.Ordinal);
        }
    }
}
