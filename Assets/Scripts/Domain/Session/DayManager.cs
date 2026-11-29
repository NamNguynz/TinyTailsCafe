using TinyTailsCafe.Assets.Scripts.Domain.Common;

namespace TinyTailsCafe.Assets.Scripts.Domain.Session
{
    public sealed class DayManager
    {
        public DayManager(RunSettings settings)
        {
            Settings = settings;
            Clock = new GameClock(settings.DayLengthSeconds);
        }

        public RunSettings Settings { get; }
        public GameClock Clock { get; }
        public int CurrentDay => Clock.CurrentDay;

        /// <summary>Hệ số ngày độc lập theo ngày, KHÔNG nhân dồn các ngày trước.</summary>
        public decimal DayMultiplier => Settings.DayMultipliers.GetValueOrDefault(CurrentDay, 1m);

        public bool Tick(double deltaSeconds) => Clock.Tick(deltaSeconds);

        public bool IsPastLastDay(int totalDays) => Clock.IsPastLastDay(totalDays);
    }
}
