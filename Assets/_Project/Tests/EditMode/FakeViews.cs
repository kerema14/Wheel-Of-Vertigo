using System;
using System.Collections.Generic;
using UnityEngine;
using WheelOfVertigo.Core.Data;
using WheelOfVertigo.Core.Domain;
using WheelOfVertigo.UI.Presenters;

namespace WheelOfVertigo.Tests
{
    // Stand-ins for the scene's views, for GamePresenterTests. They record what the presenter asked of them.
    // Animations wait until the test calls Finish, so a test can act while one is still playing; popups hide at once
    // unless the test asks one to wait.

    /// <summary>An animation's completion callback, held until the test finishes the animation.</summary>
    internal sealed class PendingAnimation
    {
        #region Fields

        private Action _onComplete;

        #endregion

        #region Properties

        public bool IsPlaying { get { return _onComplete != null; } }

        #endregion

        #region Public Methods

        public void Start(Action onComplete)
        {
            _onComplete = onComplete ?? (() => { });
        }

        public void Finish()
        {
            if (!IsPlaying)
            {
                throw new InvalidOperationException("The animation isn't playing.");
            }

            Action onComplete = _onComplete;
            _onComplete = null;
            onComplete();
        }

        #endregion
    }

    internal sealed class FakeWheelView : IWheelView
    {
        #region Properties

        public PendingAnimation Spin { get; } = new PendingAnimation();
        public PendingAnimation Bomb { get; } = new PendingAnimation();
        public PendingAnimation TierChange { get; } = new PendingAnimation();
        public Wheel BoundWheel { get; private set; }
        public bool SpinInteractable { get; private set; }
        public int SpinCount { get; private set; }
        public int SpunTo { get; private set; }

        #endregion

        #region Public Methods

        public void Bind(Wheel wheel)
        {
            BoundWheel = wheel;
        }

        public void SetSpinInteractable(bool interactable)
        {
            SpinInteractable = interactable;
        }

        public RectTransform GetSliceIcon(int sliceIndex)
        {
            return null;
        }

        public void PlaySpin(int sliceIndex, Action onComplete)
        {
            SpinCount++;
            SpunTo = sliceIndex;
            Spin.Start(onComplete);
        }

        public void PlayWin(int sliceIndex)
        {
        }

        public void PlayBomb(int sliceIndex, Action onComplete)
        {
            Bomb.Start(onComplete);
        }

        // The real wheel swaps while it is hidden, halfway through; finishing the fake swaps and then shows.
        public void PlayTierChange(Action onHidden, Action onComplete)
        {
            TierChange.Start(() =>
            {
                onHidden();
                onComplete();
            });
        }

        public void PlayRefresh()
        {
        }

        #endregion
    }

    internal sealed class FakeZoneBarView : IZoneBarView
    {
        #region Properties

        public int Zone { get; private set; }
        public bool Animated { get; private set; }

        #endregion

        #region Public Methods

        public void ShowZone(int zone, bool animate)
        {
            Zone = zone;
            Animated = animate;
        }

        #endregion
    }

    internal sealed class FakeZoneInfoView : IZoneInfoView
    {
        #region Properties

        public int Zone { get; private set; }

        #endregion

        #region Public Methods

        public void Show(int currentZone)
        {
            Zone = currentZone;
        }

        #endregion
    }

    internal sealed class FakeRewardPanelView : IRewardPanelView
    {
        #region Fields

        private readonly Dictionary<RewardDefinition, FakeRewardEntryView> _entries = new Dictionary<RewardDefinition, FakeRewardEntryView>();

        #endregion

        #region Properties

        public bool ExitInteractable { get; private set; }
        public int ClearCount { get; private set; }
        public int EntryCount { get { return _entries.Count; } }

        #endregion

        #region Public Methods

        public void SetExitInteractable(bool interactable)
        {
            ExitInteractable = interactable;
        }

        public IRewardEntryView GetOrCreateEntry(RewardDefinition reward)
        {
            if (!_entries.TryGetValue(reward, out FakeRewardEntryView entry))
            {
                entry = new FakeRewardEntryView();
                _entries.Add(reward, entry);
            }

            return entry;
        }

        public void Clear()
        {
            ClearCount++;
            _entries.Clear();
        }

        /// <summary>The amount the reward's row shows, or null when it has no row.</summary>
        public int? GetShownAmount(RewardDefinition reward)
        {
            if (_entries.TryGetValue(reward, out FakeRewardEntryView entry))
            {
                return entry.Amount;
            }

            return null;
        }

        #endregion
    }

    internal sealed class FakeRewardEntryView : IRewardEntryView
    {
        #region Properties

        public int Amount { get; private set; }

        public RectTransform IconRect { get { return null; } }

        #endregion

        #region Public Methods

        public void Bind(Sprite icon, int amount)
        {
            Amount = amount;
        }

        public void AnimateAmount(int amount)
        {
            Amount = amount;
        }

        public void Punch()
        {
        }

        #endregion
    }

    internal sealed class FakeRewardFlyAnimator : IRewardFlyAnimator
    {
        #region Properties

        public PendingAnimation Fly { get; } = new PendingAnimation();

        #endregion

        #region Public Methods

        public void Play(Sprite icon, int amount, RectTransform from, RectTransform to, Action onIconArrived, Action onComplete)
        {
            Fly.Start(() =>
            {
                onIconArrived();
                onComplete();
            });
        }

        #endregion
    }

    internal sealed class FakeWalletView : IWalletView
    {
        #region Properties

        public bool IsShown { get; private set; }
        public int AnimateCount { get; private set; }

        #endregion

        #region Public Methods

        public void Show(Wallet wallet)
        {
            IsShown = true;
        }

        public void Hide()
        {
            IsShown = false;
        }

        public void AnimateBalances(Wallet wallet)
        {
            AnimateCount++;
        }

        #endregion
    }

    internal abstract class FakePopupView : IPopupView
    {
        #region Properties

        public bool IsShown { get; protected set; }

        /// <summary>When set, Hide waits for the test to finish <see cref="Hiding"/>, like a popup animating out.</summary>
        public bool WaitsToHide { get; set; }

        public PendingAnimation Hiding { get; } = new PendingAnimation();

        #endregion

        #region Public Methods

        public void Hide(Action onHidden = null)
        {
            Hiding.Start(() =>
            {
                IsShown = false;
                onHidden?.Invoke();
            });

            if (!WaitsToHide)
            {
                Hiding.Finish();
            }
        }

        #endregion
    }

    internal sealed class FakeBombPopupView : FakePopupView, IBombPopupView
    {
        #region Properties

        public int Price { get; private set; }
        public int Balance { get; private set; }
        public int ContinuesLeft { get; private set; }
        public bool CanContinue { get; private set; }

        #endregion

        #region Public Methods

        public void Show(RewardDefinition currency, int price, int balance, int continuesLeft, bool canContinue)
        {
            Price = price;
            Balance = balance;
            ContinuesLeft = continuesLeft;
            CanContinue = canContinue;
            IsShown = true;
        }

        #endregion
    }

    internal sealed class FakeExitConfirmPopupView : FakePopupView, IExitConfirmPopupView
    {
        #region Properties

        public int RewardCount { get; private set; }

        #endregion

        #region Public Methods

        public void Show(int rewardCount)
        {
            RewardCount = rewardCount;
            IsShown = true;
        }

        #endregion
    }

    internal sealed class FakeUnlockPopupView : FakePopupView, IUnlockPopupView
    {
        #region Properties

        public RewardDefinition Reward { get; private set; }

        public RectTransform IconRect { get { return null; } }

        #endregion

        #region Public Methods

        public void Show(RewardDefinition reward)
        {
            Reward = reward;
            IsShown = true;
        }

        #endregion
    }

    internal sealed class FakeCashOutPopupView : FakePopupView, ICashOutPopupView
    {
        #region Properties

        public IReadOnlyList<RewardStack> Rewards { get; private set; }

        #endregion

        #region Public Methods

        public void Show(IReadOnlyList<RewardStack> rewards)
        {
            Rewards = rewards;
            IsShown = true;
        }

        #endregion
    }
}
