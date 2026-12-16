using WheelOfVertigo.Core.Data;

namespace WheelOfVertigo.UI.Presenters
{
    /// <summary>The rewards collected this run, and the exit button.</summary>
    public interface IRewardPanelView
    {
        void SetExitInteractable(bool interactable);

        /// <summary>The reward's row, added empty if the reward is new, so flying icons have somewhere to land.</summary>
        IRewardEntryView GetOrCreateEntry(RewardDefinition reward);

        void Clear();
    }
}
