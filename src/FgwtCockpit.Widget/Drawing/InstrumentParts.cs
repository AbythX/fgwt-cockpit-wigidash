using System.Drawing;
using FgwtCockpit.Widget.State;
using static FgwtCockpit.Widget.Drawing.ValueText;

namespace FgwtCockpit.Widget.Drawing;

/// <summary>What several instruments are made of.</summary>
/// <param name="canvas">Where they are drawn.</param>
internal sealed class InstrumentParts(Canvas canvas)
{
    public const float LabelSize = 15;

    private const float SmallLabel = 14;

    private const float ValueSize = 18;

    /// <summary>The end of the G scale. The game does not say what a ship or its pilot stands.</summary>
    private const double MostForce = 8;

    private const float ForceStart = -135;

    private const float ForceSweep = 270;

    /// <summary>A part of an area's height, from and to as shares of it.</summary>
    public static RectangleF Part(RectangleF area, float from, float to) =>
        new(area.Left, area.Top + (area.Height * from), area.Width, area.Height * (to - from));

    /// <summary>A part of an area's width, from and to as shares of it.</summary>
    public static RectangleF Side(RectangleF area, float from, float to) =>
        new(area.Left + (area.Width * from), area.Top, area.Width * (to - from), area.Height);

    /// <summary>The largest square in the middle of an area.</summary>
    public static RectangleF Square(RectangleF area)
    {
        float size = Math.Min(area.Width, area.Height);

        return new RectangleF(area.Left + ((area.Width - size) / 2), area.Top + ((area.Height - size) / 2), size, size);
    }

    /// <summary>Names with their values, one below the other.</summary>
    public void Rows(RectangleF area, params IReadOnlyList<(string Name, string Value)> rows)
    {
        for (int i = 0; i < rows.Count; i++)
        {
            var row = Part(area, i / (float)rows.Count, (i + 1) / (float)rows.Count);

            // Amber's title has a line of its own above the first row.
            if (Palette.Design != Design.Amber)
                canvas.Line(Palette.Track, 1, new PointF(row.Left, row.Top), new PointF(row.Right, row.Top));
            else if (i > 0)
                canvas.Line(Palette.Edge, 1, new PointF(row.Left, row.Top), new PointF(row.Right, row.Top), isDashed: true);

            Pair(row, rows[i].Name, rows[i].Value, Palette.Foreground);
        }
    }

    /// <summary>A name on the left and its value on the right.</summary>
    public void Pair(RectangleF area, string name, string value, Color color)
    {
        canvas.Text(name, Side(area, 0, 0.44f), LabelSize, isBold: true, Palette.Muted, StringAlignment.Near);
        canvas.Text(value, Side(area, 0.45f, 1), ValueSize, isBold: true, color, StringAlignment.Far);
    }

    /// <summary>A number with its name under it.</summary>
    public void Figure(RectangleF area, string value, string name, float size, Color color)
    {
        float label = Math.Min(canvas.Scaled(19), area.Height * 0.4f);
        canvas.Text(value, new RectangleF(area.Left, area.Top, area.Width, area.Height - label), size, isBold: true, color);
        canvas.Text(name, new RectangleF(area.Left, area.Bottom - label, area.Width, label), SmallLabel, isBold: true, Palette.Muted);
    }

    /// <summary>A name and a value over a bar of blocks.</summary>
    public void Bar(DeckState state, RectangleF area, string field, string name)
    {
        double? value = NumberOf(state, field);
        float bar = Math.Min(12, area.Height * 0.3f), text = Math.Min(canvas.Scaled(24), area.Height - bar - 3);
        float top = area.Top + ((area.Height - bar - text - 2) / 2);
        Pair(new RectangleF(area.Left, top, area.Width, text), name, Number(state, field, " %"), Palette.Foreground);
        canvas.Blocks(Palette.OfSupply(value), new RectangleF(area.Left, top + text + 2, area.Width + 3, bar), Math.Max(8, (int)(area.Width / 12)), value);
    }

    /// <summary>A round gauge, in amber an upright column, with its value and its name.</summary>
    public void Dial(RectangleF area, double? percent, string text, string name, Color color)
    {
        float label = Math.Min(canvas.Scaled(20), area.Height * 0.3f);
        var room = new RectangleF(area.Left, area.Top, area.Width, area.Height - label);
        canvas.Text(name, new RectangleF(area.Left, area.Bottom - label, area.Width, label), LabelSize, isBold: true, Palette.Muted);

        if (Palette.Design == Design.Amber)
        {
            var column = new RectangleF(room.Left + (room.Width * 0.08f), room.Top + 2, Math.Min(24, room.Width * 0.24f), room.Height - 6);
            canvas.Blocks(color, column, 10, percent);
            canvas.Text(text, RectangleF.FromLTRB(column.Right + 4, room.Top, room.Right, room.Bottom), 19, isBold: true, Palette.Foreground);
            return;
        }

        // The gauge is open below, so its circle may be larger than the room is high.
        float size = Math.Min(room.Width - 4, room.Height / 0.8f);
        var face = new RectangleF(room.Left + ((room.Width - size) / 2), room.Top + ((room.Height - (size * 0.8f)) / 2), size, size);
        canvas.Gauge(color, face, percent);
        canvas.Text(text, new RectangleF(face.Left + (size * 0.16f), face.Top + (size * 0.3f), size * 0.68f, size * 0.36f), 21, isBold: true, Palette.Foreground);
    }

    /// <summary>The ring that fills with the G force.</summary>
    /// <param name="ring">The middle of the ring's line.</param>
    /// <param name="width">How wide the line is.</param>
    /// <param name="force">The force; null for unknown.</param>
    /// <param name="most">The highest so far, marked on the ring; null for none.</param>
    public void Force(RectangleF ring, float width, double? force, double? most)
    {
        bool isThin = Palette.Design == Design.Glass;
        canvas.Arc(Palette.Unlit, ring, isThin ? 2 : width, ForceStart, ForceSweep);
        width = isThin ? 4 : width;
        var color = force switch
        {
            > 6 => Palette.Red,
            > 4 => Palette.Yellow,
            _ => Palette.Blue,
        };
        canvas.Arc(color, ring, width, ForceStart, SweepOf(force));

        if (most is not null)
            canvas.Arc(Palette.Foreground, ring, width + 5, ForceStart + SweepOf(most) - 1, 2.5f);
    }

    /// <summary>A lamp with what it stands for: green is ready, yellow is not, grey is unknown.</summary>
    public void Check(RectangleF area, string name, bool? isReady, string text)
    {
        var color = isReady switch
        {
            true => Palette.Green,
            false => Palette.Yellow,
            _ => Palette.Muted,
        };
        float size = Math.Min(14, area.Height * 0.6f);
        var lamp = new RectangleF(area.Left + 3, area.Top + ((area.Height - size) / 2), size, size);

        if (isReady is null)
            canvas.Circle(lamp, null, color, 2, isDashed: true);
        else
            canvas.Lamp(lamp, color, isReady.Value);

        var rest = RectangleF.FromLTRB(lamp.Right + 9, area.Top, area.Right, area.Bottom);
        canvas.Text(name, Side(rest, 0, 0.64f), 16, isBold: true, Palette.Foreground, StringAlignment.Near);
        canvas.Text(text, Side(rest, 0.65f, 1), LabelSize, isBold: true, color, StringAlignment.Far);
    }

    /// <summary>Lamps on a display, in two columns where there is room.</summary>
    public void Checks(RectangleF area, IReadOnlyList<(string Name, bool? IsReady, string Text)> checks)
    {
        canvas.Screen(area);
        int columns = area.Width >= 300 ? 2 : 1, rows = (checks.Count + columns - 1) / columns;
        var inner = RectangleF.Inflate(area, Palette.Design == Design.Glass ? -2 : -14, -5);
        float width = (inner.Width - ((columns - 1) * 26)) / columns, height = inner.Height / rows;

        for (int i = 0; i < checks.Count; i++)
        {
            var place = new RectangleF(inner.Left + (i % columns * (width + 26)), inner.Top + (i / columns * height), width, height);
            Check(place, checks[i].Name, checks[i].IsReady, checks[i].Text);
        }
    }

    private static float SweepOf(double? force) => (float)(Math.Min(1, Math.Max(0, (force ?? 0) / MostForce)) * ForceSweep);
}
