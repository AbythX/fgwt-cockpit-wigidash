namespace FgwtCockpit.Widget.State;

/// <summary>
/// Turns to a page when another <see cref="PageRule"/> holds than before, and only then: a page turned to by hand stays
/// until the next time.
/// </summary>
internal sealed class PageFollower
{
    /// <summary>The choice not to turn the page.</summary>
    public const string NoPage = "-";

    /// <summary>The choice to leave it to the next rule that matches; so does a page that is not there.</summary>
    public const string LikeSeat = "";

    private readonly Dictionary<string, string> _pages = PageRules.All.ToDictionary(rule => rule.Id, rule => rule.DefaultPage, StringComparer.Ordinal);

    /// <summary>Gets the rule that holds now; null until the game says where the player is.</summary>
    public PageRule? Rule { get; private set; }

    /// <summary>Gets or sets a value indicating whether pages are turned at all.</summary>
    public bool IsAuto { get; set; } = true;

    /// <summary>The page chosen for a rule.</summary>
    /// <param name="ruleId">The rule's id.</param>
    /// <returns>The page's id, <see cref="NoPage"/> or <see cref="LikeSeat"/>.</returns>
    public string PageOf(string ruleId) => _pages[ruleId];

    public void Choose(string ruleId, string pageId) => _pages[ruleId] = pageId;

    /// <summary>Which page to turn to now that values came.</summary>
    /// <param name="values">All live values.</param>
    /// <param name="hasPage">Whether the layout has a page.</param>
    /// <returns>The page's id; null to stay.</returns>
    public string? Follow(IReadOnlyDictionary<string, object?> values, Func<string, bool> hasPage)
    {
        if (!PageRules.IsKnown(values))
            return null;

        var rule = PageRules.All.FirstOrDefault(rule => (PageOf(rule.Id) == NoPage || hasPage(PageOf(rule.Id))) && rule.Matches(values));

        if (rule is null || rule == Rule)
            return null;

        Rule = rule;

        return IsAuto ? PageToShow : null;
    }

    /// <summary>Gets the page of the rule that holds now; null for none.</summary>
    public string? PageToShow => Rule is { } rule && PageOf(rule.Id) != NoPage ? PageOf(rule.Id) : null;
}
