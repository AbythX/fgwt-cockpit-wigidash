namespace FgwtCockpit.Widget.State;

/// <summary>Where a tap stands.</summary>
internal enum FeedbackStatus
{
    /// <summary>On its way to the app.</summary>
    Sent,

    /// <summary>The app is not there; the tap is lost.</summary>
    Offline,

    /// <summary>The game took it.</summary>
    Accepted,

    /// <summary>The watched value changed.</summary>
    Confirmed,

    /// <summary>No answer or no change in time.</summary>
    Unconfirmed,

    /// <summary>The app or the game refused it.</summary>
    Rejected,
}
