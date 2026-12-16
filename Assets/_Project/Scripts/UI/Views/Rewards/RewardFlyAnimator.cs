using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;
using WheelOfVertigo.UI.Presenters;

namespace WheelOfVertigo.UI.Views
{
    /// <summary>
    /// Bursts copies of a reward icon out of the wheel and flies them into the rewards panel.
    /// One copy per unit won, up to a maximum, so a single item flies alone and big stacks get a full burst.
    /// Icons are pooled, so a long run creates no garbage after the first win.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class RewardFlyAnimator : MonoBehaviour, IRewardFlyAnimator
    {
        #region Constants

        // A flight pauses while the animator is turned off and plays on once it is back, rather than being killed:
        // the presenter waits for its callback, and a killed sequence never calls back.
        private const LinkBehaviour TWEEN_LINK = LinkBehaviour.PauseOnDisablePlayOnEnable;

        #endregion

        #region Fields

        [SerializeField] private Image _iconPrefab;
        [FormerlySerializedAs("_iconCount")]
        [SerializeField, Range(1, 12)] private int _maxIconCount = 6;
        [SerializeField, Min(0f)] private float _burstRadius = 110f;
        [SerializeField, Min(0.05f)] private float _burstDuration = 0.3f;
        [Tooltip("The icons start at this scale and grow to full size during the burst.")]
        [SerializeField, Min(0f)] private float _burstFromScale = 0.4f;
        [SerializeField] private Ease _burstMoveEase = Ease.OutCubic;
        [SerializeField] private Ease _burstScaleEase = Ease.OutBack;
        [SerializeField, Min(0.05f)] private float _flyDuration = 0.5f;
        [SerializeField, Min(0f)] private float _stagger = 0.06f;
        [SerializeField, Min(0f)] private float _arrivalScale = 0.5f;
        [SerializeField] private Ease _flyMoveEase = Ease.InCubic;
        [SerializeField] private Ease _flyScaleEase = Ease.InQuad;

        private readonly Stack<Image> _pool = new Stack<Image>();

        #endregion

        #region Public Methods

        public void Play(Sprite icon, int amount, RectTransform from, RectTransform to, Action onIconArrived, Action onComplete)
        {
            int count = Mathf.Clamp(amount, 1, _maxIconCount);
            int remaining = count;
            Vector3 start = from.position;
            Vector3 end = to.position;
            float burstRadius = count == 1 ? 0f : _burstRadius;   // a lone icon pops in place instead of scattering

            for (int i = 0; i < count; i++)
            {
                Image image = Get(icon);
                RectTransform rect = image.rectTransform;
                rect.position = start;
                rect.localScale = Vector3.one * _burstFromScale;

                Vector3 burst = start + transform.TransformVector(UnityEngine.Random.insideUnitCircle * burstRadius);

                Sequence sequence = DOTween.Sequence()
                    .SetLink(gameObject, TWEEN_LINK)
                    .Append(rect.DOMove(burst, _burstDuration).SetEase(_burstMoveEase))
                    .Join(rect.DOScale(Vector3.one, _burstDuration).SetEase(_burstScaleEase))
                    .AppendInterval(i * _stagger)
                    .Append(rect.DOMove(end, _flyDuration).SetEase(_flyMoveEase))
                    .Join(rect.DOScale(Vector3.one * _arrivalScale, _flyDuration).SetEase(_flyScaleEase));

                sequence.OnComplete(() =>
                {
                    Release(image);
                    onIconArrived?.Invoke();
                    if (--remaining == 0)
                    {
                        onComplete?.Invoke();
                    }
                });
            }
        }

        #endregion

        #region Private Methods

        private Image Get(Sprite icon)
        {
            Image image = _pool.Count > 0 ? _pool.Pop() : Instantiate(_iconPrefab, transform);
            image.sprite = icon;
            image.gameObject.SetActive(true);
            return image;
        }

        private void Release(Image image)
        {
            image.gameObject.SetActive(false);
            _pool.Push(image);
        }

        #endregion
    }
}
