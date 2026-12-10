using System;
using UnityEngine;

namespace WheelOfVertigo.UI.Presenters
{
    /// <summary>Flies copies of a reward icon from where it was won to its row in the rewards panel.</summary>
    public interface IRewardFlyAnimator
    {
        /// <param name="onIconArrived">Called as each copy lands.</param>
        /// <param name="onComplete">Called once the last copy has landed.</param>
        void Play(Sprite icon, int amount, RectTransform from, RectTransform to, Action onIconArrived, Action onComplete);
    }
}
