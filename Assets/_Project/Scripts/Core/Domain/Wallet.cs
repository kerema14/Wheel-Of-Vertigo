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
        #region Fields

        private readonly IWalletStorage _storage;
        private readonly Dictionary<RewardDefinition, int> _balances = new Dictionary<RewardDefinition, int>();
        private readonly List<RewardDefinition> _currencies = new List<RewardDefinition>();

        #endregion

        #region Properties

        /// <summary>The currencies the wallet keeps, in the order the config lists them.</summary>
        public IReadOnlyList<RewardDefinition> Currencies { get { return _currencies; } }

        #endregion

        #region Constructors

        public Wallet(IWalletStorage storage, IReadOnlyList<StartingBalance> startingBalances)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            if (startingBalances == null)
            {
                throw new ArgumentNullException(nameof(startingBalances));
            }

            for (int i = 0; i < startingBalances.Count; i++)
            {
                RewardDefinition currency = startingBalances[i].Currency;
                int startingAmount = startingBalances[i].Amount;

                if (!currency)
                {
                    throw new ArgumentException($"Wallet currency {i} is empty.", nameof(startingBalances));
                }

                if (_balances.ContainsKey(currency))
                {
                    throw new ArgumentException($"{currency.name} is in the wallet twice.", nameof(startingBalances));
                }

                if (startingAmount < 0)
                {
                    throw new ArgumentException($"{currency.name} starts at {startingAmount}; a balance can't be negative.", nameof(startingBalances));
                }

                // The starting amount is only for a player who has no saved balance yet.
                _balances.Add(currency, storage.TryLoad(currency, out int saved) ? saved : startingAmount);
                _currencies.Add(currency);
            }
        }

        #endregion

        #region Public Methods

        public bool Holds(RewardDefinition reward)
        {
            return reward && _balances.ContainsKey(reward);
        }

        public int GetBalance(RewardDefinition currency)
        {
            EnsureHeld(currency);
            return _balances[currency];
        }

        public bool CanAfford(RewardDefinition currency, int price)
        {
            return GetBalance(currency) >= price;
        }

        public void Add(RewardDefinition currency, int amount)
        {
            if (amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "Only a positive amount can be added.");
            }

            SetBalance(currency, GetBalance(currency) + amount);
        }

        public void Spend(RewardDefinition currency, int amount)
        {
            if (amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "Only a positive amount can be spent.");
            }

            int balance = GetBalance(currency);
            if (balance < amount)
            {
                throw new InvalidOperationException($"Can't spend {amount} {currency.name} with a balance of {balance}.");
            }

            SetBalance(currency, balance - amount);
        }

        #endregion

        #region Private Methods

        private void SetBalance(RewardDefinition currency, int balance)
        {
            _balances[currency] = balance;
            _storage.Save(currency, balance);
        }

        private void EnsureHeld(RewardDefinition currency)
        {
            if (!currency)
            {
                throw new ArgumentNullException(nameof(currency));
            }

            if (!_balances.ContainsKey(currency))
            {
                throw new ArgumentException($"The wallet doesn't keep {currency.name}.", nameof(currency));
            }
        }

        #endregion
    }
}
