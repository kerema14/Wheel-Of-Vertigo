using System;
using UnityEngine;

namespace WheelOfVertigo.Core.Data
{
    /// <summary>A currency the wallet keeps, and how much of it a new player starts with. Edited inside the GameConfig.</summary>
    [Serializable]
    public struct StartingBalance
    {
        [SerializeField] private RewardDefinition _currency;
        [SerializeField, Min(0)] private int _amount;

        public StartingBalance(RewardDefinition currency, int amount)
        {
            _currency = currency;
            _amount = amount;
        }

        public RewardDefinition Currency => _currency;
        public int Amount => _amount;
    }
}
