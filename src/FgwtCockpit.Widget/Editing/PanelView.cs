using System.Drawing.Imaging;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using FgwtCockpit.Widget.Drawing;
using FgwtCockpit.Widget.Layouts;
using FgwtCockpit.Widget.State;

namespace FgwtCockpit.Widget.Editing;

/// <summary>The panel as it will look, in the editor: a click chooses a page or a cell, or fills a free place; a cell can be dragged.</summary>
internal sealed class PanelView : IDisposable
{
    /// <summary>The widget's size on the WigiDash, in pixels.</summary>
    private static readonly System.Drawing.Size PanelSize = new(1016, 592);

    private readonly LayoutEditor _editor;

    private readonly float _textScale;

    private readonly string? _design;

    private readonly DeckRenderer _renderer = new(PanelSize);

    private readonly Action _redraw;

    private CellDrag? _drag;

    /// <summary>Prepares the view.</summary>
    /// <param name="editor">The layout shown and changed.</param>
    /// <param name="textScale">The size of the text, 1 as designed.</param>
    /// <param name="design">The id of the panel's design; null for the first.</param>
    /// <param name="clicked">Hears that a click changed something.</param>
    /// <param name="redraw">Shows the picture anew while a cell is dragged.</param>
    public PanelView(LayoutEditor editor, float textScale, string? design, Action clicked, Action redraw)
    {
        (_editor, _textScale, _design, _redraw) = (editor, textScale, design, redraw);
        Image.MouseLeftButtonDown += (_, e) =>
        {
            Image.Focus();
            var (x, y) = PointOf(e);
            Click(x, y);
            clicked();

            if (_drag is not null)
                Image.CaptureMouse();
        };
        Image.MouseMove += (_, e) =>
        {
            var (x, y) = PointOf(e);
            Drag(x, y);
        };
        Image.MouseLeftButtonUp += (_, _) =>
        {
            if (Drop())
                clicked();
        };
        Image.LostMouseCapture += (_, _) => CancelDrag();
    }

    public Image Image { get; } = new() { Stretch = Stretch.Uniform, Cursor = Cursors.Hand, Focusable = true, FocusVisualStyle = null };

    /// <summary>A click, in the panel's pixels.</summary>
    public void Click(double x, double y)
    {
        _drag = null;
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
            var (column, row) = PlaceAt(state.Page, x, y);
            _drag = new CellDrag(_editor, (x, y), (column - cell.X, row - cell.Y));
            return;
        }

        foreach (var (freeColumn, freeRow) in LayoutRules.Slots(_editor.Page).ToList())
        {
            if (_renderer.BoundsOf(state.Page, freeColumn, freeRow).Contains((float)x, (float)y))
                _editor.AddCell(freeColumn, freeRow);
        }
    }

    /// <summary>The mouse moved with its button down: shows how it would be.</summary>
    public void Drag(double x, double y)
    {
        if (_drag is not { } drag || !drag.MoveTo((x, y), PlaceAt(State().Page, x, y)))
            return;

        Image.Cursor = drag.IsRefused ? Cursors.No : Cursors.SizeAll;
        _redraw();
    }

    /// <summary>The mouse button went up.</summary>
    /// <returns>Whether a cell was dragged.</returns>
    public bool Drop()
    {
        var drag = _drag;
        CancelDrag();

        if (drag is not { IsMoving: true })
            return false;

        drag.Drop();

        return true;
    }

    /// <summary>Leaves a dragged cell where it was.</summary>
    /// <returns>Whether one was dragged.</returns>
    public bool CancelDrag()
    {
        if (_drag is not { } drag)
            return false;

        // First: letting go of the mouse comes back here.
        _drag = null;
        Image.ReleaseMouseCapture();
        Image.Cursor = Cursors.Hand;

        if (drag.IsMoving)
            _redraw();

        return drag.IsMoving;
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

    /// <summary>A mouse position in the panel's pixels.</summary>
    private (double X, double Y) PointOf(MouseEventArgs e)
    {
        var at = e.GetPosition(Image);

        return (at.X / Image.ActualWidth * PanelSize.Width, at.Y / Image.ActualHeight * PanelSize.Height);
    }

    /// <summary>The column and row at a point, also outside the page.</summary>
    private (int X, int Y) PlaceAt(Layouts.Page page, double x, double y)
    {
        var (first, next) = (_renderer.BoundsOf(page, 0, 0), _renderer.BoundsOf(page, 1, 1));

        return ((int)Math.Floor((x - first.Left) / (next.Left - first.Left)), (int)Math.Floor((y - first.Top) / (next.Top - first.Top)));
    }

    private DeckState State()
    {
        var state = DeckState.Preview(new Layout(_drag?.Preview ?? _editor.Draft), _editor.PageIndex);
        (state.IsEditing, state.SelectedId, state.TextScale, state.DesignId) = (true, _editor.SelectedId, _textScale, _design);

        return state;
    }
}
