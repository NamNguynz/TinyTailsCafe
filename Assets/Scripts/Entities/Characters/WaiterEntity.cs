using Godot;
using TinyTailsCafe.Assets.Scripts.Domain.Characters;
using TinyTailsCafe.Assets.Scripts.Domain.Common;
using TinyTailsCafe.Assets.Scripts.Domain.Session;
using TinyTailsCafe.Assets.Scripts.Interfaces;

namespace TinyTailsCafe.Assets.Scripts.Entities.Characters
{
    /// <summary>
    /// Nhân viên phục vụ: mọi guard chuyển trạng thái nằm ở WaiterProfile.
    /// Node chỉ giữ vị trí/hiển thị và phát signal.
    /// </summary>
    public partial class WaiterEntity : CharacterEntity
    {
        private WaiterProfile? _profile;
        private PathGraph? _movementGraph;

        [Signal] 
        public delegate void StateChangedEventHandler(int state);
        [Signal] 
        public delegate void AssignmentChangedEventHandler(string tableId);
        [Signal] 
        public delegate void ArrivedAtAreaEventHandler(string areaId);

        public WaiterProfile Profile => _profile ?? throw new InvalidOperationException("WaiterEntity profile is not initialized.");
        public WaiterState State => Profile.State.Current;
        public string? AssignedTableId => Profile.AssignedTableId;
        public string? CarriedDishId => Profile.CarriedDishId;
        public override bool IsAvailable => _profile is null || Profile.IsAvailable;

        public override void _Ready()
        {
            base._Ready();
            EnsureProfile();
        }

        public void EnsureProfile()
        {
            if (_profile is not null)
            {
                return;
            }

            _profile = new WaiterProfile(CharacterId) { CurrentAreaId = CurrentAreaId };
            _profile.State.Changed += OnStateChanged;
            EmitSignal(SignalName.StateChanged, (int)_profile.State.Current);
        }

        public void BindMovementGraph(PathGraph graph)
        {
            _movementGraph = graph ?? throw new ArgumentNullException(nameof(graph));
        }

        public bool SetRoute(IReadOnlyList<string> path)
        {
            EnsureProfile();
            if (!Profile.SetRoute(path))
            {
                return false;
            }

            CurrentAreaId = Profile.CurrentAreaId;
            return true;
        }

        public bool SendTo(string areaId)
        {
            EnsureProfile();
            if (_movementGraph is null || string.IsNullOrWhiteSpace(areaId))
            {
                return false;
            }

            Result<IReadOnlyList<string>> route = _movementGraph.FindPath(CurrentAreaId, areaId);
            return route.Ok && route.Value is not null && SetRoute(route.Value);
        }

        /// <summary>Di chuyển theo graph phục vụ; gọi từ GameService._Process().</summary>
        public void Tick(double deltaSeconds)
        {
            if (_movementGraph is null)
            {
                return;
            }

            EnsureProfile();
            bool arrived = Profile.TickMovement(deltaSeconds, EffectiveSpeed, _movementGraph);
            CurrentAreaId = Profile.CurrentAreaId;
            if (arrived)
            {
                EmitSignal(SignalName.ArrivedAtArea, CurrentAreaId);
            }
        }

        public bool TryAssign(ISeatable table)
        {
            EnsureProfile();
            Result result = Profile.TryAssign(table.SeatableId);
            if (!result.Ok)
            {
                return false;
            }

            EmitSignal(SignalName.AssignmentChanged, table.SeatableId);
            return true;
        }

        public bool StartCarrying(string dishId)
        {
            EnsureProfile();
            return Profile.StartCarrying(dishId).Ok;
        }

        public bool Deliver()
        {
            EnsureProfile();
            return Profile.Deliver().Ok;
        }

        public bool FinishDelivery()
        {
            EnsureProfile();
            return Profile.FinishDelivery().Ok;
        }

        public bool ReturnToIdle()
        {
            EnsureProfile();
            return Profile.ReturnToIdle().Ok;
        }

        private void OnStateChanged(WaiterState previous, WaiterState current) => EmitSignal(SignalName.StateChanged, (int)current);
    }
}
