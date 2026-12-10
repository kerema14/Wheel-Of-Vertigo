using System;
using System.Collections.Generic;
using WheelOfVertigo.Core.Data;

namespace WheelOfVertigo.Core.Domain
{
    /// <summary>
    /// The player's currencies. Unlike the rewards of a run, the balances outlive the bomb, a restart and closing
    /// the app: every change is saved to the storage straight away.
    /// </summary>
    public sealed class Wallet
    {
        private readonly IWalletStorage _storage;
        private readonly Dictionary<RewardDefinition, int> _balances = new Dictionary<RewardDefinition, int>();
        private readonly List<RewardDefinition> _currencies = new List<RewardDefinition>();

        /// <summary>The currencies the wallet keeps, in the order the config lists them.</summary>
        public IReadOnlyList<RewardDefinition> Currencies => _currencies;

        public Wallet(IWalletStorage storage, IReadOnlyList<StartingBalance> startingBalances)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            if (startingBalances == null) throw new ArgumentNullException(nameof(startingBalances));

            for (int i = 0; i < startingBalances.Count; i++)
            {
                RewardDefinition currency = startingBalances[i].Currency;
                int startingAmount = startingBalances[i].Amount;

                if (currency == null)
                    throw new ArgumentException($"Wallet currency {i} is empty.", nameof(startingBalances));
                if (_balances.ContainsKey(currency))
                    throw new ArgumentException($"{currency.name} is in the wallet twice.", nameof(startingBalances));
                if (startingAmount < 0)
                    throw new ArgumentException($"{currency.name} starts at {startingAmount}; a balance can't be negative.", nameof(startingBalances));

                // The starting amount is only for a player who has no saved balance yet.
                _balances.Add(currency, storage.TryLoad(currency, out int saved) ? saved : startingAmount);
                _currencies.Add(currency);
            }
        }

        public bool Holds(RewardDefinition reward) => reward != null && _balances.ContainsKey(reward);

        public int GetBalance(RewardDefinition currency)
        {
            EnsureHeld(currency);
            return _balances[currency];
        }

        public bool CanAfford(RewardDefinition currency, int price) => GetBalance(currency) >= price;

        public void Add(RewardDefinition currency, int amount)
        {
            if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount), amount, "Only a positive amount can be added.");

            SetBalance(currency, GetBalance(currency) + amount);
        }

        public void Spend(RewardDefinition currency, int amount)
        {
            if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount), amount, "Only a positive amount can be spent.");

            int balance = GetBalance(currency);
            if (balance < amount)
                throw new InvalidOperationException($"Can't spend {amount} {currency.name} with a balance of {balance}.");

            SetBalance(currency, balance - amount);
        }

        private void SetBalance(RewardDefinition currency, int balance)
        {
            _balances[currency] = balance;
            _storage.Save(currency, balance);
        }

        private void EnsureHeld(RewardDefinition currency)
        {
            if (currency == null) throw new ArgumentNullException(nameof(currency));
            if (!_balances.ContainsKey(currency))
                throw new ArgumentException($"The wallet doesn't keep {currency.name}.", nameof(currency));
        }
    }
}
