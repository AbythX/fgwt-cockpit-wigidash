using FgwtCockpit.Widget.Layouts;

namespace FgwtCockpit.Widget.Editing;

/// <summary>A page to choose in the settings.</summary>
/// <param name="pages">The pages there are.</param>
/// <param name="id">The chosen page's id, <see cref="State.PageFollower.NoPage"/> or <see cref="State.PageFollower.LikeSeat"/>.</param>
/// <param name="canFallThrough">Whether it may be left to the page for a seat.</param>
/// <param name="choose">Takes another id.</param>
internal sealed class PageChoice(IReadOnlyList<Page> pages, string id, bool canFallThrough, Action<string> choose)
{
    public IReadOnlyList<Page> Pages { get; } = pages;

    public string Id { get; } = id;

    public bool CanFallThrough { get; } = canFallThrough;

    public Action<string> Choose { get; } = choose;
}
