using System;
using NUnit.Framework;
using UnityEditor;
using WheelOfVertigo.Core.Data;
using WheelOfVertigo.Core.Domain;

namespace WheelOfVertigo.Tests
{
    public class WheelFactoryTests
    {
        private const int BaseAmount = 100;

        private TestZones _zones;
        private RewardDefinition _cash;

        [SetUp]
        public void SetUp()
        {
            _zones = new TestZones();
            _cash = _zones.CreateReward("cash");
        }

        [TearDown]
        public void TearDown() => _zones.DestroyAll();

        [Test]
        public void Constructor_AcceptsOneBombOnTheDefaultWheelAndNoneOnSpecialWheels()
        {
            Assert.DoesNotThrow(() => new WheelFactory(CreateRules(Slices(bombs: 1), Slices(bombs: 0))));
        }

        [TestCase(0)]
        [TestCase(2)]
        public void Constructor_RejectsADefaultWheelWithoutExactlyOneBomb(int bombs)
        {
            ZoneRules rules = CreateRules(Slices(bombs), Slices(bombs: 0));

            AssertRejects("normal_wheel", () => new WheelFactory(rules));
        }

        [Test]
        public void Constructor_RejectsABombOnASpecialWheel()
        {
            ZoneRules rules = CreateRules(Slices(bombs: 1), Slices(bombs: 1));

            AssertRejects("safe_wheel", () => new WheelFactory(rules));
        }

        [TestCase(WheelConfig.SliceCount - 1)]
        [TestCase(WheelConfig.SliceCount + 1)]
        public void Constructor_RejectsAWheelThatDoesNotMatchTheArt(int sliceCount)
        {
            ZoneRules rules = CreateRules(Slices(bombs: 1), Slices(bombs: 0, sliceCount));

            AssertRejects("safe_wheel", () => new WheelFactory(rules));
        }

        [Test]
        public void Constructor_RejectsARewardSliceWithoutAReward()
        {
            SliceData[] slices = Slices(bombs: 0);
            slices[3] = new SliceData(SliceType.Reward, null, BaseAmount);
            ZoneRules rules = CreateRules(Slices(bombs: 1), slices);

            AssertRejects("safe_wheel", () => new WheelFactory(rules));
        }

        [Test]
        public void Constructor_RejectsARewardSliceThatGivesNothing()
        {
            SliceData[] slices = Slices(bombs: 0);
            slices[3] = new SliceData(SliceType.Reward, _cash, 0);
            ZoneRules rules = CreateRules(Slices(bombs: 1), slices);

            AssertRejects("safe_wheel", () => new WheelFactory(rules));
        }

        [Test]
        public void Constructor_RejectsAZoneTypeWithoutAWheel()
        {
            ZoneDefinition normal = _zones.Create("normal", 2, _zones.CreateWheel("normal_wheel", Slices(bombs: 1)));
            ZoneDefinition safe = _zones.Create("safe", 5);
            var rules = new ZoneRules(new[] { safe }, normal, 0.1f);

            AssertRejects("safe", () => new WheelFactory(rules));
        }

        [Test]
        public void Create_GrowsRewardAmountsWithTheZoneAndGivesBombsNone()
        {
            ZoneRules rules = CreateRules(Slices(bombs: 1), Slices(bombs: 0));

            Wheel wheel = new WheelFactory(rules).Create(11, rules.DefaultZone);

            Assert.IsTrue(wheel.Slices[0].IsBomb);
            Assert.AreEqual(0, wheel.Slices[0].Amount);
            Assert.AreSame(_cash, wheel.Slices[1].Reward);
            Assert.AreEqual(200, wheel.Slices[1].Amount, "10 zones of 10% growth double the base amount");
        }

        [Test]
        public void ShippedConfig_PassesEveryRule()
        {
            string[] guids = AssetDatabase.FindAssets($"t:{nameof(GameConfig)}");
            Assert.IsNotEmpty(guids, "no GameConfig asset found");

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var config = AssetDatabase.LoadAssetAtPath<GameConfig>(path);

                Assert.DoesNotThrow(() => new WheelFactory(config.CreateRules()), path);
            }
        }

        /// <summary>A normal zone every 2nd zone and a safe zone every 5th, each with its own wheel.</summary>
        private ZoneRules CreateRules(SliceData[] normalSlices, SliceData[] safeSlices)
        {
            ZoneDefinition normal = _zones.Create("normal", 2, _zones.CreateWheel("normal_wheel", normalSlices));
            ZoneDefinition safe = _zones.Create("safe", 5, _zones.CreateWheel("safe_wheel", safeSlices));
            return new ZoneRules(new[] { safe }, normal, 0.1f);
        }

        /// <summary><paramref name="count"/> slices: <paramref name="bombs"/> bombs first, then cash rewards.</summary>
        private SliceData[] Slices(int bombs, int count = WheelConfig.SliceCount)
        {
            var slices = new SliceData[count];
            for (int i = 0; i < count; i++)
                slices[i] = i < bombs
                    ? new SliceData(SliceType.Bomb, null, 0)
                    : new SliceData(SliceType.Reward, _cash, BaseAmount);
            return slices;
        }

        private static void AssertRejects(string assetName, TestDelegate create)
        {
            var error = Assert.Throws<ArgumentException>(create);
            StringAssert.Contains(assetName, error.Message, "the error should name the asset to fix");
        }
    }
}
