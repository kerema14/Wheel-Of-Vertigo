#if UNITY_EDITOR || DEVELOPMENT_BUILD
using WheelOfVertigo.Core.Data;
using WheelOfVertigo.Core.Domain;
using WheelOfVertigo.UI.Cheats;

namespace WheelOfVertigo.UI.Presenters
{
    /// <summary>
    /// What the cheat menu can do to a run. Every cheat goes through the session's and the wallet's normal API,
    /// so the rules still hold: skipping a zone wins it, a forced spin lands like any other spin, and wallet
    /// changes are saved like real ones. The members are internal: only the cheat menu, in this assembly, uses them.
    /// This file only exists in the Editor and development builds.
    /// </summary>
    public sealed partial class GamePresenter
    {
        #region Properties

        internal GameSession CheatSession { get { return _session; } }

        /// <summary>True when the wheel is idle and nothing is animating, the same moments the player could spin.</summary>
        internal bool CheatCanAct { get { return CanSpinNow; } }

        #endregion

        #region Internal Methods

        /// <summary>
        /// Wins every zone up to <paramref name="zone"/> instantly, claiming unlocks on the way. The target zone's
        /// own unlock, if it has one, is presented as usual.
        /// </summary>
        /// <param name="picker">The picker the session was built with, used to land each spin on a reward.</param>
        internal void CheatSkipTo(int zone, CheatSlicePicker picker)
        {
            if (!CheatCanAct || zone <= _session.CurrentZone.Index)
            {
                return;
            }

            int? forced = picker.Forced;
            while (_session.CurrentZone.Index < zone)
            {
                if (_session.State == SessionState.Unlocking)
                {
                    _session.ClaimUnlock();
                }

                picker.Forced = FirstSafeSlice(_session.CurrentZone.Wheel);
                _session.Spin();
                _session.ResolveSpin();
                _session.AdvanceZone();
            }

            picker.Forced = forced;

            ShowInventory();
            ShowZone(animate: false);   // ends with the target zone's unlock popup, or back to idle
        }

        /// <summary>Adds every reward on the current wheel, at its slice amount, to fill the reward list quickly.</summary>
        internal void CheatAddWheelRewards()
        {
            if (!CheatCanAct)
            {
                return;
            }

            foreach (WheelSlice slice in _session.CurrentZone.Wheel.Slices)
            {
                if (!slice.Reward)
                {
                    continue;   // a slice that gives nothing, like the bomb
                }

                int total = _session.Inventory.Add(slice.Reward, slice.Amount);
                _rewardPanelView.GetOrCreateEntry(slice.Reward).AnimateAmount(total);
            }
        }

        /// <summary>
        /// Adds <paramref name="amount"/> of every wallet currency, through the wallet like a cash-out does. Cheats only act
        /// while the wheel is idle, when the wallet is hidden; it shows the new balances the next time it appears.
        /// </summary>
        internal void CheatAddToWallet(int amount)
        {
            if (!CheatCanAct)
            {
                return;
            }

            foreach (RewardDefinition currency in _session.Wallet.Currencies)
            {
                _session.Wallet.Add(currency, amount);
            }
        }

        /// <summary>Spends every balance down to 0, to try the bomb popup when a continue is out of reach.</summary>
        internal void CheatEmptyWallet()
        {
            if (!CheatCanAct)
            {
                return;
            }

            foreach (RewardDefinition currency in _session.Wallet.Currencies)
            {
                int balance = _session.Wallet.GetBalance(currency);
                if (balance > 0)
                {
                    _session.Wallet.Spend(currency, balance);
                }
            }
        }

        #endregion

        #region Private Methods

        private void ShowInventory()
        {
            _rewardPanelView.Clear();
            foreach (RewardStack stack in _session.Inventory.Snapshot())
            {
                IRewardEntryView entry = _rewardPanelView.GetOrCreateEntry(stack.Reward);
                entry.Bind(stack.Reward.Icon, stack.Amount);
            }
        }

        private static int FirstSafeSlice(Wheel wheel)
        {
            for (int i = 0; i < wheel.SliceCount; i++)
            {
                if (!wheel.GetSlice(i).BustsRun)
                {
                    return i;
                }
            }

            return 0;
        }

        #endregion
    }
}
#endif
