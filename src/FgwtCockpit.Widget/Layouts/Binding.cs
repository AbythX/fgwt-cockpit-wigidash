using FgwtCockpit.Widget.Json;

namespace FgwtCockpit.Widget.Layouts;

/// <summary>When a cell lights up: the rules of <c>lit()</c> in the website's model.ts.</summary>
internal sealed class Binding
{
    private readonly string _op;

    private readonly object? _compare;

    private Binding(JsonObject json)
    {
        Value = json.Text("value") ?? "";
        Color = json.Text("color") ?? "primary";
        _op = json.Text("op") ?? "";
        _compare = json.Get("compare");
    }

    public string Value { get; }

    public string Color { get; }

    public static Binding? Of(JsonObject? json) => json is null ? null : new Binding(json);

    public bool IsLit(IReadOnlyDictionary<string, object?> values)
    {
        if (!values.TryGetValue(Value, out object? value) || value is null)
            return false;

        double? number = JsonRead.Number(value), compare = JsonRead.Number(_compare);

        return _op switch
        {
            "truthy" => IsTruthy(value),
            "falsy" => !IsTruthy(value),
            "eq" => AreEqual(value, _compare),
            "ne" => !AreEqual(value, _compare),
            "gt" => number > compare,
            "lt" => number < compare,
            _ => false,
        };
    }

    public static bool AreEqual(object? a, object? b) =>
        JsonRead.Number(a) is { } x && JsonRead.Number(b) is { } y ? x.Equals(y) : Equals(a, b);

    private static bool IsTruthy(object value) => value switch
    {
        bool flag => flag,
        string text => text.Length > 0,
        _ => JsonRead.Number(value) is not 0,
    };
}
