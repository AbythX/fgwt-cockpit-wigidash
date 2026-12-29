using System.Drawing;
using FgwtCockpit.Widget.State;
using static FgwtCockpit.Widget.Drawing.InstrumentParts;
using static FgwtCockpit.Widget.Drawing.ValueText;

namespace FgwtCockpit.Widget.Drawing;

/// <summary>How the ship moves, in numbers and with a G ring.</summary>
/// <param name="canvas">Where they are drawn.</param>
/// <param name="parts">What they are made of.</param>
internal sealed class FlightInstruments(Canvas canvas, InstrumentParts parts)
{
    /// <summary>The ship's G meter, which only the whole telemetry frame has.</summary>
    public const string ForceNow = "vehicle.state.flight.instruments.g_meter.current";

    public const string ForceMost = "vehicle.state.flight.instruments.g_meter.max";

    /// <summary>Which way the ship goes, for the label of its vertical speed.</summary>
    public static string ClimbOf(DeckState state) => NumberOf(state, "verticalSpeed") switch
    {
        > 0.05 => "Steigt",
        < -0.05 => "Sinkt",
        null => "Vertikal",
        _ => "Hält",
    };

    public void Flight(DeckState state, RectangleF area)
    {
        canvas.Text(Number(state, "speed", " m/s"), Part(area, 0, 0.42f), 54, isBold: true, Palette.Foreground);
        parts.Rows(Part(area, 0.42f, 1), ("Höhe", Number(state, "altitude", " m")), ("Boden", Number(state, "radarAltitude", " m")), ("Kurs", Number(state, "heading", "°")));
    }

    public void Motion(DeckState state, RectangleF area)
    {
        canvas.Text(Number(state, "speed", " m/s"), Part(area, 0, 0.46f), 40, isBold: true, Palette.Foreground);
        parts.Rows(Part(area, 0.46f, 1), ("G-Kraft", Exact(state, ForceNow, " g")), ("Kurs", Number(state, "heading", "°")));
    }

    public void Force(DeckState state, RectangleF area)
    {
        bool isWide = area.Width > area.Height;
        var face = RectangleF.Inflate(Square(isWide ? Side(area, 0, 0.58f) : Part(area, 0, 0.62f)), -2, -2);
        float width = face.Width * 0.065f;
        canvas.Circle(face, Palette.Glass, Palette.Edge, 2);
        parts.Force(RectangleF.Inflate(face, -width * 1.5f, -width * 1.5f), width, NumberOf(state, ForceNow), NumberOf(state, ForceMost));
        canvas.Text(Exact(state, ForceNow, " g"), RectangleF.Inflate(face, -width * 2.8f, -face.Height * 0.3f), 24, isBold: true, Palette.Foreground);

        var rest = isWide ? Side(area, 0.62f, 1) : Part(area, 0.66f, 1);
        double? boost = NumberOf(state, "boost");
        parts.Figure(isWide ? Part(rest, 0.05f, 0.48f) : Side(rest, 0, 0.5f), Number(state, "speed"), "m/s", 24, Palette.Foreground);
        parts.Figure(isWide ? Part(rest, 0.52f, 0.95f) : Side(rest, 0.5f, 1), Number(state, "boost", " %"), "Boost", 22, boost < 50 ? Palette.OfLevel(boost) : Palette.Foreground);
    }
}
