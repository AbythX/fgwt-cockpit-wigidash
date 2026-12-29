namespace FgwtCockpit.Widget.State;

/// <summary>
/// When which page is shown; the first rule that matches counts. What the player does with the ship
/// (<c>operator_mode</c>) comes only with the whole telemetry frame; without it those rules never match.
/// Its COMBAT is no rule: a pilot in plain SCM flight had it too (seen in the game on 2026-12-29).
/// </summary>
internal static class PageRules
{
    /// <summary>The rule for any seat that no other rule is for.</summary>
    public const string Seated = "seated";

    /// <summary>The rule for walking and floating.</summary>
    public const string Foot = "foot";

    private const string Locomotion = "telemetry.locomotion";

    private const string Mode = "telemetry.actor.state.operator_mode";

    private const string QuantumState = "telemetry.quantumState";

    public static IReadOnlyList<PageRule> All { get; } =
    [
        new(Foot, "Zu Fuß", "foot", IsOutOfSeat),
        new("quantum", "Quantum", "quantum", values => Is(values, Mode, "QUANTUM_NAVIGATION") || Is(values, QuantumState, "ALIGNING", "TRAVELING")),
        new("combat", "Raketen, Turm", "combat", values => Is(values, Mode, "MISSILE", "TURRET") || Is(values, "telemetry.crewRole", "GUNNER")),
        new("mining", "Scan, Bergbau", "mining", values => Is(values, Mode, "SCANNING", "MINING")),
        new("salvage", "Bergung", "salvage", values => Is(values, Mode, "SALVAGE")),
        new("start", "Gelandet, Fahrwerk draußen", "start", IsLanding),
        new(Seated, "Sonst im Sitz", "ship", values => Is(values, Locomotion, "SEATED")),
    ];

    /// <summary>Whether the game says where the player is; while it does not, no page is turned.</summary>
    public static bool IsKnown(IReadOnlyDictionary<string, object?> values) => Is(values, Locomotion, "ON_FOOT", "EVA", "SEATED");

    /// <summary>Whether the game says that the player walks or floats.</summary>
    public static bool IsOutOfSeat(IReadOnlyDictionary<string, object?> values) => Is(values, Locomotion, "ON_FOOT", "EVA");

    /// <summary>A ground vehicle always stands on the ground: it is not landing.</summary>
    private static bool IsLanding(IReadOnlyDictionary<string, object?> values)
    {
        if (values.TryGetValue("telemetry.vehicleType", out object? type) && type is string and not "spaceship")
            return false;

        return (values.TryGetValue("telemetry.landed", out object? isLanded) && isLanded is true)
            || Is(values, "telemetry.gear", "DEPLOYING", "DEPLOYED", "RETRACTING");
    }

    /// <summary>Whether a value is one of some states, as the app names them (<c>seated</c>) or as the game does (<c>LOCOMOTION_SEATED</c>).</summary>
    private static bool Is(IReadOnlyDictionary<string, object?> values, string name, params string[] states) =>
        values.TryGetValue(name, out object? value) && value is string text
        && states.Any(state => text.Equals(state, StringComparison.OrdinalIgnoreCase) || text.EndsWith("_" + state, StringComparison.OrdinalIgnoreCase));
}
