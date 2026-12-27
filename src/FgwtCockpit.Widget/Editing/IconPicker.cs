using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using FgwtCockpit.Widget.Catalogs;
using FgwtCockpit.Widget.Drawing;

namespace FgwtCockpit.Widget.Editing;

/// <summary>The icons to choose from, with a search; stays open or closed while the fields around it are shown anew.</summary>
/// <param name="fields">Where to show it.</param>
internal sealed class IconPicker(FieldList fields)
{
    private string _search = "";

    private bool _isOpen;

    /// <summary>Shows the picker.</summary>
    /// <param name="chosen">The icon now; null for none.</param>
    /// <param name="choose">Takes another one; null for none.</param>
    public void Show(string? chosen, Action<string?> choose)
    {
        var list = new WrapPanel();
        var search = new TextBox { Text = _search, Padding = new Thickness(6), ToolTip = Catalog.T("search"), Margin = new Thickness(0, 6, 0, 4) };
        search.TextChanged += (_, _) =>
        {
            _search = search.Text;
            Fill(list, choose);
        };
        Fill(list, choose);

        var content = new StackPanel();
        content.Children.Add(search);
        content.Children.Add(new ScrollViewer { Content = list, MaxHeight = 180, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });

        var expander = new Expander { Header = Header(chosen), Content = content, IsExpanded = _isOpen, Foreground = EditorBrushes.Ink };
        expander.Expanded += (_, _) => _isOpen = true;
        expander.Collapsed += (_, _) => _isOpen = false;
        fields.Add(expander);
    }

    private static StackPanel Header(string? chosen)
    {
        var header = new StackPanel { Orientation = Orientation.Horizontal };

        if (chosen is not null && IconData.Paths.ContainsKey(chosen))
            header.Children.Add(View(chosen));

        header.Children.Add(new TextBlock { Text = $" {Catalog.T("icon")} · {chosen ?? "—"}", VerticalAlignment = VerticalAlignment.Center });

        return header;
    }

    private static Viewbox View(string name)
    {
        var canvas = new System.Windows.Controls.Canvas { Width = 24, Height = 24 };

        foreach (string data in IconData.Paths[name])
        {
            canvas.Children.Add(new Path
            {
                Data = Geometry.Parse(data),
                Stroke = EditorBrushes.Ink,
                StrokeThickness = 1.7,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
            });
        }

        return new Viewbox { Child = canvas, Width = 22, Height = 22 };
    }

    private void Fill(WrapPanel list, Action<string?> choose)
    {
        list.Children.Clear();
        list.Children.Add(Choice("—", null, choose));

        foreach (string name in IconData.Paths.Keys.Where(icon => icon.IndexOf(_search, StringComparison.OrdinalIgnoreCase) >= 0))
            list.Children.Add(Choice(View(name), name, choose));
    }

    private Button Choice(object content, string? name, Action<string?> choose)
    {
        var button = fields.Button(content, () => choose(name));
        (button.ToolTip, button.Tag) = (name ?? Catalog.T("none"), "icon-" + name);
        (button.Width, button.Height, button.Margin, button.Padding) = (40, 40, new Thickness(2), new Thickness(4));

        return button;
    }
}
