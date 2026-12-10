using WheelOfVertigo.Core.Domain;

namespace WheelOfVertigo.UI.Presenters
{
    /// <summary>The wallet's balances.</summary>
    public interface IWalletView
    {
        /// <summary>Counts every balance up or down to what the wallet holds now.</summary>
        void AnimateBalances(Wallet wallet);
    }
}
