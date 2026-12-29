using System.Globalization;
using FgwtCockpit.Widget.Json;

namespace FgwtCockpit.Widget.Catalogs;

/// <summary>
/// The widget's texts in the language chosen. A text is asked for by a key or by its German words; the English files have
/// both. All cockpits of one WigiDash Manager share the language.
/// </summary>
internal static class Words
{
    public const string German = "de";

    public const string English = "en";

    /// <summary>The website's German texts, then this widget's own.</summary>
    private static readonly JsonObject[] GermanTexts = [Resource.Json("texts.json"), Resource.Json("own-texts.json")];

    /// <summary>This widget's own English texts, then the website's.</summary>
    private static readonly JsonObject[] EnglishTexts = [Resource.Json("own-texts-en.json"), Resource.Json("texts-en.json")];

    private static readonly CultureInfo GermanNumbers = CultureInfo.GetCultureInfo("de-DE");

    private static readonly CultureInfo EnglishNumbers = CultureInfo.GetCultureInfo("en-US");

    private static volatile bool _isEnglish = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName != German;

    /// <summary>Gets the languages to choose from, each by its own name.</summary>
    public static IReadOnlyList<(string Id, string Name)> Languages { get; } = [(German, "Deutsch"), (English, "English")];

    /// <summary>Gets or sets the language; that of Windows at first, English for any but German.</summary>
    public static string Language
    {
        get => _isEnglish ? English : German;
        set => _isEnglish = value == English;
    }

    /// <summary>Gets how numbers are written.</summary>
    public static CultureInfo Numbers => _isEnglish ? EnglishNumbers : GermanNumbers;

    /// <summary>A text in the language chosen.</summary>
    /// <param name="key">Its key, or its German words.</param>
    /// <returns>The text; without one the German text, and without that the key itself.</returns>
    public static string Of(string key) => (_isEnglish ? Find(EnglishTexts, key) : null) ?? Find(GermanTexts, key) ?? key;

    /// <summary>A word that may mean something else in its place: the lock's "Zu" is not the doors'.</summary>
    public static string Of(string place, string word) => (_isEnglish ? Find(EnglishTexts, place + "/" + word) : null) ?? Of(word);

    public static bool Has(string key) => Find(GermanTexts, key) is not null;

    private static string? Find(JsonObject[] sources, string key) => sources.Select(texts => texts.Text(key)).FirstOrDefault(text => text is not null);
}
