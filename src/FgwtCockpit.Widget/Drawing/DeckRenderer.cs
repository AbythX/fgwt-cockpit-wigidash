using System.Drawing;
using System.Drawing.Imaging;
using FgwtCockpit.Widget.Catalogs;
using FgwtCockpit.Widget.Layouts;
using FgwtCockpit.Widget.State;

namespace FgwtCockpit.Widget.Drawing;

/// <summary>Draws the cockpit in the look of the website's dark theme and knows where its tabs and cells are.</summary>
internal sealed class DeckRenderer : IDisposable
{
    private const int TabHeight = 60;

    private const int StatusWidth = 116;

    private const int Gap = 8;

    private readonly Size _size;

    private readonly Canvas _canvas = new();

    private readonly Instruments _instruments;

    private readonly ButtonFace _face;

    /// <summary>Prepares for pictures of one size.</summary>
    /// <param name="size">The panel's size in pixels.</param>
    public DeckRenderer(Size size)
    {
        _size = size;
        _instruments = new Instruments(_canvas);
        _face = new ButtonFace(_canvas);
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
        _canvas.Begin(graphics, state.TextScale);
        DrawTabs(state);
        DrawStatus(state);

        foreach (var cell in state.Page.Cells)
            DrawCell(state, cell);

        if (state.IsEditing)
            DrawEditing(state);

        return picture;
    }

    /// <summary>The tab at a point.</summary>
    /// <returns>The page's place; -1 for none.</returns>
    public int TabAt(DeckState state, int x, int y)
    {
        int width = _size.Width - StatusWidth;

        return y is < 0 or >= TabHeight || x < 0 || x >= width ? -1 : x * state.Layout.Pages.Count / width;
    }

    public Cell? CellAt(DeckState state, int x, int y) => state.Page.Cells.FirstOrDefault(cell => BoundsOf(state.Page, cell).Contains(x, y));

    /// <summary>The frame of a place in the grid, in pixels.</summary>
    public RectangleF BoundsOf(Page page, int x, int y, int w = 1, int h = 1)
    {
        float width = (_size.Width - Gap) / (float)page.Cols, height = (_size.Height - TabHeight - Gap) / (float)page.Rows;

        return new RectangleF(Gap + (x * width), TabHeight + Gap + (y * height), (w * width) - Gap, (h * height) - Gap);
    }

    /// <inheritdoc />
    public void Dispose() => _canvas.Dispose();

    private RectangleF BoundsOf(Page page, Cell cell) => BoundsOf(page, cell.X, cell.Y, cell.W, cell.H);

    private void DrawTabs(DeckState state)
    {
        var pages = state.Layout.Pages;
        float width = (_size.Width - StatusWidth) / (float)pages.Count;

        for (int i = 0; i < pages.Count; i++)
        {
            bool isShown = i == state.PageIndex;
            var color = isShown ? Palette.Foreground : Palette.Muted;
            float left = i * width;
            _canvas.Icon(pages[i].Icon, new RectangleF(left + (width / 2) - 10, 5, 20, 20), color);
            _canvas.Text(pages[i].Name, new RectangleF(left + 3, 27, width - 6, 27), 15, isBold: true, color);

            if (isShown)
                _canvas.Fill(Palette.Blue, new RectangleF(left + 6, TabHeight - 4, width - 12, 3));
        }

        _canvas.Fill(Palette.Line, new RectangleF(0, TabHeight - 1, _size.Width, 1));
    }

    private void DrawStatus(DeckState state)
    {
        var (text, color) = state switch
        {
            { IsEditing: true } => ("Vorschau", Palette.Amber),
            { IsOnline: false } => ("Offline", Palette.Red),
            { Game: "focused" } => ("Bereit", Palette.Green),
            { Game: "running" } => ("Spiel hinten", Palette.Amber),
            _ => ("Kein Spiel", Palette.Amber),
        };
        float left = _size.Width - StatusWidth, middle = TabHeight / 2f;
        _canvas.Dot(color, new RectangleF(left + 8, middle - 5, 10, 10));
        _canvas.Text(text, new RectangleF(left + 22, middle - 12, StatusWidth - 26, 24), 14, isBold: true, Palette.Muted, StringAlignment.Near);
    }

    private void DrawCell(DeckState state, Cell cell)
    {
        var area = BoundsOf(state.Page, cell);
        bool isLit = cell.IsLit(state.Values);
        var tone = Palette.Of(isLit ? cell.Binding?.Color : cell.Color);
        string? hint = cell.IsButton ? state.HintOf(cell) : null;

        if (hint is not null)
            _canvas.Card(area, Palette.Mix(Palette.Blue, 0.09), Palette.Mix(Palette.Muted, 0.25), 1);
        else if (isLit)
            _canvas.Card(area, Palette.Mix(tone, 0.26), tone, 2);
        else
            _canvas.Card(area, Palette.Mix(Palette.Blue, 0.09), Palette.Line, 1);

        if (cell.IsButton)
            _face.Draw(state, cell, area, hint, hint is null ? tone : Palette.Mix(Palette.Muted, 0.6));
        else
            DrawReadout(state, cell, area, tone);
    }

    private void DrawReadout(DeckState state, Cell cell, RectangleF area, Color tone)
    {
        float label = _canvas.Scaled(20);
        _canvas.Text(cell.Label, new RectangleF(area.Left + 12, area.Top + 7, area.Width - 24, label), 15, isBold: true, Palette.Blue, StringAlignment.Near);
        var inner = new RectangleF(area.Left + 14, area.Top + 9 + label, area.Width - 28, area.Height - 17 - label);

        if (cell.Kind != "value")
        {
            _instruments.Draw(cell.Widget, state, inner);
            return;
        }

        object? value = state.Value(cell.Value);
        string unit = value is null || string.IsNullOrEmpty(cell.Unit) ? "" : " " + cell.Unit;
        _canvas.Text(ValueText.Of(value, cell.Value) + unit, inner, 30, isBold: true, tone);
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
