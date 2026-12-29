using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace FgwtCockpit.Widget.Drawing;

/// <summary>Draws text, icons and shapes, and keeps their fonts and paths from picture to picture.</summary>
internal sealed partial class Canvas : IDisposable
{
    /// <summary>Text is never made smaller than this to fit; it ends in … then.</summary>
    private const float SmallestText = 10;

    private const float IconBox = 24;

    private readonly Dictionary<string, GraphicsPath> _icons = [with(StringComparer.Ordinal)];

    private readonly Dictionary<(float Size, bool IsBold), Font> _fonts = [];

    private float _scale = 1;

    private Graphics Graphics
    {
        get => field ?? throw new InvalidOperationException("No picture begun");
        set;
    }

    /// <summary>Begins a picture.</summary>
    /// <param name="graphics">Where to draw; the caller's.</param>
    /// <param name="scale">The size of the text, 1 as designed.</param>
    public void Begin(Graphics graphics, float scale)
    {
        (Graphics, _scale) = (graphics, scale);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        graphics.Clear(Palette.Background);
    }

    /// <summary>A height that grows with the text.</summary>
    public float Scaled(float size) => size * _scale;

    public void Fill(Color color, RectangleF area)
    {
        using var brush = new SolidBrush(color);
        Graphics.FillRectangle(brush, area);
    }

    public void Dot(Color color, RectangleF area)
    {
        using var brush = new SolidBrush(color);
        Graphics.FillEllipse(brush, area);
    }

    /// <summary>A bar with its filled part.</summary>
    /// <param name="color">The colour of the filled part.</param>
    /// <param name="area">The whole bar.</param>
    /// <param name="percent">How full it is; null for empty.</param>
    public void Bar(Color color, RectangleF area, double? percent)
    {
        Fill(Palette.Track, area);
        Fill(color, new RectangleF(area.Left, area.Top, area.Width * (float)(Clamp(percent) / 100), area.Height));
    }

    /// <summary>A ring with its filled part, from the top clockwise.</summary>
    public void Ring(Color color, RectangleF area, float width, double? percent)
    {
        using var track = new Pen(Palette.Track, width);
        using var arc = new Pen(color, width);
        Graphics.DrawEllipse(track, area);

        if (Clamp(percent) > 0)
            Graphics.DrawArc(arc, area, -90, (float)(Clamp(percent) * 3.6));
    }

    /// <summary>A cell's frame, filled with a fading tint.</summary>
    public void Card(RectangleF area, Color tint, Color border, float borderWidth)
    {
        using var path = Rounded(area);
        using var back = new LinearGradientBrush(area, tint, Palette.Background, 50f);
        using var pen = new Pen(border, borderWidth);
        Graphics.FillPath(back, path);
        Graphics.DrawPath(pen, path);
    }

    /// <summary>A cell's frame alone.</summary>
    public void Outline(RectangleF area, Color color, float width, bool isDashed)
    {
        using var path = Rounded(area);
        using var pen = new Pen(color, width) { DashStyle = isDashed ? DashStyle.Dash : DashStyle.Solid };
        Graphics.DrawPath(pen, path);
    }

    /// <summary>One line of text, made smaller until it fits.</summary>
    public void Text(string? text, RectangleF area, float size, bool isBold, Color color, StringAlignment align = StringAlignment.Center)
    {
        if (string.IsNullOrEmpty(text))
            return;

        using var format = new StringFormat(StringFormat.GenericTypographic)
        {
            Alignment = align,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap,
        };
        using var brush = new SolidBrush(color);

        size = Scaled(size);

        while (size > SmallestText && !Fits(text!, area, FontOf(size, isBold), format))
            size--;

        Graphics.DrawString(text, FontOf(size, isBold), brush, area, format);
    }

    /// <summary>How wide a line of text is.</summary>
    public float WidthOf(string text, float size) =>
        text.Length == 0 ? 0 : Graphics.MeasureString(text, FontOf(Scaled(size), isBold: true), PointF.Empty, StringFormat.GenericTypographic).Width;

    /// <summary>Text on as many lines as there is room for.</summary>
    public void Paragraph(string text, RectangleF area, float size, bool isBold, Color color)
    {
        using var format = new StringFormat(StringFormat.GenericTypographic) { Trimming = StringTrimming.EllipsisWord, FormatFlags = StringFormatFlags.LineLimit };
        using var brush = new SolidBrush(color);
        Graphics.DrawString(text, FontOf(Scaled(size), isBold), brush, area, format);
    }

    /// <summary>An icon; a circle with a dot for one that is not known.</summary>
    public void Icon(string? name, RectangleF area, Color color)
    {
        string known = name is not null && IconData.Paths.ContainsKey(name) ? name : "CircleDot";

        if (!_icons.TryGetValue(known, out var icon))
            _icons[known] = icon = IconPath.Of(known);

        var before = Graphics.Save();
        Graphics.TranslateTransform(area.Left, area.Top);
        Graphics.ScaleTransform(area.Width / IconBox, area.Height / IconBox);

        using (var pen = new Pen(color, 1.7f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            Graphics.DrawPath(pen, icon);

        Graphics.Restore(before);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (var icon in _icons.Values)
            icon.Dispose();

        foreach (var shape in _shapes.Values)
            shape.Dispose();

        foreach (var font in _fonts.Values)
            font.Dispose();
    }

    private static double Clamp(double? percent) => Math.Min(100, Math.Max(0, percent ?? 0));

    private static GraphicsPath Rounded(RectangleF area, float radius = 10)
    {
        float diameter = Math.Max(1, Math.Min(radius * 2, Math.Min(area.Width, area.Height)));
        var path = new GraphicsPath();
        path.AddArc(area.Left, area.Top, diameter, diameter, 180, 90);
        path.AddArc(area.Right - diameter, area.Top, diameter, diameter, 270, 90);
        path.AddArc(area.Right - diameter, area.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(area.Left, area.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();

        return path;
    }

    private bool Fits(string text, RectangleF area, Font font, StringFormat format)
    {
        var needed = Graphics.MeasureString(text, font, PointF.Empty, format);

        return needed.Width <= area.Width && needed.Height <= area.Height + 4;
    }

    private Font FontOf(float size, bool isBold)
    {
        if (!_fonts.TryGetValue((size, isBold), out var font))
            _fonts[(size, isBold)] = font = new Font("Segoe UI", size, isBold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);

        return font;
    }
}
