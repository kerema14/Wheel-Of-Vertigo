using System;
using System.Collections.Generic;
using UnityEngine;
using WheelOfVertigo.Core.Data;
using WheelOfVertigo.Core.Domain;
using WheelOfVertigo.Core.Utils;

namespace WheelOfVertigo.UI.Presenters
{
    /// <summary>
    /// Runs the game's flow. It turns the player's input events into session calls and plays the matching animations
    /// in order. It only knows the views through their interfaces, and its assembly can't even see the view classes,
    /// so it runs the same with the scene's views and with the tests' fakes. Views never talk to the session, and the
    /// session never knows about views.
    /// Each step of the flow is a named method that starts an animation and hands it the next step to run. The step
    /// being shown is kept in <see cref="Phase"/>, which, together with the session's state, decides which input is
    /// accepted.
    /// </summary>
    public sealed partial class GamePresenter : IDisposable
    {
        #region Fields

        private readonly GameSession _session;
        private readonly IWheelView _wheelView;
        private readonly IZoneBarView _zoneBarView;
        private readonly IZoneInfoView _zoneInfoView;
        private readonly IRewardPanelView _rewardPanelView;
        private readonly IWalletView _walletView;
        private readonly IRewardFlyAnimator _rewardFlyAnimator;
        private readonly IBombPopupView _bombPopupView;
        private readonly IExitConfirmPopupView _exitConfirmPopupView;
        private readonly IUnlockPopupView _unlockPopupView;
        private readonly ICashOutPopupView _cashOutPopupView;
        private readonly List<IDisposable> _subscriptions;

        private WheelConfig _shownWheel;

        #endregion

        #region Properties

        /// <summary>What the presenter is showing, and so which input it accepts.</summary>
        public PresentationPhase Phase { get; private set; }

        // The session says whether the rules allow it; the phase says whether the screen is ready for it.
        private bool CanSpinNow { get { return Phase == PresentationPhase.Idle && _session.CanSpin; } }

        private bool CanLeaveNow { get { return Phase == PresentationPhase.Idle && _session.CanLeave; } }

        #endregion

        #region Constructors

        public GamePresenter(
            GameSession session,
            EventBus bus,
            IWheelView wheelView,
            IZoneBarView zoneBarView,
            IZoneInfoView zoneInfoView,
            IRewardPanelView rewardPanelView,
            IWalletView walletView,
            IRewardFlyAnimator rewardFlyAnimator,
            IBombPopupView bombPopupView,
            IExitConfirmPopupView exitConfirmPopupView,
            IUnlockPopupView unlockPopupView,
            ICashOutPopupView cashOutPopupView)
        {
            _session = session;
            _wheelView = wheelView;
            _zoneBarView = zoneBarView;
            _zoneInfoView = zoneInfoView;
            _rewardPanelView = rewardPanelView;
            _walletView = walletView;
            _rewardFlyAnimator = rewardFlyAnimator;
            _bombPopupView = bombPopupView;
            _exitConfirmPopupView = exitConfirmPopupView;
            _unlockPopupView = unlockPopupView;
            _cashOutPopupView = cashOutPopupView;

            _subscriptions = new List<IDisposable>
            {
                bus.Subscribe<SpinRequestedEvent>(OnSpinRequested),
                bus.Subscribe<ExitRequestedEvent>(OnExitRequested),
                bus.Subscribe<LeaveConfirmedEvent>(OnLeaveConfirmed),
                bus.Subscribe<StayRequestedEvent>(OnStayRequested),
                bus.Subscribe<ContinueRequestedEvent>(OnContinueRequested),
                bus.Subscribe<RestartRequestedEvent>(OnRestartRequested),
                bus.Subscribe<ClaimRequestedEvent>(OnClaimRequested),
                bus.Subscribe<CollectRequestedEvent>(OnCollectRequested),
            };
            _session.StateChanged += OnStateChanged;
        }

        #endregion

        #region Public Methods

        /// <summary>Shows the first run. Call it once every view is set up.</summary>
        public void Start()
        {
            ShowNewRun();
        }

        /// <summary>Stops listening to the views and the session.</summary>
        public void Dispose()
        {
            foreach (IDisposable subscription in _subscriptions)
            {
                subscription.Dispose();
            }

            _subscriptions.Clear();
            _session.StateChanged -= OnStateChanged;
        }

        #endregion

        #region Private Methods

        private void OnSpinRequested(SpinRequestedEvent _)
        {
            if (!CanSpinNow)
            {
                return;
            }

            SpinResult result = _session.Spin();
            SetPhase(PresentationPhase.Spinning);
            _wheelView.PlaySpin(result.SliceIndex, OnSpinStopped);
        }

        // The slice's kind has decided what landing did to the run. The presenter shows the state the run is in now,
        // so a new kind of slice that wins or busts needs no change here.
        private void OnSpinStopped()
        {
            SpinResult result = _session.ResolveSpin();

            if (_session.State == SessionState.Busted)
            {
                PlayBomb(result);
            }
            else
            {
                PlayReward(result);
            }
        }

        private void PlayReward(SpinResult result)
        {
            _wheelView.PlayWin(result.SliceIndex);
            FlyIntoPanel(result.Slice.Reward, result.Slice.Amount, _wheelView.GetSliceIcon(result.SliceIndex));
        }

        // The reward's row is added empty if it is new, so the icons have somewhere to land. It counts up once they do.
        private void FlyIntoPanel(RewardDefinition reward, int amount, RectTransform from)
        {
            IRewardEntryView entry = _rewardPanelView.GetOrCreateEntry(reward);
            int total = _session.Inventory.GetAmount(reward);

            SetPhase(PresentationPhase.FlyingReward);
            _rewardFlyAnimator.Play(reward.Icon, amount, from, entry.IconRect, entry.Punch, () => OnRewardLanded(entry, total));
        }

        // A won reward still has to move the run on to the next zone. A claimed unlock was its zone's last step.
        private void OnRewardLanded(IRewardEntryView entry, int total)
        {
            entry.AnimateAmount(total);

            if (_session.State == SessionState.Collecting)
            {
                AdvanceZone();
            }
            else
            {
                ReturnToIdle();
            }
        }

        private void AdvanceZone()
        {
            _session.AdvanceZone();
            ShowZone(animate: true);
        }

        // A zone of a new type swaps its wheel in with an animation. The first wheel of the game just appears.
        private void ShowZone(bool animate)
        {
            Zone zone = _session.CurrentZone;
            _zoneBarView.ShowZone(zone.Index, animate);
            _zoneInfoView.Show(zone.Index);

            bool isNewWheel = _shownWheel && _shownWheel != zone.Wheel.Config;
            if (isNewWheel)
            {
                SetPhase(PresentationPhase.ChangingWheel);
                _wheelView.PlayTierChange(BindCurrentWheel, OnZoneShown);
            }
            else
            {
                BindCurrentWheel();
                if (animate)
                {
                    _wheelView.PlayRefresh();
                }

                OnZoneShown();
            }
        }

        private void BindCurrentWheel()
        {
            Wheel wheel = _session.CurrentZone.Wheel;
            _shownWheel = wheel.Config;
            _wheelView.Bind(wheel);
        }

        // Every zone ends up here once the bar and the wheel have settled on it. A zone with a guaranteed reward
        // presents it before the wheel can be spun.
        private void OnZoneShown()
        {
            if (_session.State == SessionState.Unlocking)
            {
                ShowUnlockPopup();
            }
            else
            {
                ReturnToIdle();
            }
        }

        private void ShowUnlockPopup()
        {
            SetPhase(PresentationPhase.UnlockPopup);
            _unlockPopupView.Show(_session.CurrentZone.Unlock);
        }

        private void OnClaimRequested(ClaimRequestedEvent _)
        {
            if (Phase != PresentationPhase.UnlockPopup)
            {
                return;
            }

            RewardDefinition reward = _session.ClaimUnlock();
            ClosePopup(_unlockPopupView, () => FlyIntoPanel(reward, GameSession.UNLOCK_AMOUNT, _unlockPopupView.IconRect));
        }

        private void PlayBomb(SpinResult result)
        {
            SetPhase(PresentationPhase.PlayingBomb);
            _wheelView.PlayBomb(result.SliceIndex, ShowBombPopup);
        }

        // The run's rewards stay in the panel: they are only lost if the player restarts instead of continuing.
        // The wallet only shows here, where the player decides whether to pay for a continue.
        private void ShowBombPopup()
        {
            SetPhase(PresentationPhase.BombPopup);
            RewardDefinition currency = _session.ContinueRules.Currency;
            _walletView.Show(_session.Wallet);
            _bombPopupView.Show(
                currency,
                _session.ContinuePrice,
                _session.Wallet.GetBalance(currency),
                _session.ContinuesLeft,
                _session.CanContinue);
        }

        private void OnContinueRequested(ContinueRequestedEvent _)
        {
            if (Phase != PresentationPhase.BombPopup || !_session.CanContinue)
            {
                return;
            }

            _session.Continue();

            // The wallet is still in view, so the payment counts down while the popup closes.
            _walletView.AnimateBalances(_session.Wallet);
            CloseBombPopup(ReturnToIdle);
        }

        private void OnRestartRequested(RestartRequestedEvent _)
        {
            if (Phase != PresentationPhase.BombPopup)
            {
                return;
            }

            CloseBombPopup(RestartRun);
        }

        // The wallet leaves once the popup has gone, which also gives a paid continue time to count down.
        private void CloseBombPopup(Action onClosed)
        {
            ClosePopup(_bombPopupView, () =>
            {
                _walletView.Hide();
                onClosed();
            });
        }

        private void OnExitRequested(ExitRequestedEvent _)
        {
            if (!CanLeaveNow)
            {
                return;
            }

            SetPhase(PresentationPhase.ExitPopup);
            _exitConfirmPopupView.Show(_session.Inventory.Count);
        }

        private void OnStayRequested(StayRequestedEvent _)
        {
            if (Phase != PresentationPhase.ExitPopup)
            {
                return;
            }

            ClosePopup(_exitConfirmPopupView, ReturnToIdle);
        }

        private void OnLeaveConfirmed(LeaveConfirmedEvent _)
        {
            if (Phase != PresentationPhase.ExitPopup)
            {
                return;
            }

            ClosePopup(_exitConfirmPopupView, ShowCashOutPopup);
        }

        private void ShowCashOutPopup()
        {
            SetPhase(PresentationPhase.CashOutPopup);
            _cashOutPopupView.Show(_session.CashOut());
        }

        private void OnCollectRequested(CollectRequestedEvent _)
        {
            if (Phase != PresentationPhase.CashOutPopup)
            {
                return;
            }

            ClosePopup(_cashOutPopupView, RestartRun);
        }

        private void RestartRun()
        {
            _session.Restart();
            ShowNewRun();
        }

        private void ShowNewRun()
        {
            _rewardPanelView.Clear();
            ShowZone(animate: false);
        }

        // No input is taken while a popup animates out; the next step runs once it is gone.
        private void ClosePopup(IPopupView popup, Action onClosed)
        {
            SetPhase(PresentationPhase.ClosingPopup);
            popup.Hide(onClosed);
        }

        private void ReturnToIdle()
        {
            SetPhase(PresentationPhase.Idle);
        }

        private void SetPhase(PresentationPhase phase)
        {
            Phase = phase;
            RefreshInteractivity();
        }

        // The buttons follow both the phase and the session's state, so a change to either refreshes them.
        private void OnStateChanged(SessionState state)
        {
            RefreshInteractivity();
        }

        private void RefreshInteractivity()
        {
            _wheelView.SetSpinInteractable(CanSpinNow);
            _rewardPanelView.SetExitInteractable(CanLeaveNow);
        }

        #endregion
    }
}
