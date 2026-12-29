using System.Drawing;
using FgwtCockpit.Widget.Catalogs;
using FgwtCockpit.Widget.State;
using static FgwtCockpit.Widget.Drawing.InstrumentParts;
using static FgwtCockpit.Widget.Drawing.ValueText;

namespace FgwtCockpit.Widget.Drawing;

/// <summary>Where the quantum drive goes and how far it is. The route is only a picture: the game sends no share of the way.</summary>
/// <param name="canvas">Where it is drawn.</param>
/// <param name="parts">What it is made of.</param>
internal sealed class QuantumInstrument(Canvas canvas, InstrumentParts parts)
{
    private const string Travel = "vehicle.state.quantum_travel.";

    private const string Ship = "M0 11 L10 0 L38 11 L10 22 Z";

    private static readonly PointF[] Stars =
    [
        new(0.12f, 0.2f), new(0.36f, 0.82f), new(0.56f, 0.16f), new(0.9f, 0.14f), new(0.45f, 0.36f), new(0.28f, 0.3f), new(0.1f, 0.84f), new(0.55f, 0.72f),
    ];

    public void Draw(DeckState state, RectangleF area)
    {
        if (area.Width < 620)
        {
            Small(state, area);
            return;
        }

        float text = area.Width * 0.255f, dial = Math.Min(area.Height - canvas.Scaled(10), area.Width * 0.125f), eta = area.Width * 0.115f;
        Destination(state, new RectangleF(area.Left, area.Top, text, area.Height));
        float right = area.Right - eta, dials = right - 10 - (3 * dial);
        Route(state, new RectangleF(area.Left + text + 14, area.Top + 2, dials - area.Left - text - 24, area.Height - 4));
        Dials(state, new RectangleF(dials, area.Top, 3 * dial, area.Height));

        var arrival = new RectangleF(right, area.Top, eta, area.Height);
        canvas.Text(Catalog.T("Ankunft in"), Part(arrival, 0.22f, 0.42f), LabelSize, isBold: true, Palette.Muted);
        canvas.Text(Eta(state), Part(arrival, 0.42f, 0.76f), 32, isBold: true, Palette.Amber);
    }

    private static string Eta(DeckState state) => Duration(NumberOf(state, Travel + "eta_seconds"));

    private static bool IsUnderWay(DeckState state) => Of(state, "quantumState") is var words && (words == Catalog.T("Richtet aus") || words == Catalog.T("Unterwegs"));

    private static Color ReadyColor(double? percent) => percent >= 99.5 ? Palette.Green : Palette.Lit;

    private void Small(DeckState state, RectangleF area)
    {
        canvas.Text(Of(state, "quantumDestination"), Part(area, 0, 0.26f), 22, isBold: true, Palette.Foreground);
        parts.Rows(
            Part(area, 0.28f, 1),
            (Catalog.T("Zustand"), Of(state, "quantumState")),
            (Catalog.T("Ankunft in"), Eta(state)),
            (Catalog.T("Entfernung"), Distance(NumberOf(state, Travel + "remaining_distance_m"))));
    }

    private void Destination(DeckState state, RectangleF area)
    {
        canvas.Text(Catalog.T("Ziel"), Part(area, 0, 0.16f), LabelSize, isBold: true, Palette.Muted, StringAlignment.Near);
        canvas.Text(Of(state, "quantumDestination"), Part(area, 0.16f, 0.5f), 32, isBold: true, Palette.Foreground, StringAlignment.Near);
        parts.Rows(Part(area, 0.52f, 1), (Catalog.T("Zustand"), Of(state, "quantumState")), (Catalog.T("Entfernung"), Distance(NumberOf(state, Travel + "remaining_distance_m"))));
    }

    private void Dials(DeckState state, RectangleF area)
    {
        double? spool = PercentOf(state, Travel + "spool_ratio"), aim = PercentOf(state, Travel + "calibration_ratio"), fuel = NumberOf(state, "quantumFuel");
        Dial(Side(area, 0, 0.32f), spool, Catalog.T("Hochfahren"), ReadyColor(spool));
        Dial(Side(area, 0.34f, 0.66f), aim, Catalog.T("Kalibriert"), ReadyColor(aim));
        Dial(Side(area, 0.68f, 1), fuel, Catalog.T("Treibstoff"), Palette.OfLevel(fuel));
    }

    private void Dial(RectangleF area, double? percent, string name, Color color) =>
        parts.Dial(area, percent, percent is { } known ? Of(Math.Round(known)) + " %" : None, name, color);

    private void Route(DeckState state, RectangleF area)
    {
        canvas.Screen(area);

        foreach (var star in Stars)
            canvas.Dot(Palette.Grey, new RectangleF(area.Left + (area.Width * star.X), area.Top + (area.Height * star.Y), 2.5f, 2.5f));

        float middle = area.Top + (area.Height / 2), size = Math.Min(62, Math.Min(area.Height * 0.5f, area.Width * 0.36f));
        var planet = new RectangleF(area.Left + (area.Width * 0.75f) - (size / 2), middle - (size / 2), size, size);
        canvas.Line(IsUnderWay(state) ? Palette.Lit : Palette.Edge, 4, new PointF(area.Left + 52, middle), new PointF(planet.Left - 8, middle), isDashed: true);
        canvas.Shape(Ship, new RectangleF(area.Left + 12, middle - 11, 38, 22), new SizeF(38, 22), Color.FromArgb(38, 54, 79), Palette.Soft);
        canvas.Circle(planet, Color.FromArgb(38, 98, 146), Palette.Cyan, 1.5f);
        canvas.Circle(new RectangleF(planet.Left + (size * 0.14f), planet.Top + (size * 0.12f), size * 0.5f, size * 0.5f), Color.FromArgb(70, 142, 190), null);
        var centre = new PointF(planet.Left + (size / 2), middle);
        canvas.Turned(centre, -18, () => canvas.Circle(new RectangleF(centre.X - (size * 0.68f), centre.Y - (size * 0.16f), size * 1.36f, size * 0.32f), null, Palette.Soft, 2));
    }
}
