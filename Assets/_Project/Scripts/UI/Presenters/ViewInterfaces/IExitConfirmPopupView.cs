namespace WheelOfVertigo.UI.Presenters
{
    /// <summary>Asks the player to confirm before leaving the run.</summary>
    public interface IExitConfirmPopupView : IPopupView
    {
        void Show(int rewardCount);
    }
}
