using FgwtCockpit.Widget.Json;

namespace FgwtCockpit.Widget.Layouts;

/// <summary>The cockpit as FGWT saves it (<c>deckLayoutSchema</c>, version 1), once <see cref="LayoutRules"/> found no problem.</summary>
/// <param name="json">The layout.</param>
internal sealed class Layout(JsonObject json)
{
    public IReadOnlyList<Page> Pages { get; } = [.. json.Objects("pages").Select(page => new Page(page))];

    /// <summary>The place of a page; the first when there is none with this id.</summary>
    public int IndexOf(string? id) => Math.Max(0, Pages.ToList().FindIndex(page => page.Id == id));
}
