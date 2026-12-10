namespace WheelOfVertigo.UI.Presenters
{
    /// <summary>The cards that tell the player where the next zone of each special type is, and what it unlocks.</summary>
    public interface IZoneInfoView
    {
        void Show(int currentZone);
    }
}
