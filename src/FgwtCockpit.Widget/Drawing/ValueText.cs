using System.Globalization;
using FgwtCockpit.Widget.Catalogs;
using FgwtCockpit.Widget.Json;
using FgwtCockpit.Widget.State;

namespace FgwtCockpit.Widget.Drawing;

/// <summary>Live values in words.</summary>
internal static class ValueText
{
    public const string None = "—";

    private static readonly CultureInfo German = CultureInfo.GetCultureInfo("de-DE");

    /// <summary>States of the game that have a German word; anything else is shown as it comes.</summary>
    private static readonly Dictionary<string, string> States = new(StringComparer.Ordinal)
    {
        ["retracted"] = "Eingefahren",
        ["deploying"] = "Fährt aus",
        ["deployed"] = "Ausgefahren",
        ["retracting"] = "Fährt ein",
        ["scm"] = Catalog.T("scm"),
        ["navigation"] = Catalog.T("navigation"),
        ["stealth"] = Catalog.T("stealth"),
        ["idle"] = Catalog.T("idle"),
        ["aligning"] = "Richtet aus",
        ["traveling"] = "Unterwegs",
        ["cooldown"] = "Kühlt ab",
        ["opened"] = Catalog.T("open"),
        ["closed"] = Catalog.T("closed"),
        ["locked"] = "Verriegelt",
        ["unlocked"] = "Entriegelt",
        ["off"] = Catalog.T("off"),
        ["unspecified"] = "Unbekannt",
        ["inactive"] = "Inaktiv",
        ["flight"] = "Flug",
        ["combat"] = "Waffen",
        ["turret"] = "Turm",
        ["missile"] = "Raketen",
        ["scanning"] = "Scan",
        ["mining"] = "Bergbau",
        ["quantum_navigation"] = "Quantum",
        ["refuel"] = "Tanken",
        ["salvage"] = "Bergung",
    };

    /// <summary>A value in words.</summary>
    /// <param name="value">The value; null for none.</param>
    /// <param name="name">Its name: some yes/no values have words of their own.</param>
    /// <returns>The words.</returns>
    public static string Of(object? value, string? name = null)
    {
        if (value is null)
            return None;

        if (value is bool flag)
            return Of(flag, name);

        if (JsonRead.Number(value) is { } number)
            return Of(number, digits: 2);

        string text = value.ToString();

        // The frame has the game's own names: VEHICLE_MASTER_MODE_SCM is "scm".
        if (Catalog.Value(name)?.StatePrefix is { Length: > 0 } prefix && text.StartsWith(prefix, StringComparison.Ordinal))
            text = text.Substring(prefix.Length).ToLowerInvariant();

        return States.TryGetValue(text, out string state) ? state : text.Replace('_', ' ');
    }

    /// <summary>A telemetry value in words.</summary>
    /// <param name="state">The values.</param>
    /// <param name="field">Its name without <c>telemetry.</c>.</param>
    /// <returns>The words.</returns>
    public static string Of(DeckState state, string field) => Of(state.Value("telemetry." + field), "telemetry." + field);

    /// <summary>A telemetry value as a number with its unit.</summary>
    public static string Number(DeckState state, string field, string unit = "", int digits = 0) =>
        NumberOf(state, field) is { } number ? Of(number, digits) + unit : None;

    /// <summary>A telemetry value with as many digits as asked for, so that it does not jump while it changes.</summary>
    public static string Exact(DeckState state, string field, string unit = "", int digits = 1) =>
        NumberOf(state, field) is { } number ? number.ToString("N" + digits.ToString(CultureInfo.InvariantCulture), German) + unit : None;

    /// <summary>
    /// A part of a whole in percent. The game's schema calls these values ratios and gives no scale; up to 1 is taken for
    /// a share, anything above for percent.
    /// </summary>
    public static double? PercentOf(DeckState state, string field) => NumberOf(state, field) is { } number ? number <= 1 ? number * 100 : number : null;

    /// <summary>A number of seconds as minutes and seconds, or hours and minutes.</summary>
    public static string Duration(double? seconds)
    {
        if (seconds is null or < 0 or > 359_999)
            return None;

        var time = TimeSpan.FromSeconds(Math.Round(seconds.Value));

        return time.TotalHours >= 1 ? $"{(int)time.TotalHours}:{time:mm} h" : $"{(int)time.TotalMinutes}:{time:ss}";
    }

    /// <summary>A distance in the unit that keeps it short.</summary>
    public static string Distance(double? metres) => metres switch
    {
        null => None,
        >= 1e9 => (metres.Value / 1e9).ToString("N1", German) + " Mio. km",
        >= 1e4 => (metres.Value / 1e3).ToString("N0", German) + " km",
        _ => metres.Value.ToString("N0", German) + " m",
    };

    public static double? NumberOf(DeckState state, string field) => JsonRead.Number(state.Value("telemetry." + field));

    public static string Seconds(int milliseconds) => (milliseconds / 1000.0).ToString("0.#", German) + " s";

    public static string Time(DateTime time) => time.ToString("HH:mm:ss", German);

    private static string Of(bool flag, string? name) => name switch
    {
        "telemetry.doorsOpen" => Catalog.T(flag ? "open" : "closed"),
        "telemetry.doorsLocked" => flag ? "Verriegelt" : "Entriegelt",
        _ => flag ? "An" : "Aus",
    };

    private static string Of(double number, int digits) => number.ToString("#,0." + new string('#', digits), German);
}
