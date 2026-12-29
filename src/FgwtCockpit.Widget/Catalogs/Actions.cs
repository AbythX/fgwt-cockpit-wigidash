using System.Text.RegularExpressions;
using FgwtCockpit.Widget.Json;

namespace FgwtCockpit.Widget.Catalogs;

/// <summary>
/// The game's actions from StarDeck's published list (Copyright Cloud Imperium Games, see THIRD-PARTY-NOTICES.md;
/// tools/generate-actions.mjs), without the dangerous ones. Which
/// of them the game takes, it says itself while it runs.
/// </summary>
internal static class Actions
{
    /// <summary>The groups by the game's names.</summary>
    private static readonly IReadOnlyList<(string Category, string Name)> Groups =
    [
        ("seat_general", "Türen, Sitz, Modi"),
        ("lights_controller", "Licht"),
        ("spaceship_movement", "Flug, Fahrwerk"),
        ("spaceship_power", "Energie"),
        ("spaceship_general", "Schiff"),
        ("spaceship_quantum", "Quantum"),
        ("spaceship_docking", "Andocken"),
        ("spaceship_radar", "Radar"),
        ("spaceship_scanning", "Scan"),
        ("spaceship_target_hailing", "Funk"),
        ("spaceship_weapons", "Waffen"),
        ("spaceship_mining", "Bergbau"),
        ("spaceship_salvage", "Bergung"),
        ("player", "Spieler"),
        ("player_choice", "Spieler"),
        ("player_input_optical_tracking", "FOIP, Kopfverfolgung"),
        ("player_emotes", "Emotes"),
    ];

    /// <summary>What the Companion and FGWT's relay never trigger, whatever comes after it.</summary>
    private static readonly string[] BlockedPrefixes = ["v_self_destruct", "v_eject", "v_emergency_exit", "v_jettison"];

    private static readonly Regex NamePattern = new(@"\A[a-z][a-z0-9_]{0,63}\z", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

    /// <summary>Gets all actions that may be used, in the published order.</summary>
    public static IReadOnlyList<GameAction> All { get; } =
    [
        .. Resource.Json("actions.json").Objects("actions")
            .Select(action => new GameAction(action.Text("name") ?? "", action.Text("category") ?? "", action.Flag("holdable")))
            .Where(action => IsAllowed(action.Name)),
    ];

    /// <summary>Whether an action has a name FGWT takes and is not a dangerous one.</summary>
    public static bool IsAllowed(string? action) =>
        action is not null && NamePattern.IsMatch(action) && !BlockedPrefixes.Any(prefix => action.StartsWith(prefix, StringComparison.Ordinal));

    /// <summary>Whether the game takes a hold time for an action.</summary>
    /// <param name="action">The action; null for keys, which can always be held.</param>
    /// <param name="holdable">Those the game says it takes one for; null when the Companion does not tell. Then the published list counts, and an action it does not have is left to the game.</param>
    /// <returns>Whether it does.</returns>
    public static bool IsHoldable(string? action, ICollection<string>? holdable) =>
        action is null || (holdable?.Contains(action) ?? Find(action)?.IsHoldable != false);

    /// <summary>An action as the editor's list shows it: its group, its name in words if it has one, its name.</summary>
    public static string Describe(string action)
    {
        string? category = Find(action)?.Category;
        string? group = Groups.FirstOrDefault(known => known.Category == category).Name is { } name ? Catalog.T(name) : null;

        return string.Join("  ·  ", new[] { group, Catalog.HasText(action) ? Catalog.T(action) : null, action }.Where(part => part is not null));
    }

    public static GameAction? Find(string? action) => All.FirstOrDefault(known => known.Name == action);
}
