using TinyTailsCafe.Assets.Scripts.Domain.Common;

namespace TinyTailsCafe.Assets.Scripts.Domain.Characters
{
    /// <summary>
    /// HP = ceil(HP_base × M_diff × M_day), tiền = 10% số dư lúc bắt đầu trộm × M_diff,
    /// SPD = SPD_base × M_diff.
    /// </summary>
    public sealed class ThiefRuntime
    {
        private static readonly Dictionary<ThiefState, IEnumerable<ThiefState>> Allowed = new()
            {
                [ThiefState.Entering] = new[] { ThiefState.Stealing, ThiefState.Escaping },
                [ThiefState.Stealing] = new[] { ThiefState.Escaping, ThiefState.Defeated },
                [ThiefState.Escaping] = new[] { ThiefState.Escaped },
                [ThiefState.Defeated] = Array.Empty<ThiefState>()
            };

        private ThiefRuntime(string id)
        {
            Id = id;
            State = new StateMachine<ThiefState>(ThiefState.Entering, Allowed);
        }

        public string Id { get; }
        public int MaxHp { get; private set; }
        public int CurrentHp { get; private set; }
        public decimal StolenSnapshot { get; private set; }
        public decimal Speed { get; private set; }
        public StateMachine<ThiefState> State { get; }
        public bool IsDefeated => State.Current == ThiefState.Defeated;

        public static ThiefRuntime Spawn(string id, int baseHp, decimal difficultyMultiplier, decimal dayMultiplier, decimal balanceAtStart, decimal stealRate, decimal baseSpeed)
        {
            var thief = new ThiefRuntime(id)
            {
                MaxHp = (int)Math.Ceiling(baseHp * difficultyMultiplier * dayMultiplier),
                StolenSnapshot = Money.Percent(balanceAtStart, stealRate * difficultyMultiplier),
                Speed = baseSpeed * difficultyMultiplier
            };
            thief.CurrentHp = thief.MaxHp;
            thief.State.TryGo(ThiefState.Stealing);
            return thief;
        }

        /// <summary>Trả về true nếu đây là cú đánh kết thúc trộm.</summary>
        public bool TakeDamage(int damage = 1)
        {
            if (damage <= 0 || IsDefeated)
            {
                return false;
            }

            CurrentHp = Math.Max(0, CurrentHp - damage);
            if (CurrentHp > 0)
            {
                return false;
            }

            State.TryGo(ThiefState.Defeated);
            return true;
        }

        public Result Escape()
        {
            return State.TryGo(ThiefState.Escaping) && State.TryGo(ThiefState.Escaped) ? Result.Success() : Result.Failure("INVALID_STATE");
        }
    }
}
