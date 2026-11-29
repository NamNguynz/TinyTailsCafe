using TinyTailsCafe.Assets.Scripts.Domain.Common;

namespace TinyTailsCafe.Assets.Scripts.Domain.Session
{
    /// <summary>
    /// Kế hoạch một lượt chơi, tạo một lần lúc bắt đầu. Có seed để replay/save.
    /// Chỉ tiêu giai đoạn bị ảnh hưởng bởi difficulty và day multiplier; final target
    /// bằng tổng minimum của 10 giai đoạn nhân hệ số ngẫu nhiên [1.03, 1.10].
    /// </summary>
    public sealed class RunPlan
    {
        public int Seed { get; }
        public RunSettings Settings { get; }
        public IReadOnlyList<StageTarget> Stages { get; }
        public decimal FinalTarget { get; }

        public RunPlan(int seed, RunSettings settings, IDeterministicRandom? random = null)
        {
            if (settings.DaysPerStage <= 0 || settings.TotalDays % settings.DaysPerStage != 0)
            {
                throw new ArgumentException("TotalDays must be divisible by DaysPerStage.", "settings");
            }

            Seed = seed;
            Settings = settings;
            IDeterministicRandom rng = random ?? new SeededRandom(seed);

            List<StageTarget> stages = new();
            int stageCount = settings.TotalDays / settings.DaysPerStage;
            for (int index = 0; index < stageCount; index++)
            {
                int firstDay = index * settings.DaysPerStage + 1;
                int lastDay = firstDay + settings.DaysPerStage - 1;
                decimal dayMultiplier = settings.DayMultipliers.GetValueOrDefault(firstDay, 1m);
                decimal average = Money.Round(rng.NextDecimal(settings.StageBaseMin, settings.StageBaseMax) * settings.DifficultyMultiplier * dayMultiplier);
                int sufurDay = firstDay + rng.NextInt(0, settings.DaysPerStage);

                stages.Add(new StageTarget(index, firstDay, lastDay, average, Money.Round(average * settings.DaysPerStage), sufurDay));
            }

            Stages = stages;
            FinalTarget = Money.Round(stages.Sum(stage => stage.MinimumRevenue) * rng.NextDecimal(settings.FinalTargetMin, settings.FinalTargetMax));
        }

        public int StageIndexOfDay(int day) => Math.Clamp((day - 1) / Settings.DaysPerStage, 0, Stages.Count - 1);

        public bool IsSuFURDay(int day)
        {
            foreach (var stage in Stages)
            {
                if (stage.SuFURDay == day)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
