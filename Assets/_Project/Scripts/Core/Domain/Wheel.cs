using System;
using System.Collections.Generic;
using WheelOfVertigo.Core.Data;

namespace WheelOfVertigo.Core.Domain
{
    /// <summary>The wheel the player spins in one zone.</summary>
    public sealed class Wheel
    {
        public WheelConfig Config { get; }   // the view still needs the sprites and title; null in tests
        public IReadOnlyList<WheelSlice> Slices { get; }
        public int SliceCount => Slices.Count;

        /// <summary>Whether a spin on this wheel can bust the run. The player may only leave from a wheel where none can.</summary>
        public bool CanBust { get; }

        public Wheel(WheelConfig config, IReadOnlyList<WheelSlice> slices)
        {
            if (slices == null || slices.Count == 0)
                throw new ArgumentException("A wheel needs at least one slice.", nameof(slices));

            Config = config;
            Slices = slices;
            CanBust = ContainsBust(slices);
        }

        public WheelSlice GetSlice(int index) => Slices[index];

        private static bool ContainsBust(IReadOnlyList<WheelSlice> slices)
        {
            foreach (WheelSlice slice in slices)
                if (slice.BustsRun)
                    return true;

            return false;
        }
    }
}
