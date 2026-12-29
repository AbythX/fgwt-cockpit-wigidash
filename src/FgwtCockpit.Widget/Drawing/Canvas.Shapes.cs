using System.Drawing;
using System.Drawing.Drawing2D;

namespace FgwtCockpit.Widget.Drawing;

/// <content>The shapes of the glass cockpit: panels, keys, displays, gauges.</content>
internal sealed partial class Canvas
{
    private const int GlowSteps = 4;

    private readonly Dictionary<string, GraphicsPath> _shapes = [with(StringComparer.Ordinal)];

    /// <summary>A panel that instruments and switches sit on.</summary>
    public void Panel(RectangleF area)
    {
        Box(area, Palette.PanelTop, Palette.PanelBottom, Palette.Edge);
        Shine(area, 10);
    }

    /// <summary>A panel's two screws.</summary>
    public void Screws(RectangleF area)
    {
        Screw(new RectangleF(area.Left + 6, area.Top + 6, 9, 9), 30);
        Screw(new RectangleF(area.Right - 15, area.Top + 6, 9, 9), 110);
    }

    /// <summary>The dark glass that values are shown on.</summary>
    public void Screen(RectangleF area) => Box(area, Palette.Glass, Palette.Glass, Palette.Edge, 1, 6);

    /// <summary>A raised key.</summary>
    /// <param name="area">Where.</param>
    /// <param name="top">Its colour above.</param>
    /// <param name="bottom">Its colour below.</param>
    /// <param name="border">Its edge.</param>
    /// <param name="borderWidth">How wide the edge is.</param>
    public void Key(RectangleF area, Color top, Color bottom, Color border, float borderWidth = 1)
    {
        Box(new RectangleF(area.Left, area.Top + 2, area.Width, area.Height), Color.Black, Color.Black, Color.Black, 1, 8);
        Box(area, top, bottom, border, borderWidth, 8);
        Shine(area, 8);
    }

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

    /// <summary>Slanted stripes over a rounded area: a side that takes a second tap.</summary>
    public void Stripes(RectangleF area, Color color, float radius = 8)
    {
        using var path = Rounded(area, radius);
        using var pen = new Pen(color, 7);
        var before = Graphics.Save();
        Graphics.SetClip(path, CombineMode.Intersect);

        for (float x = area.Left - area.Height; x < area.Right; x += 20)
            Graphics.DrawLine(pen, x, area.Bottom + 4, x + area.Height + 8, area.Top - 4);

        Graphics.Restore(before);
    }

    /// <summary>A key or switch that cannot be used now: dark, with grey stripes all over. Red ones are for a second tap.</summary>
    public void Locked(RectangleF area, float radius = 8)
    {
        Box(area, Palette.Background, Palette.Background, Palette.Edge, 1, radius);
        Stripes(area, Color.FromArgb(120, 71, 85, 105), radius);
        Outline(area, Palette.Edge, 1, isDashed: false);
    }

    /// <summary>Light around a lit key or lamp.</summary>
    public void Glow(RectangleF area, Color color, float radius = 8)
    {
        for (int step = GlowSteps; step > 0; step--)
        {
            using var path = Rounded(RectangleF.Inflate(area, step, step), radius + step);
            using var pen = new Pen(Color.FromArgb(70 / step, color), 2);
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
    public void Circle(RectangleF area, Color? fill, Color? border, float borderWidth = 1)
    {
        if (fill is { } color)
            Dot(color, area);

        if (border is not { } edge)
            return;

        using var pen = new Pen(edge, borderWidth);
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

    /// <summary>A ring of blocks, the first of them lit, from the top clockwise.</summary>
    /// <param name="color">The colour of the lit ones.</param>
    /// <param name="area">The middle of the ring's line.</param>
    /// <param name="width">How wide the line is.</param>
    /// <param name="count">How many blocks.</param>
    /// <param name="percent">How many are lit; null for none.</param>
    public void Segments(Color color, RectangleF area, float width, int count, double? percent)
    {
        int lit = (int)Math.Round(Clamp(percent) / 100 * count);
        float step = 360f / count, gap = step * 0.22f;
        using var on = new Pen(color, width);
        using var off = new Pen(Palette.Unlit, width);

        for (int i = 0; i < count; i++)
            Graphics.DrawArc(i < lit ? on : off, area, (i * step) + (gap / 2) - 90, step - gap);
    }

    /// <summary>A bar of blocks: from the left, or from below in an area higher than wide.</summary>
    public void Blocks(Color color, RectangleF area, int count, double? percent)
    {
        int lit = (int)Math.Round(Clamp(percent) / 100 * count);
        bool isUpright = area.Height > area.Width;
        float step = (isUpright ? area.Height : area.Width) / count;
        using var on = new SolidBrush(color);
        using var off = new SolidBrush(Palette.Unlit);

        for (int i = 0; i < count; i++)
        {
            var block = isUpright
                ? new RectangleF(area.Left, area.Bottom - ((i + 1) * step) + 3, area.Width, step - 3)
                : new RectangleF(area.Left + (i * step), area.Top, step - 3, area.Height);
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

    /// <summary>The light on an upper edge.</summary>
    private void Shine(RectangleF area, float radius)
    {
        using var pen = new Pen(Color.FromArgb(50, Color.White), 1);
        Graphics.DrawLine(pen, area.Left + radius, area.Top + 1.5f, area.Right - radius, area.Top + 1.5f);
    }

    private void Screw(RectangleF area, float turn)
    {
        Circle(area, Color.FromArgb(100, 116, 139), Color.FromArgb(51, 65, 85));
        float middle = area.Top + (area.Height / 2);
        var centre = new PointF(area.Left + (area.Width / 2), middle);
        Turned(centre, turn, () => Line(Palette.Background, 1.5f, new PointF(area.Left + 1, middle), new PointF(area.Right - 1, middle)));
    }
}
