using FgwtCockpit.Widget.Json;

namespace FgwtCockpit.Widget.Layouts;

/// <summary>One page of the cockpit: a grid of cells behind a tab.</summary>
/// <param name="json">The page as the layout has it.</param>
internal sealed class Page(JsonObject json)
{
    public string Id { get; } = json.Text("id") ?? "";

    public string Name { get; } = json.Text("name") ?? "";

    public string? Icon { get; } = json.Text("icon");

    public int Cols { get; } = json.Int("cols");

    public int Rows { get; } = json.Int("rows");

    public IReadOnlyList<Cell> Cells { get; } = [.. json.Objects("cells").Select(cell => new Cell(cell))];
}
