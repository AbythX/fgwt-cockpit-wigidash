using System.Drawing;
using FgwtCockpit.Widget.Catalogs;
using FgwtCockpit.Widget.State;

namespace FgwtCockpit.Widget.Drawing;

/// <summary>What is around every page: the pages' keys on the left with the one for turning by itself, the warning lamps on top.</summary>
internal sealed class PanelFrame(Canvas canvas, Size size)
{
    /// <summary>How wide the pages' keys are.</summary>
    public const int RailWidth = 88;

    /// <summary>How high the lamps' strip is.</summary>
    public const int StripHeight = 48;

    private const float LampWidth = 56;

    private const float LampsLeft = 286;

    private const float StatusLeft = 894;

    /// <summary>The key at a point: a page's place, or the number of pages for the key below them.</summary>
    /// <returns>The key; -1 for none.</returns>
    public int KeyAt(DeckState state, int x, int y) =>
        x is < 0 or >= RailWidth || y < 0 || y >= size.Height ? -1 : y * (state.Layout.Pages.Count + 1) / size.Height;

    public void Draw(DeckState state)
    {
        DrawPages(state);
        DrawAuto(state);
        DrawSituation(state);
        DrawLamps(state);
        DrawStatus(state);
    }

    private RectangleF KeyArea(DeckState state, int index)
    {
        float height = size.Height / (float)(state.Layout.Pages.Count + 1);

        return new RectangleF(0, index * height, RailWidth, height);
    }

    private void DrawPages(DeckState state)
    {
        var pages = state.Layout.Pages;

        for (int i = 0; i < pages.Count; i++)
        {
            bool isShown = i == state.PageIndex;
            var area = KeyArea(state, i);

            if (isShown)
            {
                canvas.Fill(Palette.Mix(Palette.Blue, 0.24), area);
                canvas.Fill(Palette.Blue, new RectangleF(0, area.Top, 4, area.Height));
            }

            DrawKey(pages[i].Icon, pages[i].Name, area, isShown ? Palette.Foreground : Palette.Muted);
        }

        canvas.Fill(Palette.Edge, new RectangleF(RailWidth - 1, 0, 1, size.Height));
    }

    private void DrawAuto(DeckState state)
    {
        var area = RectangleF.Inflate(KeyArea(state, state.Layout.Pages.Count), -5, -5);
        var tone = state.IsAuto ? Palette.Green : Palette.Amber;
        canvas.Box(area, Palette.Mix(tone, 0.26), Palette.Mix(tone, 0.18), tone, 2, 7);
        DrawKey(state.IsAuto ? "Navigation" : "Lock", state.IsAuto ? "Auto" : Catalog.T("Fest"), area, Palette.Foreground);
    }

    /// <summary>Icon and name; with many pages there is room for the name alone.</summary>
    private void DrawKey(string? icon, string name, RectangleF area, Color color)
    {
        float text = canvas.Scaled(18), picture = Math.Min(22, area.Height - text - 6);

        if (picture < 12)
        {
            canvas.Text(name, RectangleF.Inflate(area, -6, 0), 14, isBold: true, color);
            return;
        }

        float top = area.Top + ((area.Height - text - picture - 2) / 2);
        canvas.Icon(icon, new RectangleF(area.Left + ((area.Width - picture) / 2), top, picture, picture), color);
        canvas.Text(name, new RectangleF(area.Left + 5, top + picture + 2, area.Width - 8, text), 14, isBold: true, color);
    }

    private void DrawSituation(DeckState state)
    {
        var (how, why) = state switch
        {
            { IsEditing: true } => (Catalog.T("Vorschau"), state.Page.Name),
            { IsAuto: false } => (Catalog.T("Seite fest"), Catalog.T("wechselt nicht")),
            { IsByHand: true } => (Catalog.T("Von Hand"), Catalog.T("bis zum nächsten Wechsel")),
            { Situation: { } situation } => (Catalog.T("Automatisch"), Catalog.T(situation)),
            _ => (Catalog.T("Automatisch"), Catalog.T("wartet auf Telemetrie")),
        };
        canvas.Text(how, new RectangleF(RailWidth + 8, 5, 184, 19), 14, isBold: true, Palette.Blue, StringAlignment.Near);
        canvas.Text(why, new RectangleF(RailWidth + 8, 24, 184, 19), 14, isBold: true, Palette.Soft, StringAlignment.Near);
    }

    private void DrawLamps(DeckState state)
    {
        for (int i = 0; i < WarningLamps.All.Count; i++)
        {
            var (label, name) = WarningLamps.All[i];
            var area = new RectangleF(LampsLeft + (i * (LampWidth + 4)), 9, LampWidth, 30);
            string value = state.Value(name) as string ?? "";
            bool isMajor = value.Contains("_MAJOR_"), isMinor = value.Contains("_MINOR_");
            var tone = isMajor ? Palette.Red : Palette.Amber;

            if (isMajor || isMinor)
                canvas.Glow(area, tone, 4);

            var back = isMajor ? tone : isMinor ? Palette.Mix(tone, 0.26) : Palette.Background;
            var text = isMajor ? Palette.Background : isMinor ? tone : value.EndsWith("_NOMINAL", StringComparison.Ordinal) ? Palette.Muted : Palette.Mix(Palette.Muted, 0.55);
            canvas.Box(area, back, back, isMajor || isMinor ? tone : Palette.Edge, 1.5f, 4);
            canvas.Text(label, RectangleF.Inflate(area, -3, -2), 14, isBold: true, text);
        }
    }

    private void DrawStatus(DeckState state)
    {
        var (text, color) = state switch
        {
            { IsEditing: true } => ("Editor", Palette.Amber),
            { IsOnline: false } => ("Offline", Palette.Red),
            { Game: "focused" } => (Catalog.T("Bereit"), Palette.Green),
            { Game: "running" } => (Catalog.T("Spiel hinten"), Palette.Amber),
            _ => (Catalog.T("Kein Spiel"), Palette.Amber),
        };
        canvas.Dot(color, new RectangleF(StatusLeft, 19, 10, 10));
        canvas.Text(text, new RectangleF(StatusLeft + 15, 12, size.Width - StatusLeft - 19, 24), 14, isBold: true, Palette.Soft, StringAlignment.Near);
    }
}
