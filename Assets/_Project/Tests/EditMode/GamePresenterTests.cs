using NUnit.Framework;
using WheelOfVertigo.Core.Data;
using WheelOfVertigo.Core.Domain;
using WheelOfVertigo.Core.Utils;
using WheelOfVertigo.UI.Presenters;

namespace WheelOfVertigo.Tests
{
    /// <summary>
    /// Drives the presenter with a real session and fake views, publishing the same events the scene's buttons do.
    /// Zones 1, 2 and 4 are normal zones with a bomb, zone 3 is a super zone with an unlock, and zone 5 is a safe zone.
    /// Each zone type has its own wheel, so moving between types plays a tier change.
    /// </summary>
    public class GamePresenterTests
    {
        #region Constants

        private const int REWARD_SLICE = 0;
        private const int BOMB_SLICE = WheelConfig.SLICE_COUNT - 1;   // the normal wheel's last slice
        private const int BASE_AMOUNT = 100;
        private const int STARTING_GOLD = 1000;
        private const int MAX_CONTINUES = 3;
        private static readonly int[] CONTINUE_PRICES = { 100, 200 };

        #endregion

        #region Fields

        private TestZones _zones;
        private RewardDefinition _cash;
        private RewardDefinition _gold;
        private RewardDefinition _unlock;
        private FixedSlicePicker _picker;
        private Wallet _wallet;
        private GameSession _session;
        private EventBus _bus;
        private FakeWheelView _wheel;
        private FakeZoneBarView _zoneBar;
        private FakeZoneInfoView _zoneInfo;
        private FakeRewardPanelView _rewardPanel;
        private FakeWalletView _walletView;
        private FakeRewardFlyAnimator _fly;
        private FakeBombPopupView _bombPopup;
        private FakeExitConfirmPopupView _exitPopup;
        private FakeUnlockPopupView _unlockPopup;
        private FakeCashOutPopupView _cashOutPopup;
        private GamePresenter _presenter;

        #endregion

        #region Public Methods

        [SetUp]
        public void SetUp()
        {
            _zones = new TestZones();
            _cash = _zones.CreateReward("cash");
            _gold = _zones.CreateReward("gold");
            _unlock = _zones.CreateReward("unlock");

            ZoneDefinition normal = _zones.Create("normal", 2, CreateWheel("normal_wheel", bombs: 1));
            ZoneDefinition super = _zones.Create("super", 3, CreateWheel("super_wheel", bombs: 0), _unlock);
            ZoneDefinition safe = _zones.Create("safe", 5, CreateWheel("safe_wheel", bombs: 0));
            var rules = new ZoneRules(new[] { super, safe }, normal, 0.1f);

            _picker = new FixedSlicePicker();
            _wallet = new Wallet(
                new MemoryWalletStorage(),
                new[] { new StartingBalance(_cash, 0), new StartingBalance(_gold, STARTING_GOLD) });
            _session = new GameSession(
                rules, new WheelFactory(rules), _picker, _wallet, new ContinueRules(_gold, CONTINUE_PRICES, MAX_CONTINUES));

            _bus = new EventBus();
            _wheel = new FakeWheelView();
            _zoneBar = new FakeZoneBarView();
            _zoneInfo = new FakeZoneInfoView();
            _rewardPanel = new FakeRewardPanelView();
            _walletView = new FakeWalletView();
            _fly = new FakeRewardFlyAnimator();
            _bombPopup = new FakeBombPopupView();
            _exitPopup = new FakeExitConfirmPopupView();
            _unlockPopup = new FakeUnlockPopupView();
            _cashOutPopup = new FakeCashOutPopupView();
            _presenter = new GamePresenter(
                _session, _bus, _wheel, _zoneBar, _zoneInfo, _rewardPanel, _walletView, _fly,
                _bombPopup, _exitPopup, _unlockPopup, _cashOutPopup);
            _presenter.Start();
        }

        [TearDown]
        public void TearDown()
        {
            _presenter.Dispose();
            _zones.DestroyAll();
        }

        [Test]
        public void Start_ShowsZoneOneReadyToSpin()
        {
            Assert.AreEqual(1, _zoneBar.Zone);
            Assert.IsFalse(_zoneBar.Animated);
            Assert.AreEqual(1, _zoneInfo.Zone);
            Assert.AreSame(_session.CurrentZone.Wheel, _wheel.BoundWheel);
            Assert.AreEqual(PresentationPhase.Idle, _presenter.Phase);
            Assert.IsTrue(_wheel.SpinInteractable);
            Assert.IsFalse(_rewardPanel.ExitInteractable, "zone 1's wheel has a bomb");
            Assert.IsFalse(_walletView.IsShown, "the wallet only shows with the bomb popup");
        }

        [Test]
        public void SpinRequest_SpinsToThePickedSliceAndIgnoresTapsUntilItStops()
        {
            _picker.Next = 2;

            _bus.Publish(new SpinRequestedEvent());
            _bus.Publish(new SpinRequestedEvent());

            Assert.AreEqual(1, _wheel.SpinCount);
            Assert.AreEqual(2, _wheel.SpunTo);
            Assert.AreEqual(PresentationPhase.Spinning, _presenter.Phase);
            Assert.IsFalse(_wheel.SpinInteractable);
        }

        [Test]
        public void WonReward_FliesIntoThePanelBeforeTheBarMovesOn()
        {
            _picker.Next = REWARD_SLICE;
            _bus.Publish(new SpinRequestedEvent());
            _wheel.Spin.Finish();

            Assert.IsTrue(_fly.Fly.IsPlaying);
            Assert.AreEqual(PresentationPhase.FlyingReward, _presenter.Phase);
            Assert.AreEqual(0, _rewardPanel.GetShownAmount(_cash), "the new row waits, empty, for the icons");
            Assert.AreEqual(1, _zoneBar.Zone);

            _fly.Fly.Finish();

            Assert.AreEqual(_session.Inventory.GetAmount(_cash), _rewardPanel.GetShownAmount(_cash));
            Assert.AreEqual(2, _zoneBar.Zone);
            Assert.IsTrue(_zoneBar.Animated);
            Assert.AreEqual(PresentationPhase.Idle, _presenter.Phase);
            Assert.IsTrue(_wheel.SpinInteractable);
        }

        [Test]
        public void Bomb_OffersAContinueAndKeepsTheRewardsShown()
        {
            WinZones(1);
            int collected = _session.Inventory.GetAmount(_cash);

            _picker.Next = BOMB_SLICE;
            _bus.Publish(new SpinRequestedEvent());
            _wheel.Spin.Finish();
            Assert.IsFalse(_bombPopup.IsShown, "the popup waits for the bomb animation");
            Assert.IsFalse(_walletView.IsShown);
            Assert.AreEqual(PresentationPhase.PlayingBomb, _presenter.Phase);
            _wheel.Bomb.Finish();

            Assert.IsTrue(_bombPopup.IsShown);
            Assert.IsTrue(_walletView.IsShown, "the player sees what they have to pay with");
            Assert.AreEqual(PresentationPhase.BombPopup, _presenter.Phase);
            Assert.AreEqual(CONTINUE_PRICES[0], _bombPopup.Price);
            Assert.AreEqual(STARTING_GOLD, _bombPopup.Balance);
            Assert.AreEqual(MAX_CONTINUES, _bombPopup.ContinuesLeft);
            Assert.IsTrue(_bombPopup.CanContinue);
            Assert.AreEqual(collected, _rewardPanel.GetShownAmount(_cash));
        }

        [Test]
        public void ContinueRequest_PaysOnceAndPlaysTheSameZoneAgain()
        {
            WinZones(1);
            Bust();

            _bus.Publish(new ContinueRequestedEvent());
            _bus.Publish(new ContinueRequestedEvent());

            Assert.AreEqual(STARTING_GOLD - CONTINUE_PRICES[0], _wallet.GetBalance(_gold), "a double tap pays once");
            Assert.IsFalse(_bombPopup.IsShown);
            Assert.AreEqual(1, _walletView.AnimateCount);
            Assert.IsFalse(_walletView.IsShown);
            Assert.AreEqual(2, _session.CurrentZone.Index);
            Assert.IsTrue(_wheel.SpinInteractable);
        }

        [Test]
        public void ContinueRequest_IsIgnoredWhenTheWalletCannotPay()
        {
            _wallet.Spend(_gold, STARTING_GOLD);
            Bust();
            Assert.IsFalse(_bombPopup.CanContinue);

            _bus.Publish(new ContinueRequestedEvent());

            Assert.IsTrue(_bombPopup.IsShown);
            Assert.AreEqual(SessionState.Busted, _session.State);
            Assert.IsFalse(_wheel.SpinInteractable);
        }

        [Test]
        public void ClosingPopup_TakesNoInputUntilItIsGone()
        {
            WinZones(1);
            Bust();
            int spins = _wheel.SpinCount;
            _bombPopup.WaitsToHide = true;

            _bus.Publish(new ContinueRequestedEvent());

            Assert.AreEqual(PresentationPhase.ClosingPopup, _presenter.Phase);
            Assert.AreEqual(SessionState.Ready, _session.State, "the session has already taken the payment");
            Assert.AreEqual(1, _walletView.AnimateCount, "the wallet is still in view, so it counts down at once");
            Assert.IsTrue(_walletView.IsShown, "the wallet leaves once the popup has gone");
            Assert.IsFalse(_wheel.SpinInteractable);

            _bus.Publish(new RestartRequestedEvent());
            _bus.Publish(new SpinRequestedEvent());
            _bombPopup.Hiding.Finish();

            Assert.IsFalse(_walletView.IsShown);
            Assert.AreEqual(2, _session.CurrentZone.Index, "the restart tap was ignored");
            Assert.AreEqual(spins, _wheel.SpinCount, "the spin tap was ignored");
            Assert.AreEqual(PresentationPhase.Idle, _presenter.Phase);
            Assert.IsTrue(_wheel.SpinInteractable);
        }

        [Test]
        public void RestartRequest_ClearsTheRunAndShowsZoneOne()
        {
            WinZones(1);
            Bust();

            _bus.Publish(new RestartRequestedEvent());

            Assert.IsFalse(_bombPopup.IsShown);
            Assert.IsFalse(_walletView.IsShown);
            Assert.AreEqual(0, _session.Inventory.Count);
            Assert.AreEqual(0, _rewardPanel.EntryCount);
            Assert.AreEqual(1, _zoneBar.Zone);
            Assert.IsFalse(_zoneBar.Animated);
            Assert.IsTrue(_wheel.SpinInteractable);
        }

        [Test]
        public void ExitRequest_IsIgnoredInAZoneWithABomb()
        {
            _bus.Publish(new ExitRequestedEvent());

            Assert.IsFalse(_exitPopup.IsShown);
        }

        [Test]
        public void LeavingASafeZone_CashesOutAndCollectStartsANewRun()
        {
            WinZones(4);
            Assert.AreEqual(5, _session.CurrentZone.Index);
            Assert.IsTrue(_rewardPanel.ExitInteractable, "zone 5 is a safe zone");
            int collectedCash = _session.Inventory.GetAmount(_cash);

            _bus.Publish(new ExitRequestedEvent());

            Assert.IsTrue(_exitPopup.IsShown);
            Assert.AreEqual(2, _exitPopup.RewardCount, "the cash, and zone 3's unlock");

            _bus.Publish(new LeaveConfirmedEvent());

            Assert.IsFalse(_exitPopup.IsShown);
            Assert.IsTrue(_cashOutPopup.IsShown);
            Assert.AreEqual(2, _cashOutPopup.Rewards.Count);
            Assert.AreEqual(collectedCash, _wallet.GetBalance(_cash));

            Assert.IsFalse(_walletView.IsShown, "the wallet only shows with the bomb popup");

            _bus.Publish(new CollectRequestedEvent());
            _wheel.TierChange.Finish();   // zone 1's wheel replaces the safe wheel

            Assert.IsFalse(_cashOutPopup.IsShown);
            Assert.AreEqual(1, _zoneBar.Zone);
            Assert.AreEqual(0, _rewardPanel.EntryCount);
            Assert.IsTrue(_wheel.SpinInteractable);
        }

        [Test]
        public void StayRequest_KeepsTheRunGoing()
        {
            WinZones(4);
            _bus.Publish(new ExitRequestedEvent());

            _bus.Publish(new StayRequestedEvent());

            Assert.IsFalse(_exitPopup.IsShown);
            Assert.IsFalse(_cashOutPopup.IsShown);
            Assert.AreEqual(SessionState.Ready, _session.State);
            Assert.AreEqual(5, _session.CurrentZone.Index);
        }

        [Test]
        public void ExitPopup_HoldsTheWheelUntilThePlayerChooses()
        {
            WinZones(4);
            int spins = _wheel.SpinCount;

            _bus.Publish(new ExitRequestedEvent());

            Assert.AreEqual(PresentationPhase.ExitPopup, _presenter.Phase);
            Assert.IsFalse(_wheel.SpinInteractable);
            Assert.IsFalse(_rewardPanel.ExitInteractable);
            _bus.Publish(new SpinRequestedEvent());
            Assert.AreEqual(spins, _wheel.SpinCount, "no spin behind the popup");

            _bus.Publish(new StayRequestedEvent());

            Assert.AreEqual(PresentationPhase.Idle, _presenter.Phase);
            Assert.IsTrue(_wheel.SpinInteractable);
            Assert.IsTrue(_rewardPanel.ExitInteractable);
        }

        [Test]
        public void ReachingASuperZone_ShowsItsUnlockOnceTheNewWheelIsIn()
        {
            WinZones(1);
            WinSpin();

            Assert.IsTrue(_wheel.TierChange.IsPlaying);
            Assert.AreEqual(PresentationPhase.ChangingWheel, _presenter.Phase);
            Assert.IsFalse(_unlockPopup.IsShown, "the unlock waits for the new wheel");

            _wheel.TierChange.Finish();

            Assert.AreSame(_session.CurrentZone.Wheel, _wheel.BoundWheel);
            Assert.AreEqual(PresentationPhase.UnlockPopup, _presenter.Phase);
            Assert.IsTrue(_unlockPopup.IsShown);
            Assert.AreSame(_unlock, _unlockPopup.Reward);
            Assert.IsFalse(_wheel.SpinInteractable, "the unlock must be claimed first");
        }

        [Test]
        public void ClaimRequest_FliesTheUnlockInAndBlocksInputUntilItLands()
        {
            WinZones(1);
            WinSpin();
            _wheel.TierChange.Finish();

            _bus.Publish(new ClaimRequestedEvent());

            Assert.IsFalse(_unlockPopup.IsShown);
            Assert.IsTrue(_fly.Fly.IsPlaying);
            Assert.AreEqual(PresentationPhase.FlyingReward, _presenter.Phase);
            Assert.IsTrue(_session.CanSpin, "the session already holds the unlock");
            Assert.IsFalse(_wheel.SpinInteractable);

            _fly.Fly.Finish();

            Assert.AreEqual(1, _rewardPanel.GetShownAmount(_unlock));
            Assert.AreEqual(3, _session.CurrentZone.Index, "claiming doesn't move the run on");
            Assert.AreEqual(PresentationPhase.Idle, _presenter.Phase);
            Assert.IsTrue(_wheel.SpinInteractable);
            Assert.IsTrue(_rewardPanel.ExitInteractable, "a super zone's wheel has no bomb");
        }

        [Test]
        public void NewWheel_BlocksInputUntilItIsIn()
        {
            WinZones(2);
            WinSpin();   // from the super zone back to a normal one

            Assert.IsTrue(_wheel.TierChange.IsPlaying);
            Assert.IsTrue(_session.CanSpin, "only the animation holds the player back");
            Assert.IsFalse(_wheel.SpinInteractable);

            _bus.Publish(new SpinRequestedEvent());
            Assert.IsFalse(_wheel.Spin.IsPlaying);

            _wheel.TierChange.Finish();
            Assert.IsTrue(_wheel.SpinInteractable);
        }

        [Test]
        public void PopupChoices_AreIgnoredWhileTheirPopupIsNotUp()
        {
            WinZones(1);
            int clears = _rewardPanel.ClearCount;

            _bus.Publish(new RestartRequestedEvent());
            _bus.Publish(new ContinueRequestedEvent());
            _bus.Publish(new ClaimRequestedEvent());
            _bus.Publish(new LeaveConfirmedEvent());
            _bus.Publish(new StayRequestedEvent());
            _bus.Publish(new CollectRequestedEvent());

            Assert.AreEqual(PresentationPhase.Idle, _presenter.Phase);
            Assert.AreEqual(SessionState.Ready, _session.State);
            Assert.AreEqual(2, _session.CurrentZone.Index, "the run was not restarted");
            Assert.AreEqual(clears, _rewardPanel.ClearCount);
            Assert.AreEqual(0, _walletView.AnimateCount);
        }

        [Test]
        public void Dispose_StopsHandlingTheViewsEvents()
        {
            _presenter.Dispose();

            _bus.Publish(new SpinRequestedEvent());

            Assert.AreEqual(0, _wheel.SpinCount);
        }

        #endregion

        #region Private Methods

        private WheelConfig CreateWheel(string name, int bombs)
        {
            var slices = new SliceData[WheelConfig.SLICE_COUNT];
            for (int i = 0; i < slices.Length; i++)
            {
                slices[i] = i < slices.Length - bombs ? _zones.RewardSlice(_cash, BASE_AMOUNT) : _zones.BombSlice();
            }

            return _zones.CreateWheel(name, slices);
        }

        /// <summary>Lands a spin on a reward and lets the spin and the fly-in finish. The next zone's animations are left to the test.</summary>
        private void WinSpin()
        {
            _picker.Next = REWARD_SLICE;
            _bus.Publish(new SpinRequestedEvent());
            _wheel.Spin.Finish();
            _fly.Fly.Finish();
        }

        /// <summary>Wins <paramref name="count"/> zones in a row, finishing every animation and claiming unlocks on the way.</summary>
        private void WinZones(int count)
        {
            for (int i = 0; i < count; i++)
            {
                WinSpin();
                if (_wheel.TierChange.IsPlaying)
                {
                    _wheel.TierChange.Finish();
                }

                if (_unlockPopup.IsShown)
                {
                    _bus.Publish(new ClaimRequestedEvent());
                    _fly.Fly.Finish();
                }
            }
        }

        /// <summary>Lands a spin on the bomb and lets the bomb animation finish. Only normal zones have a bomb.</summary>
        private void Bust()
        {
            _picker.Next = BOMB_SLICE;
            _bus.Publish(new SpinRequestedEvent());
            _wheel.Spin.Finish();
            _wheel.Bomb.Finish();
        }

        #endregion
    }
}
