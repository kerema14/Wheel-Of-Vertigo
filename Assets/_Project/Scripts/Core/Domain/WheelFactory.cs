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
        private readonly ZoneRules _rules;

        /// <summary>Checks every zone type's wheel against the wheel rules, so bad data fails at startup rather than in the zone that uses it.</summary>
        /// <exception cref="ArgumentException">A wheel breaks a rule. The message names the asset.</exception>
        public WheelFactory(ZoneRules rules)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));

            // The default zone is the risk the player walks through; the special zones are the rewards for getting
            // that far, so their spins must be safe.
            CheckWheel(rules.DefaultZone, requiredBombs: 1);
            foreach (ZoneDefinition zone in rules.SpecialZones)
                CheckWheel(zone, requiredBombs: 0);
        }

        public Wheel Create(int zone, ZoneDefinition definition)
        {
            WheelConfig wheelConfig = definition.Wheel;
            var slices = new List<WheelSlice>(wheelConfig.Slices.Count);

            foreach (SliceData data in wheelConfig.Slices)
            {
                int amount = data.Type == SliceType.Bomb ? 0 : _rules.ScaleAmount(data.BaseAmount, zone);
                slices.Add(new WheelSlice(data.Type, data.Reward, amount));
            }

            return new Wheel(wheelConfig, slices);
        }

        private static void CheckWheel(ZoneDefinition zone, int requiredBombs)
        {
            WheelConfig wheel = zone.Wheel;
            if (wheel == null)
                throw new ArgumentException($"{zone.name} has no wheel.");

            if (wheel.Slices.Count != WheelConfig.SliceCount)
                throw new ArgumentException($"{wheel.name} has {wheel.Slices.Count} slices, but the wheel art has {WheelConfig.SliceCount}.");

            for (int i = 0; i < wheel.Slices.Count; i++)
            {
                SliceData slice = wheel.Slices[i];
                if (slice.Type != SliceType.Reward) continue;

                if (slice.Reward == null)
                    throw new ArgumentException($"{wheel.name}: slice {i} is a reward slice with no reward.");
                if (slice.BaseAmount < 1)
                    throw new ArgumentException($"{wheel.name}: slice {i} gives {slice.BaseAmount} {slice.Reward.name}; it must give at least 1.");
            }

            if (wheel.BombCount != requiredBombs)
                throw new ArgumentException($"{wheel.name} has {wheel.BombCount} bomb(s), but {zone.name}'s wheel needs exactly {requiredBombs}.");
        }
    }
}
