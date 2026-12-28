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
        ["opened"] = Catalog.T("open"),
        ["closed"] = Catalog.T("closed"),
        ["locked"] = "Verriegelt",
        ["unlocked"] = "Entriegelt",
        ["off"] = Catalog.T("off"),
        ["unspecified"] = "Unbekannt",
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
