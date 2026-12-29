namespace FgwtCockpit.Widget.Catalogs;

/// <summary>What must be so in the game for a button to do something.</summary>
internal static class Needs
{
    /// <summary>Chosen for a button that always works.</summary>
    public const string Nothing = "none";

    /// <summary>The player sits: the game reports a seat, not whether someone is aboard.</summary>
    public const string Seat = "seat";

    public const string Pilot = "pilot";

    public const string Power = "power";

    /// <summary>Actions named like the ship's that work on foot, too.</summary>
    private static readonly string[] OnFoot = ["v_starmap"];

    /// <summary>Actions of the pilot's groups that work without power, by how their names begin.</summary>
    private static readonly string[] Unpowered = ["v_atc", "v_flight_advanced_hud", "v_deploy_landing", "v_retract_landing", "v_toggle_landing"];

    private static readonly string[] PilotGroups = ["spaceship_movement", "spaceship_docking", "spaceship_general", "spaceship_quantum"];

    private static readonly string[] PowerGroups = ["spaceship_movement", "spaceship_quantum", "spaceship_radar", "spaceship_scanning", "spaceship_mining", "spaceship_salvage"];

    private static readonly string[] PowerActions =
        ["v_power_set_shields_on", "v_power_set_thrusters_on", "v_power_set_weapons_on", "v_power_toggle_shields", "v_power_toggle_thrusters", "v_power_toggle_weapons"];

    /// <summary>Gets what can be chosen for a button.</summary>
    public static IReadOnlyList<string> All { get; } = [Nothing, Seat, Pilot, Power];

    /// <summary>What an action needs, by its name and its group in the game; not confirmed one by one.</summary>
    /// <param name="action">The action; null for keys, about which nothing is known.</param>
    /// <returns>The needs; none for an action that is not the ship's.</returns>
    public static IReadOnlyList<string> Of(string? action)
    {
        if (action is null || OnFoot.Contains(action, StringComparer.Ordinal) || !IsOfShip(action))
            return [];

        string group = Actions.Find(action)?.Category ?? "";
        var needs = new List<string> { Seat };

        if (PilotGroups.Contains(group, StringComparer.Ordinal))
            needs.Add(Pilot);

        if (PowerActions.Contains(action, StringComparer.Ordinal) || (PowerGroups.Contains(group, StringComparer.Ordinal) && !StartsWithAny(action, Unpowered)))
            needs.Add(Power);

        return needs;
    }

    private static bool IsOfShip(string action) => StartsWithAny(action, ["v_", "tractor_beam_vehicle"]);

    private static bool StartsWithAny(string action, string[] starts) => starts.Any(start => action.StartsWith(start, StringComparison.Ordinal));
}
