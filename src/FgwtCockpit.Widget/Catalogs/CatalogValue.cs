namespace FgwtCockpit.Widget.Catalogs;

/// <summary>A live value the editor offers.</summary>
/// <param name="name">Its full name, e.g. <c>telemetry.gear</c>.</param>
/// <param name="type"><c>number</c>, <c>boolean</c>, <c>state</c> or <c>text</c>.</param>
/// <param name="unit">Its unit; null for none.</param>
/// <param name="states">The states it may have; empty when they are not known.</param>
internal sealed class CatalogValue(string name, string? type, string? unit, IReadOnlyList<string> states)
{
    public string Name { get; } = name;

    public string? Type { get; } = type;

    public string? Unit { get; } = unit;

    public IReadOnlyList<string> States { get; } = states;

    /// <summary>Gets what the game writes before each of the states, e.g. <c>VEHICLE_TYPE_</c>; empty for nothing.</summary>
    public string StatePrefix { get; } = PrefixOf(states);

    private static string PrefixOf(IReadOnlyList<string> states)
    {
        if (states.Count < 2)
            return "";

        string first = states[0];
        int length = Enumerable.Range(0, first.Length).TakeWhile(i => states.All(state => i < state.Length && state[i] == first[i])).Count();

        return first.Substring(0, first.Substring(0, length).LastIndexOf('_') + 1);
    }
}
