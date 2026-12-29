namespace FgwtCockpit.Widget.Editing;

/// <summary>How the editor was at a moment.</summary>
/// <param name="layout">The layout as JSON.</param>
/// <param name="page">The page shown.</param>
/// <param name="cell">The selected cell; null for none.</param>
internal sealed class EditStep(string layout, int page, string? cell)
{
    public string Layout { get; } = layout;

    public int Page { get; } = page;

    public string? Cell { get; } = cell;
}
