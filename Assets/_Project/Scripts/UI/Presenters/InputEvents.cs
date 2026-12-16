namespace WheelOfVertigo.UI.Presenters
{
    // What the player asked for, published by the views on the EventBus and handled by GamePresenter.
    // They carry no data: the presenter reads everything it needs from the session.

    /// <summary>The wheel's spin button was tapped.</summary>
    public struct SpinRequestedEvent
    {
    }

    /// <summary>The rewards panel's exit button was tapped.</summary>
    public struct ExitRequestedEvent
    {
    }

    /// <summary>The exit popup's Leave button was tapped.</summary>
    public struct LeaveConfirmedEvent
    {
    }

    /// <summary>The exit popup's Stay button was tapped.</summary>
    public struct StayRequestedEvent
    {
    }

    /// <summary>The bomb popup's Continue button was tapped.</summary>
    public struct ContinueRequestedEvent
    {
    }

    /// <summary>The bomb popup's Restart button was tapped.</summary>
    public struct RestartRequestedEvent
    {
    }

    /// <summary>The unlock popup's Claim button was tapped.</summary>
    public struct ClaimRequestedEvent
    {
    }

    /// <summary>The cash-out popup's Collect button was tapped.</summary>
    public struct CollectRequestedEvent
    {
    }
}
