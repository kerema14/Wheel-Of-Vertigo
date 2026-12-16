using System;
using System.Collections.Generic;
using WheelOfVertigo.Core.Data;

namespace WheelOfVertigo.Core.Domain
{
    /// <summary>
    /// The game's progression rules: which zone type each zone is, what reaching it unlocks, and how rewards
    /// grow. Zone types are data (<see cref="ZoneDefinition"/>), so adding one needs no change here.
    /// </summary>
    public sealed class ZoneRules
    {
        #region Constants

        public const int FIRST_ZONE = 1;

        #endregion

        #region Fields

        private readonly IReadOnlyList<ZoneDefinition> _zones;
        private readonly float _growthPerZone;

        #endregion

        #region Properties

        public ZoneDefinition DefaultZone { get; }

        /// <summary>The special zone types, in the order they claim zones.</summary>
        public IReadOnlyList<ZoneDefinition> SpecialZones { get { return _zones; } }

        #endregion

        #region Constructors

        /// <param name="zones">Special zone types. A zone takes the first one whose interval divides it.</param>
        /// <param name="defaultZone">The type of every zone that no special type claims.</param>
        public ZoneRules(IReadOnlyList<ZoneDefinition> zones, ZoneDefinition defaultZone, float growthPerZone)
        {
            _zones = zones ?? throw new ArgumentNullException(nameof(zones));
            // A zone type is a Unity object, so it's checked with Unity's bool operator; ?? would skip that check.
            DefaultZone = defaultZone ? defaultZone : throw new ArgumentNullException(nameof(defaultZone));

            if (growthPerZone < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(growthPerZone));
            }

            _growthPerZone = growthPerZone;
            CheckUnlocks(DefaultZone);

            for (int i = 0; i < _zones.Count; i++)
            {
                ZoneDefinition zone = _zones[i];
                if (!zone)
                {
                    throw new ArgumentException($"Zone type {i} is empty.", nameof(zones));
                }

                if (zone == DefaultZone)
                {
                    throw new ArgumentException($"{zone.name} is the default zone, so it can't also be a special zone.", nameof(zones));
                }

                if (zone.Interval < 2)
                {
                    throw new ArgumentException($"{zone.name} would claim every zone.", nameof(zones));
                }

                CheckUnlocks(zone);

                // If an earlier interval divides this one, every zone of this type is claimed first by the
                // earlier type and this one never appears. Ruling that out also keeps NextZoneOf finite.
                for (int j = 0; j < i; j++)
                {
                    if (zone.Interval % _zones[j].Interval == 0)
                    {
                        throw new ArgumentException($"Every {zone.name} zone would be a {_zones[j].name} zone.", nameof(zones));
                    }
                }
            }
        }

        #endregion

        #region Public Methods

        public ZoneDefinition GetZone(int zone)
        {
            foreach (ZoneDefinition definition in _zones)
            {
                if (zone % definition.Interval == 0)
                {
                    return definition;
                }
            }

            return DefaultZone;
        }

        /// <summary>1 for the first zone of its type, 2 for the second and so on.</summary>
        public int GetOrdinal(int zone)
        {
            ZoneDefinition definition = GetZone(zone);
            int step = definition == DefaultZone ? 1 : definition.Interval;
            int count = 0;

            for (int earlier = step; earlier <= zone; earlier += step)
            {
                if (GetZone(earlier) == definition)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>The reward guaranteed for reaching <paramref name="zone"/>, or null.</summary>
        public RewardDefinition GetUnlock(int zone)
        {
            IReadOnlyList<RewardDefinition> unlocks = GetZone(zone).Unlocks;
            if (unlocks.Count == 0)
            {
                return null;
            }

            return unlocks[(GetOrdinal(zone) - 1) % unlocks.Count];
        }

        /// <summary>The first zone at or after <paramref name="fromZone"/> of the given type.</summary>
        public int NextZoneOf(int fromZone, ZoneDefinition definition)
        {
            int zone = Math.Max(fromZone, FIRST_ZONE);
            int step = 1;

            if (definition != DefaultZone)
            {
                if (!Contains(definition))
                {
                    throw new ArgumentException($"{(definition ? definition.name : "null")} isn't one of the zone types.", nameof(definition));
                }

                step = definition.Interval;
                zone = (zone + step - 1) / step * step;
            }

            while (GetZone(zone) != definition)
            {
                zone += step;
            }

            return zone;
        }

        // The brief asks for "rewards that get better every zone": each zone adds the same share of the base amount.
        public int ScaleAmount(int baseAmount, int zone)
        {
            return (int)Math.Round(baseAmount * (1f + _growthPerZone * (zone - FIRST_ZONE)));
        }

        #endregion

        #region Private Methods

        // GetUnlock hands these entries out as rewards, so an empty one would reach the player as a null reward.
        private static void CheckUnlocks(ZoneDefinition zone)
        {
            for (int i = 0; i < zone.Unlocks.Count; i++)
            {
                if (!zone.Unlocks[i])
                {
                    throw new ArgumentException($"{zone.name}: unlock {i} is empty.");
                }
            }
        }

        private bool Contains(ZoneDefinition definition)
        {
            foreach (ZoneDefinition zone in _zones)
            {
                if (zone == definition)
                {
                    return true;
                }
            }

            return false;
        }

        #endregion
    }
}
