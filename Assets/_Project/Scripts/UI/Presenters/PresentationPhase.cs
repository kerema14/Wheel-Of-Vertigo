namespace WheelOfVertigo.UI.Presenters
{
    /// <summary>
    /// What the presenter is showing right now. The session's state says what the rules allow; the phase says whether
    /// the screen is ready for it. Each input is only accepted in the phase that waits for it, so a tap that arrives
    /// mid-animation, or from a popup that isn't up, is ignored.
    /// </summary>
    public enum PresentationPhase
    {
        Idle,            // nothing is playing: waiting for Spin, or Exit where the session allows leaving
        Spinning,        // the wheel turns to the slice the session picked
        PlayingBomb,     // the wheel shakes on the bomb
        BombPopup,       // waiting for Continue or Restart
        FlyingReward,    // a won or claimed reward flies into the rewards panel
        ChangingWheel,   // the wheel shrinks, swaps to the new zone type's wheel and pops back
        UnlockPopup,     // waiting for Claim
        ExitPopup,       // waiting for Leave or Stay
        CashOutPopup,    // waiting for Collect
        ClosingPopup     // a popup animates out; the next step starts once it is gone
    }
}
