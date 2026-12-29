using FgwtCockpit.Widget.Catalogs;
using FgwtCockpit.Widget.Json;

namespace FgwtCockpit.Widget.Layouts;

/// <summary>One field of a page: a button, a value or a ready-made instrument.</summary>
/// <param name="json">The cell as the layout has it.</param>
internal sealed class Cell(JsonObject json)
{
    private readonly JsonObject? _input = json.Object("input");

    private readonly JsonObject? _activeInput = json.Object("activeInput");

    private readonly object? _offCompare = json.Get("offCompare");

    private readonly string? _guard = json.Text("guard");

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

    /// <summary>Gets how a button looks and is tapped, one of <see cref="CellFace"/>.</summary>
    public string Face { get; } = json.Text("face") ?? CellFace.Push;

    /// <summary>Gets the word on a switch's side that lights with the binding.</summary>
    public string OnText { get => field ?? Catalog.T("An"); } = json.Text("onText");

    /// <summary>Gets the word on a switch's other side.</summary>
    public string OffText { get => field ?? Catalog.T("Aus"); } = json.Text("offText");

    /// <summary>Gets the colour of a switch's other side; null for grey.</summary>
    public string? OffColor { get; } = json.Text("offColor");

    /// <summary>Gets what must be so in the game for the button to do something: what the layout says, else what its action is known to need.</summary>
    public IReadOnlyList<string> Needs { get; } = NeedsOf(json);

    public bool IsButton => Kind == "button";

    public bool IsSwitch => IsButton && Face != CellFace.Push;

    public bool IsHold { get; } = json.Text("mode") == "hold";

    /// <summary>Gets the game action the button triggers while it is not lit; null for keys or none.</summary>
    public string? Action => _input.Text("kind") == "action" ? _input.Text("action") : null;

    /// <summary>Gets a value indicating whether the button does nothing, lit or not.</summary>
    public bool HasNoInput => _input.Text("kind") is null or "none";

    public bool IsLit(IReadOnlyDictionary<string, object?> values) => Binding?.IsLit(values) == true;

    /// <summary>What a tap asks for now: a lit button may have an input of its own.</summary>
    public JsonObject? InputFor(IReadOnlyDictionary<string, object?> values) => IsLit(values) ? _activeInput ?? _input : _input;

    /// <summary>Which side of a switch the game reports: true for on, false for off, null for neither or unknown.</summary>
    public bool? IsOn(IReadOnlyDictionary<string, object?> values)
    {
        if (Binding is null || !values.TryGetValue(Binding.Value, out object? value) || value is null)
            return null;

        if (Binding.IsLit(values))
            return true;

        return _offCompare is null || Binding.AreEqual(value, _offCompare) ? false : null;
    }

    /// <summary>What a switch sends to get to a side.</summary>
    public JsonObject? InputOf(bool isOn) => isOn ? _input : _activeInput ?? _input;

    /// <summary>Whether a switch's side takes a second tap.</summary>
    public bool IsGuarded(bool isOn) => _guard == (isOn ? "on" : "off");

    public bool Covers(int x, int y) => x >= X && x < X + W && y >= Y && y < Y + H;

    private static IReadOnlyList<string> NeedsOf(JsonObject json)
    {
        var input = json.Object("input");

        return json.Text("needs") switch
        {
            null => Catalogs.Needs.Of(input.Text("kind") == "action" ? input.Text("action") : null),
            Catalogs.Needs.Nothing => [],
            { } need => [need],
        };
    }
}
