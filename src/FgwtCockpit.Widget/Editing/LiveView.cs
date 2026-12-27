namespace FgwtCockpit.Widget.Editing;

/// <summary>What the editor shows of the running cockpit: the values and what the Companion offers now.</summary>
/// <param name="isOnline">Whether the app is there.</param>
/// <param name="actions">The actions the game offers; null while that is not known.</param>
/// <param name="values">The live values.</param>
internal sealed class LiveView(bool isOnline, IReadOnlyList<string>? actions, JsonObject values)
{
    public bool IsOnline { get; } = isOnline;

    public IReadOnlyList<string>? Actions { get; } = actions;

    public JsonObject Values { get; } = values;

    public object? Value(string? name) => name is not null && Values.TryGetValue(name, out object? value) ? value : null;
}
