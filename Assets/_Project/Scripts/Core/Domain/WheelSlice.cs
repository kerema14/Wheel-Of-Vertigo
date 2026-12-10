using UnityEngine;
using WheelOfVertigo.Core.Data;

namespace WheelOfVertigo.Core.Domain
{
    /// <summary>A slice of the wheel for one zone, built by its kind with the amount already grown for that zone.</summary>
    public sealed class WheelSlice
    {
        public SliceKind Kind { get; }
        public RewardDefinition Reward { get; }   // null when the kind gives no reward, like the bomb
        public int Amount { get; }                // 0 when the kind gives nothing
        public Sprite Icon { get; }               // what the wheel shows on the slice
        public string Label { get; }              // the text under the icon; empty shows the icon alone
        public bool BustsRun => Kind.BustsRun;

        public WheelSlice(SliceKind kind, RewardDefinition reward, int amount, Sprite icon, string label)
        {
            Kind = kind;
            Reward = reward;
            Amount = amount;
            Icon = icon;
            Label = label;
        }

        /// <summary>Lets the slice's kind decide what landing here does to the run.</summary>
        public void Land(ISpinLanding run) => Kind.Land(this, run);
    }
}
