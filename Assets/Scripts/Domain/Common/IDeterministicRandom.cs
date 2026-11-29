namespace TinyTailsCafe.Assets.Scripts.Domain.Common
{
    /// <summary>
    /// Random có seed để một lượt chơi có thể replay / lưu khôi phục chính xác.
    /// </summary>
    public interface IDeterministicRandom
    {
        int NextInt(int minInclusive, int maxExclusive);
        double NextDouble();
        decimal NextDecimal(decimal minInclusive, decimal maxInclusive);
    }

    public sealed class SeededRandom : IDeterministicRandom
    {
        private readonly Random _random;

        public SeededRandom(int seed)
        {
            _random = new Random(seed);
        }

        public int NextInt(int minInclusive, int maxExclusive) => _random.Next(minInclusive, maxExclusive);

        public double NextDouble() => _random.NextDouble();

        public decimal NextDecimal(decimal minInclusive, decimal maxInclusive)
        {
            if (maxInclusive < minInclusive)
            {
                throw new ArgumentException("max must be greater than or equal to min.");
            }

            return minInclusive + (decimal)_random.NextDouble() * (maxInclusive - minInclusive);
        }
    }
}
