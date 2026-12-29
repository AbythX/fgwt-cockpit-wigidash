using WigiDashWidgetFramework;

namespace FgwtCockpit.Widget;

/// <summary>What WigiDash Manager keeps for one cockpit: its settings, and lines in the manager's log.</summary>
/// <param name="widget">The widget; it knows the manager.</param>
/// <param name="instance">The cockpit the settings belong to.</param>
internal sealed class WidgetHost(CockpitWidget widget, IWidgetInstance instance)
{
    /// <summary>A saved setting.</summary>
    /// <param name="name">Its name.</param>
    /// <returns>The value; null when there is none.</returns>
    public string? Load(string name) =>
        widget.WidgetManager is { } manager && manager.LoadSetting(instance, name, out string value) && !string.IsNullOrEmpty(value) ? value : null;

    /// <summary>Saves a setting with the WigiDash profile.</summary>
    /// <returns>Whether it was saved.</returns>
    public bool Store(string name, string value)
    {
        try
        {
            return widget.WidgetManager?.StoreSetting(instance, name, value, true) == true;
        }
        catch (Exception exception)
        {
            Log(LogLevel.WARN, $"Saving {name}: {exception.Message}");

            return false;
        }
    }

    /// <summary>
    /// Writes to the manager's log. WigiDash Manager 1.2.9519 prints only the third argument, so the message is in it, too.
    /// </summary>
    public void Log(LogLevel level, string message) => widget.WidgetManager?.WriteLogMessage(instance, level, "FgwtCockpit: " + message, message);
}
