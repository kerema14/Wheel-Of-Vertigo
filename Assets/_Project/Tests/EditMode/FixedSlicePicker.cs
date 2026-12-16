using WheelOfVertigo.Core.Domain;

namespace WheelOfVertigo.Tests
{
    /// <summary>Lands every spin on the slice the test chose.</summary>
    internal sealed class FixedSlicePicker : ISlicePicker
    {
        #region Properties

        public int Next { get; set; }

        #endregion

        #region Public Methods

        public int Pick(Wheel wheel)
        {
            return Next;
        }

        #endregion
    }
}
