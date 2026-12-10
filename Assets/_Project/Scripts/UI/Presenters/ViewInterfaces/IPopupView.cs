using System;

namespace WheelOfVertigo.UI.Presenters
{
    /// <summary>What every popup can do. Each popup's own interface adds the Show that fills it in.</summary>
    public interface IPopupView
    {
        /// <param name="onHidden">Called once the popup has finished animating out.</param>
        void Hide(Action onHidden = null);
    }
}
