using FgwtCockpit.Widget.Json;

namespace FgwtCockpit.Widget.Layouts;

/// <summary>One field of a page: a button, a value or a ready-made instrument.</summary>
/// <param name="json">The cell as the layout has it.</param>
internal sealed class Cell(JsonObject json)
{
    private readonly JsonObject? _input = json.Object("input");

    private readonly JsonObject? _activeInput = json.Object("activeInput");

    public string Id { get; } = json.Text("id") ?? "";

    public string? Kind { get; } = json.Text("kind");

    public string Label { get; } = json.Text("label") ?? "";

    public string? ActiveLabel { get; } = json.Text("activeLabel");

    public string? Icon { get; } = json.Text("icon");

    public string? Color { get; } = json.Text("color");

    public string? State { get; } = json.Text("state");

    public string? Value { get; } = json.Text("value");

    public string? Unit { get; } = json.Text("unit");

    public string? Widget { get; } = json.Text("widget");

    public int X { get; } = json.Int("x");

    public int Y { get; } = json.Int("y");

    public int W { get; } = json.Int("w");

    public int H { get; } = json.Int("h");

    public int? HoldMs { get; } = json.Get("holdMs") as int?;

    public Binding? Binding { get; } = Binding.Of(json.Object("binding"));

    public bool IsButton => Kind == "button";

    public bool IsHold { get; } = json.Text("mode") == "hold";

    /// <summary>Gets the game action the button triggers while it is not lit; null for keys or none.</summary>
    public string? Action => _input.Text("kind") == "action" ? _input.Text("action") : null;

    /// <summary>Gets a value indicating whether the button does nothing, lit or not.</summary>
    public bool HasNoInput => _input.Text("kind") is null or "none";

    public bool IsLit(IReadOnlyDictionary<string, object?> values) => Binding?.IsLit(values) == true;

    /// <summary>What a tap asks for now: a lit button may have an input of its own.</summary>
    public JsonObject? InputFor(IReadOnlyDictionary<string, object?> values) => IsLit(values) ? _activeInput ?? _input : _input;

    public bool Covers(int x, int y) => x >= X && x < X + W && y >= Y && y < Y + H;
}
