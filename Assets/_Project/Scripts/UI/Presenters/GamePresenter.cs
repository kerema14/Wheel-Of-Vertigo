using System;
using System.Collections.Generic;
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
    /// </summary>
    public sealed partial class GamePresenter : IDisposable
    {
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
        private bool _isAnimating;   // true while a presentation step must finish before the player acts again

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

        /// <summary>Shows the first run. Call it once every view is set up.</summary>
        public void Start() => ShowNewRun();

        /// <summary>Stops listening to the views and the session.</summary>
        public void Dispose()
        {
            foreach (IDisposable subscription in _subscriptions)
                subscription.Dispose();
            _subscriptions.Clear();
            _session.StateChanged -= OnStateChanged;
        }

        private void OnSpinRequested(SpinRequestedEvent _)
        {
            if (!CanAct(_session.CanSpin)) return;

            SpinResult result = _session.Spin();
            _wheelView.PlaySpin(result.SliceIndex, OnSpinStopped);
        }

        // The slice's kind has decided what landing did to the run. The presenter shows the state the run is in now,
        // so a new kind of slice that wins or busts needs no change here.
        private void OnSpinStopped()
        {
            SpinResult result = _session.ResolveSpin();

            if (_session.State == SessionState.Busted)
                PlayBomb(result);
            else
                PlayReward(result);
        }

        private void PlayReward(SpinResult result)
        {
            RewardDefinition reward = result.Slice.Reward;
            int total = _session.Inventory.GetAmount(reward);
            IRewardEntryView entry = _rewardPanelView.GetOrCreateEntry(reward);

            _wheelView.PlayWin(result.SliceIndex);
            _rewardFlyAnimator.Play(
                reward.Icon,
                result.Slice.Amount,
                _wheelView.GetSliceIcon(result.SliceIndex),
                entry.IconRect,
                entry.Punch,
                () =>
                {
                    entry.AnimateAmount(total);
                    AdvanceZone();
                });
        }

        private void AdvanceZone()
        {
            _session.AdvanceZone();
            ShowZone(animate: true, onShown: ShowUnlockIfAny);
        }

        // A zone with a guaranteed reward presents it once the bar and the wheel have settled on the zone.
        private void ShowUnlockIfAny()
        {
            if (_session.State == SessionState.Unlocking)
                _unlockPopupView.Show(_session.CurrentZone.Unlock);
        }

        private void OnClaimRequested(ClaimRequestedEvent _)
        {
            if (_session.State != SessionState.Unlocking) return;

            SetAnimating(true);
            RewardDefinition reward = _session.ClaimUnlock();
            int total = _session.Inventory.GetAmount(reward);
            IRewardEntryView entry = _rewardPanelView.GetOrCreateEntry(reward);

            _unlockPopupView.Hide(() => _rewardFlyAnimator.Play(
                reward.Icon,
                1,
                _unlockPopupView.IconRect,
                entry.IconRect,
                entry.Punch,
                () =>
                {
                    entry.AnimateAmount(total);
                    SetAnimating(false);
                }));
        }

        private void PlayBomb(SpinResult result) => _wheelView.PlayBomb(result.SliceIndex, ShowBombPopup);

        // The run's rewards stay in the panel: they are only lost if the player restarts instead of continuing.
        private void ShowBombPopup()
        {
            RewardDefinition currency = _session.ContinueRules.Currency;
            _bombPopupView.Show(
                currency,
                _session.ContinuePrice,
                _session.Wallet.GetBalance(currency),
                _session.ContinuesLeft,
                _session.CanContinue);
        }

        private void OnContinueRequested(ContinueRequestedEvent _)
        {
            if (!_session.CanContinue) return;

            _session.Continue();
            _bombPopupView.Hide(() => _walletView.AnimateBalances(_session.Wallet));
        }

        private void OnExitRequested(ExitRequestedEvent _)
        {
            if (!CanAct(_session.CanLeave)) return;

            _exitConfirmPopupView.Show(_session.Inventory.Count);
        }

        private void OnLeaveConfirmed(LeaveConfirmedEvent _) => _exitConfirmPopupView.Hide(() =>
        {
            if (_session.CanLeave)
                _cashOutPopupView.Show(_session.CashOut());
        });

        private void OnStayRequested(StayRequestedEvent _) => _exitConfirmPopupView.Hide();

        private void OnRestartRequested(RestartRequestedEvent _) => _bombPopupView.Hide(RestartRun);

        // CashOut already put the currencies in the wallet; the balances count up once the summary is out of the way.
        private void OnCollectRequested(CollectRequestedEvent _) => _cashOutPopupView.Hide(() =>
        {
            _walletView.AnimateBalances(_session.Wallet);
            RestartRun();
        });

        private void RestartRun()
        {
            _session.Restart();
            ShowNewRun();
        }

        private void ShowNewRun()
        {
            _rewardPanelView.Clear();
            ShowZone(animate: false);
            RefreshInteractivity();
        }

        private void ShowZone(bool animate, Action onShown = null)
        {
            Zone zone = _session.CurrentZone;
            _zoneBarView.ShowZone(zone.Index, animate);
            _zoneInfoView.Show(zone.Index);

            if (_shownWheel == null)
            {
                BindWheel(zone);
                onShown?.Invoke();
            }
            else if (_shownWheel != zone.Wheel.Config)
            {
                SetAnimating(true);
                _wheelView.PlayTierChange(() => BindWheel(zone), () =>
                {
                    SetAnimating(false);
                    onShown?.Invoke();
                });
            }
            else
            {
                BindWheel(zone);
                if (animate) _wheelView.PlayRefresh();
                onShown?.Invoke();
            }
        }

        private void BindWheel(Zone zone)
        {
            _shownWheel = zone.Wheel.Config;
            _wheelView.Bind(zone.Wheel);
        }

        private bool CanAct(bool sessionAllows) => sessionAllows && !_isAnimating;

        private void SetAnimating(bool animating)
        {
            _isAnimating = animating;
            RefreshInteractivity();
        }

        private void OnStateChanged(SessionState state) => RefreshInteractivity();

        private void RefreshInteractivity()
        {
            _wheelView.SetSpinInteractable(CanAct(_session.CanSpin));
            _rewardPanelView.SetExitInteractable(CanAct(_session.CanLeave));
        }
    }
}
