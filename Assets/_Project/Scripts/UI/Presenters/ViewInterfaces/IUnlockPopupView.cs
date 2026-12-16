using UnityEngine;
using WheelOfVertigo.Core.Data;

namespace WheelOfVertigo.UI.Presenters
{
    /// <summary>Presents a zone's guaranteed reward until the player claims it.</summary>
    public interface IUnlockPopupView : IPopupView
    {
        /// <summary>Where the claimed reward flies from.</summary>
        RectTransform IconRect { get; }

        void Show(RewardDefinition reward);
    }
}
