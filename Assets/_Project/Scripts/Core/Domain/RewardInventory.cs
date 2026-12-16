using System;
using System.Collections.Generic;
using WheelOfVertigo.Core.Data;

namespace WheelOfVertigo.Core.Domain
{
    public readonly struct RewardStack
    {
        #region Properties

        public RewardDefinition Reward { get; }
        public int Amount { get; }

        #endregion

        #region Constructors

        public RewardStack(RewardDefinition reward, int amount)
        {
            Reward = reward;
            Amount = amount;
        }

        #endregion
    }

    /// <summary>
    /// The rewards collected during the current run. Leaving the run moves its currencies into the wallet; a restart,
    /// which the bomb forces unless the player pays to continue, clears them.
    /// </summary>
    public sealed class RewardInventory
    {
        #region Fields

        private readonly Dictionary<RewardDefinition, int> _amounts = new Dictionary<RewardDefinition, int>();

        // The dictionary has no order, and the panel and the cash-out summary list rewards in the order they were won.
        private readonly List<RewardDefinition> _order = new List<RewardDefinition>();

        #endregion

        #region Properties

        public int Count { get { return _order.Count; } }

        #endregion

        #region Public Methods

        public int Add(RewardDefinition reward, int amount)
        {
            if (!reward)
            {
                throw new ArgumentNullException(nameof(reward));
            }

            if (amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            if (!_amounts.TryGetValue(reward, out int current))
            {
                _order.Add(reward);
            }

            int total = current + amount;
            _amounts[reward] = total;
            return total;
        }

        public int GetAmount(RewardDefinition reward)
        {
            if (reward && _amounts.TryGetValue(reward, out int amount))
            {
                return amount;
            }

            return 0;
        }

        public void Clear()
        {
            _amounts.Clear();
            _order.Clear();
        }

        /// <summary>A copy of the stacks, so callers can't change the inventory.</summary>
        public IReadOnlyList<RewardStack> Snapshot()
        {
            var stacks = new List<RewardStack>(_order.Count);
            foreach (RewardDefinition reward in _order)
            {
                stacks.Add(new RewardStack(reward, _amounts[reward]));
            }

            return stacks;
        }

        #endregion
    }
}
