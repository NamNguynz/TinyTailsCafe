namespace TinyTailsCafe.Assets.Scripts.Domain.Common
{
    /// <summary>
    /// Đồng hồ ngày. Mỗi ngày dài DayLengthSeconds (mặc định 5 phút theo thiết kế).
    /// </summary>
    public sealed class GameClock
    {
        public double DayLengthSeconds { get; }
        public int CurrentDay { get; private set; }
        public double ElapsedInDay { get; private set; }
        public double DayProgress => Math.Clamp(ElapsedInDay / DayLengthSeconds, 0.0, 1.0);

        public GameClock(double dayLengthSeconds = 300.0, int startDay = 1)
        {
            if (dayLengthSeconds <= 0.0)
            {
                throw new ArgumentOutOfRangeException("dayLengthSeconds");
            }

            DayLengthSeconds = dayLengthSeconds;
            CurrentDay = startDay;
        }

        /// <summary>Trả về true nếu vừa sang ngày mới.</summary>
        public bool Tick(double deltaSeconds)
        {
            if (deltaSeconds <= 0.0)
            {
                return false;
            }

            ElapsedInDay += deltaSeconds;
            if (ElapsedInDay < DayLengthSeconds)
            {
                return false;
            }

            ElapsedInDay -= DayLengthSeconds;
            CurrentDay++;
            return true;
        }

        public bool IsPastLastDay(int totalDays) => CurrentDay > totalDays;

        public void Reset(int startDay = 1)
        {
            CurrentDay = startDay;
            ElapsedInDay = 0.0;
        }
    }
}
