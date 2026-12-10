using UnityEngine;

namespace WheelOfVertigo.UI.Presenters
{
    /// <summary>One row of the rewards panel: an icon with an amount.</summary>
    public interface IRewardEntryView
    {
        /// <summary>Where a reward's icons fly to.</summary>
        RectTransform IconRect { get; }

        void Bind(Sprite icon, int amount);

        /// <summary>Counts the shown amount up to <paramref name="amount"/>.</summary>
        void AnimateAmount(int amount);

        /// <summary>A small bounce, played as each flying icon lands.</summary>
        void Punch();
    }
}
