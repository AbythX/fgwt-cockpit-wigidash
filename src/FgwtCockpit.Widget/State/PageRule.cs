namespace FgwtCockpit.Widget.State;

/// <summary>A situation in the game that has a page of its own.</summary>
/// <param name="id">Its name in the code.</param>
/// <param name="name">Its name in the settings and on the panel.</param>
/// <param name="defaultPage">The id of its page until another is chosen.</param>
/// <param name="matches">Whether the live values say that it is so.</param>
internal sealed class PageRule(string id, string name, string defaultPage, Func<IReadOnlyDictionary<string, object?>, bool> matches)
{
    public string Id { get; } = id;

    public string Name { get; } = name;

    public string DefaultPage { get; } = defaultPage;

    /// <summary>Gets a value indicating whether another rule may still match when this one has no page.</summary>
    public bool CanFallThrough { get; } = id is not (PageRules.Foot or PageRules.Seated);

    /// <summary>Gets the name its page is kept under in the WigiDash profile.</summary>
    public string Setting { get; } = id + "Page";

    public bool Matches(IReadOnlyDictionary<string, object?> values) => matches(values);
}
