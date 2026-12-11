using System.Collections.Generic;
using UnityEngine;
using WheelOfVertigo.Core.Data;
using WheelOfVertigo.Core.Domain;
using WheelOfVertigo.UI.Presenters;

namespace WheelOfVertigo.UI.Views
{
    /// <summary>
    /// The wallet's balances, one row per currency. Unlike the rewards panel, they carry over between runs.
    /// The rows go straight under the panel, whose layout group stacks them below the title and grows the
    /// panel's frame to fit however many currencies the config lists.
    /// The panel's canvas sorts above the popups (order 2), so the balances stay in view while a popup asks the
    /// player to pay or collect.
    /// </summary>
    public sealed class WalletView : MonoBehaviour, IWalletView
    {
        #region Fields

        [SerializeField] private RewardEntryView _entryPrefab;

        private readonly Dictionary<RewardDefinition, RewardEntryView> _entries = new Dictionary<RewardDefinition, RewardEntryView>();

        #endregion

        #region Public Methods

        /// <summary>Adds a row for each of the wallet's currencies, showing its balance.</summary>
        public void Initialize(Wallet wallet)
        {
            foreach (RewardDefinition currency in wallet.Currencies)
            {
                RewardEntryView entry = Instantiate(_entryPrefab, transform);
                entry.Bind(currency.Icon, wallet.GetBalance(currency));
                _entries.Add(currency, entry);
            }
        }

        /// <summary>Counts every row up or down to its balance; rows that didn't change stay as they are.</summary>
        public void AnimateBalances(Wallet wallet)
        {
            foreach (KeyValuePair<RewardDefinition, RewardEntryView> pair in _entries)
            {
                pair.Value.AnimateAmount(wallet.GetBalance(pair.Key));
            }
        }

        #endregion
    }
}
