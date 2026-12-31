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

    /// <summary>From this size on glass writes in regular type, below in a stronger one. The website's thin type is hard to read on the panel.</summary>
    private const float RegularFrom = 34;

    /// <summary>The type of road signs and instruments, part of Windows since 2017.</summary>
    private const string Din = "Bahnschrift";

    /// <summary>Its letters stand higher in their line than those of Segoe UI; this much of the size brings them level.</summary>
    private const float DinDrop = 0.08f;

    /// <summary>Its lines are measured lower than those of Segoe UI; with this they get the same room.</summary>
    private const float DinLine = 1.33f;

    /// <summary>The first of these that Windows has is amber's; Consolas always is.</summary>
    private static readonly string Mono = new[] { "JetBrains Mono", "Cascadia Mono", "Consolas" }.First(IsInstalled);

    private static readonly string GlassLarge = IsInstalled(Din) ? Din : "Segoe UI";

    private static readonly string GlassSmall = IsInstalled(Din + " SemiBold") ? Din + " SemiBold" : "Segoe UI Semibold";

    private readonly Dictionary<string, GraphicsPath> _icons = [with(StringComparer.Ordinal)];

    private readonly Dictionary<(string Family, float Size, bool IsBold), Font> _fonts = [];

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

    /// <summary>A cell's frame alone.</summary>
    public void Outline(RectangleF area, Color color, float width, bool isDashed, float radius = 10)
    {
        using var path = Rounded(area, radius);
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
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap,
        };
        using var brush = new SolidBrush(color);

        size = Scaled(size);

        while (size > SmallestText && !Fits(text!, area, FontOf(size, isBold), format))
            size--;

        // Placed here and not by the format: GDI+ centres some words up to two pixels higher than others.
        // The height is that of the type, not of the word: a sign from another font would change it.
        // On a whole pixel, as it rounds a part of one differently from word to word.
        var font = FontOf(size, isBold);
        float height = Graphics.MeasureString("H", font, PointF.Empty, format).Height;
        float top = (float)Math.Round(area.Top + ((area.Height - height) / 2) + (IsDin(font) ? size * DinDrop : 0));
        Graphics.TextRenderingHint = Smoothing;
        Graphics.DrawString(text, font, brush, new RectangleF(area.Left, top, area.Width, height * 1.5f), format);
    }

    /// <summary>How wide a line of text is.</summary>
    public float WidthOf(string text, float size) =>
        text.Length == 0 ? 0 : Graphics.MeasureString(text, FontOf(Scaled(size), isBold: true), PointF.Empty, StringFormat.GenericTypographic).Width;

    /// <summary>Text on as many lines as there is room for.</summary>
    public void Paragraph(string text, RectangleF area, float size, bool isBold, Color color)
    {
        using var format = new StringFormat(StringFormat.GenericTypographic) { Trimming = StringTrimming.EllipsisWord, FormatFlags = StringFormatFlags.LineLimit };
        using var brush = new SolidBrush(color);
        Graphics.TextRenderingHint = Smoothing;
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

        using (var pen = new Pen(color, Palette.Design == Design.Glass ? 1.3f : 1.7f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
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
        // Glass has hardly any round corners, amber none.
        radius = Palette.Design switch
        {
            Design.Glass => Math.Min(4, radius),
            Design.Amber => 0,
            _ => radius,
        };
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

        return needed.Width <= area.Width && (needed.Height * (IsDin(font) ? DinLine : 1)) <= area.Height + 4;
    }

    private static bool IsDin(Font font) => font.Name.StartsWith(Din, StringComparison.Ordinal);

    /// <summary>Gets how letters are smoothed: Bahnschrift keeps even gaps only without the pixel grid.</summary>
    private static TextRenderingHint Smoothing =>
        Palette.Design == Design.Glass ? TextRenderingHint.AntiAlias : TextRenderingHint.AntiAliasGridFit;

    private static bool IsInstalled(string family)
    {
        using var font = new Font(family, 12, GraphicsUnit.Pixel);

        return string.Equals(font.Name, family, StringComparison.OrdinalIgnoreCase);
    }

    private Font FontOf(float size, bool isBold)
    {
        var (family, isHeavy) = Palette.Design switch
        {
            Design.Glass => (size >= RegularFrom ? GlassLarge : GlassSmall, false),
            Design.Amber => (Mono, isBold),
            _ => ("Segoe UI", isBold),
        };

        if (!_fonts.TryGetValue((family, size, isHeavy), out var font))
            _fonts[(family, size, isHeavy)] = font = new Font(family, size, isHeavy ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);

        return font;
    }
}
