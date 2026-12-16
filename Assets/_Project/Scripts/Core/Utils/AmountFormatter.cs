using System;
using System.Globalization;

namespace WheelOfVertigo.Core.Utils
{
    /// <summary>Short reward amounts for small labels: 950, 1.2K, 10K, 3.4M.</summary>
    public static class AmountFormatter
    {
        #region Constants

        private const int THOUSAND = 1_000;
        private const int MILLION = 1_000_000;

        #endregion

        #region Public Methods

        public static string Format(int amount)
        {
            if (amount < THOUSAND)
            {
                return amount.ToString(CultureInfo.InvariantCulture);
            }

            if (amount < MILLION)
            {
                return Shorten(amount, THOUSAND, "K");
            }

            return Shorten(amount, MILLION, "M");
        }

        public static string FormatMultiplier(int amount)
        {
            return "x" + Format(amount);
        }

        #endregion

        #region Private Methods

        // Rounds down, so a label never shows more than the player really has.
        private static string Shorten(int amount, int unit, string suffix)
        {
            double value = Math.Floor(amount * 10.0 / unit) / 10.0;
            return value.ToString("0.#", CultureInfo.InvariantCulture) + suffix;
        }

        #endregion
    }
}
