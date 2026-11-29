using TinyTailsCafe.Assets.Scripts.Domain.Common;
using TinyTailsCafe.Assets.Scripts.Domain.Kitchen;

namespace TinyTailsCafe.Assets.Scripts.Domain.Session
{
    public enum OrderLineState
    {
        Pending,
        Preparing,
        Ready,
        Served,
        Eaten,
        Cancelled
    }

    public sealed class OrderLine
    {
        public OrderLine(DishSpec spec)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
        }

        public string LineId { get; } = Guid.NewGuid().ToString();
        public DishSpec Spec { get; }
        public OrderLineState State { get; private set; }
        public DishInstance? Instance { get; private set; }

        // Audit: hệ số/thành tiền lúc gửi món. Giữ lại để đối chiếu và save/load sau này.
        public MultiplierSet? ContextAtServe { get; private set; }
        public decimal ProfitAtServe { get; private set; }
        public bool TipApplied { get; private set; }
        public decimal TipMultiplierAtServe { get; private set; } = 1m;

        // Giá trị thật được cộng vào ví: chốt lúc ăn xong theo trạng thái hiện tại.
        public MultiplierSet? ContextAtEat { get; private set; }
        public decimal ProfitAtEat { get; private set; }
        public bool IsSettled { get; private set; }
        public double EatingRemainingSeconds { get; private set; }

        public Result MarkPreparing()
        {
            if (State != OrderLineState.Pending)
            {
                return Result.Failure("INVALID_STATE");
            }

            State = OrderLineState.Preparing;
            return Result.Success();
        }

        public Result MarkReady()
        {
            if (State is not (OrderLineState.Pending or OrderLineState.Preparing))
            {
                return Result.Failure("INVALID_STATE");
            }

            Instance = new DishInstance(Spec);
            State = OrderLineState.Ready;
            return Result.Success();
        }

        /// <summary>
        /// Gửi món: chỉ khóa tip và thời gian ăn. ProfitAtServe chỉ là snapshot audit,
        /// không phải giá trị cộng vào ví.
        /// </summary>
        public Result Serve(MultiplierSet context, ProfitCalculator calculator, double eatingSeconds, bool tipApplied, decimal tipMultiplier)
        {
            if (State != OrderLineState.Ready)
            {
                return Result.Failure("INVALID_STATE");
            }

            ContextAtServe = context.Clone();
            TipApplied = tipApplied;
            TipMultiplierAtServe = tipApplied && tipMultiplier > 0m ? tipMultiplier : 1m;
            ProfitAtServe = calculator.Calculate(Spec, ContextAtServe);
            EatingRemainingSeconds = Math.Max(0.0, eatingSeconds);
            State = OrderLineState.Served;
            return Result.Success();
        }

        /// <summary>
        /// Chốt tiền lúc ăn xong: lấy hệ số hiện tại, chỉ thay tip bằng giá trị đã khóa lúc Serve.
        /// Gọi lại nhiều lần vẫn trả cùng một kết quả.
        /// </summary>
        public decimal Settle(MultiplierSet currentContext, ProfitCalculator calculator)
        {
            if (State != OrderLineState.Eaten)
            {
                return 0m;
            }

            if (IsSettled)
            {
                return ProfitAtEat;
            }

            MultiplierSet context = currentContext.Clone().Set(MultiplierKeys.Tip, TipMultiplierAtServe);
            ContextAtEat = context.Clone();
            ProfitAtEat = calculator.Calculate(Spec, context);
            IsSettled = true;
            return ProfitAtEat;
        }

        /// <summary>Trả về true nếu món này vừa ăn xong trong tick này.</summary>
        public bool TickEating(double deltaSeconds, MultiplierSet currentContext, ProfitCalculator calculator)
        {
            if (State != OrderLineState.Served)
            {
                return false;
            }

            EatingRemainingSeconds = Math.Max(0.0, EatingRemainingSeconds - Math.Max(0.0, deltaSeconds));
            if (EatingRemainingSeconds > 0.0)
            {
                return false;
            }

            State = OrderLineState.Eaten;
            Settle(currentContext, calculator);
            return true;
        }

        public Result Cancel()
        {
            if (State is OrderLineState.Served or OrderLineState.Eaten)
            {
                return Result.Failure("INVALID_STATE");
            }

            State = OrderLineState.Cancelled;
            return Result.Success();
        }
    }
}
