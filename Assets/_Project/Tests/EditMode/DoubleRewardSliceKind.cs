using WheelOfVertigo.Core.Data;
using WheelOfVertigo.Core.Domain;

namespace WheelOfVertigo.Tests
{
    /// <summary>
    /// A kind of slice the game doesn't have: it gives twice its reward. The tests use it to show that a new kind works
    /// without any change to the session.
    /// </summary>
    internal sealed class DoubleRewardSliceKind : SliceKind
    {
        #region Properties

        public override bool BustsRun { get { return false; } }

        #endregion

        #region Public Methods

        public override WheelSlice CreateSlice(SliceData data, int zone, ZoneRules rules)
        {
            return new WheelSlice(this, data.Reward, data.BaseAmount, data.Reward.Icon, "x2");
        }

        public override void Land(WheelSlice slice, ISpinLanding run)
        {
            run.WinReward(slice.Reward, slice.Amount * 2);
        }

        #endregion
    }
}
