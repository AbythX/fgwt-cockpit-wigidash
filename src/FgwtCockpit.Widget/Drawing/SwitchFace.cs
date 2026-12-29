using System.Drawing;
using FgwtCockpit.Widget.Layouts;
using FgwtCockpit.Widget.State;

namespace FgwtCockpit.Widget.Drawing;

/// <summary>
/// The switches: they show the side the game reports. A tap only marks the side asked for, until the game says that it
/// is there.
/// </summary>
internal sealed class SwitchFace(Canvas canvas)
{
    /// <summary>A rocker this many times higher than wide has its keys above each other.</summary>
    private const float UprightShare = 1.2f;

    /// <summary>The least height of a slide switch's slot.</summary>
    private const float MinSlot = 24;

    /// <summary>The side of a switch at a point. A slide switch turns over wherever it is touched, unless nobody knows how it is.</summary>
    /// <param name="cell">The switch.</param>
    /// <param name="area">Its cell.</param>
    /// <param name="x">Pixels from the left.</param>
    /// <param name="y">Pixels from the top.</param>
    /// <param name="now">The side it is on; null when the game does not say.</param>
    /// <returns>True for on.</returns>
    public static bool SideAt(Cell cell, RectangleF area, int x, int y, bool? now)
    {
        bool isUpper = y < area.Top + (area.Height / 2);

        return cell.Face switch
        {
            CellFace.Slide => now is { } isOn ? !isOn : x >= area.Left + (area.Width / 2),
            CellFace.Lever => !isUpper,
            _ => IsUpright(area) ? isUpper : x < area.Left + (area.Width / 2),
        };
    }

    /// <summary>Draws a switch.</summary>
    /// <param name="state">What to show.</param>
    /// <param name="cell">The switch.</param>
    /// <param name="area">Its cell.</param>
    public void Draw(DeckState state, Cell cell, RectangleF area)
    {
        var look = new SwitchLook(state, cell);

        if (look.IsLocked)
            canvas.Locked(area, 10);
        else
            canvas.Panel(area);

        if (cell.Face == CellFace.Slide)
        {
            DrawSlide(look, area);
            return;
        }

        float label = canvas.Scaled(20), status = canvas.Scaled(18);
        canvas.Text(cell.Label, new RectangleF(area.Left + 5, area.Top + 4, area.Width - 10, label), 15, isBold: true, look.LabelColor);
        canvas.Text(look.Status, new RectangleF(area.Left + 5, area.Bottom - status - 3, area.Width - 10, status), 14, isBold: true, look.StatusColor);
        var inner = new RectangleF(area.Left + 9, area.Top + label + 8, area.Width - 18, area.Height - label - status - 16);

        if (cell.Face == CellFace.Lever)
            DrawLever(look, inner);
        else
            DrawRocker(look, area, inner);
    }

    private static bool IsUpright(RectangleF area) => area.Height > area.Width * UprightShare;

    private void DrawRocker(SwitchLook look, RectangleF area, RectangleF inner)
    {
        const float Space = 6;

        if (IsUpright(area))
        {
            float height = (inner.Height - Space) / 2;
            DrawSide(look.On, new RectangleF(inner.Left, inner.Top, inner.Width, height));
            DrawSide(look.Off, new RectangleF(inner.Left, inner.Top + height + Space, inner.Width, height));
        }
        else
        {
            float width = (inner.Width - Space) / 2;
            DrawSide(look.On, new RectangleF(inner.Left, inner.Top, width, inner.Height));
            DrawSide(look.Off, new RectangleF(inner.Left + width + Space, inner.Top, width, inner.Height));
        }
    }

    private void DrawSide(SwitchSide side, RectangleF area)
    {
        DrawKey(side, area);
        bool isHigh = area.Height > canvas.Scaled(36);
        float text = canvas.Scaled(area.Height > 80 ? 30 : 22), light = isHigh ? 10 : 0, top = area.Top + ((area.Height - text - light) / 2);

        if (isHigh)
        {
            float width = Math.Min(38, area.Width * 0.45f);
            canvas.Box(new RectangleF(area.Left + ((area.Width - width) / 2), top, width, 5), side.Light, side.Light, side.Light, 1, 3);
        }

        canvas.Text(side.Text, new RectangleF(area.Left + 4, top + light, area.Width - 8, text), area.Height > 80 ? 24 : 18, isBold: true, side.TextColor);
    }

    private void DrawKey(SwitchSide side, RectangleF area)
    {
        if (side.IsLit)
            canvas.Glow(area, side.Border);

        canvas.Key(area, side.Top, side.Bottom, side.Border, 2);

        if (!side.HasStripes)
            return;

        canvas.Stripes(area, Color.FromArgb(70, 160, 50, 60));
        canvas.Outline(area, side.Border, 2, isDashed: false);
    }

    private void DrawLever(SwitchLook look, RectangleF area)
    {
        const float Knob = 32;
        float middle = area.Left + (Knob / 2), half = area.Height / 2;
        canvas.Box(new RectangleF(middle - 6, area.Top + 4, 12, area.Height - 8), Palette.Glass, Palette.Glass, Palette.Edge, 1, 6);

        foreach (var (side, top) in new[] { (look.Off, area.Top), (look.On, area.Top + half) })
        {
            float height = Math.Min(half - 8, canvas.Scaled(30));
            var plate = new RectangleF(area.Left + Knob + 6, top + ((half - height) / 2), area.Width - Knob - 6, height);

            if (side.IsLit)
                canvas.Glow(plate, side.Border, 5);

            canvas.Box(plate, side.Top, side.Bottom, side.Border, 2, 5);
            canvas.Text(side.Text, RectangleF.Inflate(plate, -3, -1), 14, isBold: true, side.TextColor);
        }

        float y = look.IsOn switch { false => area.Top + (half / 2), true => area.Bottom - (half / 2), _ => area.Top + half };
        var knob = new RectangleF(middle - (Knob / 2), y - (Knob / 2), Knob, Knob);
        canvas.Circle(RectangleF.Inflate(knob, 1, 1), Color.FromArgb(30, 41, 59), look.IsOn is null && !look.IsDimmed ? Palette.Amber : Palette.Grey, 2);
        canvas.Circle(RectangleF.Inflate(knob, -6, -6), Color.FromArgb(100, 116, 139), Palette.Soft);
        canvas.Dot(Palette.Foreground, RectangleF.Inflate(knob, -12, -12));
    }

    private void DrawSlide(SwitchLook look, RectangleF area)
    {
        if (look.IsDimmed)
        {
            DrawWithoutSlot(look, area);
            return;
        }

        // The reason to doubt goes below, if that leaves enough of the slot.
        float label = canvas.Scaled(20), below = look.Remark is null ? 0 : canvas.Scaled(18);
        below = area.Height - label - below - 10 < MinSlot ? 0 : below;
        float height = Math.Min(36, area.Height - label - below - (below > 0 ? 10 : 12)), top = area.Top + ((area.Height - label - height - below - 4) / 2);
        var (text, color) = look.IsRefused ? (look.Status, look.StatusColor) : (look.Name, look.LabelColor);
        canvas.Text(text, new RectangleF(area.Left + 4, top, area.Width - 8, label), 15, isBold: true, color);
        var slot = new RectangleF(area.Left + 7, top + label + 4, area.Width - 14, height);

        if (below > 0)
            canvas.Text(look.Remark!, new RectangleF(area.Left + 4, slot.Bottom + 1, area.Width - 8, below), 14, isBold: true, look.Doubt is null ? Palette.Soft : Palette.Amber);

        var side = look.IsOn == true ? look.On : look.Off;
        canvas.Box(slot, side.Bottom, side.Top, look.SlotBorder, 2, height / 2);
        float knob = Math.Min(34, slot.Width * 0.4f);
        float left = look.IsOn switch { true => slot.Right - knob - 3, false => slot.Left + 3, _ => slot.Left + ((slot.Width - knob) / 2) };
        DrawKnob(new RectangleF(left, slot.Top + 3, knob, height - 6), look.HasNoData);

        if (look.IsOn is not { } isOn)
            return;

        float room = slot.Width - knob - 12;
        canvas.Text(look.SlotText, new RectangleF(isOn ? slot.Left + 6 : slot.Right - room - 6, slot.Top, room, height), 14, isBold: true, look.SlotColor);
    }

    /// <summary>Name and reason alone: an empty slot would look like a key without a name.</summary>
    private void DrawWithoutSlot(SwitchLook look, RectangleF area)
    {
        float label = canvas.Scaled(20), status = look.Status.Length > 0 ? canvas.Scaled(18) : 0, top = area.Top + ((area.Height - label - status) / 2);
        canvas.Text(look.Name, new RectangleF(area.Left + 4, top, area.Width - 8, label), 15, isBold: true, look.LabelColor);
        canvas.Text(look.Status, new RectangleF(area.Left + 4, top + label, area.Width - 8, status), 14, isBold: true, look.StatusColor);
    }

    private void DrawKnob(RectangleF area, bool isUnknown)
    {
        canvas.Box(area, Color.FromArgb(241, 245, 249), Color.FromArgb(82, 97, 120), Palette.Background, 1, area.Height / 2);

        if (isUnknown)
        {
            canvas.Text("?", area, 18, isBold: true, Palette.Background);
            return;
        }

        float middle = area.Left + (area.Width / 2);

        for (int i = -1; i <= 1; i++)
            canvas.Line(Color.FromArgb(51, 65, 85), 2, new PointF(middle + (i * 5), area.Top + 8), new PointF(middle + (i * 5), area.Bottom - 8));
    }
}
