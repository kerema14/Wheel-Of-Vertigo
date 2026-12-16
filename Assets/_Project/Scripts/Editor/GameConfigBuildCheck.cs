using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using WheelOfVertigo.Core.Data;
using WheelOfVertigo.Core.Domain;

namespace WheelOfVertigo.EditorTools
{
    /// <summary>
    /// Stops a build when a GameConfig breaks the game's rules, by running the same checks the game runs at startup.
    /// Without it, bad data would only show up as an exception on the player's device.
    /// </summary>
    public sealed class GameConfigBuildCheck : IPreprocessBuildWithReport
    {
        #region Properties

        public int callbackOrder { get { return 0; } }

        #endregion

        #region Public Methods

        public void OnPreprocessBuild(BuildReport report)
        {
            foreach (string guid in AssetDatabase.FindAssets($"t:{nameof(GameConfig)}"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var config = AssetDatabase.LoadAssetAtPath<GameConfig>(path);

                try
                {
                    // Builds what the game builds at startup. The wallet gets a throwaway storage, so the check
                    // never reads or writes saved balances.
                    ZoneRules rules = config.CreateRules();
                    _ = new GameSession(
                        rules,
                        new WheelFactory(rules),
                        new RandomSlicePicker(config.Seed),
                        config.CreateWallet(new MemoryWalletStorage()),
                        config.CreateContinueRules());
                }
                catch (ArgumentException e)
                {
                    throw new BuildFailedException($"{path}: {e.Message}");
                }
            }
        }

        #endregion
    }
}
