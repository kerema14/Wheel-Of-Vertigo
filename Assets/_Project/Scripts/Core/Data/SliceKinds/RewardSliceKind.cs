using System;
using UnityEngine;
using WheelOfVertigo.Core.Domain;
using WheelOfVertigo.Core.Utils;

namespace WheelOfVertigo.Core.Data
{
    /// <summary>Gives the slice's reward, at its base amount grown for the zone. The wheel shows the reward's icon and the amount.</summary>
    [CreateAssetMenu(menuName = "Wheel Of Vertigo/Slice Kinds/Reward", fileName = "slice_kind_reward")]
    public sealed class RewardSliceKind : SliceKind
    {
        #region Properties

        public override bool BustsRun { get { return false; } }

        #endregion

        #region Public Methods

        public override void Check(SliceData slice, string sliceName)
        {
            if (!slice.Reward)
            {
                throw new ArgumentException($"{sliceName} is a reward slice with no reward.");
            }

            if (slice.BaseAmount < 1)
            {
                throw new ArgumentException($"{sliceName} gives {slice.BaseAmount} {slice.Reward.name}; it must give at least 1.");
            }
        }

        public override WheelSlice CreateSlice(SliceData data, int zone, ZoneRules rules)
        {
            int amount = rules.ScaleAmount(data.BaseAmount, zone);
            return new WheelSlice(this, data.Reward, amount, data.Reward.Icon, AmountFormatter.FormatMultiplier(amount));
        }

        public override void Land(WheelSlice slice, ISpinLanding run)
        {
            run.WinReward(slice.Reward, slice.Amount);
        }

        #endregion
    }
}
