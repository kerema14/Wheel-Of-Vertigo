using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using WheelOfVertigo.Core.Utils;
using WheelOfVertigo.UI.Common;
using WheelOfVertigo.UI.Presenters;

namespace WheelOfVertigo.UI.Views
{
    /// <summary>
    /// Shared show/hide behaviour for full-screen popups. Each popup is its own Canvas, so its animations never
    /// rebuild the rest of the UI. A hidden popup only has its Canvas and GraphicRaycaster turned off: nothing is
    /// drawn or hit, and its meshes are kept for the next time it shows. The root never moves; the dim and the
    /// content child do the animating.
    /// The popup canvases sort above the HUD (sorting order 1). The root canvas has no raycaster, so Unity doesn't
    /// compare depth across the per-panel raycasters; the sorting order is what puts the dim's hit first.
    /// The wallet, shown only with the bomb popup, sorts above the popups (order 2). A popup can lift other HUD panels
    /// to that order while it shows, so they stay bright above its dim.
    /// </summary>
    public abstract class PopupView : MonoBehaviour, IPopupView
    {
        #region Constants

        // The show and hide sequences pause while the popup is turned off and play on once it is back, rather than
        // being killed: the presenter waits for Hide's callback, and a killed sequence never calls back.
        private const LinkBehaviour TWEEN_LINK = LinkBehaviour.PauseOnDisablePlayOnEnable;

        #endregion

        #region Fields

        [SerializeField, Range(0f, 1f)] private float _dimAlpha = 0.85f;
        [SerializeField, Min(0.05f)] private float _showDuration = 0.35f;
        [SerializeField, Min(0.05f)] private float _hideDuration = 0.2f;
        [Tooltip("How long the dim and the content take to fade in. Shorter than the show, so the content is clear while it settles.")]
        [SerializeField, Min(0.05f)] private float _showFadeDuration = 0.21f;
        [Tooltip("The content grows from this scale as it shows.")]
        [SerializeField, Min(0f)] private float _showFromScale = 0.7f;
        [SerializeField] private Ease _showEase = Ease.OutBack;
        [Tooltip("The content shrinks to this scale as it hides.")]
        [SerializeField, Min(0f)] private float _hideToScale = 0.8f;
        [SerializeField] private Ease _hideEase = Ease.InBack;

        [Tooltip("HUD panels that stay bright above the dim while this popup shows, such as the rewards the bomb puts at stake.")]
        [SerializeField] private Canvas[] _panelsAboveDim;

        [Header("References (set from the hierarchy in OnValidate)")]
        [SerializeField] private Canvas _canvas;
        [SerializeField] private GraphicRaycaster _raycaster;
        [SerializeField] private Image _dim;
        [SerializeField] private RectTransform _content;
        [SerializeField] private CanvasGroup _contentGroup;

        private Sequence _sequence;

        #endregion

        #region Properties

        /// <summary>The middle part of the child names, e.g. "bomb" for ui_image_popup_bomb_dim.</summary>
        protected abstract string PopupId { get; }

        /// <summary>Where the popup's buttons publish the player's choice.</summary>
        protected EventBus Bus { get; private set; }

        #endregion

        #region Unity Methods

        // Popups start hidden whatever the scene says, so turning one on to edit it can't leave it showing.
        protected virtual void Awake()
        {
            SetShown(false);
        }

        protected virtual void OnValidate()
        {
            TryGetComponent(out _canvas);
            TryGetComponent(out _raycaster);
            transform.AssignIfFound(ref _dim, $"ui_image_popup_{PopupId}_dim");
            transform.AssignIfFound(ref _content, $"ui_rect_popup_{PopupId}_content");
            transform.AssignIfFound(ref _contentGroup, $"ui_rect_popup_{PopupId}_content");
        }

        #endregion

        #region Public Methods

        public void Initialize(EventBus bus)
        {
            Bus = bus;
        }

        public void Show()
        {
            _sequence?.Kill();
            SetShown(true);
            SetPanelsAboveDim(true);

            SetDimAlpha(0f);
            _content.localScale = Vector3.one * _showFromScale;
            _contentGroup.alpha = 0f;
            _contentGroup.interactable = false;

            _sequence = DOTween.Sequence()
                .SetLink(gameObject, TWEEN_LINK)
                .Append(_dim.DOFade(_dimAlpha, _showFadeDuration))
                .Join(_content.DOScale(Vector3.one, _showDuration).SetEase(_showEase))
                .Join(_contentGroup.DOFade(1f, _showFadeDuration))
                .OnComplete(() => _contentGroup.interactable = true);

            OnShow();
        }

        public void Hide(Action onHidden = null)
        {
            _sequence?.Kill();
            _contentGroup.interactable = false;

            _sequence = DOTween.Sequence()
                .SetLink(gameObject, TWEEN_LINK)
                .Append(_content.DOScale(Vector3.one * _hideToScale, _hideDuration).SetEase(_hideEase))
                .Join(_contentGroup.DOFade(0f, _hideDuration))
                .Join(_dim.DOFade(0f, _hideDuration))
                .OnComplete(() =>
                {
                    SetShown(false);
                    // Only now that the dim has faded out, so the panels don't drop under it and flash dark.
                    SetPanelsAboveDim(false);
                    OnHidden();
                    onHidden?.Invoke();
                });
        }

        #endregion

        #region Protected Methods

        /// <summary>Lets a popup add its own flourish once it starts showing.</summary>
        protected virtual void OnShow()
        {
        }

        /// <summary>Lets a popup stop anything it left running, such as a looping tween.</summary>
        protected virtual void OnHidden()
        {
        }

        #endregion

        #region Private Methods

        private void SetShown(bool shown)
        {
            _canvas.enabled = shown;
            _raycaster.enabled = shown;
        }

        private void SetDimAlpha(float alpha)
        {
            Color color = _dim.color;
            color.a = alpha;
            _dim.color = color;
        }

        // One above this popup's canvas: the panel draws over the dim, and its raycaster is hit before the dim's.
        private void SetPanelsAboveDim(bool above)
        {
            foreach (Canvas panel in _panelsAboveDim)
            {
                panel.overrideSorting = above;
                panel.sortingOrder = _canvas.sortingOrder + 1;
            }
        }

        #endregion
    }
}
