using UnityEngine;
using WheelOfVertigo.Core.Data;

namespace WheelOfVertigo.Core.Domain
{
    /// <summary>A slice of the wheel for one zone, built by its kind with the amount already grown for that zone.</summary>
    public sealed class WheelSlice
    {
        #region Properties

        public SliceKind Kind { get; }
        public RewardDefinition Reward { get; }   // null when the kind gives no reward, like the bomb
        public int Amount { get; }                // 0 when the kind gives nothing
        public Sprite Icon { get; }
        public string Label { get; }              // empty shows the icon alone
        public bool BustsRun { get { return Kind.BustsRun; } }

        #endregion

        #region Constructors

        public WheelSlice(SliceKind kind, RewardDefinition reward, int amount, Sprite icon, string label)
        {
            Kind = kind;
            Reward = reward;
            Amount = amount;
            Icon = icon;
            Label = label;
        }

        #endregion

        #region Public Methods

        /// <summary>Lets the slice's kind decide what landing here does to the run.</summary>
        public void Land(ISpinLanding run)
        {
            Kind.Land(this, run);
        }

        #endregion
    }
}
