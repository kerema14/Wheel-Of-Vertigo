using System.Collections.Generic;
using WheelOfVertigo.Core.Domain;

namespace WheelOfVertigo.UI.Presenters
{
    /// <summary>A summary of the rewards the player left the run with.</summary>
    public interface ICashOutPopupView : IPopupView
    {
        void Show(IReadOnlyList<RewardStack> rewards);
    }
}
