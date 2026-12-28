namespace FgwtCockpit.Widget.State;

/// <summary>
/// Which page belongs to where the player is. Answers only when that changed, so a page the player turned to stays.
/// Not safe to use from several threads: the instance holds a lock.
/// </summary>
internal sealed class PageFollower
{
    /// <summary>The value that tells where the player is.</summary>
    public const string ValueName = "telemetry.locomotion";

    /// <summary>Chosen instead of a page's id: do not turn the page.</summary>
    public const string NoPage = "-";

    private bool? _wasSeated;

    /// <summary>Gets or sets the id of the page for a seat; the starter layout's page for the ship at first.</summary>
    public string SeatedPage { get; set; } = "ship";

    /// <summary>Gets or sets the id of the page for walking and floating; the starter layout's page for that at first.</summary>
    public string FootPage { get; set; } = "foot";

    /// <summary>Takes where the player is now.</summary>
    /// <param name="locomotion">The value; anything unknown changes nothing, so a lost connection does not count as a change.</param>
    /// <returns>The id of the page to turn to; null when the page stays.</returns>
    public string? Follow(object? locomotion)
    {
        bool? isSeated = locomotion switch
        {
            "seated" => true,
            "on_foot" or "eva" => false,
            _ => null,
        };

        if (isSeated is null || isSeated == _wasSeated)
            return null;

        _wasSeated = isSeated;
        string page = isSeated == true ? SeatedPage : FootPage;

        return page == NoPage ? null : page;
    }
}
