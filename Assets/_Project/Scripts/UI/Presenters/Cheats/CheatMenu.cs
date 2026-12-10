#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;
using WheelOfVertigo.Core.Data;
using WheelOfVertigo.Core.Domain;
using WheelOfVertigo.UI.Presenters;

namespace WheelOfVertigo.UI.Cheats
{
    /// <summary>
    /// A cheat menu for testing: skip to a zone, choose where the next spin lands, fill the reward list,
    /// fill or empty the wallet and change the game speed. It is drawn with IMGUI so it stays out of the game's
    /// canvas, prefabs and atlases. GameInstaller adds it at runtime, and it only exists in the Editor and
    /// development builds. It sits in the presenter's assembly because it calls the presenter's internal cheats.
    /// </summary>
    public sealed class CheatMenu : MonoBehaviour
    {
        private const float ReferenceHeight = 1080f;   // the menu is laid out at 1080p and scaled to the screen
        private const float Margin = 24f;
        private const float PanelWidth = 460f;
        private const float PanelTop = 270f;           // below the zone info cards, over the wallet
        private static readonly float[] Speeds = { 0.25f, 1f, 3f };

        private GamePresenter _presenter;
        private CheatSlicePicker _picker;
        private bool _open;
        private string _zoneField = "30";
        private GUIStyle _button;
        private GUIStyle _selectedButton;
        private GUIStyle _sliceButton;
        private GUIStyle _selectedSliceButton;
        private GUIStyle _label;
        private GUIStyle _field;
        private GUIStyle _panel;
        private Texture2D _panelBackground;

        /// <param name="picker">The picker the presenter's session was built with.</param>
        public void Initialize(GamePresenter presenter, CheatSlicePicker picker)
        {
            _presenter = presenter;
            _picker = picker;
        }

        private void OnDestroy()
        {
            // Time.timeScale outlives Play mode in the Editor, so leave it the way the game expects.
            Time.timeScale = 1f;
            Destroy(_panelBackground);
        }

        private void OnGUI()
        {
            if (_presenter == null) return;
            CreateStyles();

            float scale = Screen.height / ReferenceHeight;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            // Keep clear of notches: IMGUI's y runs down from the top, the safe area's runs up from the bottom.
            Rect safe = Screen.safeArea;
            float right = safe.xMax / scale - Margin;
            float bottom = (Screen.height - safe.yMin) / scale - Margin;

            if (GUI.Button(new Rect(right - 200f, bottom - 64f, 200f, 64f), _open ? "CLOSE" : "CHEATS", _button))
                _open = !_open;
            if (!_open) return;

            GUILayout.BeginArea(new Rect(right - PanelWidth, PanelTop, PanelWidth, bottom - 64f - Margin - PanelTop), _panel);
            DrawPanel();
            GUILayout.EndArea();
        }

        private void DrawPanel()
        {
            GameSession session = _presenter.CheatSession;
            Zone zone = session.CurrentZone;
            GUILayout.Label($"Zone {zone.Index}  ·  {ShortName(zone.Definition, "zone_")}  ·  {session.State}", _label);

            GUI.enabled = _presenter.CheatCanAct;
            DrawSkip(session);
            DrawNextSpin(zone);

            GUILayout.Space(8f);
            if (GUILayout.Button("Add this wheel's rewards", _button))
                _presenter.CheatAddWheelRewards();
            DrawWallet();

            GUI.enabled = true;
            DrawSpeed();
        }

        private void DrawSkip(GameSession session)
        {
            GUILayout.Label("SKIP TO ZONE", _label);
            GUILayout.BeginHorizontal();
            _zoneField = GUILayout.TextField(_zoneField, 4, _field, GUILayout.Width(120f));
            if (GUILayout.Button("Go", _button) && int.TryParse(_zoneField, out int target))
                _presenter.CheatSkipTo(target, _picker);
            if (GUILayout.Button("+1", _button))
                _presenter.CheatSkipTo(session.CurrentZone.Index + 1, _picker);
            GUILayout.EndHorizontal();

            // One button per special zone type, so a new type (a Mega Zone, say) shows up here by itself.
            GUILayout.BeginHorizontal();
            foreach (ZoneDefinition special in session.Rules.SpecialZones)
            {
                int next = session.Rules.NextZoneOf(session.CurrentZone.Index + 1, special);
                if (GUILayout.Button($"{ShortName(special, "zone_")} {next}", _button))
                    _presenter.CheatSkipTo(next, _picker);
            }
            GUILayout.EndHorizontal();
        }

        private void DrawNextSpin(Zone zone)
        {
            GUILayout.Label("NEXT SPIN LANDS ON", _label);
            Wheel wheel = zone.Wheel;

            for (int i = 0; i < wheel.SliceCount; i += 2)
            {
                GUILayout.BeginHorizontal();
                DrawSliceButton(wheel, i);
                if (i + 1 < wheel.SliceCount) DrawSliceButton(wheel, i + 1);
                GUILayout.EndHorizontal();
            }
        }

        private void DrawSliceButton(Wheel wheel, int index)
        {
            WheelSlice slice = wheel.GetSlice(index);
            // A slice that gives nothing, like the bomb, is named after its kind's asset.
            string text = slice.Reward
                ? $"{slice.Reward.DisplayName} {slice.Label}"
                : ShortName(slice.Kind, "slice_kind_").ToUpperInvariant();
            bool selected = _picker.Forced == index;

            // Tapping the chosen slice again goes back to a random landing.
            if (GUILayout.Button(text, selected ? _selectedSliceButton : _sliceButton, GUILayout.Width(PanelWidth / 2f - 14f)))
                _picker.Forced = selected ? (int?)null : index;
        }

        private void DrawWallet()
        {
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Wallet +1K each", _button))
                _presenter.CheatAddToWallet(1000);
            if (GUILayout.Button("Empty wallet", _button))
                _presenter.CheatEmptyWallet();
            GUILayout.EndHorizontal();
        }

        private void DrawSpeed()
        {
            GUILayout.Label("GAME SPEED", _label);
            GUILayout.BeginHorizontal();
            foreach (float speed in Speeds)
            {
                bool selected = Mathf.Approximately(Time.timeScale, speed);
                if (GUILayout.Button($"{speed}x", selected ? _selectedButton : _button))
                    Time.timeScale = speed;
            }
            GUILayout.EndHorizontal();
        }

        // An asset's name without its type prefix: "zone_safe" → "safe".
        private static string ShortName(Object asset, string prefix) =>
            asset.name.StartsWith(prefix) ? asset.name.Substring(prefix.Length) : asset.name;

        private void CreateStyles()
        {
            if (_button != null) return;   // GUIStyle is a plain C# class, not a Unity object

            _button = new GUIStyle(GUI.skin.button) { fontSize = 22, fixedHeight = 48f, clipping = TextClipping.Clip };
            _selectedButton = new GUIStyle(_button) { fontStyle = FontStyle.Bold };
            _selectedButton.normal.textColor = _selectedButton.hover.textColor = new Color(1f, 0.78f, 0.22f);
            // Long reward names wrap onto a second line instead of being cut off.
            _sliceButton = new GUIStyle(_button) { fontSize = 17, wordWrap = true };
            _selectedSliceButton = new GUIStyle(_sliceButton) { fontStyle = FontStyle.Bold };
            _selectedSliceButton.normal.textColor = _selectedSliceButton.hover.textColor = _selectedButton.normal.textColor;
            _label = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, margin = new RectOffset(4, 4, 10, 2) };
            _field = new GUIStyle(GUI.skin.textField) { fontSize = 24, fixedHeight = 48f, alignment = TextAnchor.MiddleCenter };
            // The default box is see-through, and the panel covers the wallet, so it gets a solid background.
            _panelBackground = new Texture2D(1, 1);
            _panelBackground.SetPixel(0, 0, new Color(0.1f, 0.1f, 0.1f));
            _panelBackground.Apply();
            _panel = new GUIStyle(GUI.skin.box) { padding = new RectOffset(12, 12, 10, 12) };
            _panel.normal.background = _panelBackground;
        }
    }
}
#endif
