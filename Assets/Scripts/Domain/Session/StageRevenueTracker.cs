using TinyTailsCafe.Assets.Scripts.Domain.Common;

namespace TinyTailsCafe.Assets.Scripts.Domain.Session
{
    public sealed class StageRevenueTracker
    {
        private readonly RunPlan _plan;
        private decimal _stageRevenue;
        private int _currentStage;

        public StageRevenueTracker(RunPlan plan)
        {
            _plan = plan;
        }

        public decimal TotalRevenue { get; private set; }
        public GameOutcome Outcome { get; private set; } = GameOutcome.Undecided;

        public Result RecordProfit(decimal profit)
        {
            if (profit < 0m)
            {
                return Result.Failure("NEGATIVE_PROFIT");
            }

            _stageRevenue += profit;
            TotalRevenue += profit;
            return Result.Success();
        }

        /// <summary>Gọi cuối mỗi ngày; chỉ chốt ở ngày 3, 6, ..., 30.</summary>
        public StageResult? CompleteDay(int day)
        {
            if (day % _plan.Settings.DaysPerStage != 0 || _currentStage >= _plan.Stages.Count)
            {
                return null;
            }

            StageTarget stage = _plan.Stages[_currentStage];
            bool passed = _stageRevenue >= stage.MinimumRevenue;
            var result = new StageResult(stage, _stageRevenue, passed, TotalRevenue);

            _stageRevenue = 0m;
            _currentStage++;
            if (!passed)
            {
                Outcome = GameOutcome.Lose;
            }

            return result;
        }

        public GameOutcome EvaluateFinal()
        {
            if (Outcome == GameOutcome.Undecided)
            {
                Outcome = TotalRevenue >= _plan.FinalTarget ? GameOutcome.Win : GameOutcome.Lose;
            }

            return Outcome;
        }
    }
}
