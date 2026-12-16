using WheelOfVertigo.Core.Data;

namespace WheelOfVertigo.UI.Presenters
{
    /// <summary>Shown when the wheel lands on the bomb: pay to continue, or restart.</summary>
    public interface IBombPopupView : IPopupView
    {
        /// <param name="continuesLeft">How many more continues the run may buy, to explain a disabled Continue button.</param>
        void Show(RewardDefinition currency, int price, int balance, int continuesLeft, bool canContinue);
    }
}
