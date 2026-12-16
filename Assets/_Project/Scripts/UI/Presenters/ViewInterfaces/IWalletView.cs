using WheelOfVertigo.Core.Domain;

namespace WheelOfVertigo.UI.Presenters
{
    /// <summary>The wallet's balances, shown only while the player decides whether to pay for a continue.</summary>
    public interface IWalletView
    {
        /// <summary>Fades the wallet in, showing what it holds now.</summary>
        void Show(Wallet wallet);

        void Hide();

        /// <summary>Counts every balance up or down to what the wallet holds now.</summary>
        void AnimateBalances(Wallet wallet);
    }
}
