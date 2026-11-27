namespace TinyTailsCafe.Assets.Scripts.Domain.Common
{
    /// <summary>
    /// Máy trạng thái dùng chung cho Customer / Waiter / Thief / Order.
    /// Kiểm tra chuyển trạng thái có hợp lệ hay không, và phát sự kiện khi trạng thái thay đổi.
    /// </summary>
    public sealed class StateMachine<TState> where TState : struct, Enum
    {
        /// <summary>
        /// Trạng thái kế tiếp được phép chuyển sau trạng thái TState
        /// </summary>
        private readonly IReadOnlyDictionary<TState, IReadOnlyCollection<TState>> _allowed;
        private readonly object _gate = new();                      // Biến điều phối tiến trình theo phương pháp Monitor. StateMachine là tài nguyên găng
        public TState Current { get; private set; }
        public event Action<TState, TState>? Changed;

        public StateMachine(TState initial, IDictionary<TState, IEnumerable<TState>> allowed)
        {
            Current = initial;
            var builtAllowed = new Dictionary<TState, IReadOnlyCollection<TState>>();

            foreach (KeyValuePair<TState, IEnumerable<TState>> pair in allowed)
            {
                TState[] allowedNextStates = pair.Value.ToArray();
                builtAllowed[pair.Key] = allowedNextStates;
            }

            _allowed = builtAllowed;
        }

        public bool CanGo(TState next)
        {
            if (EqualityComparer<TState>.Default.Equals(Current, next))     // Dùng EqualityComparer<T>.Default vì nếu dùng .Equals() sẽ upcast(box) sang Object, gây tốn bộ nhớ và chậm hơn. Default với enum sẽ dùng bộ so sánh enum.
            {
                return true;
            }

            return _allowed.TryGetValue(Current, out IReadOnlyCollection<TState>? nexts) && nexts.Contains(next);
        }

        public bool TryGo(TState next)
        {
            lock (_gate)
            {
                if (!CanGo(next))
                {
                    return false;
                }

                TState previous = Current;
                if (EqualityComparer<TState>.Default.Equals(previous, next))
                {
                    return true;
                }

                Current = next;
                Changed?.Invoke(previous, next);
                return true;
            }
        }

        /// <summary>Chỉ dùng khi khôi phục save/load</summary>
        public bool TryRestore(TState state) => TryGo(state);
    }
}
