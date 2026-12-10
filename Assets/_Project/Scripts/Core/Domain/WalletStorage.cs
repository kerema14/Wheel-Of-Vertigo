using System.Collections.Generic;
using WheelOfVertigo.Core.Data;

namespace WheelOfVertigo.Core.Domain
{
    /// <summary>Where the wallet's balances are kept between launches. The game saves to PlayerPrefs; tests keep them in memory.</summary>
    public interface IWalletStorage
    {
        /// <summary>False when no balance has been saved for the currency yet.</summary>
        bool TryLoad(RewardDefinition currency, out int balance);

        void Save(RewardDefinition currency, int balance);
    }

    /// <summary>Keeps balances only while the object lives. Used by tests and by the build check, which must not touch saved data.</summary>
    public sealed class MemoryWalletStorage : IWalletStorage
    {
        #region Fields

        private readonly Dictionary<RewardDefinition, int> _balances = new Dictionary<RewardDefinition, int>();

        #endregion

        #region Public Methods

        public bool TryLoad(RewardDefinition currency, out int balance)
        {
            return _balances.TryGetValue(currency, out balance);
        }

        public void Save(RewardDefinition currency, int balance)
        {
            _balances[currency] = balance;
        }

        #endregion
    }
}
