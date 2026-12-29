using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace FgwtCockpit.Widget.Editing;

/// <summary>
/// WigiDash Manager gives every control of its program the look of HandyControl, which fixes a button's height at
/// 30 pixels and cuts its text. Windows' own look is used here instead.
/// </summary>
internal static class PlainStyles
{
    private static readonly Type[] Controls =
    [
        typeof(Button), typeof(CheckBox), typeof(TextBox), typeof(ComboBox), typeof(ComboBoxItem), typeof(Expander), typeof(ToggleButton),
        typeof(RepeatButton), typeof(ScrollViewer), typeof(ScrollBar), typeof(Thumb), typeof(TextBlock), typeof(ToolTip),
    ];

    public static void Use(ResourceDictionary resources)
    {
        foreach (var control in Controls)
            resources[control] = new Style(control);
    }
}

