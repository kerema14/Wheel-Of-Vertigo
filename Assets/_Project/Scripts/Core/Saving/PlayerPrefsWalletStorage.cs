using UnityEngine;
using WheelOfVertigo.Core.Data;
using WheelOfVertigo.Core.Domain;

namespace WheelOfVertigo.Core.Saving
{
    /// <summary>
    /// Saves each balance as a PlayerPrefs int keyed by the currency asset's name, e.g. "wallet.reward_gold".
    /// Renaming a currency asset therefore starts its balance over.
    /// </summary>
    public sealed class PlayerPrefsWalletStorage : IWalletStorage
    {
        #region Constants

        private const string KEY_PREFIX = "wallet.";

        #endregion

        #region Public Methods

        public bool TryLoad(RewardDefinition currency, out int balance)
        {
            string key = KEY_PREFIX + currency.name;
            if (!PlayerPrefs.HasKey(key))
            {
                balance = 0;
                return false;
            }

            balance = PlayerPrefs.GetInt(key);
            return true;
        }

        public void Save(RewardDefinition currency, int balance)
        {
            PlayerPrefs.SetInt(KEY_PREFIX + currency.name, balance);
            // Unity only writes PlayerPrefs to disk when the app quits normally. Writing now keeps the balance
            // when a phone kills the app in the background or it crashes.
            PlayerPrefs.Save();
        }

        #endregion
    }
}
