using System.Drawing;
using FgwtCockpit.Widget.Catalogs;
using FgwtCockpit.Widget.State;
using static FgwtCockpit.Widget.Drawing.InstrumentParts;
using static FgwtCockpit.Widget.Drawing.ValueText;

namespace FgwtCockpit.Widget.Drawing;

/// <summary>Near the ground: the height over it with a picture, and whether the ship is ready to go.</summary>
/// <param name="canvas">Where they are drawn.</param>
/// <param name="parts">What they are made of.</param>
internal sealed class LandingInstruments(Canvas canvas, InstrumentParts parts)
{
    private const string ShipFront = "M4 14 L26 7 L38 0 L50 7 L72 14 L50 17 H26 Z";

    private const string Legs = "M24 17 V23 M52 17 V23 M20 23 H28 M48 23 H56";

    /// <summary>The height at which the ship is at the top of the picture, in metres.</summary>
    private const double Highest = 2000;

    /// <summary>Below this share of its tank a ship should not leave.</summary>
    private const double EnoughFuel = 25;

    private static readonly SizeF ShipBox = new(76, 24);

    public void Landing(DeckState state, RectangleF area)
    {
        if (area.Width < 330)
        {
            Hover(state, area);
            return;
        }

        float scene = Math.Min(140, area.Width * 0.32f), rows = Math.Min(190, area.Width * 0.37f);
        Scene(state, new RectangleF(area.Left, area.Top, scene, area.Height));
        var middle = new RectangleF(area.Left + scene + 8, area.Top, area.Width - scene - rows - 16, area.Height);
        Height(state, Part(middle, 0.18f, 0.82f), 40);
        parts.Rows(
            new RectangleF(area.Right - rows, area.Top, rows, area.Height),
            (FlightInstruments.ClimbOf(state), Exact(state, "verticalSpeed", " m/s")),
            (Catalog.T("Tempo"), Number(state, "speed", " m/s")),
            (Catalog.T("Kurs"), Number(state, "heading", "°")));
    }

    public void Hover(DeckState state, RectangleF area)
    {
        bool hasScene = area.Width >= 260;
        float scene = hasScene ? Math.Min(140, area.Width * 0.42f) : 0;

        if (hasScene)
            Scene(state, new RectangleF(area.Left, area.Top, scene, area.Height));

        var rest = new RectangleF(area.Left + scene + (hasScene ? 14 : 0), area.Top, area.Width - scene - (hasScene ? 14 : 0), area.Height);
        Height(state, Part(rest, 0, 0.48f), 36);
        parts.Rows(Part(rest, 0.5f, 1), (FlightInstruments.ClimbOf(state), Exact(state, "verticalSpeed", " m/s")), (Catalog.T("Tempo"), Number(state, "speed", " m/s")));
    }

    public void Checklist(DeckState state, RectangleF area)
    {
        bool? areDoorsOpen = state.Value("telemetry.doorsOpen") as bool?, hasShields = state.Value("telemetry.vehicle.state.power.shield_generators") as bool?;
        (bool? isGearStill, string gear) = state.Value("telemetry.gear") switch
        {
            "deployed" => (true, Catalog.T("Unten")),
            "retracted" => (true, Catalog.T("Oben")),
            null => ((bool?)null, None),
            _ => (false, Catalog.T("Fährt")),
        };
        parts.Checks(
            area,
            [
                (Catalog.T("Türen"), !areDoorsOpen, state.Value("telemetry.doorsOpen") switch { true => Catalog.T("Auf"), false => Catalog.T("Zu"), _ => ValueText.None }),
                (Catalog.T("Schilde"), hasShields, Of(hasShields)),
                (Catalog.T("Triebwerke"), state.Value("telemetry.engines") as bool?, Of(state, "engines")),
                (Catalog.T("Wasserstoff"), IsEnough(state, "hydrogenFuel"), Number(state, "hydrogenFuel", " %")),
                (Catalog.T("Fahrwerk"), isGearStill, gear),
                ("Quantum", IsEnough(state, "quantumFuel"), Number(state, "quantumFuel", " %")),
            ]);
    }

    private static bool? IsEnough(DeckState state, string field) => NumberOf(state, field) is { } percent ? percent >= EnoughFuel : null;

    private void Height(DeckState state, RectangleF area, float size) =>
        parts.Figure(area, Number(state, "radarAltitude", " m"), Catalog.T("über Boden"), size, Palette.Foreground);

    /// <summary>The ship over the ground. The scale is not even: the last metres have the most room.</summary>
    private void Scene(DeckState state, RectangleF area)
    {
        canvas.Screen(area);
        float ground = area.Bottom - Math.Min(20, area.Height * 0.16f), middle = area.Left + (area.Width / 2);

        for (int i = 1; i <= 4; i++)
        {
            float y = area.Top + ((ground - area.Top) * i / 5);
            canvas.Fill(Palette.Grey, new RectangleF(area.Left + 8, y, 11, 1.5f));
            canvas.Fill(Palette.Grey, new RectangleF(area.Right - 19, y, 11, 1.5f));
        }

        canvas.Within(RectangleF.FromLTRB(area.Left + 1, ground, area.Right - 1, area.Bottom - 1), () =>
        {
            for (float x = area.Left; x < area.Right + 14; x += 14)
                canvas.Line(Palette.Mix(Palette.Amber, 0.45), 1.5f, new PointF(x, ground), new PointF(x - 12, area.Bottom));
        });
        canvas.Fill(Palette.Amber, new RectangleF(area.Left + 1, ground, area.Width - 2, 2));

        if (NumberOf(state, "radarAltitude") is not { } height)
            return;

        double share = Math.Min(1, Math.Log10(1 + Math.Max(0, height)) / Math.Log10(1 + Highest));
        float bottom = ground - 1 - (float)(share * (ground - area.Top - ShipBox.Height - 6));
        var ship = new RectangleF(middle - (ShipBox.Width / 2), bottom - ShipBox.Height, ShipBox.Width, ShipBox.Height);

        if (ground - bottom > 6)
            canvas.Line(Palette.Lit, 1.5f, new PointF(middle, bottom), new PointF(middle, ground), isDashed: true);

        if (LegsOf(state.Value("telemetry.gear")) is { } color)
            canvas.Shape(Legs, ship, ShipBox, null, color, 2.5f);

        canvas.Shape(ShipFront, ship, ShipBox, Color.FromArgb(38, 54, 79), Palette.Soft);
    }

    private static Color? LegsOf(object? gear) => gear switch
    {
        "deployed" => Palette.Green,
        "deploying" or "retracting" => Palette.Amber,
        _ => null,
    };
}
