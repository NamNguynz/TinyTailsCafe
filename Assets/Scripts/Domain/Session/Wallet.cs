namespace TinyTailsCafe.Assets.Scripts.Domain.Session
{
    /// <summary>Ví Piyo Coin duy nhất. Mọi thu chi đi qua đây.</summary>
    public sealed class Wallet
    {
        public Wallet(decimal initialBalance)
        {
            if (initialBalance < 0m)
            {
                throw new ArgumentOutOfRangeException(nameof(initialBalance));
            }

            Balance = initialBalance;
        }

        public decimal Balance { get; private set; }

        public event Action<decimal>? BalanceChanged;

        public bool CanAfford(decimal amount) => amount >= 0m && Balance >= amount;

        public bool TrySpend(decimal amount)
        {
            if (!CanAfford(amount))
            {
                return false;
            }

            Balance -= amount;
            BalanceChanged?.Invoke(Balance);
            return true;
        }

        public void Add(decimal amount)
        {
            if (amount < 0m)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            Balance += amount;
            BalanceChanged?.Invoke(Balance);
        }

        public decimal Snapshot() => Balance;

        public void Restore(decimal balance)
        {
            if (balance < 0m)
            {
                throw new ArgumentOutOfRangeException(nameof(balance));
            }

            Balance = balance;
            BalanceChanged?.Invoke(Balance);
        }
    }
}
