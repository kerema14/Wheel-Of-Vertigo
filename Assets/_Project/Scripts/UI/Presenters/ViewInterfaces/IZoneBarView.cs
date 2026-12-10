namespace WheelOfVertigo.UI.Presenters
{
    /// <summary>The numbered strip at the top, centred on the current zone.</summary>
    public interface IZoneBarView
    {
        /// <param name="animate">Slide to the zone, when it is the next one; otherwise the bar jumps there.</param>
        void ShowZone(int zone, bool animate);
    }
}
