namespace TinyTailsCafe.Assets.Scripts.Domain.Common
{
    public static class MultiplierKeys
    {
        // string lưu vào Database dễ quan sát hơn enum, enum phải thêm convert vào database, và enum không thể mở rộng được.
        public const string Spec = "spec";
        public const string Area = "area";
        public const string Decoration = "decoration";
        public const string Tip = "tip";
        public const string Dirty = "dirty";
        public const string EatingTime = "eatingTime";
        public const string SpawnFrequency = "spawnFrequency";
        public const string WaiterSpeed = "waiterSpeed";
        public const string UpgradeSpeed = "upgradeSpeed";
    }

    /// <summary>
    /// Tập hệ số nhân có tên. Mọi hệ số của thiết kế đều đi qua đây và nhân dồn.
    /// </summary>
    public sealed class MultiplierSet
    {
        private readonly Dictionary<string, decimal> _factors = new(StringComparer.Ordinal);
        public IReadOnlyDictionary<string, decimal> Factors => _factors;        // Dùng IReadOnlyDictionary để tránh bị sửa trực tiếp.
        /// <summary>
        /// Nhân tất cả các hệ số nhân hiện tại đang có
        /// </summary>
        public decimal Product => _factors.Values.Aggregate(1m, (acc, factor) => acc * factor);

        public MultiplierSet Set(string key, decimal value)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException("Multiplier key is required.", "key");
            }

            if (value <= 0m)
            {
                throw new ArgumentOutOfRangeException("value", "A multiplier must be positive.");
            }

            _factors[key] = value;
            return this;
        }

        /// <summary>Lấy giá trị của một hệ số nhân theo tên hệ số nhân</summary>
        public bool TryGet(string key, out decimal value) => _factors.TryGetValue(key, out value);

        /// <summary>Tạo một bản sao của MultiplierSet hiện tại. Dùng để tránh sửa trực tiếp MultiplierSet đang dùng.</summary>
        public MultiplierSet Clone()
        {
            var copy = new MultiplierSet();
            foreach (KeyValuePair<string, decimal> pair in _factors)
            {
                copy._factors[pair.Key] = pair.Value;
            }

            return copy;
        }
    }
}
