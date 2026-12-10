using System;
using System.Collections.Generic;
using NUnit.Framework;
using WheelOfVertigo.Core.Data;
using WheelOfVertigo.Core.Domain;

namespace WheelOfVertigo.Tests
{
    public class GameSessionTests
    {
        #region Constants

        private const int REWARD_SLICE = 0;
        private const int BOMB_SLICE = 1;
        private const int BASE_AMOUNT = 100;
        private const int STARTING_CASH = 50;
        private const int STARTING_GOLD = 1000;
        private const int MAX_CONTINUES = 3;
        private static readonly int[] CONTINUE_PRICES = { 100, 200 };

        #endregion

        #region Fields

        private TestZones _zones;
        private ZoneDefinition _normal;
        private ZoneDefinition _safe;
        private ZoneDefinition _super;
        private RewardDefinition _cash;
        private RewardDefinition _gold;
        private RewardDefinition _unlock;
        private FixedSlicePicker _picker;
        private ZoneRules _rules;
        private Wallet _wallet;
        private GameSession _session;

        #endregion

        #region Public Methods

        [SetUp]
        public void SetUp()
        {
            _zones = new TestZones();
            _cash = _zones.CreateReward("cash");
            _gold = _zones.CreateReward("gold");
            _unlock = _zones.CreateReward("unlock");
            _normal = _zones.Create("normal", 2);
            _safe = _zones.Create("safe", 5);
            _super = _zones.Create("super", 30, _unlock);
            _picker = new FixedSlicePicker();
            _rules = new ZoneRules(new[] { _super, _safe }, _normal, 0.1f);
            _wallet = new Wallet(
                new MemoryWalletStorage(),
                new[] { new StartingBalance(_cash, STARTING_CASH), new StartingBalance(_gold, STARTING_GOLD) });
            _session = CreateSession(new ContinueRules(_gold, CONTINUE_PRICES, MAX_CONTINUES));
        }

        [TearDown]
        public void TearDown()
        {
            _zones.DestroyAll();
        }

        [Test]
        public void NewSession_StartsReadyAtZoneOne()
        {
            Assert.AreEqual(1, _session.CurrentZone.Index);
            Assert.AreEqual(SessionState.Ready, _session.State);
            Assert.IsTrue(_session.CanSpin);
        }

        [Test]
        public void WinningSpin_AddsRewardThenAdvancesZone()
        {
            SpinAndResolve(REWARD_SLICE);

            Assert.AreEqual(SessionState.Collecting, _session.State);
            Assert.AreEqual(BASE_AMOUNT, _session.Inventory.GetAmount(_cash));

            _session.AdvanceZone();

            Assert.AreEqual(2, _session.CurrentZone.Index);
            Assert.AreEqual(SessionState.Ready, _session.State);
        }

        [Test]
        public void Bomb_BustsTheRunAndPutsItsRewardsAtStake()
        {
            PlayWinningZones(3);
            int collected = _session.Inventory.GetAmount(_cash);

            SpinAndResolve(BOMB_SLICE);

            Assert.AreEqual(SessionState.Busted, _session.State);
            Assert.AreEqual(collected, _session.Inventory.GetAmount(_cash), "the rewards wait for a continue or a restart");
            Assert.IsFalse(_session.CanSpin);
            Assert.IsFalse(_session.CanLeave);
        }

        [Test]
        public void ResolveSpin_DoesWhatTheSlicesKindDecides()
        {
            var doubleReward = _zones.CreateKind<DoubleRewardSliceKind>();
            _session = CreateSession(
                new ContinueRules(_gold, CONTINUE_PRICES, MAX_CONTINUES),
                new SliceData(doubleReward, _cash, BASE_AMOUNT));

            SpinAndResolve(REWARD_SLICE);

            Assert.AreEqual(SessionState.Collecting, _session.State);
            Assert.AreEqual(BASE_AMOUNT * 2, _session.Inventory.GetAmount(_cash), "a new kind needed no change to the session");
        }

        [Test]
        public void LandingCalls_AreRejectedOutsideResolveSpin()
        {
            var landing = (ISpinLanding)_session;

            Assert.Throws<InvalidOperationException>(() => landing.Bust());
            Assert.Throws<InvalidOperationException>(() => landing.WinReward(_cash, BASE_AMOUNT));
            Assert.AreEqual(SessionState.Ready, _session.State);
            Assert.AreEqual(0, _session.Inventory.Count);
        }

        [Test]
        public void Continue_PaysAndPlaysTheSameZoneAgainWithTheRewards()
        {
            PlayWinningZones(3);
            int collected = _session.Inventory.GetAmount(_cash);
            SpinAndResolve(BOMB_SLICE);
            Assert.IsTrue(_session.CanContinue);

            _session.Continue();

            Assert.AreEqual(SessionState.Ready, _session.State);
            Assert.AreEqual(4, _session.CurrentZone.Index);
            Assert.AreEqual(collected, _session.Inventory.GetAmount(_cash));
            Assert.AreEqual(STARTING_GOLD - CONTINUE_PRICES[0], _wallet.GetBalance(_gold));
            Assert.AreEqual(1, _session.ContinuesUsed);
        }

        [Test]
        public void Continue_PriceFollowsTheListAndRepeatsItsLastPrice()
        {
            var paid = new List<int>();
            for (int i = 0; i < MAX_CONTINUES; i++)
            {
                SpinAndResolve(BOMB_SLICE);
                paid.Add(_session.ContinuePrice);
                _session.Continue();
            }

            CollectionAssert.AreEqual(new[] { 100, 200, 200 }, paid);
            Assert.AreEqual(STARTING_GOLD - 500, _wallet.GetBalance(_gold));
        }

        [Test]
        public void Continue_IsRefusedOnceTheRunHasUsedItsLimit()
        {
            for (int i = 0; i < MAX_CONTINUES; i++)
            {
                SpinAndResolve(BOMB_SLICE);
                _session.Continue();
            }

            SpinAndResolve(BOMB_SLICE);
            int gold = _wallet.GetBalance(_gold);

            Assert.AreEqual(0, _session.ContinuesLeft);
            Assert.IsFalse(_session.CanContinue);
            Assert.Throws<InvalidOperationException>(() => _session.Continue());
            Assert.AreEqual(SessionState.Busted, _session.State);
            Assert.AreEqual(gold, _wallet.GetBalance(_gold), "a refused continue costs nothing");
        }

        [Test]
        public void Continue_IsRefusedWithoutEnoughCurrency()
        {
            _wallet.Spend(_gold, STARTING_GOLD - (CONTINUE_PRICES[0] - 1));
            SpinAndResolve(BOMB_SLICE);

            Assert.IsFalse(_session.CanContinue);
            Assert.Throws<InvalidOperationException>(() => _session.Continue());
            Assert.AreEqual(SessionState.Busted, _session.State);
            Assert.AreEqual(CONTINUE_PRICES[0] - 1, _wallet.GetBalance(_gold));
        }

        [Test]
        public void Continue_ThrowsWhenTheRunIsNotBusted()
        {
            Assert.IsFalse(_session.CanContinue);
            Assert.Throws<InvalidOperationException>(() => _session.Continue());
            Assert.AreEqual(STARTING_GOLD, _wallet.GetBalance(_gold));
        }

        [Test]
        public void Continue_IsOffWithALimitOfZero()
        {
            _session = CreateSession(new ContinueRules(_gold, CONTINUE_PRICES, 0));
            SpinAndResolve(BOMB_SLICE);

            Assert.IsFalse(_session.CanContinue);
        }

        [Test]
        public void Constructor_RejectsAContinueCurrencyTheWalletDoesNotKeep()
        {
            var error = Assert.Throws<ArgumentException>(
                () => CreateSession(new ContinueRules(_unlock, CONTINUE_PRICES, MAX_CONTINUES)));
            StringAssert.Contains(_unlock.name, error.Message);
        }

        [Test]
        public void CanLeave_OnlyInZonesWithoutABombWhileReady()
        {
            Assert.IsFalse(_session.CanLeave, "zone 1 is a normal zone, and its wheel has a bomb");

            PlayWinningZones(4);
            Assert.AreEqual(5, _session.CurrentZone.Index);
            Assert.IsTrue(_session.CanLeave, "zone 5 is a safe zone");

            _picker.Next = REWARD_SLICE;
            _session.Spin();
            Assert.IsFalse(_session.CanLeave, "can't leave while the wheel is spinning");

            _session.ResolveSpin();
            Assert.IsFalse(_session.CanLeave, "can't leave while the won reward is being collected");

            _session.AdvanceZone();
            Assert.AreEqual(6, _session.CurrentZone.Index);
            Assert.IsFalse(_session.CanLeave, "zone 6 is a normal zone");
        }

        [Test]
        public void CanLeave_InASuperZoneOnceItsUnlockIsClaimed()
        {
            PlayWinningZones(29);

            Assert.AreEqual(30, _session.CurrentZone.Index);
            Assert.AreSame(_super, _session.CurrentZone.Definition);
            Assert.IsTrue(_session.CanLeave);
        }

        [Test]
        public void CashOut_ThrowsInANormalZone()
        {
            PlayWinningZones(1);
            Assert.AreSame(_normal, _session.CurrentZone.Definition);

            Assert.Throws<InvalidOperationException>(() => _session.CashOut());
            Assert.AreEqual(SessionState.Ready, _session.State, "a refused cash-out leaves the run as it was");
        }

        [Test]
        public void CashOut_ReturnsCollectedRewards()
        {
            PlayWinningZones(4);

            IReadOnlyList<RewardStack> rewards = _session.CashOut();

            Assert.AreEqual(SessionState.CashedOut, _session.State);
            Assert.AreEqual(1, rewards.Count);
            Assert.Greater(rewards[0].Amount, 0);
        }

        [Test]
        public void CashOut_AddsTheRunsCurrenciesToTheWallet()
        {
            PlayWinningZones(29);
            Assert.AreSame(_super, _session.CurrentZone.Definition);
            int collectedCash = _session.Inventory.GetAmount(_cash);
            Assert.AreEqual(1, _session.Inventory.GetAmount(_unlock));

            IReadOnlyList<RewardStack> rewards = _session.CashOut();

            Assert.AreEqual(STARTING_CASH + collectedCash, _wallet.GetBalance(_cash));
            Assert.AreEqual(STARTING_GOLD, _wallet.GetBalance(_gold));
            Assert.IsFalse(_wallet.Holds(_unlock), "the unlock isn't a wallet currency");
            Assert.AreEqual(2, rewards.Count, "the summary still lists every reward");
        }

        [Test]
        public void CashOut_ThrowsWhileSpinning()
        {
            PlayWinningZones(4);
            Assert.AreSame(_safe, _session.CurrentZone.Definition, "a safe zone, so only the spin stops the cash-out");

            _picker.Next = REWARD_SLICE;
            _session.Spin();

            Assert.Throws<InvalidOperationException>(() => _session.CashOut());
        }

        [Test]
        public void Spin_ThrowsWhenNotReady()
        {
            _picker.Next = REWARD_SLICE;
            _session.Spin();

            Assert.Throws<InvalidOperationException>(() => _session.Spin());
        }

        [Test]
        public void SafeAndSuperWheels_HaveNoBomb()
        {
            PlayWinningZones(4);
            Assert.AreSame(_safe, _session.CurrentZone.Definition);
            AssertNoBomb(_session.CurrentZone.Wheel);

            PlayWinningZones(25);
            Assert.AreEqual(30, _session.CurrentZone.Index);
            Assert.AreSame(_super, _session.CurrentZone.Definition);
            AssertNoBomb(_session.CurrentZone.Wheel);
        }

        [Test]
        public void ReachingSuperZone_WaitsForUnlockToBeClaimed()
        {
            PlayWinningZones(28);
            SpinAndResolve(REWARD_SLICE);
            _session.AdvanceZone();

            Assert.AreEqual(30, _session.CurrentZone.Index);
            Assert.AreSame(_unlock, _session.CurrentZone.Unlock);
            Assert.AreEqual(SessionState.Unlocking, _session.State);
            Assert.IsFalse(_session.CanSpin, "can't spin before claiming");
            Assert.IsFalse(_session.CanLeave, "can't leave before claiming");
        }

        [Test]
        public void ClaimUnlock_AddsRewardAndReadiesZone()
        {
            PlayWinningZones(28);
            SpinAndResolve(REWARD_SLICE);
            _session.AdvanceZone();

            RewardDefinition claimed = _session.ClaimUnlock();

            Assert.AreSame(_unlock, claimed);
            Assert.AreEqual(1, _session.Inventory.GetAmount(_unlock));
            Assert.AreEqual(SessionState.Ready, _session.State);
            Assert.IsTrue(_session.CanSpin);
        }

        [Test]
        public void ClaimUnlock_ThrowsWithNothingToUnlock()
        {
            Assert.IsFalse(_session.CurrentZone.HasUnlock);
            Assert.Throws<InvalidOperationException>(() => _session.ClaimUnlock());
        }

        [Test]
        public void ClaimedUnlock_IsLostWhenABustedRunRestarts()
        {
            PlayWinningZones(30);
            Assert.AreEqual(31, _session.CurrentZone.Index);
            Assert.AreEqual(1, _session.Inventory.GetAmount(_unlock));

            SpinAndResolve(BOMB_SLICE);
            Assert.AreEqual(1, _session.Inventory.GetAmount(_unlock), "still at stake while the player decides");

            _session.Restart();
            Assert.AreEqual(0, _session.Inventory.GetAmount(_unlock));
        }

        [Test]
        public void Rewards_GrowWithZone()
        {
            int zoneOneAmount = _session.CurrentZone.Wheel.GetSlice(REWARD_SLICE).Amount;
            PlayWinningZones(1);
            int zoneTwoAmount = _session.CurrentZone.Wheel.GetSlice(REWARD_SLICE).Amount;

            Assert.Greater(zoneTwoAmount, zoneOneAmount);
        }

        [Test]
        public void Restart_ResetsZoneAndRewards()
        {
            PlayWinningZones(2);
            SpinAndResolve(BOMB_SLICE);

            _session.Restart();

            Assert.AreEqual(1, _session.CurrentZone.Index);
            Assert.AreEqual(SessionState.Ready, _session.State);
            Assert.AreEqual(0, _session.Inventory.Count);
        }

        [Test]
        public void Restart_GivesTheNextRunEveryContinueAgain()
        {
            SpinAndResolve(BOMB_SLICE);
            _session.Continue();
            SpinAndResolve(BOMB_SLICE);

            _session.Restart();

            Assert.AreEqual(0, _session.ContinuesUsed);
            Assert.AreEqual(MAX_CONTINUES, _session.ContinuesLeft);
            Assert.AreEqual(CONTINUE_PRICES[0], _session.ContinuePrice);
        }

        [Test]
        public void StateChanged_IsRaisedForEveryTransition()
        {
            var states = new List<SessionState>();
            _session.StateChanged += states.Add;

            SpinAndResolve(REWARD_SLICE);
            _session.AdvanceZone();

            CollectionAssert.AreEqual(
                new[] { SessionState.Spinning, SessionState.Collecting, SessionState.Ready }, states);
        }

        #endregion

        #region Private Methods

        private GameSession CreateSession(ContinueRules continueRules)
        {
            return CreateSession(continueRules, _zones.RewardSlice(_cash, BASE_AMOUNT));
        }

        private GameSession CreateSession(ContinueRules continueRules, SliceData firstSlice)
        {
            return new GameSession(
                _rules, new TestWheelFactory(firstSlice, _zones.BombSlice(), _normal, _rules), _picker, _wallet, continueRules);
        }

        private void SpinAndResolve(int sliceIndex)
        {
            _picker.Next = sliceIndex;
            _session.Spin();
            _session.ResolveSpin();
        }

        /// <summary>Wins <paramref name="count"/> zones in a row, claiming any super zone unlock on the way.</summary>
        private void PlayWinningZones(int count)
        {
            for (int i = 0; i < count; i++)
            {
                SpinAndResolve(REWARD_SLICE);
                _session.AdvanceZone();
                if (_session.State == SessionState.Unlocking)
                {
                    _session.ClaimUnlock();
                }
            }
        }

        private static void AssertNoBomb(Wheel wheel)
        {
            foreach (WheelSlice slice in wheel.Slices)
            {
                Assert.IsFalse(slice.BustsRun);
            }
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Normal wheels are [first, bomb]; every other zone type's wheel is [first, first]. The slices are built by
        /// their kinds, as in the game, without needing wheel config assets.
        /// </summary>
        private sealed class TestWheelFactory : IWheelFactory
        {
            #region Fields

            private readonly SliceData _first;
            private readonly SliceData _bomb;
            private readonly ZoneDefinition _normal;
            private readonly ZoneRules _rules;

            #endregion

            #region Constructors

            public TestWheelFactory(SliceData first, SliceData bomb, ZoneDefinition normal, ZoneRules rules)
            {
                _first = first;
                _bomb = bomb;
                _normal = normal;
                _rules = rules;
            }

            #endregion

            #region Public Methods

            public Wheel Create(int zone, ZoneDefinition definition)
            {
                WheelSlice first = _first.Kind.CreateSlice(_first, zone, _rules);
                WheelSlice second = definition == _normal
                    ? _bomb.Kind.CreateSlice(_bomb, zone, _rules)
                    : first;
                return new Wheel(null, new[] { first, second });
            }

            #endregion
        }

        #endregion
    }
}
