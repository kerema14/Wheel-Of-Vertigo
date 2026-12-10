using System;
using System.Collections.Generic;
using WheelOfVertigo.Core.Data;

namespace WheelOfVertigo.Core.Domain
{
    /// <summary>The wheel the player spins in one zone.</summary>
    public sealed class Wheel
    {
        #region Properties

        /// <summary>The asset the wheel was built from, kept for the view's sprites and title. Null in tests.</summary>
        public WheelConfig Config { get; }

        public IReadOnlyList<WheelSlice> Slices { get; }
        public int SliceCount { get { return Slices.Count; } }

        /// <summary>Whether a spin on this wheel can bust the run. The player may only leave from a wheel where none can.</summary>
        public bool CanBust { get; }

        #endregion

        #region Constructors

        public Wheel(WheelConfig config, IReadOnlyList<WheelSlice> slices)
        {
            if (slices == null || slices.Count == 0)
            {
                throw new ArgumentException("A wheel needs at least one slice.", nameof(slices));
            }

            Config = config;
            Slices = slices;
            CanBust = ContainsBust(slices);
        }

        #endregion

        #region Public Methods

        public WheelSlice GetSlice(int index)
        {
            return Slices[index];
        }

        #endregion

        #region Private Methods

        private static bool ContainsBust(IReadOnlyList<WheelSlice> slices)
        {
            foreach (WheelSlice slice in slices)
            {
                if (slice.BustsRun)
                {
                    return true;
                }
            }

            return false;
        }

        #endregion
    }
}
