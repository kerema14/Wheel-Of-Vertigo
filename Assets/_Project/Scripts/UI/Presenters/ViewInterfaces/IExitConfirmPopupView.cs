namespace WheelOfVertigo.UI.Presenters
{
    /// <summary>Asks the player to confirm before leaving the run, so a stray tap on Exit doesn't end it.</summary>
    public interface IExitConfirmPopupView : IPopupView
    {
        void Show(int rewardCount);
    }
}
