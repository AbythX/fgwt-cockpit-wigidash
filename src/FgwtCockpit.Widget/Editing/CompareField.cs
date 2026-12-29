using System.Globalization;
using FgwtCockpit.Widget.Catalogs;
using FgwtCockpit.Widget.Drawing;

namespace FgwtCockpit.Widget.Editing;

/// <summary>What a live value is compared with: a list for states and yes/no, a text field for the rest.</summary>
/// <param name="fields">Where it is shown.</param>
/// <param name="tag">The field's name, and the key of its label.</param>
/// <param name="change">Takes what is chosen; null for nothing, which only an optional field gives.</param>
/// <param name="isOptional">Whether it may stay empty.</param>
internal sealed class CompareField(FieldList fields, string tag, Action<object?> change, bool isOptional = false)
{
    /// <summary>Shows the field.</summary>
    /// <param name="name">The value's name.</param>
    /// <param name="compare">What it is compared with now; null for nothing.</param>
    /// <param name="isNumber">Whether the value is a number.</param>
    public void Show(string name, object? compare, bool isNumber)
    {
        var known = Catalog.Value(name);

        if (known is { States.Count: > 0 })
        {
            var states = compare is string { Length: > 0 } state ? known.States.Concat([state]) : known.States;
            var options = states.Distinct(StringComparer.Ordinal).Select(state => (state, ValueText.Of(state, name)));
            ShowList(options, compare as string, value => value);
        }
        else if (known?.Type == "boolean")
        {
            string? chosen = compare is bool flag ? (flag ? "true" : "false") : isOptional ? null : "false";
            ShowList(Options.Texts("true", "false"), chosen, value => value == "true");
        }
        else
        {
            fields.Input(tag, tag, Convert.ToString(compare, CultureInfo.CurrentCulture), 64, text => Take(text, isNumber));
        }
    }

    private void ShowList(IEnumerable<(string Value, string Text)> options, string? chosen, Func<string, object> read) =>
        fields.Choice(tag, tag, isOptional ? options.Prepend(Options.None) : options, isOptional ? chosen ?? "" : chosen, value => change(value.Length == 0 ? null : read(value)));

    private void Take(string text, bool isNumber)
    {
        if (isOptional && text.Length == 0)
            change(null);
        else if (!isNumber)
            change(text);
        else if (decimal.TryParse(text, NumberStyles.Number, CultureInfo.CurrentCulture, out decimal number))
            change(number);
    }
}
