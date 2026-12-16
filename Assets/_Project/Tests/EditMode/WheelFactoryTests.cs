using System;
using NUnit.Framework;
using UnityEngine;
using WheelOfVertigo.Core.Data;
using WheelOfVertigo.Core.Domain;

namespace WheelOfVertigo.Tests
{
    public class WheelFactoryTests
    {
        #region Constants

        private const int BASE_AMOUNT = 100;

        #endregion

        #region Fields

        private TestZones _zones;
        private RewardDefinition _cash;

        #endregion

        #region Public Methods

        [SetUp]
        public void SetUp()
        {
            _zones = new TestZones();
            _cash = _zones.CreateReward("cash");
        }

        [TearDown]
        public void TearDown()
        {
            _zones.DestroyAll();
        }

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

        [TestCase(WheelConfig.SLICE_COUNT - 1)]
        [TestCase(WheelConfig.SLICE_COUNT + 1)]
        public void Constructor_RejectsAWheelThatDoesNotMatchTheArt(int sliceCount)
        {
            ZoneRules rules = CreateRules(Slices(bombs: 1), Slices(bombs: 0, sliceCount));

            AssertRejects("safe_wheel", () => new WheelFactory(rules));
        }

        [Test]
        public void Constructor_RejectsARewardSliceWithoutAReward()
        {
            SliceData[] slices = Slices(bombs: 0);
            slices[3] = _zones.RewardSlice(null, BASE_AMOUNT);
            ZoneRules rules = CreateRules(Slices(bombs: 1), slices);

            AssertRejects("safe_wheel", () => new WheelFactory(rules));
        }

        [Test]
        public void Constructor_RejectsARewardSliceThatGivesNothing()
        {
            SliceData[] slices = Slices(bombs: 0);
            slices[3] = _zones.RewardSlice(_cash, 0);
            ZoneRules rules = CreateRules(Slices(bombs: 1), slices);

            AssertRejects("safe_wheel", () => new WheelFactory(rules));
        }

        [Test]
        public void Constructor_RejectsASliceWithoutAKind()
        {
            SliceData[] slices = Slices(bombs: 0);
            slices[3] = new SliceData(null, _cash, BASE_AMOUNT);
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

            Assert.IsTrue(wheel.Slices[0].BustsRun);
            Assert.AreEqual(0, wheel.Slices[0].Amount);
            Assert.IsFalse(wheel.Slices[1].BustsRun);
            Assert.AreSame(_cash, wheel.Slices[1].Reward);
            Assert.AreEqual(200, wheel.Slices[1].Amount, "10 zones of 10% growth double the base amount");
        }

        [Test]
        public void Create_LetsEachKindChooseHowItsSliceLooks()
        {
            Sprite cashIcon = _zones.CreateSprite("cash_icon");
            Sprite bombIcon = _zones.CreateSprite("bomb_icon");
            RewardDefinition cash = _zones.CreateReward("cash_with_icon", cashIcon);
            SliceData[] normal = Slices(bombs: 1);
            normal[0] = new SliceData(_zones.CreateBombKind(bombIcon), null, 1);
            normal[1] = _zones.RewardSlice(cash, 1500);
            ZoneRules rules = CreateRules(normal, Slices(bombs: 0));

            Wheel wheel = new WheelFactory(rules).Create(1, rules.DefaultZone);

            Assert.AreSame(bombIcon, wheel.Slices[0].Icon);
            Assert.AreEqual(string.Empty, wheel.Slices[0].Label, "the bomb shows its icon alone");
            Assert.AreSame(cashIcon, wheel.Slices[1].Icon);
            Assert.AreEqual("x1.5K", wheel.Slices[1].Label);
        }

        #endregion

        #region Private Methods

        /// <summary>A normal zone every 2nd zone and a safe zone every 5th, each with its own wheel.</summary>
        private ZoneRules CreateRules(SliceData[] normalSlices, SliceData[] safeSlices)
        {
            ZoneDefinition normal = _zones.Create("normal", 2, _zones.CreateWheel("normal_wheel", normalSlices));
            ZoneDefinition safe = _zones.Create("safe", 5, _zones.CreateWheel("safe_wheel", safeSlices));
            return new ZoneRules(new[] { safe }, normal, 0.1f);
        }

        /// <summary><paramref name="count"/> slices: <paramref name="bombs"/> bombs first, then cash rewards.</summary>
        private SliceData[] Slices(int bombs, int count = WheelConfig.SLICE_COUNT)
        {
            var slices = new SliceData[count];
            for (int i = 0; i < count; i++)
            {
                slices[i] = i < bombs ? _zones.BombSlice() : _zones.RewardSlice(_cash, BASE_AMOUNT);
            }

            return slices;
        }

        private static void AssertRejects(string assetName, TestDelegate create)
        {
            var error = Assert.Throws<ArgumentException>(create);
            StringAssert.Contains(assetName, error.Message, "the error should name the asset to fix");
        }

        #endregion
    }
}
