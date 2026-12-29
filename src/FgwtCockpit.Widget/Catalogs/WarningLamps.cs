namespace FgwtCockpit.Widget.Catalogs;

/// <summary>The ship's warning lamps (annunciators), in the order they are shown.</summary>
internal static class WarningLamps
{
    private const string Path = "telemetry.vehicle.state.annunciators.";

    /// <summary>Gets each lamp's label and the value it shows.</summary>
    public static IReadOnlyList<(string Label, string Value)> All { get; } =
        [.. new[] { "pwr", "wpn", "thr", "shld", "cool", "qdrv", "radr", "prox", "hit", "misl" }.Select(name => (name.ToUpperInvariant(), Path + name))];
}
