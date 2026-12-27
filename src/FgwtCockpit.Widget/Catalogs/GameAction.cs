namespace FgwtCockpit.Widget.Catalogs;

/// <summary>An action of the game from the published list.</summary>
/// <param name="name">Its name, e.g. <c>v_toggle_all_doors</c>.</param>
/// <param name="category">The game's name for its group.</param>
/// <param name="isHoldable">Whether the game takes a hold time for it.</param>
internal sealed class GameAction(string name, string category, bool isHoldable)
{
    public string Name { get; } = name;

    public string Category { get; } = category;

    public bool IsHoldable { get; } = isHoldable;
}
