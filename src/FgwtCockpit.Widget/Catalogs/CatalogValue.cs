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
}
