using System;
using NUnit.Framework;
using WheelOfVertigo.Core.Data;
using WheelOfVertigo.Core.Domain;

namespace WheelOfVertigo.Tests
{
    public class WalletTests
    {
        #region Constants

        private const int STARTING_GOLD = 500;
        private const int STARTING_CASH = 2000;

        #endregion

        #region Fields

        private TestZones _zones;
        private RewardDefinition _gold;
        private RewardDefinition _cash;
        private MemoryWalletStorage _storage;
        private Wallet _wallet;

        #endregion

        #region Public Methods

        [SetUp]
        public void SetUp()
        {
            _zones = new TestZones();
            _gold = _zones.CreateReward("gold");
            _cash = _zones.CreateReward("cash");
            _storage = new MemoryWalletStorage();
            _wallet = CreateWallet();
        }

        [TearDown]
        public void TearDown()
        {
            _zones.DestroyAll();
        }

        [Test]
        public void NewPlayer_StartsWithTheStartingBalances()
        {
            Assert.AreEqual(STARTING_GOLD, _wallet.GetBalance(_gold));
            Assert.AreEqual(STARTING_CASH, _wallet.GetBalance(_cash));
            CollectionAssert.AreEqual(new[] { _gold, _cash }, _wallet.Currencies, "the config's order, for the HUD");
        }

        [Test]
        public void SavedBalance_ReplacesTheStartingAmount()
        {
            _storage.Save(_gold, 42);

            Wallet wallet = CreateWallet();

            Assert.AreEqual(42, wallet.GetBalance(_gold));
            Assert.AreEqual(STARTING_CASH, wallet.GetBalance(_cash), "nothing saved for cash yet");
        }

        [Test]
        public void Changes_AreThereAtTheNextLaunch()
        {
            _wallet.Add(_gold, 100);
            _wallet.Spend(_cash, 500);

            Wallet nextLaunch = CreateWallet();

            Assert.AreEqual(STARTING_GOLD + 100, nextLaunch.GetBalance(_gold));
            Assert.AreEqual(STARTING_CASH - 500, nextLaunch.GetBalance(_cash));
        }

        [Test]
        public void CanAfford_IncludesTheWholeBalance()
        {
            Assert.IsTrue(_wallet.CanAfford(_gold, STARTING_GOLD));
            Assert.IsFalse(_wallet.CanAfford(_gold, STARTING_GOLD + 1));
        }

        [Test]
        public void Spend_ThrowsWhenTheBalanceIsTooLow()
        {
            Assert.Throws<InvalidOperationException>(() => _wallet.Spend(_gold, STARTING_GOLD + 1));
            Assert.AreEqual(STARTING_GOLD, _wallet.GetBalance(_gold), "a refused spend leaves the balance alone");
        }

        [TestCase(0)]
        [TestCase(-5)]
        public void AddAndSpend_RejectAnAmountBelowOne(int amount)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _wallet.Add(_gold, amount));
            Assert.Throws<ArgumentOutOfRangeException>(() => _wallet.Spend(_gold, amount));
            Assert.AreEqual(STARTING_GOLD, _wallet.GetBalance(_gold));
        }

        [Test]
        public void ACurrencyTheWalletDoesNotKeep_IsRejected()
        {
            RewardDefinition gem = _zones.CreateReward("gem");

            Assert.IsFalse(_wallet.Holds(gem));
            Assert.Throws<ArgumentException>(() => _wallet.GetBalance(gem));
            Assert.Throws<ArgumentException>(() => _wallet.Add(gem, 10));
        }

        [Test]
        public void Constructor_RejectsAnEmptyCurrency()
        {
            Assert.Throws<ArgumentException>(() => new Wallet(_storage, new[] { new StartingBalance(null, 10) }));
        }

        [Test]
        public void Constructor_RejectsACurrencyListedTwice()
        {
            var error = Assert.Throws<ArgumentException>(() => new Wallet(
                _storage,
                new[] { new StartingBalance(_gold, 1), new StartingBalance(_gold, 2) }));
            StringAssert.Contains(_gold.name, error.Message);
        }

        [Test]
        public void Constructor_RejectsANegativeStartingAmount()
        {
            Assert.Throws<ArgumentException>(() => new Wallet(_storage, new[] { new StartingBalance(_gold, -1) }));
        }

        #endregion

        #region Private Methods

        private Wallet CreateWallet()
        {
            return new Wallet(_storage, new[] { new StartingBalance(_gold, STARTING_GOLD), new StartingBalance(_cash, STARTING_CASH) });
        }

        #endregion
    }
}
