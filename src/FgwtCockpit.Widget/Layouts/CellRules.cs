using FgwtCockpit.Widget.Catalogs;
using FgwtCockpit.Widget.Json;

namespace FgwtCockpit.Widget.Layouts;

/// <summary>Whether a cell of a layout is valid, and if not, why.</summary>
internal static class CellRules
{
    public const int MaxKeys = 4;

    public const int MaxHoldMs = 5000;

    /// <summary>How long the word on a switch's side may be.</summary>
    public const int MaxSideLength = 12;

    private const int MaxCompareLength = 64;

    /// <summary>What is wrong with a cell.</summary>
    /// <param name="cell">The cell.</param>
    /// <returns>The problem in words; null for none.</returns>
    public static string? ProblemOf(JsonObject cell)
    {
        bool isValid = FieldRules.IsId(cell.Get("id")) && FieldRules.IsText(cell.Get("label"), 32) && FieldRules.IsIcon(cell.Get("icon"))
            && FieldRules.IsColor(cell.Get("color")) && HasValidKind(cell);

        if (!isValid)
            return Catalog.T("invalid");

        return cell.Text("kind") switch
        {
            "button" => InputsProblemOf(cell) ?? BindingProblemOf(cell),
            "value" => BindingProblemOf(cell),
            _ => null,
        };
    }

    /// <summary>What is wrong with a button's input and the one it has while lit.</summary>
    public static string? InputsProblemOf(JsonObject cell) =>
        InputProblemOf(cell.Object("input")) ?? (cell.Get("activeInput") is null ? null : InputProblemOf(cell.Object("activeInput")));

    private static bool HasValidKind(JsonObject cell) => cell.Text("kind") switch
    {
        "button" => cell.Text("mode") is "tap" or "hold"
            && (cell.Get("holdMs") is null || cell.Int("holdMs") is >= 0 and <= MaxHoldMs)
            && FieldRules.IsTextOrNone(cell.Get("activeLabel"), 32)
            && (cell.Get("state") is null || FieldRules.IsValueName(cell.Get("state")))
            && HasValidFace(cell),
        "value" => FieldRules.IsValueName(cell.Get("value")) && FieldRules.IsTextOrNone(cell.Get("unit"), 12),
        "widget" => Catalog.Widgets.Contains(cell.Text("widget"), StringComparer.Ordinal),
        _ => false,
    };

    private static bool HasValidFace(JsonObject cell)
    {
        object? off = cell.Get("offCompare");

        return (cell.Get("face") is null || CellFace.All.Contains(cell.Text("face"), StringComparer.Ordinal))
            && FieldRules.IsTextOrNone(cell.Get("onText"), MaxSideLength) && FieldRules.IsTextOrNone(cell.Get("offText"), MaxSideLength)
            && FieldRules.IsColor(cell.Get("offColor"))
            && (cell.Get("guard") is null || cell.Text("guard") is "on" or "off")
            && (cell.Get("needs") is null || Needs.All.Contains(cell.Text("needs"), StringComparer.Ordinal))
            && (off is null or bool or string { Length: <= MaxCompareLength } || JsonRead.Number(off) is not null);
    }

    private static string? InputProblemOf(JsonObject? input) => input.Text("kind") switch
    {
        "none" => null,
        "action" => ActionProblemOf(input.Text("action")),
        "keys" => KeysProblemOf(input.List("keys")),
        _ => Catalog.T("invalid"),
    };

    private static string? ActionProblemOf(string? action)
    {
        if (string.IsNullOrEmpty(action))
            return Catalog.T("actionHint");

        return Actions.IsAllowed(action) ? null : Catalog.T("blocked");
    }

    private static string? KeysProblemOf(object?[] keys)
    {
        if (keys.Length == 0)
            return Catalog.T("keyHint");

        bool isValid = keys.Length <= MaxKeys && keys.All(key => Catalog.Keys.Contains(key as string, StringComparer.Ordinal))
            && keys.Distinct().Count() == keys.Length;

        return isValid ? null : Catalog.T("invalidKey");
    }

    private static string? BindingProblemOf(JsonObject cell)
    {
        if (cell.Get("binding") is null)
            return null;

        var binding = cell.Object("binding");
        bool isValid = FieldRules.IsValueName(binding.Get("value")) && FieldRules.IsColor(binding.Get("color")) && HasValidCondition(binding);

        return isValid ? null : Catalog.T("compare") + "?";
    }

    private static bool HasValidCondition(JsonObject? binding)
    {
        object? compare = binding.Get("compare");
        bool isNumber = JsonRead.Number(compare) is not null;
        bool isKnown = compare is null or bool or string { Length: <= MaxCompareLength } || isNumber;

        return isKnown && binding.Text("op") switch
        {
            "truthy" or "falsy" => true,
            "eq" or "ne" => compare is not null,
            "gt" or "lt" => isNumber,
            _ => false,
        };
    }
}
