using TinyTailsCafe.Assets.Scripts.Domain.Common;
using TinyTailsCafe.Assets.Scripts.Domain.Kitchen;

namespace TinyTailsCafe.Assets.Scripts.Domain.Session
{
    public sealed record OrderRules(decimal TipMultiplier, double TipTimeRatio);

    /// <summary>
    /// Đơn hàng của một khách. Tip được khóa lúc gửi món; hệ số species/area/decoration/dirty
    /// được đọc lại lúc ăn xong để tính ProfitAtEat - giá trị duy nhất được cộng vào ví.
    /// </summary>
    public sealed class OrderTicket
    {
        private readonly List<OrderLine> _lines = new();
        public string TicketId { get; } = Guid.NewGuid().ToString();
        public string CustomerId { get; }
        public string TableId { get; }
        public decimal SpeciesMultiplier { get; }
        public double WaitingTimeSeconds { get; }
        public double RemainingWaitSeconds { get; private set; }
        public IReadOnlyList<OrderLine> Lines => _lines;
        public bool IsSent { get; private set; }
        public bool IsFinishedEating => IsSent && _lines.All(line => line.State is OrderLineState.Eaten or OrderLineState.Cancelled);

        public OrderTicket(string customerId, string tableId, double waitingTimeSeconds, decimal speciesMultiplier = 1m)
        {
            CustomerId = customerId;
            TableId = tableId;
            SpeciesMultiplier = speciesMultiplier > 0m ? speciesMultiplier : 1m;
            WaitingTimeSeconds = waitingTimeSeconds;
            RemainingWaitSeconds = waitingTimeSeconds;
        }

        public Result AddDish(DishSpec spec)
        {
            if (IsSent)
            {
                return Result.Failure("ORDER_ALREADY_SENT");
            }

            _lines.Add(new OrderLine(spec));
            return Result.Success();
        }

        public Result MarkReady(string dishId)
        {
            OrderLine? line = _lines.FirstOrDefault(item => item.Spec.DishId == dishId && item.State != OrderLineState.Ready);
            return line is null ? Result.Failure("DISH_NOT_FOUND") : line.MarkReady();
        }

        public void TickWait(double deltaSeconds)
        {
            if (!IsSent)
            {
                RemainingWaitSeconds = Math.Max(0.0, RemainingWaitSeconds - Math.Max(0.0, deltaSeconds));
            }
        }

        /// <summary>
        /// Gửi món: chụp snapshot để audit và khóa tip/thời gian ăn. Không tính tiền cộng ví ở đây.
        /// </summary>
        public Result Serve(MultiplierSet baseContext, OrderRules rules, ProfitCalculator calculator, bool tableDirty, decimal dirtyMultiplier, decimal eatingTimeMultiplier)
        {
            if (IsSent || _lines.Count == 0 || _lines.Any(line => line.State != OrderLineState.Ready))
            {
                return Result.Failure("ORDER_NOT_READY");
            }

            bool tipEligible = WaitingTimeSeconds > 0.0 && RemainingWaitSeconds / WaitingTimeSeconds >= rules.TipTimeRatio;
            decimal tipMultiplier = tipEligible && rules.TipMultiplier > 0m ? rules.TipMultiplier : 1m;
            decimal dirtyAtServe = tableDirty && dirtyMultiplier > 0m ? dirtyMultiplier : 1m;

            foreach (OrderLine line in _lines)
            {
                MultiplierSet serveContext = baseContext.Clone().Set(MultiplierKeys.Tip, tipMultiplier).Set(MultiplierKeys.Dirty, dirtyAtServe);

                // SuFUR chỉ đổi thời gian ăn, KHÔNG nhân vào lợi nhuận.
                Result served = line.Serve(serveContext, calculator, line.Spec.EatingTime * (double)eatingTimeMultiplier, tipEligible, tipMultiplier);
                if (!served.Ok)
                {
                    return served;
                }
            }

            IsSent = true;
            return Result.Success();
        }

        /// <summary>Trả về true nếu toàn bộ món vừa ăn xong trong tick này.</summary>
        public bool TickEating(double deltaSeconds, MultiplierSet currentContext, ProfitCalculator calculator)
        {
            if (!IsSent)
            {
                return false;
            }

            foreach (OrderLine line in _lines)
            {
                line.TickEating(deltaSeconds, currentContext, calculator);
            }

            return IsFinishedEating;
        }

        /// <summary>Đảm bảo mọi món đã ăn được chốt tiền theo context hiện tại; trả về tổng đã settle.</summary>
        public decimal Settle(MultiplierSet currentContext, ProfitCalculator calculator)
        {
            foreach (OrderLine line in _lines)
            {
                if (line.State == OrderLineState.Eaten)
                {
                    line.Settle(currentContext, calculator);
                }
            }

            return SettledProfit();
        }

        /// <summary>Khách rời sớm: hủy mọi món chưa ăn, không cộng tiền.</summary>
        public Result Cancel()
        {
            if (IsSent)
            {
                return Result.Failure("ORDER_ALREADY_SENT");
            }

            foreach (OrderLine line in _lines)
            {
                line.Cancel();
            }

            return Result.Success();
        }

        /// <summary>Chỉ cộng ProfitAtEat, không cộng ProfitAtServe audit.</summary>
        public decimal SettledProfit() => _lines.Where(line => line.State == OrderLineState.Eaten).Sum(line => line.ProfitAtEat);
    }
}
