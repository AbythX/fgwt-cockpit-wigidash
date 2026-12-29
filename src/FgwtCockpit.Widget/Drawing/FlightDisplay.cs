using System.Drawing;
using FgwtCockpit.Widget.Catalogs;
using FgwtCockpit.Widget.State;
using static FgwtCockpit.Widget.Drawing.ValueText;

namespace FgwtCockpit.Widget.Drawing;

/// <summary>
/// The main flight display: a compass with the G force inside, between scales for speed and altitude. There is no
/// horizon: the game does not send how the ship is turned.
/// </summary>
/// <param name="canvas">Where it is drawn.</param>
/// <param name="parts">What it is made of.</param>
/// <param name="simple">What a cell gets that is too small for it.</param>
internal sealed class FlightDisplay(Canvas canvas, InstrumentParts parts, FlightInstruments simple)
{
    private const float TapeWidth = 112;

    /// <summary>Half the height of the box with the number, and room for the scale's numbers beside it.</summary>
    private const float Pointer = 21;

    private static readonly Dictionary<int, string> Winds = new() { [0] = "N", [90] = "O", [180] = "S", [270] = "W" };

    public void Draw(DeckState state, RectangleF area)
    {
        if (area.Width < 380 || area.Height < 170)
        {
            simple.Flight(state, area);
            return;
        }

        float line = canvas.Scaled(22);
        var left = new RectangleF(area.Left, area.Top, TapeWidth, area.Height);
        var right = new RectangleF(area.Right - TapeWidth, area.Top, TapeWidth, area.Height);
        canvas.Text(Catalog.T("Tempo"), new RectangleF(left.Left, left.Top, TapeWidth, line), 15, isBold: true, Palette.Cyan);
        canvas.Text(Catalog.T("Höhe"), new RectangleF(right.Left, right.Top, TapeWidth, line), 15, isBold: true, Palette.Cyan);
        Tape(Between(left, line), NumberOf(state, "speed"), Number(state, "speed", " m/s"), (1.25f, 10, 50), isLeft: true);
        Tape(Between(right, line), NumberOf(state, "altitude"), Number(state, "altitude", " m"), (0.075f, 250, 500), isLeft: false);
        Below(left, line, FlightInstruments.ClimbOf(state), Exact(state, "verticalSpeed", " m/s"));
        Below(right, line, Catalog.T("Boden"), Number(state, "radarAltitude", " m"));
        Compass(state, area);
    }

    private static RectangleF Between(RectangleF column, float line) => new(column.Left, column.Top + line + 2, column.Width, column.Height - (2 * line) - 6);

    private void Below(RectangleF column, float line, string name, string value)
    {
        var row = new RectangleF(column.Left, column.Bottom - line, column.Width, line);
        canvas.Text(name, InstrumentParts.Side(row, 0, 0.42f), 14, isBold: true, Palette.Muted, StringAlignment.Near);
        canvas.Text(value, InstrumentParts.Side(row, 0.42f, 1), 15, isBold: true, Palette.Foreground, StringAlignment.Far);
    }

    /// <summary>A scale that moves behind the box with the value.</summary>
    /// <param name="area">Where.</param>
    /// <param name="value">The value; null for none.</param>
    /// <param name="text">The value in words.</param>
    /// <param name="scale">Pixels for one, from tick to tick, from number to number.</param>
    /// <param name="isLeft">Whether it stands left of the compass; its ticks are on the inner side.</param>
    private void Tape(RectangleF area, double? value, string text, (float Pixels, int Step, int Every) scale, bool isLeft)
    {
        canvas.Screen(area);
        float middle = area.Top + (area.Height / 2);

        if (value is { } now)
        {
            canvas.Within(RectangleF.Inflate(area, -1, -1), () =>
            {
                double reach = area.Height / 2 / scale.Pixels;

                for (double at = Math.Max(0, Math.Ceiling((now - reach) / scale.Step) * scale.Step); at <= now + reach; at += scale.Step)
                    Tick(area, middle - (float)((at - now) * scale.Pixels), at % scale.Every == 0 ? Of(at) : null, isLeft, middle);
            });
        }

        var box = new RectangleF(area.Left + 4, middle - Pointer, area.Width - 8, Pointer * 2);
        canvas.Box(box, Color.FromArgb(11, 32, 54), Color.FromArgb(11, 32, 54), Palette.Cyan, 2, 5);
        canvas.Text(text, RectangleF.Inflate(box, -5, -3), 21, isBold: true, Palette.Foreground);
    }

    private void Tick(RectangleF area, float y, string? text, bool isLeft, float middle)
    {
        float length = text is null ? 9 : 18;
        canvas.Fill(Palette.Grey, new RectangleF(isLeft ? area.Right - length : area.Left, y - 1, length, 2));

        // A number half behind the box would only confuse.
        if (text is null || Math.Abs(y - middle) < Pointer + (canvas.Scaled(18) / 2))
            return;

        float height = canvas.Scaled(18);
        var place = new RectangleF(isLeft ? area.Left + 4 : area.Left + 24, y - (height / 2), area.Width - 28, height);
        canvas.Text(text, place, 14, isBold: true, Palette.Muted, isLeft ? StringAlignment.Far : StringAlignment.Near);
    }

    private void Compass(DeckState state, RectangleF area)
    {
        const float Box = 32;
        float size = Math.Min(area.Height - Box - 5, area.Width - (2 * TapeWidth) + 6), centre = area.Left + (area.Width / 2);
        var face = new RectangleF(centre - (size / 2), area.Top + Box + 4, size, size);
        canvas.Circle(face, Color.FromArgb(9, 24, 41), Color.FromArgb(71, 95, 133), 3);
        Rose(face, (float)(NumberOf(state, "heading") ?? 0));

        float width = size * 0.033f, inset = size * 0.205f;
        parts.Force(RectangleF.Inflate(face, -inset, -inset), width, NumberOf(state, FlightInstruments.ForceNow), NumberOf(state, FlightInstruments.ForceMost));
        var inner = RectangleF.Inflate(face, -size * 0.26f, -size * 0.25f);
        canvas.Text(Of(state, "masterMode"), InstrumentParts.Part(inner, 0, 0.24f), 15, isBold: true, Palette.Cyan);
        canvas.Text(Exact(state, FlightInstruments.ForceNow, " g"), InstrumentParts.Part(inner, 0.24f, 0.72f), 32, isBold: true, Palette.Foreground);
        canvas.Text("max " + Exact(state, FlightInstruments.ForceMost, " g"), RectangleF.Inflate(InstrumentParts.Part(inner, 0.74f, 0.98f), -inner.Width * 0.08f, 0), 14, isBold: true, Palette.Soft);

        var box = new RectangleF(centre - 31, area.Top + 1, 62, Box - 2);
        canvas.Box(box, Color.FromArgb(11, 32, 54), Color.FromArgb(11, 32, 54), Palette.Cyan, 2, 5);
        canvas.Text(Number(state, "heading", "°"), RectangleF.Inflate(box, -3, -2), 19, isBold: true, Palette.Foreground);
        canvas.Shape("M0 0 H16 L8 9 Z", new RectangleF(centre - 8, box.Bottom, 16, 9), new SizeF(16, 9), Palette.Cyan, null);
    }

    /// <summary>The compass card, turned so that the heading is on top.</summary>
    private void Rose(RectangleF face, float heading)
    {
        var centre = new PointF(face.Left + (face.Width / 2), face.Top + (face.Height / 2));

        for (int degrees = 0; degrees < 360; degrees += 10)
        {
            int at = degrees;
            bool isMain = at % 30 == 0;
            canvas.Turned(centre, at - heading, () =>
            {
                canvas.Line(isMain ? Palette.Soft : Palette.Grey, isMain ? 2.5f : 1.5f, new PointF(centre.X, face.Top + 5), new PointF(centre.X, face.Top + (isMain ? 15 : 10)));

                if (isMain)
                    Letter(new RectangleF(centre.X - 16, face.Top + 15, 32, 20), at);
            });
        }
    }

    private void Letter(RectangleF place, int degrees)
    {
        bool isWind = Winds.TryGetValue(degrees, out string? text);
        var color = degrees == 0 ? Palette.Amber : isWind ? Palette.Foreground : Palette.Muted;
        canvas.Text(isWind ? Catalog.T(text!) : Of(degrees / 10), place, isWind ? 17 : 13, isBold: true, color);
    }
}
