using Godot;
using TinyTailsCafe.Assets.Scripts.Definitions;
using TinyTailsCafe.Assets.Scripts.Domain.Characters;
using TinyTailsCafe.Assets.Scripts.Domain.Common;
using TinyTailsCafe.Assets.Scripts.Domain.Kitchen;
using TinyTailsCafe.Assets.Scripts.Domain.Session;
using TinyTailsCafe.Assets.Scripts.Interfaces;

namespace TinyTailsCafe.Assets.Scripts.Entities.Characters
{
    /// <summary>
    /// Khách là Node mỏng. Trạng thái, thời gian chờ và hệ số nằm ở CustomerProfile/OrderTicket.
    /// Entity chỉ chuyển lệnh sang Domain và phát signal cho phần nhìn/UI.
    /// </summary>
    public partial class CustomerEntity : CharacterEntity
    {
        [Export] 
        private CustomerSpeciesDefinition? _speciesDefinition;
        private CustomerProfile? _profile;
        private GameSession? _session;
        private IDeterministicRandom? _random;
        private PathGraph? _movementGraph;
        private IReadOnlyList<DishSpec> _menu = Array.Empty<DishSpec>();

        [Signal] 
        public delegate void StateChangedEventHandler(int state);
        [Signal] 
        public delegate void SeatedEventHandler(string tableId, int seatIndex);
        [Signal] 
        public delegate void TicketBoundEventHandler(string ticketId);
        [Signal] 
        public delegate void LeftEventHandler(bool satisfied);
        [Signal] 
        public delegate void ArrivedAtAreaEventHandler(string areaId);

        public bool HasProfile => _profile is not null;
        public CustomerProfile Profile => _profile ?? throw new InvalidOperationException("CustomerEntity.Initialize() must be called first.");
        public Species Species => Profile.Spec.Species;
        public OrderTicket? Ticket => Profile.Ticket;
        public string? CurrentTableId => Profile.TableId;
        public int? SeatIndex => Profile.SeatIndex;
        public double DoorWaitRemainingSeconds => Profile.DoorWaitRemainingSeconds;
        public double RemainingWaitSeconds => Profile.RemainingWaitSeconds;
        public override bool IsAvailable => !HasProfile || Profile.HasLeft;

        public override void _Ready()
        {
            base._Ready();
            if (_speciesDefinition is not null)
            {
                Initialize(_speciesDefinition);
            }
        }

        /// <summary>Gắn config Resource. Gọi từ Inspector (_Ready) hoặc từ GameService lúc spawn.</summary>
        public void Initialize(CustomerSpeciesDefinition definition)
        {
            if (definition is null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            Initialize(definition.ToSpec());
        }

        public void Initialize(SpeciesSpec spec)
        {
            if (_profile is not null)
            {
                return;
            }

            if (CurrentAreaId == "Kitchen")
            {
                CurrentAreaId = "Entrance";
            }

            _profile = new CustomerProfile(CharacterId, spec) { CurrentAreaId = CurrentAreaId };
            _profile.State.Changed += OnStateChanged;
            EmitSignal(SignalName.StateChanged, (int)_profile.State.Current);
        }

        public void BindSession(GameSession session, IDeterministicRandom random, IReadOnlyList<DishSpec> menu)
        {
            _session = session;
            _random = random;
            _menu = menu ?? Array.Empty<DishSpec>();
        }

        public void BindMovementGraph(PathGraph graph)
        {
            _movementGraph = graph ?? throw new ArgumentNullException(nameof(graph));
        }

        public bool SetRoute(IReadOnlyList<string> path)
        {
            if (!HasProfile || !Profile.SetRoute(path))
            {
                return false;
            }

            CurrentAreaId = Profile.CurrentAreaId;
            return true;
        }

        public bool SendTo(string areaId)
        {
            if (_movementGraph is null || !HasProfile || string.IsNullOrWhiteSpace(areaId))
            {
                return false;
            }

            Result<IReadOnlyList<string>> route = _movementGraph.FindPath(CurrentAreaId, areaId);
            return route.Ok && route.Value is not null && SetRoute(route.Value);
        }

        public bool CanAppearOnDay(int day) => HasProfile && Profile.Spec.AvailableDay <= day;

        public bool TrySeat(ISeatable table, int seatIndex)
        {
            if (!HasProfile)
            {
                return false;
            }

            if (!table.TrySeat(CharacterId, seatIndex))
            {
                return false;
            }

            Result result = Profile.SeatAt(table.SeatableId, seatIndex);
            if (!result.Ok)
            {
                table.Vacate(seatIndex);
                return false;
            }

            EmitSignal(SignalName.Seated, table.SeatableId, seatIndex);
            return true;
        }

        /// <summary>Chọn món theo pattern của loài; danh sách món lấy từ Definitions/DishDefinition.</summary>
        public bool TryBuildOrder(out IReadOnlyList<DishSpec> dishes)
        {
            dishes = Array.Empty<DishSpec>();
            if (!HasProfile || _menu.Count == 0)
            {
                return false;
            }

            IDeterministicRandom random = _random ?? new SeededRandom(EntityId.GetHashCode());
            dishes = OrderPatternResolver.Resolve(Profile.Spec.OrderPattern, _menu, random);
            return dishes.Count > 0;
        }

        public bool BindTicket(OrderTicket ticket)
        {
            if (!HasProfile)
            {
                return false;
            }

            Result result = Profile.BindTicket(ticket);
            if (!result.Ok)
            {
                return false;
            }

            EmitSignal(SignalName.TicketBound, ticket.TicketId);
            return true;
        }

        public bool BeginEating()
        {
            if (!HasProfile)
            {
                return false;
            }

            Result result = Profile.BeginEating();
            return result.Ok;
        }

        public void Leave(bool satisfied)
        {
            if (!HasProfile || Profile.HasLeft)
            {
                return;
            }

            if (!satisfied)
            {
                CancelOrder();
            }

            SendTo("Entrance");
            Profile.Leave(satisfied);
            EmitSignal(SignalName.Left, satisfied);
        }

        /// <summary>Cập nhật timer của khách và di chuyển trên graph khách; timer món do GameSession.Tick xử lý.</summary>
        public void Tick(double deltaSeconds)
        {
            if (!HasProfile)
            {
                return;
            }

            if (!Profile.HasLeft)
            {
                Result door = Profile.TickDoorWait(deltaSeconds);
                if (!door.Ok)
                {
                    Leave(false);
                }
                else if (Ticket is not null)
                {
                    if (!Ticket.IsSent && Ticket.RemainingWaitSeconds <= 0.0)
                    {
                        Leave(false);
                    }
                }
                else
                {
                    Result wait = Profile.TickWait(deltaSeconds);
                    if (!wait.Ok)
                    {
                        Leave(false);
                    }
                }
            }

            TickMovement(deltaSeconds);
        }

        private void TickMovement(double deltaSeconds)
        {
            if (_movementGraph is null)
            {
                return;
            }

            if (Profile.TickMovement(deltaSeconds, EffectiveSpeed, _movementGraph))
            {
                CurrentAreaId = Profile.CurrentAreaId;
                EmitSignal(SignalName.ArrivedAtArea, CurrentAreaId);
            }
            else
            {
                CurrentAreaId = Profile.CurrentAreaId;
            }
        }

        private void CancelOrder()
        {
            OrderTicket? ticket = Ticket;
            if (ticket is null || ticket.IsSent)
            {
                return;
            }

            ticket.Cancel();
            _session?.CancelOrder(ticket.TicketId);
        }

        private void OnStateChanged(CustomerState previous, CustomerState current) => EmitSignal(SignalName.StateChanged, (int)current);
    }
}
