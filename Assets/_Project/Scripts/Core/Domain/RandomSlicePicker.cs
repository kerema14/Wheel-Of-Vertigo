using System;

namespace WheelOfVertigo.Core.Domain
{
    /// <summary>Picks the slice a spin lands on. Swapped for a fixed picker in tests.</summary>
    public interface ISlicePicker
    {
        int Pick(Wheel wheel);
    }

    /// <summary>Every slice is equally likely. A seed makes a run repeatable.</summary>
    public sealed class RandomSlicePicker : ISlicePicker
    {
        #region Fields

        private readonly Random _random;

        #endregion

        #region Constructors

        public RandomSlicePicker(int seed)
        {
            _random = seed == 0 ? new Random() : new Random(seed);
        }

        #endregion

        #region Public Methods

        public int Pick(Wheel wheel)
        {
            return _random.Next(wheel.SliceCount);
        }

        #endregion
    }
}
