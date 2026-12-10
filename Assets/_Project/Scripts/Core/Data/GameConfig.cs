using System;
using UnityEngine;
using WheelOfVertigo.Core.Domain;

namespace WheelOfVertigo.Core.Data
{
    /// <summary>
    /// The single tuning asset for the game: the zone types, reward growth, the random seed,
    /// the wallet's currencies and what a continue costs.
    /// </summary>
    [CreateAssetMenu(menuName = "Wheel Of Vertigo/Game Config", fileName = "game_config")]
    public class GameConfig : ScriptableObject
    {
        #region Fields

        [Header("Zones")]
        [Tooltip("The type of every zone that none of the zone types below claims.")]
        [SerializeField] private ZoneDefinition _defaultZone;
        [Tooltip("A zone takes the first type in this list whose interval divides its number, so put the rarer types first.")]
        [SerializeField] private ZoneDefinition[] _zones = Array.Empty<ZoneDefinition>();
        [Tooltip("0.15 means slice amounts grow by 15% of their base amount every zone.")]
        [SerializeField, Min(0f)] private float _rewardGrowthPerZone = 0.15f;

        [Header("Randomness")]
        [Tooltip("0 picks a new seed every run. Any other value replays the same spins, which helps testing.")]
        [SerializeField] private int _seed;

        [Header("Wallet")]
        [Tooltip("The currencies the wallet keeps, and what a new player starts with. Cashing out adds the run's amounts of these currencies; other rewards aren't kept.")]
        [SerializeField] private StartingBalance[] _wallet = Array.Empty<StartingBalance>();

        [Header("Continue")]
        [Tooltip("What a continue after the bomb costs. It must be one of the wallet's currencies.")]
        [SerializeField] private RewardDefinition _continueCurrency;
        [Tooltip("The price of a run's 1st, 2nd, 3rd... continue. Once the list runs out, the last price repeats.")]
        [SerializeField] private int[] _continuePrices = { 100, 150, 250, 400, 600, 900, 1400 };
        [Tooltip("How many continues one run can buy. 0 turns continues off.")]
        [SerializeField, Min(0)] private int _maxContinuesPerRun = 10;

        #endregion

        #region Properties

        public int Seed { get { return _seed; } }

        #endregion

        #region Public Methods

        public ZoneRules CreateRules()
        {
            return new ZoneRules(_zones, _defaultZone, _rewardGrowthPerZone);
        }

        public Wallet CreateWallet(IWalletStorage storage)
        {
            return new Wallet(storage, _wallet);
        }

        public ContinueRules CreateContinueRules()
        {
            return new ContinueRules(_continueCurrency, _continuePrices, _maxContinuesPerRun);
        }

        #endregion
    }
}
