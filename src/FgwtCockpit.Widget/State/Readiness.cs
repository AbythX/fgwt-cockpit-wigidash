using FgwtCockpit.Widget.Catalogs;
using FgwtCockpit.Widget.Layouts;

namespace FgwtCockpit.Widget.State;

/// <summary>
/// Whether the game is in a state a button is for. What the game does not tell never counts against a button.
/// </summary>
internal static class Readiness
{
    /// <summary>The value for power, which only a whole frame has.</summary>
    public const string PowerValue = "telemetry.vehicle.state.power.powerplants";

    /// <summary>How many buttons must be out of reach before one banner speaks for all.</summary>
    private const int MinLocked = 4;

    /// <summary>The part of a page an instrument must take in both directions to carry the banner.</summary>
    private const double MinShare = 0.25;

    /// <summary>Whether a button cannot work because the player is not in a seat.</summary>
    public static bool LacksSeat(Cell cell, IReadOnlyDictionary<string, object?> values) => cell.Needs.Count > 0 && PageRules.IsOutOfSeat(values);

    /// <summary>Why a button will probably do nothing; it can be tapped all the same, as the telemetry may be wrong.</summary>
    /// <param name="cell">The button.</param>
    /// <param name="values">All live values.</param>
    /// <returns>The reason; null for none.</returns>
    public static string? DoubtOf(Cell cell, IReadOnlyDictionary<string, object?> values)
    {
        if (cell.Needs.Contains(Needs.Pilot, StringComparer.Ordinal) && values.TryGetValue("telemetry.crewRole", out object? role) && role is "gunner" or "crew")
            return Catalog.T("Nur Pilot");

        return cell.Needs.Contains(Needs.Power, StringComparer.Ordinal) && values.TryGetValue(PowerValue, out object? isOn) && isOn is false ? Catalog.T("Kein Strom") : null;
    }

    /// <summary>The instrument that carries the banner while most of a page's buttons need a seat and there is none.</summary>
    /// <returns>The cell; null for no banner.</returns>
    public static Cell? BannerPlaceOf(Page page, IReadOnlyDictionary<string, object?> values)
    {
        if (!PageRules.IsOutOfSeat(values))
            return null;

        var buttons = page.Cells.Where(cell => cell.IsButton && !cell.HasNoInput).ToList();
        int locked = buttons.Count(cell => LacksSeat(cell, values));

        if (locked < MinLocked || locked * 2 < buttons.Count)
            return null;

        return page.Cells.Where(cell => cell.Kind == "widget" && cell.W >= page.Cols * MinShare && cell.H >= page.Rows * MinShare)
            .OrderByDescending(cell => cell.W * cell.H).FirstOrDefault();
    }
}
