using WheelOfVertigo.Core.Domain;

namespace WheelOfVertigo.Tests
{
    /// <summary>Lands every spin on the slice the test chose.</summary>
    internal sealed class FixedSlicePicker : ISlicePicker
    {
        public int Next { get; set; }

        public int Pick(Wheel wheel) => Next;
    }
}
