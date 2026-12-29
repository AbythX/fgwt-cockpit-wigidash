using System.Drawing;
using FgwtCockpit.Widget.Catalogs;
using FgwtCockpit.Widget.State;
using static FgwtCockpit.Widget.Drawing.InstrumentParts;
using static FgwtCockpit.Widget.Drawing.ValueText;

namespace FgwtCockpit.Widget.Drawing;

/// <summary>How the player is, where, and what there is to do.</summary>
/// <param name="canvas">Where they are drawn.</param>
/// <param name="parts">What they are made of.</param>
internal sealed class PlayerInstruments(Canvas canvas, InstrumentParts parts)
{
    /// <summary>Only a picture: the game sends the rate, not the beat.</summary>
    private const string Beat = "M0 20 H24 L30 13 L36 20 H42 L48 2 L56 32 L62 20 H70 L76 15 L82 20 H100";

    /// <summary>More steps than this are only told in numbers.</summary>
    private const int MostSteps = 12;

    public void Rings(DeckState state, RectangleF area)
    {
        // Whether much hunger is a high or a low number the game's schema does not say, so those two do not warn.
        (string Field, string Name, bool Warns)[] rings = [("health", Catalog.T("Gesundheit"), true), ("oxygen", Catalog.T("Sauerstoff"), true), ("hunger", "Hunger", false), ("thirst", Catalog.T("Durst"), false)];
        float width = area.Width / (rings.Length + 1);

        for (int i = 0; i < rings.Length; i++)
        {
            double? value = NumberOf(state, rings[i].Field);
            var place = new RectangleF(area.Left + (i * width), area.Top, width - 4, area.Height);
            parts.Dial(place, value, Number(state, rings[i].Field, " %"), rings[i].Name, rings[i].Warns ? Palette.OfLevel(value) : Palette.Lit);
        }

        Pulse(state, new RectangleF(area.Left + (rings.Length * width) + 2, area.Top + 3, width - 2, area.Height - 6));
    }

    public void Vitals(DeckState state, RectangleF area)
    {
        (string Name, string Value)[] columns = [(Catalog.T("Gesundheit"), Number(state, "health", " %")), (Catalog.T("Sauerstoff"), Number(state, "oxygen", " %")), (Catalog.T("Puls"), Number(state, "heartRate"))];
        canvas.Screen(area);

        for (int i = 0; i < columns.Length; i++)
            parts.Figure(RectangleF.Inflate(Side(area, i / (float)columns.Length, (i + 1) / (float)columns.Length), -4, -5), columns[i].Value, columns[i].Name, 27, Palette.Foreground);
    }

    public void Air(DeckState state, RectangleF area)
    {
        var (text, color) = state.Value("telemetry.breathable") switch
        {
            true => (Catalog.T("Atembar"), Palette.Green),
            false => (Catalog.T("Keine Atemluft"), Palette.Red),
            _ => (None, Palette.Muted),
        };
        canvas.Text(text, Part(area, 0, 0.27f), 21, isBold: true, color);
        parts.Rows(
            Part(area, 0.28f, 1),
            (Catalog.T("Außen"), Number(state, "outsideTemperature", " °C", 1)),
            (Catalog.T("Schwerkraft"), Number(state, "gravity", " g", 2)),
            (Catalog.T("Strahlung"), Number(state, "radiation", "", 2)));
    }

    public void Location(DeckState state, RectangleF area)
    {
        string place = Of(state, "location");

        if (area.Width < 180 || area.Height < 90)
        {
            canvas.Text(place, area, 22, isBold: true, Palette.Foreground);
            return;
        }

        canvas.Text(place, Part(area, 0, 0.27f), 22, isBold: true, Palette.Foreground);
        string armistice = state.Value("telemetry.actor.state.location.armistice_zone") switch
        {
            true => Catalog.T("Ja"),
            false => Catalog.T("Nein"),
            _ => None,
        };
        parts.Rows(Part(area, 0.28f, 1), (Catalog.T("Waffenruhe"), armistice), ("CrimeStat", Number(state, "actor.state.crime_stat")), (Catalog.T("Guthaben"), Number(state, "balance", " aUEC")));
    }

    public void Clock(RectangleF area)
    {
        canvas.Screen(area);
        canvas.Text(Time(DateTime.Now), RectangleF.Inflate(area, -8, -4), 38, isBold: true, Palette.Cyan);
    }

    public void Contract(DeckState state, RectangleF area)
    {
        canvas.Screen(area);
        var inner = RectangleF.Inflate(area, -14, -7);

        if (state.Value("telemetry.contractTitle") is not string title)
        {
            canvas.Paragraph(Catalog.T("noContract"), inner, 18, isBold: false, Palette.Muted);
            return;
        }

        float line = canvas.Scaled(30), small = canvas.Scaled(20), steps = canvas.Scaled(20);
        canvas.Text(title, new RectangleF(inner.Left, inner.Top, inner.Width, line), 20, isBold: true, Palette.Foreground, StringAlignment.Near);
        float goalHeight = canvas.Scaled(25);

        // What to do comes before who asks for it.
        if (inner.Height >= line + small + 4 + goalHeight + steps)
        {
            canvas.Text(Of(state, "contractGiver"), new RectangleF(inner.Left, inner.Top + line, inner.Width, small), LabelSize, isBold: true, Palette.Muted, StringAlignment.Near);
            line += small + 4;
        }

        var goal = RectangleF.FromLTRB(inner.Left, inner.Top + line, inner.Right, inner.Bottom - steps);

        if (goal.Height >= goalHeight)
            canvas.Paragraph(Of(state, "contractObjective"), goal, 17, isBold: false, Palette.Foreground);

        Steps(state, new RectangleF(inner.Left, inner.Bottom - steps, inner.Width, steps));
    }

    private void Steps(DeckState state, RectangleF area)
    {
        if (NumberOf(state, "contractTotal") is not { } all || all <= 0)
            return;

        double done = NumberOf(state, "contractCompleted") ?? 0;
        canvas.Text($"{Of(done)} / {Of(all)}", Side(area, 0.86f, 1), LabelSize, isBold: true, Palette.Foreground, StringAlignment.Far);

        if (all <= MostSteps)
            canvas.Blocks(Palette.Lit, new RectangleF(area.Left, area.Top + (area.Height / 2) - 4, area.Width * 0.84f, 8), (int)all, done / all * 100);
    }

    private void Pulse(DeckState state, RectangleF area)
    {
        canvas.Screen(area);
        bool isKnown = NumberOf(state, "heartRate") is not null;
        float width = area.Width - 14, height = Math.Min(width * 0.34f, area.Height * 0.32f);
        canvas.Shape(Beat, new RectangleF(area.Left + 7, area.Top + (area.Height * 0.08f), width, height), new SizeF(100, 34), null, isKnown ? Palette.Red : Palette.Edge, 2.5f);
        parts.Figure(Part(area, 0.42f, 0.96f), Number(state, "heartRate"), "BPM", 30, Palette.Foreground);
    }
}
