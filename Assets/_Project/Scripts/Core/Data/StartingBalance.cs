using System;
using UnityEngine;

namespace WheelOfVertigo.Core.Data
{
    /// <summary>A currency the wallet keeps, and how much of it a new player starts with. Edited inside the GameConfig.</summary>
    [Serializable]
    public struct StartingBalance
    {
        #region Fields

        [SerializeField] private RewardDefinition _currency;
        [SerializeField, Min(0)] private int _amount;

        #endregion

        #region Properties

        public RewardDefinition Currency { get { return _currency; } }
        public int Amount { get { return _amount; } }

        #endregion

        #region Constructors

        public StartingBalance(RewardDefinition currency, int amount)
        {
            _currency = currency;
            _amount = amount;
        }

        #endregion
    }
}
