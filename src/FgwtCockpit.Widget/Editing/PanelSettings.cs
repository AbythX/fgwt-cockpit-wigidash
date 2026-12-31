using System.Windows;

namespace FgwtCockpit.Widget.Editing;

/// <summary>What the settings screen shows, and what it does with a change.</summary>
internal sealed class PanelSettings
{
    /// <summary>Gets or sets the size of the text, 1 as designed.</summary>
    public float TextScale { get; set; }

    /// <summary>Gets or sets the id of the design.</summary>
    public string? Design { get; set; }

    /// <summary>Gets or sets a value indicating whether pages turn by themselves.</summary>
    public bool IsAuto { get; set; }

    /// <summary>Gets or sets the situations in the order they are looked at, each with its page.</summary>
    public IReadOnlyList<(string Name, PageChoice Choice)> Rules { get; set; } = [];

    /// <summary>Gets or sets what opens the editor over a window.</summary>
    public Action<Window?> Edit { get; set; } = _ => { };

    /// <summary>Gets or sets what takes another size of the text, in percent.</summary>
    public Action<int> SetTextSize { get; set; } = _ => { };

    public Action<string> SetDesign { get; set; } = _ => { };

    public Action<bool> SetAuto { get; set; } = _ => { };

    public Action<string> SetLanguage { get; set; } = _ => { };
}
