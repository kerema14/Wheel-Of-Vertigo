using WheelOfVertigo.Core.Data;

namespace WheelOfVertigo.Core.Domain
{
    /// <summary>
    /// What landing on a slice can do to the run. The session implements it, and the landed slice's kind picks one,
    /// so the session never checks which kind of slice it landed on.
    /// </summary>
    public interface ISpinLanding
    {
        /// <summary>Adds the reward to the run. The zone advances once the win has been shown.</summary>
        void WinReward(RewardDefinition reward, int amount);

        /// <summary>Busts the run: its rewards are lost unless the player pays to continue.</summary>
        void Bust();
    }
}
