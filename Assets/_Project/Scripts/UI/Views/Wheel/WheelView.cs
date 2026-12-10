using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WheelOfVertigo.Core.Data;
using WheelOfVertigo.Core.Domain;
using WheelOfVertigo.Core.Utils;
using WheelOfVertigo.UI.Common;
using WheelOfVertigo.UI.Presenters;

namespace WheelOfVertigo.UI.Views
{
    /// <summary>
    /// Shows a wheel and plays its animations. It never decides an outcome:
    /// the presenter tells it which slice to land on.
    /// </summary>
    public sealed class WheelView : MonoBehaviour, IWheelView
    {
        #region Constants

        private const string SPIN_BUTTON_NAME = "ui_button_wheel_spin";
        private const string CONTENT_NAME = "ui_rect_wheel_content";
        private const string SPIN_ROOT_NAME = "ui_rect_wheel_spin_root";
        private const string BASE_IMAGE_NAME = "ui_image_wheel_base_value";
        private const string INDICATOR_IMAGE_NAME = "ui_image_wheel_indicator_value";
        private const string TITLE_TEXT_NAME = "ui_text_wheel_title_value";
        private const string SUBTITLE_TEXT_NAME = "ui_text_wheel_subtitle_value";

        // Every tween here is linked to the wheel's GameObject: it pauses while the wheel is turned off, plays on once
        // the wheel is back, and is killed if the wheel is destroyed. Killing it on disable would drop the callback
        // the presenter is waiting for, and the game would never take input again.
        private const LinkBehaviour TWEEN_LINK = LinkBehaviour.PauseOnDisablePlayOnEnable;

        private const float FULL_TURN_DEGREES = 360f;

        #endregion

        #region Fields

        [SerializeField] private WheelSpinSettings _settings;
        [SerializeField, Min(0f)] private float _sliceRadius = 143f;

        [Header("References (set from the hierarchy in OnValidate)")]
        [SerializeField] private Button _spinButton;
        [SerializeField] private RectTransform _content;
        [SerializeField] private RectTransform _spinRoot;
        [SerializeField] private Image _baseImage;
        [SerializeField] private Image _indicatorImage;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _subtitleText;
        [SerializeField] private WheelSliceView[] _slices = Array.Empty<WheelSliceView>();

        private EventBus _bus;
        private float _angle;   // unwrapped, so a spin always knows how far it has turned
        private int _lastTickSlice;
        private Tween _spinTween;
        private Tween _indicatorTween;
        private Sequence _contentSequence;

        #endregion

        #region Properties

        private float SliceAngle { get { return FULL_TURN_DEGREES / _slices.Length; } }
        private float HalfSliceAngle { get { return SliceAngle / 2f; } }

        #endregion

        #region Unity Methods

        private void Awake()
        {
            LayoutSlices();
            _angle = _spinRoot.localEulerAngles.z;
        }

        private void OnEnable()
        {
            _spinButton.onClick.AddListener(HandleSpinClicked);
        }

        private void OnDisable()
        {
            _spinButton.onClick.RemoveListener(HandleSpinClicked);
        }

        private void OnValidate()
        {
            transform.AssignIfFound(ref _spinButton, SPIN_BUTTON_NAME);
            transform.AssignIfFound(ref _content, CONTENT_NAME);
            transform.AssignIfFound(ref _spinRoot, SPIN_ROOT_NAME);
            transform.AssignIfFound(ref _baseImage, BASE_IMAGE_NAME);
            transform.AssignIfFound(ref _indicatorImage, INDICATOR_IMAGE_NAME);
            transform.AssignIfFound(ref _titleText, TITLE_TEXT_NAME);
            transform.AssignIfFound(ref _subtitleText, SUBTITLE_TEXT_NAME);

            if (_spinRoot)
            {
                _slices = _spinRoot.GetComponentsInChildren<WheelSliceView>(true);
            }
        }

        #endregion

        #region Public Methods

        /// <param name="bus">Where the spin button's taps are published.</param>
        public void Initialize(EventBus bus)
        {
            _bus = bus;
        }

        public void SetSpinInteractable(bool interactable)
        {
            _spinButton.interactable = interactable;
        }

        public RectTransform GetSliceIcon(int sliceIndex)
        {
            return _slices[sliceIndex].IconRect;
        }

        public void Bind(Wheel wheel)
        {
            WheelConfig config = wheel.Config;
            _baseImage.sprite = config.BaseSprite;
            _indicatorImage.sprite = config.IndicatorSprite;
            _titleText.text = config.Title;
            _titleText.color = config.TitleColor;
            _subtitleText.text = config.Subtitle;

            if (wheel.SliceCount != _slices.Length)
            {
                Debug.LogError($"{name}: the wheel has {wheel.SliceCount} slices but the view has {_slices.Length} slots.", this);
            }

            int count = Mathf.Min(wheel.SliceCount, _slices.Length);
            // Each slice's kind already chose its icon and label, so the view shows any kind the same way.
            for (int i = 0; i < count; i++)
            {
                WheelSlice slice = wheel.GetSlice(i);
                _slices[i].Show(slice.Icon, slice.Label);
            }
        }

        /// <summary>Spins clockwise from wherever the wheel is now and stops with the given slice under the indicator.</summary>
        public void PlaySpin(int sliceIndex, Action onComplete)
        {
            _spinTween?.Kill();

            float jitter = UnityEngine.Random.Range(-1f, 1f) * _settings.LandingJitter * HalfSliceAngle;
            float landing = sliceIndex * SliceAngle + jitter;
            float clockwiseDistance = Mathf.Repeat(_angle - landing, FULL_TURN_DEGREES);
            float target = _angle - clockwiseDistance - FULL_TURN_DEGREES * _settings.FullTurns;

            _lastTickSlice = TickSliceAt(_angle);
            _spinTween = DOTween.To(() => _angle, SetAngle, target, _settings.SpinDuration)
                .SetEase(_settings.SpinEase)
                .SetLink(gameObject, TWEEN_LINK)
                .OnComplete(() => onComplete?.Invoke());
        }

        public void PlayWin(int sliceIndex)
        {
            PunchSlice(sliceIndex, _settings.WinPunchScale, _settings.WinPunchDuration);
        }

        public void PlayBomb(int sliceIndex, Action onComplete)
        {
            PunchSlice(sliceIndex, _settings.WinPunchScale, _settings.WinPunchDuration);

            ResetContentSequence();
            _contentSequence.Append(_content.DOShakeAnchorPos(
                    _settings.BombShakeDuration, _settings.BombShakeStrength, _settings.BombShakeVibrato))
                .OnComplete(() => onComplete?.Invoke());
        }

        /// <summary>Shrinks the wheel away, lets the caller swap it while hidden, then pops it back.</summary>
        public void PlayTierChange(Action onHidden, Action onComplete)
        {
            ResetContentSequence();
            _contentSequence.Append(_content.DOScale(Vector3.zero, _settings.TierChangeShrinkDuration)
                    .SetEase(_settings.TierChangeShrinkEase))
                .AppendCallback(() => onHidden?.Invoke())
                .Append(_content.DOScale(Vector3.one, _settings.TierChangeGrowDuration)
                    .SetEase(_settings.TierChangeGrowEase))
                .OnComplete(() => onComplete?.Invoke());
        }

        /// <summary>A light pulse across the slices, so the player notices the amounts grew.</summary>
        public void PlayRefresh()
        {
            for (int i = 0; i < _slices.Length; i++)
            {
                PunchSlice(i, _settings.RefreshPunchScale, _settings.RefreshPunchDuration)
                    .SetDelay(i * _settings.RefreshPunchStagger);
            }
        }

        #endregion

        #region Private Methods

        private Tween PunchSlice(int sliceIndex, float strength, float duration)
        {
            return _slices[sliceIndex].Punch(strength, duration, _settings.SlicePunchVibrato, _settings.SlicePunchElasticity);
        }

        private void SetAngle(float angle)
        {
            _angle = angle;
            _spinRoot.localRotation = Quaternion.Euler(0f, 0f, angle);

            int tickSlice = TickSliceAt(angle);
            if (tickSlice == _lastTickSlice)
            {
                return;
            }

            _lastTickSlice = tickSlice;
            TickIndicator();
        }

        // Counts slice borders passing the indicator, so it flicks once per border like a real peg.
        private int TickSliceAt(float angle)
        {
            return Mathf.FloorToInt((angle + HalfSliceAngle) / SliceAngle);
        }

        private void TickIndicator()
        {
            RectTransform indicator = _indicatorImage.rectTransform;
            _indicatorTween?.Kill();
            indicator.localRotation = Quaternion.Euler(0f, 0f, _settings.IndicatorTickAngle);
            _indicatorTween = indicator.DOLocalRotate(Vector3.zero, _settings.IndicatorTickDuration)
                .SetEase(_settings.IndicatorTickEase)
                .SetLink(gameObject, TWEEN_LINK);
        }

        private void ResetContentSequence()
        {
            _contentSequence?.Kill(true);
            _contentSequence = DOTween.Sequence().SetLink(gameObject, TWEEN_LINK);
        }

        /// <summary>Places the slice slots evenly around the wheel, clockwise from the top. Slot i sits at i slice angles.</summary>
        [ContextMenu("Layout Slices")]
        private void LayoutSlices()
        {
            for (int i = 0; i < _slices.Length; i++)
            {
                float degrees = i * SliceAngle;
                float radians = degrees * Mathf.Deg2Rad;
                var slot = (RectTransform)_slices[i].transform;
                slot.anchoredPosition = new Vector2(Mathf.Sin(radians), Mathf.Cos(radians)) * _sliceRadius;
                slot.localRotation = Quaternion.Euler(0f, 0f, -degrees);
            }
        }

        private void HandleSpinClicked()
        {
            _bus.Publish(new SpinRequestedEvent());
        }

        #endregion
    }
}
