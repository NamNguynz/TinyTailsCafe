using Godot;
using TinyTailsCafe.Assets.Scripts.Definitions;
using TinyTailsCafe.Assets.Scripts.Domain.Characters;
using TinyTailsCafe.Assets.Scripts.Domain.Common;
using TinyTailsCafe.Assets.Scripts.Domain.Session;

namespace TinyTailsCafe.Assets.Scripts.Entities.Characters
{
    /// <summary>
    /// HP/tốc độ/tiền bị lấy được đều do Domain tính;
    /// Node chỉ gọi TakeDamage/Escape và phát tín hiệu.
    /// </summary>
    public partial class StealerEntity : CharacterEntity
    {
        [Export] 
        private EventConfig? _eventConfig;

        private ThiefRuntime? _runtime;
        private GameSession? _session;

        [Signal] 
        public delegate void StateChangedEventHandler(int state);
        [Signal] 
        public delegate void DefeatedEventHandler(string thiefId);
        [Signal] 
        public delegate void EscapedEventHandler(string thiefId);

        public bool HasRuntime => _runtime is not null;
        public ThiefRuntime Runtime => _runtime ?? throw new InvalidOperationException("StealerEntity has not been spawned.");
        public ThiefState State => HasRuntime ? Runtime.State.Current : ThiefState.Entering;
        public int CurrentHp => HasRuntime ? Runtime.CurrentHp : 0;
        public int MaxHp => HasRuntime ? Runtime.MaxHp : 0;
        public double Speed => HasRuntime ? (double)Runtime.Speed : 0.0;
        public decimal StolenSnapshot => HasRuntime ? Runtime.StolenSnapshot : 0m;
        public bool IsDefeated => HasRuntime && Runtime.IsDefeated;
        public override bool IsAvailable => !HasRuntime || IsDefeated;

        public void BindSession(GameSession session) => _session = session;

        /// <summary>Gọi từ GameService: roll xác suất + tạo runtime trong GameSession.</summary>
        public bool TrySpawn()
        {
            if (_session is null || HasRuntime)
            {
                return false;
            }

            ThiefRules rules = _eventConfig?.ToThiefRules() ?? new ThiefRules(2, 0.1m, 150m);
            decimal baseProbability = Money.FromConfig(_eventConfig?.ThiefBaseProbability ?? 0.03);
            Result<ThiefRuntime> result = _session.SpawnThief(CharacterId, rules, baseProbability);
            if (!result.Ok || result.Value is null)
            {
                return false;
            }

            Bind(result.Value);
            return true;
        }

        public void Bind(ThiefRuntime runtime)
        {
            _runtime = runtime;
            runtime.State.Changed += OnStateChanged;
            CurrentAreaId = "Kitchen";
            BaseMovementSpeed = (double)runtime.Speed;
            EmitSignal(SignalName.StateChanged, (int)runtime.State.Current);
        }

        public bool TakeDamage(int damage = 1)
        {
            if (!HasRuntime)
            {
                return false;
            }

            bool finished = Runtime.TakeDamage(damage);
            if (finished)
            {
                EmitSignal(SignalName.Defeated, CharacterId);
                _session?.ResolveThief(CharacterId, defeated: true);
            }

            return finished;
        }

        public bool Escape()
        {
            if (!HasRuntime || !Runtime.Escape().Ok)
            {
                return false;
            }

            EmitSignal(SignalName.Escaped, CharacterId);
            _session?.ResolveThief(CharacterId, defeated: false);
            return true;
        }

        private void OnStateChanged(ThiefState previous, ThiefState current) => EmitSignal(SignalName.StateChanged, (int)current);
    }
}
