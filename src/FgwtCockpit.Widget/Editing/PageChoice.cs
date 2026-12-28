using FgwtCockpit.Widget.Layouts;

namespace FgwtCockpit.Widget.Editing;

/// <summary>A page to choose in the settings.</summary>
/// <param name="pages">The pages there are.</param>
/// <param name="id">The chosen page's id, or <see cref="State.PageFollower.NoPage"/>.</param>
/// <param name="choose">Takes another id.</param>
internal sealed class PageChoice(IReadOnlyList<Page> pages, string id, Action<string> choose)
{
    public IReadOnlyList<Page> Pages { get; } = pages;

    public string Id { get; } = id;

    public Action<string> Choose { get; } = choose;
}
