namespace FgwtCockpit.Widget.State;

/// <summary>What a tap on a button became, for the line under its label.</summary>
/// <param name="pressId">The id the app answers with.</param>
/// <param name="before">The value the button watches, before the tap.</param>
internal sealed class Feedback(string pressId, object? before)
{
    public string PressId { get; } = pressId;

    public object? Before { get; } = before;

    public DateTime At { get; } = DateTime.UtcNow;

    public FeedbackStatus Status { get; set; }

    /// <summary>Gets or sets why it was refused, as the app says it.</summary>
    public string? Reason { get; set; }

    /// <summary>Gets or sets a value indicating whether the watched value changed since the tap.</summary>
    public bool HasChanged { get; set; }
}
