using System.Drawing;
using FgwtCockpit.Widget.Catalogs;
using FgwtCockpit.Widget.State;
using static FgwtCockpit.Widget.Drawing.InstrumentParts;
using static FgwtCockpit.Widget.Drawing.ValueText;

namespace FgwtCockpit.Widget.Drawing;

/// <summary>What the ship has and how it is.</summary>
/// <param name="canvas">Where they are drawn.</param>
/// <param name="parts">What they are made of.</param>
internal sealed class ShipInstruments(Canvas canvas, InstrumentParts parts)
{
    private const string ShipTop =
        "M91 34 L98 62 L103 84 L136 112 L136 122 L104 116 L101 132 L112 142 L112 148 L91 143 L70 148 L70 142 L81 132 L78 116 L46 122 L46 112 L79 84 L84 62 Z";

    private const string Cockpit = "M91 58 L95 76 L91 82 L87 76 Z";

    private const string Gun = "M9 0 H15 V24 H22 V58 H2 V24 H9 Z";

    /// <summary>More weapons than this become blocks.</summary>
    private const int MostGuns = 12;

    private static readonly SizeF ShipBox = new(182, 182);

    /// <summary>The ship in the ring of its shields, with both in percent. The game's value is for all shields together.</summary>
    public void Status(DeckState state, RectangleF area)
    {
        bool isHigh = area.Height > area.Width * 0.95f;
        float share = area.Width > area.Height * 1.8f ? 0.56f : 0.62f;
        var picture = Square(isHigh ? Part(area, 0, 0.78f) : Side(area, 0, share));
        Ship(picture, NumberOf(state, "shields"), NumberOf(state, "hull"));

        var numbers = isHigh ? Part(area, 0.8f, 1) : Side(area, share + 0.02f, 1);
        var first = isHigh ? Side(numbers, 0, 0.5f) : Part(numbers, 0.06f, 0.48f);
        var second = isHigh ? Side(numbers, 0.5f, 1) : Part(numbers, 0.52f, 0.94f);
        parts.Figure(first, Number(state, "shields", " %"), Catalog.T("Schilde"), area.Width > 260 ? 30 : 23, Palette.Cyan);
        parts.Figure(second, Number(state, "hull", " %"), Catalog.T("Hülle"), area.Width > 260 ? 30 : 23, Palette.Foreground);
    }

    public void Reserves(DeckState state, RectangleF area)
    {
        (string Field, string Name, string Short)[] tanks = [("hydrogenFuel", Catalog.T("Wasserstoff"), "H2"), ("quantumFuel", "Quantum", "Quantum"), ("boost", "Boost", "Boost")];
        bool isHigh = area.Height > area.Width;

        for (int i = 0; i < tanks.Length; i++)
        {
            float from = i / (float)tanks.Length, to = (i + 1) / (float)tanks.Length;

            if (isHigh)
                Column(state, Side(area, from, to), tanks[i].Field, tanks[i].Short);
            else
                parts.Bar(state, Part(area, from, to), tanks[i].Field, tanks[i].Name);
        }
    }

    public void Weapons(DeckState state, RectangleF area)
    {
        int ready = (int)(NumberOf(state, "weaponsReady") ?? 0), all = Math.Max(ready, (int)(NumberOf(state, "weapons") ?? 0));
        var top = Part(area, 0, 0.6f);
        Guns(Side(top, 0, 0.6f), ready, all);
        var text = Side(top, 0.63f, 1);
        canvas.Text(Number(state, "weaponsReady") + " / " + Number(state, "weapons"), Part(text, 0, 0.5f), 30, isBold: true, Palette.Foreground);
        canvas.Text(Catalog.T("feuerbereit"), Part(text, 0.5f, 0.75f), LabelSize, isBold: true, Palette.Muted);
        canvas.Text(Of(state, "weaponPreset"), Part(text, 0.75f, 1), LabelSize, isBold: true, Palette.Cyan);

        var bottom = Part(area, 0.66f, 1);
        Counter(new RectangleF(bottom.Left, bottom.Top, (bottom.Width / 2) - 5, bottom.Height), "Decoy", Number(state, "decoys"));
        Counter(new RectangleF(bottom.Left + (bottom.Width / 2) + 5, bottom.Top, (bottom.Width / 2) - 5, bottom.Height), "Noise", Number(state, "noise"));
    }

    public void Systems(DeckState state, RectangleF area)
    {
        (string Field, string Name)[] systems =
        [
            ("powerplants", Catalog.T("Kraftwerk")), ("coolers", Catalog.T("Kühler")), ("life_support", Catalog.T("Lebenserhaltung")),
            ("gravity_generators", Catalog.T("Schwerkraft")), ("sensors", Catalog.T("Sensoren")), ("shield_emitters", Catalog.T("Schildemitter")),
        ];
        parts.Checks(area, [.. systems.Select(system => (system.Name, state.Value("telemetry.vehicle.state.power." + system.Field) as bool?, Of(state, "vehicle.state.power." + system.Field)))]);
    }

    public void Connection(DeckState state, RectangleF area) => parts.Rows(
        area,
        (Catalog.T("Bildrate"), Number(state, "game.debug.fps", " FPS")),
        ("Ping", Number(state, "game.debug.network.ping_ms", " ms")),
        ("Server", Number(state, "game.debug.server.fps", " FPS")),
        (Catalog.T("Paketverlust"), Number(state, "game.debug.network.packet_loss_percent", " %", 1)));

    public void Vehicle(DeckState state, RectangleF area)
    {
        canvas.Text(Of(state, "ship"), Part(area, 0, 0.26f), 21, isBold: true, Palette.Cyan);
        parts.Rows(
            Part(area, 0.28f, 1),
            (Catalog.T("Tempo"), Number(state, "speed", " m/s")),
            (Catalog.T("Fahrwerk"), Of(state, "gear")),
            (Catalog.T("Wasserstoff"), Number(state, "hydrogenFuel", " %")),
            ("Quantum", Number(state, "quantumFuel", " %")));
    }

    public void Warnings(DeckState state, RectangleF area)
    {
        string? warnings = state.Value("telemetry.warnings") as string;
        bool isQuiet = string.IsNullOrEmpty(warnings);
        canvas.Screen(area);
        canvas.Text(isQuiet ? None : warnings, RectangleF.Inflate(area, -8, -4), 22, isBold: true, isQuiet ? Palette.Muted : Palette.Red);
    }

    private void Ship(RectangleF area, double? shields, double? hull)
    {
        float inset = area.Width * 0.06f;
        canvas.Segments(shields < 25 ? Palette.Red : Palette.Lit, RectangleF.Inflate(area, -inset, -inset), area.Width * 0.05f, 28, shields);
        var line = hull switch
        {
            null => Palette.Edge,
            < 30 => Palette.Red,
            < 60 => Palette.Amber,
            _ => Palette.Soft,
        };
        canvas.Shape(ShipTop, area, ShipBox, Palette.Mix(line, 0.2), line);
        canvas.Shape(Cockpit, area, ShipBox, Palette.Glass, line, 1.5f);
    }

    private void Column(DeckState state, RectangleF area, string field, string name)
    {
        double? value = NumberOf(state, field);
        float line = Math.Min(canvas.Scaled(24), area.Height * 0.16f), width = Math.Min(44, area.Width - 12);
        canvas.Text(Number(state, field, " %"), new RectangleF(area.Left, area.Top, area.Width, line), 18, isBold: true, Palette.Foreground);
        canvas.Text(name, new RectangleF(area.Left, area.Bottom - line, area.Width, line), 14, isBold: true, Palette.Muted);
        var glass = new RectangleF(area.Left + ((area.Width - width) / 2), area.Top + line + 2, width, area.Height - (2 * line) - 4);
        canvas.Screen(glass);
        canvas.Blocks(Palette.OfLevel(value), new RectangleF(glass.Left + 5, glass.Top + 2, glass.Width - 10, glass.Height - 6), Math.Max(6, (int)(glass.Height / 10)), value);
    }

    private void Guns(RectangleF area, int ready, int all)
    {
        if (all > MostGuns)
        {
            canvas.Blocks(Palette.Green, new RectangleF(area.Left, area.Top + (area.Height * 0.3f), area.Width, area.Height * 0.4f), all, ready * 100.0 / all);
            return;
        }

        float step = Math.Min(area.Width / Math.Max(6, all), 40), height = Math.Min(area.Height - 6, 62), width = step * 0.8f;

        for (int i = 0; i < all; i++)
        {
            var place = new RectangleF(area.Left + (i * step), area.Top + ((area.Height - height) / 2), width, height);
            canvas.Shape(Gun, place, new SizeF(24, 60), i < ready ? Color.FromArgb(31, 122, 74) : Palette.Glass, i < ready ? Palette.Green : Palette.Grey);
        }
    }

    private void Counter(RectangleF area, string name, string value)
    {
        canvas.Screen(area);
        var inner = RectangleF.Inflate(area, -12, -2);
        canvas.Text(name, Side(inner, 0, 0.5f), LabelSize, isBold: true, Palette.Muted, StringAlignment.Near);
        canvas.Text(value, Side(inner, 0.5f, 1), 25, isBold: true, Palette.Amber, StringAlignment.Far);
    }
}
