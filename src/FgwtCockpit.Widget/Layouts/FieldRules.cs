using System.Text.RegularExpressions;
using FgwtCockpit.Widget.Catalogs;

namespace FgwtCockpit.Widget.Layouts;

/// <summary>What single fields of a layout may hold, as the website's schema has it.</summary>
internal static class FieldRules
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(1);

    private static readonly Regex Icon = new(@"\A[A-Za-z0-9]{1,40}\z", RegexOptions.CultureInvariant, Patience);

    private static readonly Regex ValueName = new(@"\A[a-z][a-zA-Z0-9]{0,31}(\.[a-zA-Z][a-zA-Z0-9]{0,31}){1,3}\z", RegexOptions.CultureInvariant, Patience);

    public static bool IsId(object? value) => value is string { Length: >= 1 and <= 40 };

    public static bool IsText(object? value, int max) => value is string text && text.Trim().Length <= max;

    public static bool IsTextOrNone(object? value, int max) => value is null || IsText(value, max);

    public static bool IsIcon(object? value) => value is null || (value is string text && Icon.IsMatch(text));

    public static bool IsColor(object? value) => value is null || Catalog.Colors.Contains(value as string, StringComparer.Ordinal);

    public static bool IsValueName(object? value) => value is string text && ValueName.IsMatch(text);
}
