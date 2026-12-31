using System.Drawing;
using System.Drawing.Imaging;
using FgwtCockpit.Widget.Catalogs;
using FgwtCockpit.Widget.Layouts;
using FgwtCockpit.Widget.State;

namespace FgwtCockpit.Widget.Drawing;

/// <summary>Draws the cockpit in the design chosen and knows where its pages' keys and its cells are.</summary>
internal sealed class DeckRenderer : IDisposable
{
    private const int Gap = 8;

    private readonly Size _size;

    private readonly Canvas _canvas = new();

    private readonly Instruments _instruments;

    private readonly ButtonFace _face;

    private readonly SwitchFace _switch;

    private readonly PanelFrame _frame;

    /// <summary>Prepares for pictures of one size.</summary>
    /// <param name="size">The panel's size in pixels.</param>
    public DeckRenderer(Size size)
    {
        _size = size;
        _instruments = new Instruments(_canvas);
        _face = new ButtonFace(_canvas);
        _switch = new SwitchFace(_canvas);
        _frame = new PanelFrame(_canvas, size);
    }

    /// <summary>The starter layout as WigiDash Manager shows it in its list of widgets.</summary>
    public static Bitmap Preview(Size size)
    {
        using var renderer = new DeckRenderer(size);

        return renderer.Draw(DeckState.Preview(new Layout(Catalog.Starter())));
    }

    /// <summary>Draws the page shown.</summary>
    /// <param name="state">What to show.</param>
    /// <returns>The picture in the panel's own colour format; the caller's to dispose.</returns>
    public Bitmap Draw(DeckState state)
    {
        var picture = new Bitmap(_size.Width, _size.Height, PixelFormat.Format16bppRgb565);
        using var graphics = Graphics.FromImage(picture);
        Palette.Use(state.Design);
        _canvas.Begin(graphics, state.TextScale);
        _frame.Draw(state);

        foreach (var cell in state.Page.Cells)
            DrawCell(state, cell);

        if (state.BannerPlace is { } place)
            DrawBanner(BoundsOf(state.Page, place));

        if (state.IsEditing)
            DrawEditing(state);

        return picture;
    }

    /// <summary>The page whose key is at a point.</summary>
    /// <returns>The page's place; -1 for none.</returns>
    public int TabAt(DeckState state, int x, int y) => _frame.KeyAt(state, x, y) is var key && key < state.Layout.Pages.Count ? key : -1;

    /// <summary>Whether the key for turning pages by itself is at a point.</summary>
    public bool IsAutoAt(DeckState state, int x, int y) => _frame.KeyAt(state, x, y) == state.Layout.Pages.Count;

    /// <summary>The side of a switch at a point; null for a cell that has none.</summary>
    public bool? SideAt(DeckState state, Cell cell, int x, int y) =>
        cell.IsSwitch ? SwitchFace.SideAt(cell, BoundsOf(state.Page, cell), x, y, cell.IsOn(state.Values)) : null;

    public Cell? CellAt(DeckState state, int x, int y) => state.Page.Cells.FirstOrDefault(cell => BoundsOf(state.Page, cell).Contains(x, y));

    /// <summary>The frame of a place in the grid, in pixels.</summary>
    public RectangleF BoundsOf(Page page, int x, int y, int w = 1, int h = 1)
    {
        const int Left = PanelFrame.RailWidth, Top = PanelFrame.StripHeight;
        float width = (_size.Width - Left - Gap) / (float)page.Cols, height = (_size.Height - Top - Gap) / (float)page.Rows;

        return new RectangleF(Left + Gap + (x * width), Top + Gap + (y * height), (w * width) - Gap, (h * height) - Gap);
    }

    /// <inheritdoc />
    public void Dispose() => _canvas.Dispose();

    private RectangleF BoundsOf(Page page, Cell cell) => BoundsOf(page, cell.X, cell.Y, cell.W, cell.H);

    private void DrawCell(DeckState state, Cell cell)
    {
        var area = BoundsOf(state.Page, cell);

        if (cell.IsSwitch)
            _switch.Draw(state, cell, area);
        else if (cell.IsButton)
            _face.Draw(state, cell, area);
        else
            DrawReadout(state, cell, area);
    }

    /// <summary>Says once for all locked buttons why they are.</summary>
    private void DrawBanner(RectangleF place)
    {
        float title = _canvas.Scaled(34), text = _canvas.Scaled(22), width = Math.Min(430, place.Width - 16), height = Math.Min(title + text + 24, place.Height - 8);
        var area = new RectangleF(place.Left + ((place.Width - width) / 2), place.Top + ((place.Height - height) / 2), width, height);
        _canvas.Glow(area, Palette.Yellow, 10);
        _canvas.Box(area, Palette.Mix(Palette.Yellow, 0.12), Palette.Mix(Palette.Yellow, 0.06), Palette.Yellow, 2);
        float top = area.Top + ((height - title - text) / 2);
        _canvas.Text(Catalog.T("Nicht im Sitz"), new RectangleF(area.Left + 10, top, width - 20, title), 24, isBold: true, Palette.Foreground);
        _canvas.Text(Catalog.T("Tasten mit Schloss gehen nur im Sitz"), new RectangleF(area.Left + 10, top + title, width - 20, text), 15, isBold: true, Palette.Yellow);
    }

    private void DrawReadout(DeckState state, Cell cell, RectangleF area)
    {
        bool isLit = cell.IsLit(state.Values);
        var tone = Palette.Of(isLit ? cell.Binding?.Color : cell.Color);

        if (isLit)
            _canvas.Glow(area, tone, 10);

        _canvas.Panel(area);

        if (isLit)
            _canvas.Outline(area, tone, 2, isDashed: false);

        // It has captions of its own.
        if (cell.Widget == "flightDisplay")
        {
            _instruments.Draw(cell.Widget, state, RectangleF.Inflate(area, -8, -8));
            return;
        }

        float label = _canvas.Scaled(20);
        _canvas.Title(cell.Label, new RectangleF(area.Left + 13, area.Top + 6, area.Width - 26, label));
        var inner = new RectangleF(area.Left + 13, area.Top + 10 + label, area.Width - 26, area.Height - 20 - label);

        if (cell.Kind != "value")
        {
            _instruments.Draw(cell.Widget, state, inner);
            return;
        }

        object? value = state.Value(cell.Value);
        string unit = value is null || string.IsNullOrEmpty(cell.Unit) ? "" : " " + cell.Unit;
        bool hasTone = isLit || cell.Color is not (null or "default");
        _canvas.Display(ValueText.Of(value, cell.Value) + unit, RectangleF.Inflate(inner, 4, 1), 28, hasTone ? tone : null, value is not null);
    }

    /// <summary>The editor's marks: free places and the selected cell.</summary>
    private void DrawEditing(DeckState state)
    {
        var page = state.Page;
        var free = from y in Enumerable.Range(0, page.Rows)
                   from x in Enumerable.Range(0, page.Cols)
                   where !page.Cells.Any(cell => cell.Covers(x, y))
                   select BoundsOf(page, x, y);

        foreach (var place in free)
        {
            _canvas.Outline(place, Palette.Mix(Palette.Muted, 0.6), 1, isDashed: true);
            _canvas.Icon("Plus", new RectangleF(place.Left + (place.Width / 2) - 10, place.Top + (place.Height / 2) - 10, 20, 20), Palette.Muted);
        }

        if (page.Cells.FirstOrDefault(cell => cell.Id == state.SelectedId) is { } selected)
            _canvas.Outline(BoundsOf(page, selected), Palette.Foreground, 4, isDashed: false);
    }
}
