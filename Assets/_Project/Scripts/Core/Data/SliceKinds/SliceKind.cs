using UnityEngine;
using WheelOfVertigo.Core.Domain;

namespace WheelOfVertigo.Core.Data
{
    /// <summary>
    /// What a kind of slice is and does: how its data is checked, how it is built for a zone, how the wheel shows it
    /// and what landing on it does to the run. Each kind is an asset that the wheel configs' slices point to. The
    /// factory, the session and the wheel view ask the slice's kind instead of checking which kind it is, so a new kind
    /// is a new subclass and asset, with no change to them.
    /// </summary>
    public abstract class SliceKind : ScriptableObject
    {
        #region Properties

        /// <summary>
        /// Whether landing here busts the run. Special zones' wheels can't have such a slice, and the player can only
        /// leave from a wheel without one.
        /// </summary>
        public abstract bool BustsRun { get; }

        #endregion

        #region Public Methods

        /// <summary>Throws an ArgumentException when a slice of this kind is set up wrong.</summary>
        /// <param name="slice">The slice's data in its wheel config.</param>
        /// <param name="sliceName">Names the slice in the message, like "wheel_bronze: slice 3".</param>
        public virtual void Check(SliceData slice, string sliceName)
        {
        }

        /// <summary>Builds the slice for <paramref name="zone"/>, with everything the session and the wheel view need.</summary>
        public abstract WheelSlice CreateSlice(SliceData data, int zone, ZoneRules rules);

        public abstract void Land(WheelSlice slice, ISpinLanding run);

        #endregion
    }
}
