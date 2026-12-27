using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using FgwtCockpit.Widget.Catalogs;

namespace FgwtCockpit.Widget.Editing;

/// <summary>How the editor's window is laid out: tools above the panel, what is wrong below it, the fields on the right.</summary>
internal sealed class EditorFrame : Grid
{
    private const double FieldsWidth = 420;

    private readonly TextBlock _error = new() { Foreground = EditorBrushes.Problem, TextWrapping = TextWrapping.Wrap, FontWeight = FontWeights.SemiBold };

    private readonly TextBlock _status = new() { Foreground = EditorBrushes.Quiet, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };

    /// <summary>Puts the parts in their places.</summary>
    /// <param name="tools">The buttons above.</param>
    /// <param name="panel">The panel's picture.</param>
    /// <param name="fields">The fields.</param>
    public EditorFrame(IEnumerable<Button> tools, UIElement panel, UIElement fields)
    {
        var above = new WrapPanel { Margin = new Thickness(14, 10, 14, 0) };

        foreach (var tool in tools)
            above.Children.Add(tool);

        above.Children.Add(_status);
        DockPanel.SetDock(above, Dock.Top);

        var below = new StackPanel { Margin = new Thickness(14, 0, 14, 10) };
        below.Children.Add(_error);
        below.Children.Add(new TextBlock { Text = Catalog.T("rules"), Foreground = EditorBrushes.Quiet, FontSize = 12 });
        DockPanel.SetDock(below, Dock.Bottom);

        var left = new DockPanel();
        left.Children.Add(above);
        left.Children.Add(below);
        left.Children.Add(new Border { Child = panel, Margin = new Thickness(14, 10, 14, 10) });

        var right = new ScrollViewer { Content = fields, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Background = Brushes.White };
        SetColumn(right, 1);

        ColumnDefinitions.Add(new ColumnDefinition());
        ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(FieldsWidth) });
        Children.Add(left);
        Children.Add(right);
    }

    public string Error
    {
        get => _error.Text;
        set => _error.Text = value;
    }

    public string Status
    {
        get => _status.Text;
        set => _status.Text = value;
    }
}
