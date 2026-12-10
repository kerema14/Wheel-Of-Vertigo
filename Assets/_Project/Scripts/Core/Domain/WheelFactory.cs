using System;
using System.Collections.Generic;
using WheelOfVertigo.Core.Data;

namespace WheelOfVertigo.Core.Domain
{
    /// <summary>Builds the wheel for a zone. Tests supply their own wheels without any assets.</summary>
    public interface IWheelFactory
    {
        Wheel Create(int zone, ZoneDefinition definition);
    }

    /// <summary>Builds a zone's wheel from its zone type's wheel config, with amounts grown for the zone.</summary>
    public sealed class WheelFactory : IWheelFactory
    {
        #region Fields

        private readonly ZoneRules _rules;

        #endregion

        #region Constructors

        /// <summary>Checks every zone type's wheel against the wheel rules, so bad data fails at startup rather than in the zone that uses it.</summary>
        /// <exception cref="ArgumentException">A wheel breaks a rule. The message names the asset.</exception>
        public WheelFactory(ZoneRules rules)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));

            // The default zone is the risk the player walks through; the special zones are the rewards for getting
            // that far, so their spins must be safe.
            CheckWheel(rules.DefaultZone, requiredBusts: 1);
            foreach (ZoneDefinition zone in rules.SpecialZones)
            {
                CheckWheel(zone, requiredBusts: 0);
            }
        }

        #endregion

        #region Public Methods

        public Wheel Create(int zone, ZoneDefinition definition)
        {
            WheelConfig wheelConfig = definition.Wheel;
            var slices = new List<WheelSlice>(wheelConfig.Slices.Count);

            foreach (SliceData data in wheelConfig.Slices)
            {
                slices.Add(data.Kind.CreateSlice(data, zone, _rules));
            }

            return new Wheel(wheelConfig, slices);
        }

        #endregion

        #region Private Methods

        /// <param name="requiredBusts">How many slices must bust the run: the default zone's bomb, or none.</param>
        private static void CheckWheel(ZoneDefinition zone, int requiredBusts)
        {
            WheelConfig wheel = zone.Wheel;
            if (!wheel)
            {
                throw new ArgumentException($"{zone.name} has no wheel.");
            }

            if (wheel.Slices.Count != WheelConfig.SLICE_COUNT)
            {
                throw new ArgumentException($"{wheel.name} has {wheel.Slices.Count} slices, but the wheel art has {WheelConfig.SLICE_COUNT}.");
            }

            int busts = 0;
            for (int i = 0; i < wheel.Slices.Count; i++)
            {
                SliceData slice = wheel.Slices[i];
                if (!slice.Kind)
                {
                    throw new ArgumentException($"{wheel.name}: slice {i} has no kind.");
                }

                slice.Kind.Check(slice, $"{wheel.name}: slice {i}");
                if (slice.Kind.BustsRun)
                {
                    busts++;
                }
            }

            if (busts != requiredBusts)
            {
                throw new ArgumentException(
                    $"{wheel.name} has {busts} slice(s) that bust the run, but {zone.name}'s wheel needs exactly {requiredBusts}.");
            }
        }

        #endregion
    }
}
