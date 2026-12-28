using System.Drawing.Imaging;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using FgwtCockpit.Widget.Drawing;
using FgwtCockpit.Widget.Layouts;
using FgwtCockpit.Widget.State;

namespace FgwtCockpit.Widget.Editing;

/// <summary>The panel as it will look, in the editor: a click chooses a page or a cell, or fills a free place.</summary>
internal sealed class PanelView : IDisposable
{
    /// <summary>The widget's size on the WigiDash, in pixels.</summary>
    private static readonly System.Drawing.Size PanelSize = new(1016, 592);

    private readonly LayoutEditor _editor;

    private readonly float _textScale;

    private readonly DeckRenderer _renderer = new(PanelSize);

    /// <summary>Prepares the view.</summary>
    /// <param name="editor">The layout shown and changed.</param>
    /// <param name="textScale">The size of the text, 1 as designed.</param>
    /// <param name="clicked">Hears that a click changed something.</param>
    public PanelView(LayoutEditor editor, float textScale, Action clicked)
    {
        (_editor, _textScale) = (editor, textScale);
        Image.MouseLeftButtonDown += (_, e) =>
        {
            var at = e.GetPosition(Image);
            Click(at.X / Image.ActualWidth * PanelSize.Width, at.Y / Image.ActualHeight * PanelSize.Height);
            clicked();
        };
    }

    public Image Image { get; } = new() { Stretch = Stretch.Uniform, Cursor = Cursors.Hand };

    /// <summary>A click, in the panel's pixels.</summary>
    public void Click(double x, double y)
    {
        var state = State();
        int tab = _renderer.TabAt(state, (int)x, (int)y);

        if (tab >= 0)
        {
            _editor.SelectPage(tab);
            return;
        }

        if (_renderer.CellAt(state, (int)x, (int)y) is { } cell)
        {
            _editor.SelectCell(cell.Id);
            return;
        }

        foreach (var (column, row) in LayoutRules.Slots(_editor.Page).ToList())
        {
            if (_renderer.BoundsOf(state.Page, column, row).Contains((float)x, (float)y))
                _editor.AddCell(column, row);
        }
    }

    public void Draw(LiveView now)
    {
        var state = State();
        state.Holdable = now.Holdable;

        foreach (var value in now.Values)
            state.Values[value.Key] = value.Value;

        using var picture = _renderer.Draw(state);
        var data = picture.LockBits(new(System.Drawing.Point.Empty, picture.Size), ImageLockMode.ReadOnly, picture.PixelFormat);

        try
        {
            Image.Source = BitmapSource.Create(picture.Width, picture.Height, 96, 96, PixelFormats.Bgr565, null, data.Scan0, data.Stride * data.Height, data.Stride);
        }
        finally
        {
            picture.UnlockBits(data);
        }
    }

    /// <inheritdoc />
    public void Dispose() => _renderer.Dispose();

    private DeckState State()
    {
        var state = DeckState.Preview(new Layout(_editor.Draft), _editor.PageIndex);
        (state.IsEditing, state.SelectedId, state.TextScale) = (true, _editor.SelectedId, _textScale);

        return state;
    }
}
