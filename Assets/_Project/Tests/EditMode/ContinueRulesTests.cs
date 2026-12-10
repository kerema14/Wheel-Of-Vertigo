using System;
using NUnit.Framework;
using WheelOfVertigo.Core.Data;
using WheelOfVertigo.Core.Domain;

namespace WheelOfVertigo.Tests
{
    public class ContinueRulesTests
    {
        #region Fields

        private TestZones _zones;
        private RewardDefinition _gold;

        #endregion

        #region Public Methods

        [SetUp]
        public void SetUp()
        {
            _zones = new TestZones();
            _gold = _zones.CreateReward("gold");
        }

        [TearDown]
        public void TearDown()
        {
            _zones.DestroyAll();
        }

        [Test]
        public void GetPrice_FollowsTheListThenRepeatsTheLastPrice()
        {
            var rules = new ContinueRules(_gold, new[] { 100, 150, 250 }, 10);

            Assert.AreEqual(100, rules.GetPrice(0));
            Assert.AreEqual(150, rules.GetPrice(1));
            Assert.AreEqual(250, rules.GetPrice(2));
            Assert.AreEqual(250, rules.GetPrice(3));
            Assert.AreEqual(250, rules.GetPrice(1000));
        }

        [Test]
        public void Constructor_RejectsAMissingCurrency()
        {
            Assert.Throws<ArgumentException>(() => new ContinueRules(null, new[] { 100 }, 10));
        }

        [Test]
        public void Constructor_RejectsAnEmptyPriceList()
        {
            Assert.Throws<ArgumentException>(() => new ContinueRules(_gold, Array.Empty<int>(), 10));
        }

        [TestCase(0)]
        [TestCase(-100)]
        public void Constructor_RejectsAPriceBelowOne(int price)
        {
            Assert.Throws<ArgumentException>(() => new ContinueRules(_gold, new[] { 100, price }, 10));
        }

        [Test]
        public void Constructor_RejectsANegativeLimit()
        {
            Assert.Throws<ArgumentException>(() => new ContinueRules(_gold, new[] { 100 }, -1));
        }

        #endregion
    }
}
