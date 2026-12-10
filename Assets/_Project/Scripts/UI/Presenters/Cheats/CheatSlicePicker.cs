#if UNITY_EDITOR || DEVELOPMENT_BUILD
using WheelOfVertigo.Core.Domain;

namespace WheelOfVertigo.UI.Cheats
{
    /// <summary>
    /// Picks like the picker it wraps, unless the cheat menu has chosen where the next spin lands.
    /// Public because GameInstaller, in the game's main assembly, builds the session with it.
    /// </summary>
    public sealed class CheatSlicePicker : ISlicePicker
    {
        #region Fields

        private readonly ISlicePicker _picker;

        #endregion

        #region Properties

        /// <summary>The slice the next spin lands on, or null to pick normally. Used up by that spin.</summary>
        public int? Forced { get; set; }

        #endregion

        #region Constructors

        public CheatSlicePicker(ISlicePicker picker)
        {
            _picker = picker;
        }

        #endregion

        #region Public Methods

        public int Pick(Wheel wheel)
        {
            if (Forced is int index && index < wheel.SliceCount)
            {
                Forced = null;
                return index;
            }

            Forced = null;
            return _picker.Pick(wheel);
        }

        #endregion
    }
}
#endif
