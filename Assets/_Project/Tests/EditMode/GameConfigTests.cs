using NUnit.Framework;
using UnityEditor;
using WheelOfVertigo.Core.Data;
using WheelOfVertigo.Core.Domain;

namespace WheelOfVertigo.Tests
{
    public class GameConfigTests
    {
        #region Public Methods

        [Test]
        public void ShippedConfig_PassesEveryRule()
        {
            string[] guids = AssetDatabase.FindAssets($"t:{nameof(GameConfig)}");
            Assert.IsNotEmpty(guids, "no GameConfig asset found");

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var config = AssetDatabase.LoadAssetAtPath<GameConfig>(path);

                Assert.DoesNotThrow(() => StartGame(config), path);
            }
        }

        #endregion

        #region Private Methods

        // What GameInstaller builds at startup, with a storage that leaves saved balances alone.
        private static GameSession StartGame(GameConfig config)
        {
            ZoneRules rules = config.CreateRules();
            return new GameSession(
                rules,
                new WheelFactory(rules),
                new RandomSlicePicker(config.Seed),
                config.CreateWallet(new MemoryWalletStorage()),
                config.CreateContinueRules());
        }

        #endregion
    }
}
