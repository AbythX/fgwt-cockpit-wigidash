using System.Drawing;
using System.Drawing.Drawing2D;

namespace FgwtCockpit.Widget.Drawing;

/// <content>Simple shapes, and those of gauges.</content>
internal sealed partial class Canvas
{
    private const int GlowSteps = 4;

    private readonly Dictionary<string, GraphicsPath> _shapes = [with(StringComparer.Ordinal)];

    /// <summary>A rounded area, its colour fading from top to bottom.</summary>
    public void Box(RectangleF area, Color top, Color bottom, Color border, float borderWidth = 1, float radius = 10)
    {
        if (area.Width < 1 || area.Height < 1)
            return;

        using var path = Rounded(area, radius);
        using var back = new LinearGradientBrush(RectangleF.Inflate(area, 1, 1), top, bottom, LinearGradientMode.Vertical);
        using var pen = new Pen(border, borderWidth);
        Graphics.FillPath(back, path);
        Graphics.DrawPath(pen, path);
    }

    /// <summary>Slanted stripes over an area: a side or key that takes a second tap.</summary>
    public void Stripes(RectangleF area, Color color) => Within(area, () =>
    {
        using var pen = new Pen(color, 5);

        for (float x = area.Left - area.Height; x < area.Right + area.Height; x += 12)
            Graphics.DrawLine(pen, x, area.Bottom + 2, x + (area.Height * 0.6f) + 2, area.Top - 2);
    });

    /// <summary>Light around a lit key or lamp; only the station has it.</summary>
    public void Glow(RectangleF area, Color color, float radius = 8)
    {
        if (Palette.Design != Design.Station)
            return;

        for (int step = GlowSteps; step > 0; step--)
        {
            using var path = Rounded(RectangleF.Inflate(area, step, step), radius + step);
            using var pen = new Pen(Color.FromArgb(48 / step, color), 2);
            Graphics.DrawPath(pen, path);
        }
    }

    /// <summary>A round lamp; lit it glows, else only its edge is there.</summary>
    public void Lamp(RectangleF area, Color color, bool isLit)
    {
        Glow(area, color, area.Width / 2);

        if (isLit)
            Dot(color, area);
        else
            Circle(area, null, color, 2);
    }

    /// <summary>A circle, filled, outlined or both.</summary>
    public void Circle(RectangleF area, Color? fill, Color? border, float borderWidth = 1, bool isDashed = false)
    {
        if (fill is { } color)
            Dot(color, area);

        if (border is not { } edge)
            return;

        using var pen = new Pen(edge, borderWidth) { DashStyle = isDashed ? DashStyle.Dash : DashStyle.Solid };
        Graphics.DrawEllipse(pen, area);
    }

    /// <summary>A part of a circle's line, in degrees clockwise from the top.</summary>
    public void Arc(Color color, RectangleF area, float width, float from, float sweep)
    {
        if (Math.Abs(sweep) < 0.1f)
            return;

        using var pen = new Pen(color, width);
        Graphics.DrawArc(pen, area, from - 90, sweep);
    }

    /// <summary>A gauge open below: blocks of light, in glass tick marks with a pointer.</summary>
    /// <param name="color">The colour of the lit part.</param>
    /// <param name="area">The whole circle.</param>
    /// <param name="percent">How much is lit; null for nothing.</param>
    public void Gauge(Color color, RectangleF area, double? percent)
    {
        const float Start = -120, Sweep = 240;
        double share = Clamp(percent) / 100;

        if (Palette.Design == Design.Glass)
        {
            GlassGauge(color, area, Start, Sweep, percent is null ? null : share);
            return;
        }

        const int Count = 14;
        const float Step = Sweep / Count;
        float width = area.Width * 0.09f;
        var ring = RectangleF.Inflate(area, -width * 0.6f, -width * 0.6f);

        for (int i = 0; i < Count; i++)
            Arc(share * Count >= i + 0.5 ? color : Palette.Unlit, ring, width, Start + (i * Step) + 1.5f, Step - 3);
    }

    /// <summary>A ring that fills from the top to both sides.</summary>
    public void Ring(Color color, RectangleF area, float width, double? percent)
    {
        bool isThin = Palette.Design == Design.Glass;
        float length = (float)(Clamp(percent) * 3.6), radius = area.Width / 2;
        Arc(Palette.Unlit, area, isThin ? 2 : width, 0, 360);
        Arc(color, area, isThin ? 4 : width, -length / 2, length);

        if (!isThin || length is <= 0 or > 355)
            return;

        foreach (float end in new[] { -length / 2, length / 2 })
        {
            double angle = (end - 90) * Math.PI / 180;
            float x = area.Left + radius + (float)(Math.Cos(angle) * radius), y = area.Top + radius + (float)(Math.Sin(angle) * radius);
            Dot(color, new RectangleF(x - 4, y - 4, 8, 8));
        }
    }

    /// <summary>A bar: from the left, or from below in an area higher than wide. Blocks, in glass tick marks.</summary>
    /// <param name="color">The colour of the lit part.</param>
    /// <param name="area">Where.</param>
    /// <param name="count">How many blocks.</param>
    /// <param name="percent">How much is lit; null for nothing.</param>
    /// <param name="isExact">Whether each block stands for one thing, so that there must be as many in every design.</param>
    public void Blocks(Color color, RectangleF area, int count, double? percent, bool isExact = false)
    {
        bool isUpright = area.Height > area.Width, isTicks = Palette.Design == Design.Glass && !isExact;
        float length = isUpright ? area.Height : area.Width;

        if (isTicks)
            count = Math.Max(count, (int)(length / 6));

        int lit = (int)Math.Round(Clamp(percent) / 100 * count);
        float step = length / count, gap = Palette.Design == Design.Amber ? 2 : 3;
        using var on = new SolidBrush(color);
        using var off = new SolidBrush(Palette.Unlit);

        for (int i = 0; i < count; i++)
        {
            float thick = !isTicks ? step - gap : i < lit ? 2.2f : 1.4f, share = !isTicks || i < lit ? 1 : 0.62f;
            var block = isUpright
                ? new RectangleF(area.Left, area.Bottom - ((i + 1) * step) + gap, area.Width * share, thick)
                : new RectangleF(area.Left + (i * step), area.Top + (area.Height * (1 - share)), thick, area.Height * share);
            Graphics.FillRectangle(i < lit ? on : off, block);
        }
    }

    public void Line(Color color, float width, PointF from, PointF to, bool isDashed = false)
    {
        using var pen = new Pen(color, width) { DashStyle = isDashed ? DashStyle.Dash : DashStyle.Solid };
        Graphics.DrawLine(pen, from, to);
    }

    /// <summary>A shape from SVG path data.</summary>
    /// <param name="data">The path data; kept from picture to picture, so it must not change with the values.</param>
    /// <param name="area">Where its box goes.</param>
    /// <param name="box">The size of the box the data is drawn in.</param>
    /// <param name="fill">What fills it; null for nothing.</param>
    /// <param name="line">Its line; null for none.</param>
    /// <param name="width">How wide the line is, in the box's measure.</param>
    public void Shape(string data, RectangleF area, SizeF box, Color? fill, Color? line, float width = 2)
    {
        if (!_shapes.TryGetValue(data, out var path))
            _shapes[data] = path = IconPath.Of([data]);

        var before = Graphics.Save();
        Graphics.TranslateTransform(area.Left, area.Top);
        Graphics.ScaleTransform(area.Width / box.Width, area.Height / box.Height);

        if (fill is { } inside)
        {
            using var brush = new SolidBrush(inside);
            Graphics.FillPath(brush, path);
        }

        if (line is { } edge)
        {
            using var pen = new Pen(edge, width) { LineJoin = LineJoin.Round };
            Graphics.DrawPath(pen, path);
        }

        Graphics.Restore(before);
    }

    /// <summary>Draws something turned around a point, in degrees clockwise.</summary>
    public void Turned(PointF centre, float degrees, Action draw)
    {
        var before = Graphics.Save();
        Graphics.TranslateTransform(centre.X, centre.Y);
        Graphics.RotateTransform(degrees);
        Graphics.TranslateTransform(-centre.X, -centre.Y);
        draw();
        Graphics.Restore(before);
    }

    /// <summary>Draws something of which only the part in an area shows.</summary>
    public void Within(RectangleF area, Action draw)
    {
        var before = Graphics.Save();
        Graphics.SetClip(area, CombineMode.Intersect);
        draw();
        Graphics.Restore(before);
    }

    private void GlassGauge(Color color, RectangleF area, float start, float sweep, double? share)
    {
        const int Count = 40;
        float radius = area.Width / 2, top = area.Top + 1;
        var centre = new PointF(area.Left + radius, area.Top + radius);

        for (int i = 0; i <= Count; i++)
        {
            bool isLit = share > 0 && share * Count >= i - 0.01;
            float length = radius * (i % 10 == 0 ? 0.20f : 0.13f);
            Turned(centre, start + (i * sweep / Count), () => Line(isLit ? color : Palette.Unlit, isLit ? 2 : 1.3f, new PointF(centre.X, top), new PointF(centre.X, top + length)));
        }

        // The pointer stands inside of the marks and looks at them.
        if (share is { } now)
            Turned(centre, start + (float)(now * sweep), () => Shape("M4 0 L8 8 H0 Z", new RectangleF(centre.X - 4, top + (radius * 0.23f), 8, 8), new SizeF(8, 8), color, null));
    }
}
