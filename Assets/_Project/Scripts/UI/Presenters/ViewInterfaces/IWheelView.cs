using System;
using UnityEngine;
using WheelOfVertigo.Core.Domain;

namespace WheelOfVertigo.UI.Presenters
{
    /// <summary>The wheel: shows a zone's wheel and plays its animations. It never decides an outcome.</summary>
    public interface IWheelView
    {
        void Bind(Wheel wheel);

        void SetSpinInteractable(bool interactable);

        /// <summary>Where a won reward's icons fly from.</summary>
        RectTransform GetSliceIcon(int sliceIndex);

        /// <summary>Spins and stops with the given slice under the indicator.</summary>
        void PlaySpin(int sliceIndex, Action onComplete);

        void PlayWin(int sliceIndex);

        void PlayBomb(int sliceIndex, Action onComplete);

        /// <summary>Hides the wheel, calls <paramref name="onHidden"/> so the caller can bind the new one, then shows it again.</summary>
        void PlayTierChange(Action onHidden, Action onComplete);

        /// <summary>A light pulse, so the player notices the amounts grew.</summary>
        void PlayRefresh();
    }
}
