namespace TinyTailsCafe.Assets.Scripts.Domain.Common
{
    /// <summary>
    /// P = P_base × M_diff × M_day, kèm khoảng cách kiểm tra và thời gian chờ giữa 2 lần.
    /// Dùng chung cho bàn bẩn và trộm.
    /// </summary>
    public sealed class ProbabilityGate
    {
        private readonly Func<double> _random;
        private readonly double _checkInterval;
        private readonly double _cooldown;
        private double _sinceCheck;
        private double _cooldownRemaining;

        public ProbabilityGate(Func<double>? random = null, double checkInterval = 1.0, double cooldown = 0.0)
        {
            _random = random ?? (() => Random.Shared.NextDouble());                 // ??: Nếu vế trái null -> dùng vế phải. Shared: Random.Shared là một instance Random dùng chung, tránh tạo nhiều instance Random.
            _checkInterval = Math.Max(0.0, checkInterval);
            _cooldown = Math.Max(0.0, cooldown);
        }

        public bool IsCoolingDown => _cooldownRemaining > 0.0;

        public void Tick(double deltaSeconds)                                       // Gọi trong _Process() để cập nhật thời gian chờ và khoảng cách kiểm tra. deltaSeconds là thời gian trôi qua kể từ lần gọi trước.
        {
            if (deltaSeconds <= 0.0)
            {
                return;
            }

            _sinceCheck += deltaSeconds;
            _cooldownRemaining = Math.Max(0.0, _cooldownRemaining - deltaSeconds);
        }

        public bool TryRoll(decimal baseProbability, decimal difficultyMultiplier, decimal dayMultiplier)       // Kích hoạt sự kiện dự trên xác suất baseProbability, nhân với hệ số difficultyMultiplier và dayMultiplier. Nếu xác suất < random() thì không kích hoạt.
        {
            if (IsCoolingDown || _sinceCheck < _checkInterval)
            {
                return false;
            }

            _sinceCheck = 0.0;
            double probability = (double)(baseProbability * difficultyMultiplier * dayMultiplier);
            probability = Math.Clamp(probability, 0.0, 1.0);
            if (_random() >= probability)
            {
                return false;
            }

            _cooldownRemaining = _cooldown;
            return true;
        }

        public void Reset()
        {
            _sinceCheck = 0.0;
            _cooldownRemaining = 0.0;
        }
    }
}
