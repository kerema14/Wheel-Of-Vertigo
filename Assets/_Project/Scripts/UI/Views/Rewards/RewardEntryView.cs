using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WheelOfVertigo.Core.Utils;
using WheelOfVertigo.UI.Common;
using WheelOfVertigo.UI.Presenters;

namespace WheelOfVertigo.UI.Views
{
    /// <summary>An icon with an amount. Used by the rewards panel and the cash-out popup.</summary>
    public sealed class RewardEntryView : MonoBehaviour, IRewardEntryView
    {
        #region Constants

        private const string CONTENT_NAME = "ui_rect_reward_entry_content";
        private const string ICON_NAME = "ui_image_reward_entry_icon_value";
        private const string AMOUNT_NAME = "ui_text_reward_entry_amount_value";

        #endregion

        #region Fields

        [SerializeField, Min(0.05f)] private float _countDuration = 0.5f;
        [SerializeField] private Ease _countEase = Ease.OutQuad;
        [SerializeField, Min(0.05f)] private float _appearDuration = 0.25f;
        [SerializeField] private Ease _appearEase = Ease.OutBack;

        [Header("Punch, as each flying icon lands")]
        [SerializeField, Min(0f)] private float _punchStrength = 0.2f;
        [SerializeField, Min(0.05f)] private float _punchDuration = 0.2f;
        [SerializeField, Min(1)] private int _punchVibrato = 4;
        [Tooltip("How far each wobble swings back past the entry's size: 0 not at all, 1 as far as the punch.")]
        [SerializeField, Range(0f, 1f)] private float _punchElasticity = 0.5f;

        [Header("References (set from the hierarchy in OnValidate)")]
        [SerializeField] private RectTransform _content;
        [SerializeField] private Image _icon;
        [SerializeField] private TMP_Text _amount;

        private int _shownAmount;
        private Tween _countTween;

        #endregion

        #region Properties

        public RectTransform IconRect { get { return _icon.rectTransform; } }

        #endregion

        #region Unity Methods

        private void OnDisable()
        {
            _countTween?.Kill();
            _content.DOKill(true);
        }

        private void OnValidate()
        {
            transform.AssignIfFound(ref _content, CONTENT_NAME);
            transform.AssignIfFound(ref _icon, ICON_NAME);
            transform.AssignIfFound(ref _amount, AMOUNT_NAME);
        }

        #endregion

        #region Public Methods

        public void Bind(Sprite icon, int amount)
        {
            _countTween?.Kill();
            _icon.sprite = icon;
            SetShownAmount(amount);
        }

        public void AnimateAmount(int amount)
        {
            _countTween?.Kill();
            _countTween = DOTween.To(() => _shownAmount, SetShownAmount, amount, _countDuration).SetEase(_countEase);
        }

        public void PlayAppear()
        {
            _content.DOKill(true);
            _content.localScale = Vector3.zero;
            _content.DOScale(Vector3.one, _appearDuration).SetEase(_appearEase);
        }

        public void Punch()
        {
            _content.DOKill(true);
            _content.DOPunchScale(Vector3.one * _punchStrength, _punchDuration, _punchVibrato, _punchElasticity);
        }

        #endregion

        #region Private Methods

        private void SetShownAmount(int amount)
        {
            _shownAmount = amount;
            _amount.text = AmountFormatter.Format(amount);
        }

        #endregion
    }
}
