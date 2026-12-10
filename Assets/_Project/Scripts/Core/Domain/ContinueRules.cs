using System;
using System.Collections.Generic;
using WheelOfVertigo.Core.Data;

namespace WheelOfVertigo.Core.Domain
{
    /// <summary>
    /// What continuing after the bomb costs, and how many continues one run may buy. The price depends on how many
    /// continues the run has already bought, not on the zone.
    /// </summary>
    public sealed class ContinueRules
    {
        #region Fields

        private readonly int[] _prices;

        #endregion

        #region Properties

        public RewardDefinition Currency { get; }
        public int MaxPerRun { get; }

        #endregion

        #region Constructors

        public ContinueRules(RewardDefinition currency, IReadOnlyList<int> prices, int maxPerRun)
        {
            if (!currency)
            {
                throw new ArgumentException("No currency is set to pay for continues.", nameof(currency));
            }

            if (prices == null || prices.Count == 0)
            {
                throw new ArgumentException("The continue price list is empty.", nameof(prices));
            }

            if (maxPerRun < 0)
            {
                throw new ArgumentException($"The continue limit is {maxPerRun}; use 0 to turn continues off.", nameof(maxPerRun));
            }

            _prices = new int[prices.Count];
            for (int i = 0; i < prices.Count; i++)
            {
                if (prices[i] < 1)
                {
                    throw new ArgumentException($"Continue price {i} is {prices[i]}; a continue must cost at least 1.", nameof(prices));
                }

                _prices[i] = prices[i];
            }

            Currency = currency;
            MaxPerRun = maxPerRun;
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// The price of the next continue for a run that has already bought <paramref name="continuesUsed"/>.
        /// Past the end of the list the last price repeats, so the last entry is the most a continue can cost.
        /// </summary>
        public int GetPrice(int continuesUsed)
        {
            if (continuesUsed < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(continuesUsed));
            }

            return _prices[Math.Min(continuesUsed, _prices.Length - 1)];
        }

        #endregion
    }
}
