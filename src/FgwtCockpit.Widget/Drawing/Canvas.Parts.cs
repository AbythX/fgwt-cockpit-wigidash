using System.Drawing;

namespace FgwtCockpit.Widget.Drawing;

/// <content>What each design draws in its own way: panels, titles, displays, keys, marks.</content>
internal sealed partial class Canvas
{
    /// <summary>The space between a title's letters, as a share of its size.</summary>
    private const float Tracking = 0.12f;

    private const float TitleSize = 14;

    /// <summary>A line after a title shorter than this is left out.</summary>
    private const float ShortestRule = 14;

    /// <summary>The room under a key's text for glass's pill.</summary>
    private const float PillRoom = 13;

    /// <summary>The part of a key that its icon and text go in: the rest is for what tells that it is lit.</summary>
    public static RectangleF KeyRoom(RectangleF area) => Palette.Design switch
    {
        Design.Station => new RectangleF(area.Left, area.Top + 6, area.Width, area.Height - 8),
        Design.Glass => new RectangleF(area.Left, area.Top + 2, area.Width, area.Height - PillRoom - 2),
        _ => area,
    };

    /// <summary>A panel that instruments and switches sit on.</summary>
    public void Panel(RectangleF area)
    {
        switch (Palette.Design)
        {
            case Design.Glass:
                Outline(area, Palette.Track, 1, isDashed: false);
                break;

            case Design.Amber:
                Outline(RectangleF.Inflate(area, -1, -1), Palette.Edge, 2, isDashed: false);
                break;

            default:
                Box(area, Palette.Mix(Palette.Blue, 0.09), Palette.Background, Palette.Edge);
                break;
        }
    }

    /// <summary>What a switch sits on; flat and quiet when it cannot be used now.</summary>
    public void SwitchBase(RectangleF area, bool isOff)
    {
        if (Palette.Design == Design.Glass)
            Line(Palette.Edge, 1, new PointF(area.Left, area.Top), new PointF(area.Right, area.Top), isOff);
        else if (isOff)
            Key(area, KeyLook.Off, Palette.Muted);
        else
            Panel(area);
    }

    /// <summary>The small lock on what cannot be used now.</summary>
    public void LockSign(RectangleF area) => Icon("Lock", new RectangleF(area.Right - 18, area.Top + 5, 13, 13), Palette.Muted);

    /// <summary>A panel's title, from the left, with the design's line after or below it.</summary>
    public void Title(string? text, RectangleF area)
    {
        if (string.IsNullOrEmpty(text))
            return;

        if (Palette.Design == Design.Glass)
        {
            Text(text, area, TitleSize + 1, isBold: false, Palette.Heading, StringAlignment.Near);
            return;
        }

        float end = Spaced(Palette.Caption(text!), area);

        if (Palette.Design == Design.Amber)
            Fill(Palette.Edge, new RectangleF(area.Left, area.Bottom, area.Width, 2));
        else if (area.Right - end - 10 >= ShortestRule)
            Fill(Palette.Edge, new RectangleF(end + 10, area.Top + (area.Height / 2), area.Right - end - 10, 1));
    }

    /// <summary>What a drawing or a list is on.</summary>
    public void Screen(RectangleF area)
    {
        if (Palette.Design == Design.Station)
            Box(area, Palette.Recess, Palette.Recess, Palette.Edge, 1, 8);
        else if (Palette.Design == Design.Amber)
            Outline(area, Palette.Unlit, 2, isDashed: false);
    }

    /// <summary>A single value, big and alone.</summary>
    /// <param name="text">The value in words.</param>
    /// <param name="area">Where.</param>
    /// <param name="size">The size of the text.</param>
    /// <param name="tone">Its colour; null for the design's own.</param>
    /// <param name="isKnown">Whether there is a value.</param>
    public void Display(string? text, RectangleF area, float size, Color? tone = null, bool isKnown = true)
    {
        var color = !isKnown ? Palette.Muted : tone ?? (Palette.Design == Design.Glass ? Palette.Foreground : Palette.Blue);

        if (Palette.Design == Design.Station)
        {
            var back = Palette.Mix(isKnown ? color : Palette.Blue, 0.09);
            Box(area, back, back, isKnown && tone is not null ? color : Palette.Edge, 1, 8);
        }
        else if (Palette.Design == Design.Amber)
        {
            if (isKnown)
                Fill(color, area);
            else
                Outline(RectangleF.Inflate(area, -1, -1), Palette.Edge, 2, isDashed: true);

            color = isKnown ? Palette.Background : color;
        }

        Text(text, RectangleF.Inflate(area, Palette.Design == Design.Glass ? 0 : -7, -2), size, isBold: true, color);
    }

    /// <summary>The mark on a scale that holds the value now.</summary>
    public void Marker(string text, RectangleF area, float size)
    {
        if (text == ValueText.None && Palette.Design == Design.Amber)
        {
            Display(text, area, size, isKnown: false);
            return;
        }

        if (Palette.Design == Design.Amber)
        {
            Fill(Palette.Blue, area);
        }
        else
        {
            var back = Palette.Mix(Palette.Blue, Palette.Design == Design.Glass ? 0 : 0.16);
            Box(area, back, back, Palette.Blue, Palette.Design == Design.Glass ? 1 : 2, 5);
        }

        Text(text, RectangleF.Inflate(area, -4, -2), size, isBold: true, Palette.OnLit(Palette.Foreground));
    }

    /// <summary>The body of a key.</summary>
    /// <param name="area">Where.</param>
    /// <param name="look">How it is.</param>
    /// <param name="tone">The colour it is lit in.</param>
    public void Key(RectangleF area, KeyLook look, Color tone)
    {
        switch (Palette.Design)
        {
            case Design.Glass:
                GlassKey(area, look, tone);
                break;

            case Design.Amber:
                if (look == KeyLook.Lit)
                    Fill(tone, area);
                else
                    Outline(RectangleF.Inflate(area, -1, -1), Palette.Edge, 2, look == KeyLook.Off);

                break;

            default:
                StationKey(area, look, tone);
                break;
        }
    }

    /// <summary>The short bar of light at the top of a lit key.</summary>
    public void LightBar(RectangleF area, Color tone, bool isLit = true)
    {
        float width = Math.Min(64, area.Width * 0.42f);
        var bar = new RectangleF(area.Left + ((area.Width - width) / 2), area.Top + 5, width, 4);

        if (isLit)
            Glow(bar, tone, 2);

        Box(bar, tone, tone, tone, 1, 2);
    }

    /// <summary>The striped edge of a safety cover: what is below it takes a second tap. The middle stays free for the light.</summary>
    /// <returns>How much of the area's top it takes.</returns>
    public float Cover(RectangleF area)
    {
        float height = Palette.Design == Design.Amber ? 8 : 6, side = area.Width * (Palette.Design == Design.Station ? 0.24f : 0.5f);
        var strip = new RectangleF(area.Left + 5, area.Top + 4, area.Width - 10, height);
        Stripes(new RectangleF(strip.Left, strip.Top, Math.Min(side, strip.Width / 2), height), Palette.Yellow);
        Stripes(new RectangleF(strip.Right - Math.Min(side, strip.Width / 2), strip.Top, Math.Min(side, strip.Width / 2), height), Palette.Yellow);

        return strip.Bottom - area.Top;
    }

    private void StationKey(RectangleF area, KeyLook look, Color tone)
    {
        if (look == KeyLook.Off)
        {
            Box(area, Palette.Background, Palette.Background, Palette.Track);
            return;
        }

        bool isLit = look == KeyLook.Lit;

        if (isLit)
            Glow(area, tone, 10);

        var (top, bottom) = isLit ? (Palette.Mix(tone, 0.20), Palette.Mix(tone, 0.06)) : (Palette.Mix(Palette.Foreground, 0.10), Palette.Mix(Palette.Blue, 0.04));

        // The lower edge first: the cap stands on it.
        var foot = Palette.Mix(Palette.Foreground, 0.13);
        Box(area, foot, foot, isLit ? tone : Palette.Edge);
        Box(new RectangleF(area.Left, area.Top, area.Width, area.Height - 4), top, bottom, top);
        Outline(area, isLit ? tone : Palette.Edge, isLit ? 1.5f : 1, isDashed: false);

        if (isLit)
            LightBar(area, tone);
    }

    private void GlassKey(RectangleF area, KeyLook look, Color tone)
    {
        bool isLit = look == KeyLook.Lit, isOff = look == KeyLook.Off;

        if (isLit)
            Fill(Palette.Mix(tone, 0.07), area);

        Line(isLit ? tone : Palette.Edge, 1, new PointF(area.Left, area.Top), new PointF(area.Right, area.Top), isOff);
        float width = Math.Min(42, area.Width * 0.5f);
        var pill = new RectangleF(area.Left + ((area.Width - width) / 2), area.Bottom - 11, width, 6);

        if (isLit)
            Box(pill, tone, tone, tone, 1, 3);
        else
            Outline(pill, Palette.Mix(Palette.Muted, isOff ? 0.4 : 0.6), 1.3f, isOff, 3);
    }

    /// <summary>A line of text with space between its letters, from the left; less space or smaller letters where it would not fit.</summary>
    /// <returns>Where it ends.</returns>
    private float Spaced(string text, RectangleF area)
    {
        float size = TitleSize, width = WidthOf(text, size), space = Math.Min(Scaled(size) * Tracking, (area.Width - width) / text.Length);

        if (space < 0.5f)
        {
            Text(text, area, size, isBold: true, Palette.Heading, StringAlignment.Near);
            return Math.Min(area.Right, area.Left + width);
        }

        float x = area.Left;

        foreach (char letter in text)
        {
            float wide = letter == ' ' ? Scaled(size) * 0.3f : WidthOf(letter.ToString(), size);
            Text(letter.ToString(), new RectangleF(x, area.Top, wide + 2, area.Height), size, isBold: true, Palette.Heading, StringAlignment.Near);
            x += wide + space;
        }

        return x;
    }
}
