using TinyTailsCafe.Assets.Scripts.Domain.Common;
using TinyTailsCafe.Assets.Scripts.Domain.Session;

namespace TinyTailsCafe.Assets.Scripts.Domain.Characters
{
    public sealed class WaiterProfile
    {
        private static readonly Dictionary<WaiterState, IEnumerable<WaiterState>> Allowed = new()
            {
                [WaiterState.Idle] = new[] { WaiterState.MovingToKitchen },
                [WaiterState.MovingToKitchen] = new[] { WaiterState.CarryingFood, WaiterState.Idle },
                [WaiterState.CarryingFood] = new[] { WaiterState.MovingToTable, WaiterState.Idle },
                [WaiterState.MovingToTable] = new[] { WaiterState.Returning },
                [WaiterState.Returning] = new[] { WaiterState.Idle }
            };

        public WaiterProfile(string id)
        {
            Id = id;
            State = new StateMachine<WaiterState>(WaiterState.Idle, Allowed);
        }

        public string Id { get; }
        public StateMachine<WaiterState> State { get; }
        public string CurrentAreaId { get; set; } = "Kitchen";
        public string? AssignedTableId { get; private set; }
        public string? CarriedDishId { get; private set; }
        public PathMovement Movement { get; } = new();

        public bool IsAvailable => State.Current == WaiterState.Idle;

        /// <summary>Gán đường đi trên graph phục vụ; trả về false nếu path rỗng.</summary>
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

        public Result TryAssign(string tableId)
        {
            if (!IsAvailable)
            {
                return Result.Failure("WAITER_BUSY");
            }

            AssignedTableId = tableId;
            return State.TryGo(WaiterState.MovingToKitchen) ? Result.Success() : Result.Failure("INVALID_STATE");
        }

        public Result StartCarrying(string dishId)
        {
            if (State.Current != WaiterState.MovingToKitchen)
            {
                return Result.Failure("INVALID_STATE");
            }

            CarriedDishId = dishId;
            return State.TryGo(WaiterState.CarryingFood) ? Result.Success() : Result.Failure("INVALID_STATE");
        }

        public Result Deliver()
        {
            return State.TryGo(WaiterState.MovingToTable) ? Result.Success() : Result.Failure("INVALID_STATE");
        }

        public Result FinishDelivery()
        {
            if (!State.TryGo(WaiterState.Returning))
            {
                return Result.Failure("INVALID_STATE");
            }

            CarriedDishId = null;
            AssignedTableId = null;
            return Result.Success();
        }

        public Result ReturnToIdle() => State.TryGo(WaiterState.Idle) ? Result.Success() : Result.Failure("INVALID_STATE");
    }
}
