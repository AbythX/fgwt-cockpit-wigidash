using System.Windows;
using System.Windows.Controls;
using FgwtCockpit.Widget.Drawing;

namespace FgwtCockpit.Widget.Editing;

/// <summary>What WigiDash Manager shows as the widget's settings: the way into the editor and the size of the text.</summary>
internal sealed class SettingsPanel : UserControl
{
    private const double TextSize = 14;

    /// <summary>Builds the panel.</summary>
    /// <param name="textScale">The size of the text now.</param>
    /// <param name="setTextSize">Takes another size, in percent.</param>
    /// <param name="edit">Opens the editor over the given window.</param>
    public SettingsPanel(float textScale, Action<int> setTextSize, Action<Window?> edit)
    {
        var button = new Button
        {
            Content = "Cockpit bearbeiten …",
            Padding = new Thickness(18, 9, 18, 9),
            FontSize = TextSize,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
        };
        button.Click += (_, _) => edit(Window.GetWindow(this));

        var row = new WrapPanel();
        row.Children.Add(button);
        row.Children.Add(new TextBlock { Text = "Schriftgröße", FontSize = TextSize, Margin = new Thickness(24, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center });
        row.Children.Add(SizeBox(textScale, setTextSize));

        var content = new StackPanel { Margin = new Thickness(12) };
        PlainStyles.Use(content.Resources);
        content.Children.Add(row);
        content.Children.Add(new TextBlock
        {
            Margin = new Thickness(0, 10, 0, 0),
            TextWrapping = TextWrapping.Wrap,
            Text = "Seiten, Knöpfe, Aktionen, Tasten und Telemetriewerte. Für Live-Werte und Knopfdrücke muss die FGWT Companion App auf diesem PC laufen.",
        });
        Content = content;
    }

    private static ComboBox SizeBox(float textScale, Action<int> setTextSize)
    {
        var box = new ComboBox { Width = 150, Padding = new Thickness(8, 6, 8, 6), FontSize = TextSize, VerticalAlignment = VerticalAlignment.Center };
        int now = (int)Math.Round(textScale * 100);

        foreach (var (percent, name) in TextSizes.All)
            box.Items.Add(new ComboBoxItem { Content = name, Tag = percent, IsSelected = percent == now });

        box.SelectionChanged += (_, _) =>
        {
            if (box.SelectedItem is ComboBoxItem { Tag: int percent })
                setTextSize(percent);
        };

        return box;
    }
}
