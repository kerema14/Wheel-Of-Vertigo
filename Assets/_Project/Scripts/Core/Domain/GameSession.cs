using System;
using System.Collections.Generic;
using WheelOfVertigo.Core.Data;

namespace WheelOfVertigo.Core.Domain
{
    public enum SessionState
    {
        Ready,        // waiting for the player to spin, or to leave if the zone has no bomb
        Spinning,     // a slice has been picked and the wheel is turning
        Collecting,   // a reward was won; the zone advances once the reward animation is done
        Unlocking,    // reached a zone with a guaranteed reward, which is waiting to be claimed
        Busted,       // hit the bomb; the rewards are lost on restart unless the player pays to continue
        CashedOut     // left the run; its currencies are in the wallet
    }

    public readonly struct SpinResult
    {
        #region Properties

        public int SliceIndex { get; }
        public WheelSlice Slice { get; }

        #endregion

        #region Constructors

        public SpinResult(int sliceIndex, WheelSlice slice)
        {
            SliceIndex = sliceIndex;
            Slice = slice;
        }

        #endregion
    }

    /// <summary>
    /// One run of the game as a small state machine. It knows nothing about Unity or animation,
    /// so the presenter decides when each step happens and the rules stay unit-testable.
    /// </summary>
    public sealed class GameSession : ISpinLanding
    {
        #region Constants

        /// <summary>How many of the zone's guaranteed reward one claim adds to the run.</summary>
        public const int UNLOCK_AMOUNT = 1;

        #endregion

        #region Fields

        private readonly IWheelFactory _wheelFactory;
        private readonly ISlicePicker _picker;
        private SpinResult _pendingResult;

        #endregion

        #region Events

        public event Action<SessionState> StateChanged;

        #endregion

        #region Properties

        public ZoneRules Rules { get; }
        public ContinueRules ContinueRules { get; }
        public Wallet Wallet { get; }
        public RewardInventory Inventory { get; } = new RewardInventory();
        public Zone CurrentZone { get; private set; }
        public SessionState State { get; private set; }

        /// <summary>Continues bought in the current run. A restart sets it back to 0.</summary>
        public int ContinuesUsed { get; private set; }

        public bool CanSpin { get { return State == SessionState.Ready; } }

        // The brief allows leaving only in safe and super zones, so walking away can't be used to dodge the bomb.
        public bool CanLeave { get { return State == SessionState.Ready && !CurrentZone.Wheel.CanBust; } }

        public int ContinuesLeft { get { return ContinueRules.MaxPerRun - ContinuesUsed; } }
        public int ContinuePrice { get { return ContinueRules.GetPrice(ContinuesUsed); } }

        public bool CanContinue
        {
            get
            {
                return State == SessionState.Busted && ContinuesLeft > 0 && Wallet.CanAfford(ContinueRules.Currency, ContinuePrice);
            }
        }

        #endregion

        #region Constructors

        public GameSession(ZoneRules rules, IWheelFactory wheelFactory, ISlicePicker picker, Wallet wallet, ContinueRules continueRules)
        {
            Rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _wheelFactory = wheelFactory ?? throw new ArgumentNullException(nameof(wheelFactory));
            _picker = picker ?? throw new ArgumentNullException(nameof(picker));
            Wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            ContinueRules = continueRules ?? throw new ArgumentNullException(nameof(continueRules));

            if (!wallet.Holds(continueRules.Currency))
            {
                throw new ArgumentException(
                    $"Continues cost {continueRules.Currency.name}, which the wallet doesn't keep.", nameof(continueRules));
            }

            CurrentZone = CreateZone(ZoneRules.FIRST_ZONE);
            State = SessionState.Ready;
        }

        #endregion

        #region Public Methods

        /// <summary>Picks the slice the wheel will land on. The result is applied by <see cref="ResolveSpin"/>.</summary>
        public SpinResult Spin()
        {
            EnsureState(SessionState.Ready, nameof(Spin));

            int index = _picker.Pick(CurrentZone.Wheel);
            _pendingResult = new SpinResult(index, CurrentZone.Wheel.GetSlice(index));
            SetState(SessionState.Spinning);
            return _pendingResult;
        }

        /// <summary>
        /// Called when the wheel stops. The landed slice's kind decides what happens, through <see cref="ISpinLanding"/>:
        /// a reward moves the run to <see cref="SessionState.Collecting"/>, a bust to <see cref="SessionState.Busted"/>.
        /// A busted run keeps its rewards until the player continues or restarts.
        /// </summary>
        public SpinResult ResolveSpin()
        {
            EnsureState(SessionState.Spinning, nameof(ResolveSpin));

            _pendingResult.Slice.Land(this);
            return _pendingResult;
        }

        // Implemented explicitly, so they aren't part of the session's own API: only a landing slice calls them,
        // from ResolveSpin, and the state check stops any other caller.
        void ISpinLanding.WinReward(RewardDefinition reward, int amount)
        {
            EnsureState(SessionState.Spinning, nameof(ISpinLanding.WinReward));

            Inventory.Add(reward, amount);
            SetState(SessionState.Collecting);
        }

        void ISpinLanding.Bust()
        {
            EnsureState(SessionState.Spinning, nameof(ISpinLanding.Bust));

            SetState(SessionState.Busted);
        }

        /// <summary>
        /// Moves to the next zone once the won reward has been shown. A zone with a guaranteed reward
        /// waits in <see cref="SessionState.Unlocking"/> until <see cref="ClaimUnlock"/> is called.
        /// </summary>
        public Zone AdvanceZone()
        {
            EnsureState(SessionState.Collecting, nameof(AdvanceZone));

            CurrentZone = CreateZone(CurrentZone.Index + 1);
            SetState(CurrentZone.HasUnlock ? SessionState.Unlocking : SessionState.Ready);
            return CurrentZone;
        }

        /// <summary>Adds the current zone's guaranteed reward to the run. Like any reward, a later bomb puts it at stake.</summary>
        public RewardDefinition ClaimUnlock()
        {
            EnsureState(SessionState.Unlocking, nameof(ClaimUnlock));

            Inventory.Add(CurrentZone.Unlock, UNLOCK_AMOUNT);
            SetState(SessionState.Ready);
            return CurrentZone.Unlock;
        }

        /// <summary>
        /// Pays for a continue after the bomb: the run keeps its rewards and plays the same zone again.
        /// Only allowed when <see cref="CanContinue"/> is true.
        /// </summary>
        public void Continue()
        {
            if (!CanContinue)
            {
                throw new InvalidOperationException(
                    $"Can't continue while {State}, with {ContinuesUsed} of {ContinueRules.MaxPerRun} continues used " +
                    $"and {Wallet.GetBalance(ContinueRules.Currency)} {ContinueRules.Currency.name} for a price of {ContinuePrice}.");
            }

            Wallet.Spend(ContinueRules.Currency, ContinuePrice);
            ContinuesUsed++;
            SetState(SessionState.Ready);
        }

        /// <summary>
        /// Leaves the run and adds its currencies to the wallet. Only allowed when <see cref="CanLeave"/> is true.
        /// Returns every reward of the run, for the summary.
        /// </summary>
        public IReadOnlyList<RewardStack> CashOut()
        {
            if (!CanLeave)
            {
                throw new InvalidOperationException(
                    $"Can't leave at zone {CurrentZone.Index} while {State}: leaving needs an idle wheel without a bomb.");
            }

            IReadOnlyList<RewardStack> rewards = Inventory.Snapshot();
            foreach (RewardStack stack in rewards)
            {
                if (Wallet.Holds(stack.Reward))
                {
                    Wallet.Add(stack.Reward, stack.Amount);
                }
            }

            SetState(SessionState.CashedOut);
            return rewards;
        }

        /// <summary>Starts a new run from zone 1. The run's rewards are dropped; the wallet keeps its balances.</summary>
        public void Restart()
        {
            Inventory.Clear();
            ContinuesUsed = 0;
            CurrentZone = CreateZone(ZoneRules.FIRST_ZONE);
            SetState(SessionState.Ready);
        }

        #endregion

        #region Private Methods

        private Zone CreateZone(int index)
        {
            ZoneDefinition definition = Rules.GetZone(index);
            return new Zone(index, definition, _wheelFactory.Create(index, definition), Rules.GetUnlock(index));
        }

        private void EnsureState(SessionState expected, string action)
        {
            if (State != expected)
            {
                throw new InvalidOperationException($"{action} needs the session to be {expected}, but it is {State}.");
            }
        }

        private void SetState(SessionState state)
        {
            State = state;
            StateChanged?.Invoke(state);
        }

        #endregion
    }
}
