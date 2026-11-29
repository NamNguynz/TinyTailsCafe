using TinyTailsCafe.Assets.Scripts.Domain.Common;

namespace TinyTailsCafe.Assets.Scripts.Domain.Session
{
    /// <summary>
    /// Quản lý sự kiện: tối đa 1 bàn bẩn, tối đa 2 trộm/ngày,
    /// SuFUR đúng 1 lần/giai đoạn và khóa sự kiện ngẫu nhiên trong lúc diễn ra.
    /// </summary>
    public sealed class EventManager
    {
        private readonly ProbabilityGate _dirtyGate;
        private readonly ProbabilityGate _thiefGate;
        private readonly HashSet<string> _dirtyTables = new(StringComparer.Ordinal);
        private readonly int _maxDirtyTables;
        private readonly int _maxThievesPerDay;
        private int _thievesToday;

        public EventManager(ProbabilityGate? dirtyGate = null, ProbabilityGate? thiefGate = null, int maxDirtyTables = 1, int maxThievesPerDay = 2)
        {
            _dirtyGate = dirtyGate ?? new ProbabilityGate(cooldown: 10.0);
            _thiefGate = thiefGate ?? new ProbabilityGate(cooldown: 5.0);
            _maxDirtyTables = maxDirtyTables;
            _maxThievesPerDay = maxThievesPerDay;
        }

        public bool IsSuFURActive { get; private set; }
        public IReadOnlyCollection<string> DirtyTables => _dirtyTables;

        public decimal EatingTimeMultiplier => IsSuFURActive ? 0.75m : 1m;
        public decimal SpawnFrequencyMultiplier => IsSuFURActive ? 1.5m : 1m;
        public decimal WaiterSpeedMultiplier => IsSuFURActive ? 1.5m : 1m;

        public void Tick(double deltaSeconds)
        {
            _dirtyGate.Tick(deltaSeconds);
            _thiefGate.Tick(deltaSeconds);
        }

        public void StartDay()
        {
            _thievesToday = 0;
            _dirtyGate.Reset();
            _thiefGate.Reset();
        }

        public bool TryRollDirty(decimal baseProbability, decimal difficultyMultiplier, decimal dayMultiplier) => !IsSuFURActive && _dirtyTables.Count < _maxDirtyTables && _dirtyGate.TryRoll(baseProbability, difficultyMultiplier, dayMultiplier);

        public bool TryRollThief(decimal baseProbability, decimal difficultyMultiplier, decimal dayMultiplier)
        {
            if (IsSuFURActive || _thievesToday >= _maxThievesPerDay)
            {
                return false;
            }

            if (!_thiefGate.TryRoll(baseProbability, difficultyMultiplier, dayMultiplier))
            {
                return false;
            }

            _thievesToday++;
            return true;
        }

        public Result<bool> MakeDirty(string tableId)
        {
            if (string.IsNullOrWhiteSpace(tableId))
            {
                return Result<bool>.Failure("INVALID_TABLE");
            }

            if (IsSuFURActive)
            {
                return Result<bool>.Failure("EVENT_LOCKED");
            }

            if (_dirtyTables.Count >= _maxDirtyTables)
            {
                return Result<bool>.Failure("DIRTY_LIMIT_REACHED");
            }

            if (!_dirtyTables.Add(tableId))
            {
                return Result<bool>.Failure("ALREADY_DIRTY");
            }

            return Result<bool>.Success(true);
        }

        public Result Clean(string tableId) => _dirtyTables.Remove(tableId) ? Result.Success() : Result.Failure("NOT_DIRTY");

        public void BeginSuFUR() => IsSuFURActive = true;

        public void EndSuFUR() => IsSuFURActive = false;
    }
}
