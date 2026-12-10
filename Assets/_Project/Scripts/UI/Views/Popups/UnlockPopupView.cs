using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WheelOfVertigo.Core.Data;
using WheelOfVertigo.UI.Common;
using WheelOfVertigo.UI.Presenters;

namespace WheelOfVertigo.UI.Views
{
    /// <summary>Shown on reaching a super zone: presents the zone's guaranteed reward until the player claims it.</summary>
    public sealed class UnlockPopupView : PopupView, IUnlockPopupView
    {
        private const string ClaimButtonName = "ui_button_popup_unlock_claim";
        private const string IconName = "ui_image_popup_unlock_icon_value";
        private const string NameTextName = "ui_text_popup_unlock_name_value";
        private const string GlowName = "ui_image_popup_unlock_glow";

        private const float FullTurnDegrees = 360f;
        private const int LoopForever = -1;   // DOTween's loop count for a loop that never ends

        [SerializeField, Min(1f)] private float _glowTurnDuration = 12f;

        [Header("Icon pop")]
        [Tooltip("Waits for the popup to grow in before the reward's icon pops.")]
        [SerializeField, Min(0f)] private float _iconPopDelay = 0.15f;
        [SerializeField, Min(0.05f)] private float _iconPopDuration = 0.5f;
        [Tooltip("The icon grows from this scale.")]
        [SerializeField, Min(0f)] private float _iconPopFromScale = 0.6f;
        [SerializeField] private Ease _iconPopEase = Ease.OutBack;

        [Header("References (set from the hierarchy in OnValidate)")]
        [SerializeField] private Button _claimButton;
        [SerializeField] private Image _icon;
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private RectTransform _glow;

        /// <summary>Where the claimed reward flies from.</summary>
        public RectTransform IconRect => _icon.rectTransform;

        protected override string PopupId => "unlock";

        public void Show(RewardDefinition reward)
        {
            _icon.sprite = reward.Icon;
            _nameText.text = reward.DisplayName.ToUpperInvariant();
            Show();
        }

        protected override void OnShow()
        {
            RectTransform icon = _icon.rectTransform;
            icon.DOKill(true);
            icon.localScale = Vector3.one * _iconPopFromScale;
            icon.DOScale(Vector3.one, _iconPopDuration).SetEase(_iconPopEase).SetDelay(_iconPopDelay);

            // One clockwise turn at an even speed, repeated, so the loop has no seam.
            _glow.DOKill();
            _glow.localRotation = Quaternion.identity;
            _glow.DOLocalRotate(Vector3.back * FullTurnDegrees, _glowTurnDuration, RotateMode.FastBeyond360)
                .SetEase(Ease.Linear)
                .SetLoops(LoopForever);
        }

        // The glow loops forever, so it stops with the popup rather than turning behind a hidden canvas.
        protected override void OnHidden() => _glow.DOKill();

        private void OnEnable() => _claimButton.onClick.AddListener(HandleClaimClicked);

        private void OnDisable()
        {
            _claimButton.onClick.RemoveListener(HandleClaimClicked);
            _icon.rectTransform.DOKill(true);
            _glow.DOKill();
        }

        private void HandleClaimClicked() => Bus.Publish(new ClaimRequestedEvent());

        protected override void OnValidate()
        {
            base.OnValidate();
            transform.AssignIfFound(ref _claimButton, ClaimButtonName);
            transform.AssignIfFound(ref _icon, IconName);
            transform.AssignIfFound(ref _nameText, NameTextName);
            transform.AssignIfFound(ref _glow, GlowName);
        }
    }
}
