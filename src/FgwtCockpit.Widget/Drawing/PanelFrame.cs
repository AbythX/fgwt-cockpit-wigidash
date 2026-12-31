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
                DrawChosen(area);

            DrawKey(pages[i].Icon, pages[i].Name, area, isShown ? Palette.OnLit(Palette.Foreground) : Palette.Muted);
        }

        canvas.Fill(Palette.Edge, new RectangleF(RailWidth - 1, 0, 1, size.Height));
    }

    private void DrawChosen(RectangleF area)
    {
        if (Palette.Design == Design.Station)
            canvas.Fill(Palette.Mix(Palette.Blue, 0.14), area);

        if (Palette.Design == Design.Amber)
            canvas.Fill(Palette.Blue, area);
        else
            canvas.Fill(Palette.Blue, new RectangleF(0, area.Top, Palette.Design == Design.Glass ? 2 : 4, area.Height));
    }

    /// <summary>In amber turning by itself is filled and a fixed page an outline.</summary>
    private void DrawAuto(DeckState state)
    {
        var area = RectangleF.Inflate(KeyArea(state, state.Layout.Pages.Count), -5, -5);
        var tone = state.IsAuto ? Palette.Green : Palette.Yellow;
        bool isFilled = Palette.Design == Design.Amber && state.IsAuto;
        var back = isFilled ? tone : Palette.Mix(tone, Palette.Design == Design.Station ? 0.16 : 0.04);
        canvas.Box(area, back, back, tone, Palette.Design == Design.Glass ? 1 : 2, 7);
        DrawKey(state.IsAuto ? "Navigation" : "Lock", state.IsAuto ? "Auto" : Catalog.T("Fest"), area, isFilled ? Palette.Background : tone);
    }

    /// <summary>Icon and name; with many pages there is room for the name alone.</summary>
    private void DrawKey(string? icon, string name, RectangleF area, Color color)
    {
        float text = canvas.Scaled(18), picture = Math.Min(22, area.Height - text - 6);

        if (picture < 12)
        {
            canvas.Text(Palette.Caption(name), RectangleF.Inflate(area, -6, 0), 14, isBold: true, color);
            return;
        }

        float top = area.Top + ((area.Height - text - picture - 2) / 2);
        canvas.Icon(icon, new RectangleF(area.Left + ((area.Width - picture) / 2), top, picture, picture), color);
        canvas.Text(Palette.Caption(name), new RectangleF(area.Left + 5, top + picture + 2, area.Width - 8, text), 14, isBold: true, color);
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
            DrawLamp(label, value, area);
        }
    }

    /// <summary>One lamp: caution and alarm differ in more than their colour, and one that is not reported is dashed.</summary>
    private void DrawLamp(string label, string value, RectangleF area)
    {
        bool isMajor = value.Contains("_MAJOR_"), isOn = isMajor || value.Contains("_MINOR_"), isFilled = isMajor && Palette.Design == Design.Amber;
        var tone = isMajor ? Palette.Red : isOn ? Palette.Yellow : Palette.Muted;
        var text = area;

        switch (Palette.Design)
        {
            case Design.Glass:
                DrawFoot(area, tone, isMajor, isOn, value.Length == 0);
                break;

            case Design.Amber:
                if (isFilled)
                    canvas.Fill(tone, area);
                else
                    canvas.Outline(area, isOn ? tone : Palette.Unlit, 2, isDashed: value.Length == 0);

                label = isMajor ? "!!" + label : isOn ? "!" + label : label;
                break;

            default:
                text = RectangleF.FromLTRB(area.Left, area.Top + 7, area.Right, area.Bottom);
                DrawSegments(area, tone, isMajor, isOn, value.Length == 0);
                break;
        }

        canvas.Text(label, RectangleF.Inflate(text, -3, -2), 14, isBold: true, isFilled ? Palette.Background : isOn || value.Length > 0 ? tone : Palette.Mix(tone, 0.7));
    }

    /// <summary>The station's lamp: one segment for a caution, three for an alarm.</summary>
    private void DrawSegments(RectangleF area, Color tone, bool isMajor, bool isOn, bool isUnknown)
    {
        if (isOn)
            canvas.Glow(area, tone, 4);

        var back = isOn ? Palette.Mix(tone, 0.12) : Palette.Background;
        canvas.Box(area, back, back, isUnknown ? back : isOn ? Palette.Mix(tone, 0.65) : Palette.Track, 1, 4);

        if (isUnknown)
            canvas.Outline(area, Palette.Edge, 1, isDashed: true, 4);

        var bar = new RectangleF(area.Left + (area.Width * 0.18f), area.Top + 4, area.Width * 0.64f, isMajor ? 5 : 3);
        int count = isMajor ? 3 : 1;

        for (int i = 0; i < count; i++)
            canvas.Fill(isOn ? tone : Palette.Track, new RectangleF(bar.Left + (i * bar.Width / count), bar.Top, (bar.Width / count) - (isMajor ? 2 : 0), bar.Height));
    }

    /// <summary>Glass has only a line below: thick for a caution, double for an alarm.</summary>
    private void DrawFoot(RectangleF area, Color tone, bool isMajor, bool isOn, bool isUnknown)
    {
        if (isMajor)
        {
            canvas.Fill(Palette.Mix(tone, 0.14), area);
            canvas.Fill(tone, new RectangleF(area.Left, area.Bottom - 5, area.Width, 1.5f));
        }

        canvas.Line(isOn ? tone : Palette.Edge, isOn ? 2 : 1, new PointF(area.Left, area.Bottom), new PointF(area.Right, area.Bottom), isUnknown);
    }

    private void DrawStatus(DeckState state)
    {
        var (text, color) = state switch
        {
            { IsEditing: true } => ("Editor", Palette.Yellow),
            { IsOnline: false } => ("Offline", Palette.Red),
            { Game: "focused" } => (Catalog.T("Bereit"), Palette.Green),
            { Game: "running" } => (Catalog.T("Spiel hinten"), Palette.Yellow),
            _ => (Catalog.T("Kein Spiel"), Palette.Yellow),
        };
        canvas.Dot(color, new RectangleF(StatusLeft, 19, 10, 10));
        canvas.Text(text, new RectangleF(StatusLeft + 15, 12, size.Width - StatusLeft - 19, 24), 14, isBold: true, Palette.Soft, StringAlignment.Near);
    }
}
