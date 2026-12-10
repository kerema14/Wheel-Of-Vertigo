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

        /// <summary>Whether a spin on this wheel can end the run. The player may only leave from a wheel without one.</summary>
        public bool HasBomb { get; }

        public Wheel(WheelConfig config, IReadOnlyList<WheelSlice> slices)
        {
            if (slices == null || slices.Count == 0)
                throw new ArgumentException("A wheel needs at least one slice.", nameof(slices));

            Config = config;
            Slices = slices;
            HasBomb = ContainsBomb(slices);
        }

        public WheelSlice GetSlice(int index) => Slices[index];

        private static bool ContainsBomb(IReadOnlyList<WheelSlice> slices)
        {
            foreach (WheelSlice slice in slices)
                if (slice.IsBomb)
                    return true;

            return false;
        }
    }
}
