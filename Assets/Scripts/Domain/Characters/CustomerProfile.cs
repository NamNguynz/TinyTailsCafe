using TinyTailsCafe.Assets.Scripts.Domain.Common;
using TinyTailsCafe.Assets.Scripts.Domain.Session;

namespace TinyTailsCafe.Assets.Scripts.Domain.Characters
{
    /// <summary>Trạng thái runtime của một khách; không chứa Node hay Godot type.</summary>
    public sealed class CustomerProfile
    {
        private static readonly Dictionary<CustomerState, IEnumerable<CustomerState>> Allowed = new()
            {
                [CustomerState.Entering] = new[] { CustomerState.WaitingForTable, CustomerState.LeavingEarly },
                [CustomerState.WaitingForTable] = new[] { CustomerState.Ordering, CustomerState.LeavingEarly },
                [CustomerState.Ordering] = new[] { CustomerState.WaitingForFood, CustomerState.LeavingEarly },
                [CustomerState.WaitingForFood] = new[] { CustomerState.Eating, CustomerState.LeavingEarly },
                [CustomerState.Eating] = new[] { CustomerState.LeavingSatisfied, CustomerState.LeavingEarly }
            };

        public CustomerProfile(string id, SpeciesSpec spec)
        {
            Id = id;
            Spec = spec;
            WaitingTimeSeconds = spec.WaitingTimeSeconds;
            RemainingWaitSeconds = spec.WaitingTimeSeconds;
            State = new StateMachine<CustomerState>(CustomerState.Entering, Allowed);
        }

        public string Id { get; }
        public SpeciesSpec Spec { get; }
        public double WaitingTimeSeconds { get; }
        public double RemainingWaitSeconds { get; private set; }
        public double DoorWaitRemainingSeconds { get; private set; } = 15.0;
        public string CurrentAreaId { get; set; } = "Entrance";
        public string? TableId { get; private set; }
        public int? SeatIndex { get; private set; }
        public OrderTicket? Ticket { get; private set; }
        public PathMovement Movement { get; } = new();
        public StateMachine<CustomerState> State { get; }

        public bool IsEarlyLeaver => State.Current == CustomerState.LeavingEarly;
        public bool HasLeft => State.Current is CustomerState.LeavingSatisfied or CustomerState.LeavingEarly;
        public bool TipEligible => WaitingTimeSeconds > 0.0 && RemainingWaitSeconds / WaitingTimeSeconds >= 0.75;

        /// <summary>Gán đường đi trên graph khách; trả về false nếu path rỗng.</summary>
        public bool SetRoute(IReadOnlyList<string> path)
        {
            if (path is null || path.Count == 0)
            {
                return false;
            }

            CurrentAreaId = path[0];
            Movement.SetPath(path);
            return true;
        }

        /// <summary>Trả về true nếu vừa tới khu vực cuối của path trong tick này.</summary>
        public bool TickMovement(double deltaSeconds, double speed, PathGraph graph)
        {
            bool arrived = Movement.Tick(deltaSeconds, speed, graph);
            if (Movement.CurrentAreaId is not null)
            {
                CurrentAreaId = Movement.CurrentAreaId;
            }

            return arrived;
        }

        public Result SeatAt(string tableId, int seatIndex)
        {
            if (TableId is not null || !State.TryGo(CustomerState.WaitingForTable))
            {
                return Result.Failure("INVALID_STATE");
            }

            TableId = tableId;
            SeatIndex = seatIndex;
            DoorWaitRemainingSeconds = 0.0;
            return Result.Success();
        }

        public Result TickDoorWait(double deltaSeconds)
        {
            if (State.Current != CustomerState.Entering)
            {
                return Result.Success();
            }

            DoorWaitRemainingSeconds = Math.Max(0.0, DoorWaitRemainingSeconds - Math.Max(0.0, deltaSeconds));
            if (DoorWaitRemainingSeconds <= 0.0)
            {
                State.TryGo(CustomerState.LeavingEarly);
                return Result.Failure("NO_TABLE_IN_TIME");
            }

            return Result.Success();
        }

        public Result BindTicket(OrderTicket ticket)
        {
            if (!State.TryGo(CustomerState.Ordering) || !State.TryGo(CustomerState.WaitingForFood))
            {
                return Result.Failure("INVALID_STATE");
            }

            Ticket = ticket;
            return Result.Success();
        }

        public Result TickWait(double deltaSeconds)
        {
            if (State.Current != CustomerState.WaitingForFood)
            {
                return Result.Success();
            }

            RemainingWaitSeconds = Math.Max(0.0, RemainingWaitSeconds - Math.Max(0.0, deltaSeconds));
            return RemainingWaitSeconds > 0.0 ? Result.Success() : Result.Failure("WAIT_TIMEOUT");
        }

        public Result BeginEating()
        {
            return State.TryGo(CustomerState.Eating) ? Result.Success() : Result.Failure("INVALID_STATE");
        }

        public Result Leave(bool paid)
        {
            CustomerState target = paid ? CustomerState.LeavingSatisfied : CustomerState.LeavingEarly;
            return State.TryGo(target) ? Result.Success() : Result.Failure("INVALID_STATE");
        }
    }
}
