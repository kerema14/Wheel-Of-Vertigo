using UnityEngine;
using WheelOfVertigo.Core.Domain;

namespace WheelOfVertigo.Core.Data
{
    /// <summary>Busts the run. It gives nothing, so the wheel shows its icon without an amount.</summary>
    [CreateAssetMenu(menuName = "Wheel Of Vertigo/Slice Kinds/Bomb", fileName = "slice_kind_bomb")]
    public sealed class BombSliceKind : SliceKind
    {
        #region Fields

        [SerializeField] private Sprite _icon;

        #endregion

        #region Properties

        public override bool BustsRun { get { return true; } }

        #endregion

        #region Public Methods

        public override WheelSlice CreateSlice(SliceData data, int zone, ZoneRules rules)
        {
            return new WheelSlice(this, null, 0, _icon, string.Empty);
        }

        public override void Land(WheelSlice slice, ISpinLanding run)
        {
            run.Bust();
        }

        #endregion
    }
}
