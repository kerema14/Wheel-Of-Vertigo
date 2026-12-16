#if UNITY_EDITOR || DEVELOPMENT_BUILD
using WheelOfVertigo.Core.Domain;
using WheelOfVertigo.UI.Cheats;

namespace WheelOfVertigo.UI.Installers
{
    /// <summary>Builds the session with a picker the cheat menu can steer, and adds the menu. This file only exists in the Editor and development builds.</summary>
    public sealed partial class GameInstaller
    {
        #region Fields

        private CheatSlicePicker _cheatPicker;

        #endregion

        #region Private Methods

        partial void WrapPickerForCheats(ref ISlicePicker picker)
        {
            _cheatPicker = new CheatSlicePicker(picker);
            picker = _cheatPicker;
        }

        partial void AddCheatMenu()
        {
            gameObject.AddComponent<CheatMenu>().Initialize(_presenter, _cheatPicker);
        }

        #endregion
    }
}
#endif
