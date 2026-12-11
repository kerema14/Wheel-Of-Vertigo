using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using WheelOfVertigo.Core.Data;
using WheelOfVertigo.Core.Domain;
using WheelOfVertigo.UI.Presenters;

namespace WheelOfVertigo.UI.Views
{
    /// <summary>
    /// The wallet's balances, one row per currency. Unlike the rewards panel, they carry over between runs.
    /// The rows go straight under the panel, whose layout group stacks them below the title and grows the
    /// panel's frame to fit however many currencies the config lists.
    /// The wallet only shows with the bomb popup. It isn't part of the HUD: it sits in its own safe-area overlay at
    /// the top-right corner, and its canvas sorts above the popups (order 2) to draw over the dim. Hidden, it has its
    /// Canvas turned off like a popup, so nothing is drawn.
    /// </summary>
    public sealed class WalletView : MonoBehaviour, IWalletView
    {
        #region Constants

        // A fade paused while the panel is turned off plays on once it is back, so Hide still turns the canvas off.
        private const LinkBehaviour TWEEN_LINK = LinkBehaviour.PauseOnDisablePlayOnEnable;

        #endregion

        #region Fields

        [SerializeField] private RewardEntryView _entryPrefab;
        [SerializeField, Min(0.05f)] private float _fadeDuration = 0.2f;

        [Header("References (set from the hierarchy in OnValidate)")]
        [SerializeField] private Canvas _canvas;
        [SerializeField] private CanvasGroup _group;

        private readonly Dictionary<RewardDefinition, RewardEntryView> _entries = new Dictionary<RewardDefinition, RewardEntryView>();
        private Tween _fade;

        #endregion

        #region Unity Methods

        // The wallet starts hidden whatever the scene says, so it can stay visible in the Editor for layout work.
        private void Awake()
        {
            _canvas.enabled = false;
            _group.alpha = 0f;
        }

        private void OnValidate()
        {
            TryGetComponent(out _canvas);
            TryGetComponent(out _group);
        }

        #endregion

        #region Public Methods

        /// <summary>Adds a row for each of the wallet's currencies.</summary>
        public void Initialize(Wallet wallet)
        {
            foreach (RewardDefinition currency in wallet.Currencies)
            {
                RewardEntryView entry = Instantiate(_entryPrefab, transform);
                entry.Bind(currency.Icon, wallet.GetBalance(currency));
                _entries.Add(currency, entry);
            }
        }

        // The balances are set as the wallet shows, so changes made while it was hidden need no animation.
        public void Show(Wallet wallet)
        {
            foreach (KeyValuePair<RewardDefinition, RewardEntryView> pair in _entries)
            {
                pair.Value.Bind(pair.Key.Icon, wallet.GetBalance(pair.Key));
            }

            _fade?.Kill();
            _canvas.enabled = true;
            _fade = _group.DOFade(1f, _fadeDuration).SetLink(gameObject, TWEEN_LINK);
        }

        public void Hide()
        {
            _fade?.Kill();
            _fade = _group.DOFade(0f, _fadeDuration)
                .SetLink(gameObject, TWEEN_LINK)
                .OnComplete(() => _canvas.enabled = false);
        }

        /// <summary>Counts every row up or down to its balance; rows that didn't change stay as they are.</summary>
        public void AnimateBalances(Wallet wallet)
        {
            foreach (KeyValuePair<RewardDefinition, RewardEntryView> pair in _entries)
            {
                pair.Value.AnimateAmount(wallet.GetBalance(pair.Key));
            }
        }

        #endregion
    }
}
