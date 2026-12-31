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

        canvas.SwitchBase(area, look.IsDimmed);

        if (look.IsLocked)
            canvas.LockSign(area);

        if (cell.Face == CellFace.Slide)
        {
            DrawSlide(look, area);
            return;
        }

        float label = canvas.Scaled(20), status = canvas.Scaled(18);
        float side = look.IsLocked ? 19 : 5;
        canvas.Text(Palette.Caption(cell.Label), new RectangleF(area.Left + side, area.Top + 4, area.Width - (2 * side), label), 15, isBold: true, look.LabelColor);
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

        // The housing both keys sit in.
        if (Palette.Design == Design.Station && !look.IsDimmed)
            canvas.Box(RectangleF.Inflate(inner, 4, 4), Palette.Recess, Palette.Recess, Palette.SwitchEdge, 1.5f);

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
        DrawPlate(side, area, 7);

        // The light is at the top, but not with little room. A cover always is, and the text stays below it.
        bool hasLight = Palette.Design == Design.Station && !side.IsDimmed && !side.HasCover && area.Height > canvas.Scaled(36);
        float top = hasLight ? 9 : 0;

        if (hasLight && (side.IsLit || side.IsArmed))
            canvas.LightBar(area, side.Tone);
        else if (hasLight)
            canvas.LightBar(area, Palette.Recess, isLit: false);

        if (side.HasCover)
            top = canvas.Cover(area);

        canvas.Text(side.Text, new RectangleF(area.Left + 4, area.Top + top, area.Width - 8, area.Height - top), area.Height > 80 ? 24 : 18, isBold: true, side.TextColor);
    }

    /// <summary>One side's key: raised, or pressed in and with a lit edge when the game reports it.</summary>
    private void DrawPlate(SwitchSide side, RectangleF area, float radius)
    {
        bool isLit = side.IsLit || side.IsArmed;

        if (isLit)
            canvas.Glow(area, side.Tone, radius);

        var (top, bottom) = side switch
        {
            { IsDimmed: true } => (Palette.Background, Palette.Background),
            { IsFilled: true } => (side.Tone, side.Tone),
            _ when Palette.Design == Design.Amber => (Palette.Background, Palette.Background),
            _ when isLit => (Palette.Mix(side.Tone, 0.14), Palette.Mix(side.Tone, 0.05)),
            _ when Palette.Design == Design.Glass => (Palette.Background, Palette.Background),
            _ => (Palette.CapTop, Palette.CapBottom),
        };
        float width = isLit && Palette.Design == Design.Amber ? 4 : isLit || side.IsWaiting ? 2.4f : 1.5f;
        canvas.Box(area, top, bottom, side.IsUnknown ? Palette.Background : side.Border, width, radius);

        if (side.IsUnknown)
            canvas.Outline(area, side.Border, width, isDashed: true, radius);
    }

    private void DrawLever(SwitchLook look, RectangleF area)
    {
        const float Knob = 32;
        float middle = area.Left + (Knob / 2), half = area.Height / 2;
        float y = look.IsOn switch { false => area.Top + (half / 2), true => area.Bottom - (half / 2), _ => area.Top + half };
        DrawGate(new RectangleF(middle - 8, area.Top + 2, 16, area.Height - 4), y, look);

        foreach (var (side, top) in new[] { (look.Off, area.Top), (look.On, area.Top + half) })
        {
            float height = Math.Min(half - 8, canvas.Scaled(30));
            var plate = new RectangleF(area.Left + Knob + 6, top + ((half - height) / 2), area.Width - Knob - 6, height);
            DrawPlate(side, plate, 5);
            canvas.Text(side.Text, RectangleF.Inflate(plate, -3, -1), 14, isBold: true, side.TextColor);
        }

        DrawBall(new RectangleF(middle - (Knob / 2), y - (Knob / 2), Knob, Knob), look);
    }

    /// <summary>What the lever moves in, and its stem from the middle to the knob.</summary>
    private void DrawGate(RectangleF area, float y, SwitchLook look)
    {
        float middle = area.Left + (area.Width / 2);
        var centre = new PointF(middle, area.Top + (area.Height / 2));

        if (Palette.Design == Design.Glass)
        {
            canvas.Line(Palette.Unlit, 2, new PointF(middle, area.Top), new PointF(middle, area.Bottom));
            canvas.Line(Palette.Muted, 2, new PointF(area.Left, area.Top), new PointF(area.Right, area.Top));
            canvas.Line(Palette.Muted, 2, new PointF(area.Left, area.Bottom), new PointF(area.Right, area.Bottom));
        }
        else
        {
            canvas.Box(area, Palette.Recess, Palette.Recess, Palette.SwitchEdge, 2, 8);
        }

        if (look.IsOn is not null && !look.IsDimmed)
            canvas.Line(Palette.Design == Design.Glass ? look.Now.Tone : Palette.SwitchEdge, Palette.Design == Design.Glass ? 3 : 9, centre, new PointF(middle, y));
    }

    private void DrawBall(RectangleF area, SwitchLook look)
    {
        var tone = look switch
        {
            { IsDimmed: true } => Palette.Track,
            { IsOn: null } => Palette.Yellow,
            _ => look.Now.Tone,
        };
        bool isOn = look.IsOn == true && !look.IsDimmed;
        var ball = RectangleF.Inflate(area, -2, -2);
        canvas.Circle(ball, isOn && Palette.Design == Design.Amber ? tone : Palette.CapBottom, tone, 2.5f, isDashed: look.HasNoData);

        if (look.HasNoData)
            canvas.Text("?", area, 18, isBold: true, tone);
        else if (isOn)
            canvas.Dot(Palette.OnLit(tone), RectangleF.Inflate(area, -11, -11));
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
        var (text, color) = look.IsRefused ? (look.Status, look.StatusColor) : (Palette.Caption(look.Name), look.LabelColor);
        canvas.Text(text, new RectangleF(area.Left + 4, top, area.Width - 8, label), 15, isBold: true, color);
        var slot = new RectangleF(area.Left + 7, top + label + 4, area.Width - 14, height);

        if (below > 0)
            canvas.Text(look.Remark!, new RectangleF(area.Left + 4, slot.Bottom + 1, area.Width - 8, below), 14, isBold: true, look.Doubt is null ? Palette.Soft : Palette.Yellow);

        float width = Math.Min(34, slot.Width * 0.4f);
        float left = look.IsOn switch { true => slot.Right - width - 4, false => slot.Left + 4, _ => slot.Left + ((slot.Width - width) / 2) };
        var knob = new RectangleF(left, slot.Top + 4, width, height - 8);
        DrawSlot(slot, knob, look);
        DrawKnob(knob, look);

        if (look.IsOn is not { } isOn)
            return;

        float room = slot.Width - width - 14;
        var word = look.Now.IsFilled ? Palette.Background : look.SlotColor;
        canvas.Text(look.SlotText, new RectangleF(isOn ? slot.Left + 6 : slot.Right - room - 6, slot.Top, room, height), 14, isBold: true, word);
    }

    /// <summary>Name and reason alone: an empty slot would look like a key without a name.</summary>
    private void DrawWithoutSlot(SwitchLook look, RectangleF area)
    {
        float label = canvas.Scaled(20), status = look.Status.Length > 0 ? canvas.Scaled(18) : 0, top = area.Top + ((area.Height - label - status) / 2);
        canvas.Text(Palette.Caption(look.Name), new RectangleF(area.Left + 4, top, area.Width - 8, label), 15, isBold: true, look.LabelColor);
        canvas.Text(look.Status, new RectangleF(area.Left + 4, top + label, area.Width - 8, status), 14, isBold: true, look.StatusColor);
    }

    /// <summary>What the knob slides in; the way it has come is lit when the switch is on.</summary>
    private void DrawSlot(RectangleF slot, RectangleF knob, SwitchLook look)
    {
        bool isOn = look.IsOn == true;
        var tone = look.Now.Tone;

        if (Palette.Design == Design.Glass)
        {
            // The line is at the foot of the slot: the word stands on it.
            float y = slot.Bottom - 1;
            canvas.Line(look.SlotBorder, 1.5f, new PointF(slot.Left, y), new PointF(slot.Right, y));
            canvas.Line(Palette.Muted, 1.5f, new PointF(slot.Left, y - 8), new PointF(slot.Left, y));
            canvas.Line(Palette.Muted, 1.5f, new PointF(slot.Right, y - 8), new PointF(slot.Right, y));

            if (isOn)
                canvas.Line(tone, 3, new PointF(slot.Left, y), new PointF(knob.Left, y));

            return;
        }

        canvas.Box(slot, Palette.Recess, Palette.Recess, look.SlotBorder, 2);

        if (!isOn)
            return;

        var way = Palette.Design == Design.Amber ? RectangleF.Inflate(slot, -4, -4) : RectangleF.FromLTRB(slot.Left + 4, slot.Top + 4, knob.Left + (knob.Width / 2), slot.Bottom - 4);
        var fill = Palette.Design == Design.Amber ? tone : Palette.Mix(tone, 0.28);
        canvas.Box(way, fill, fill, fill, 1, 7);
    }

    private void DrawKnob(RectangleF area, SwitchLook look)
    {
        var tone = look.IsOn is null ? Palette.Yellow : look.Now.Tone;
        canvas.Box(area, Palette.CapTop, Palette.CapBottom, look.HasNoData ? Palette.CapBottom : tone, 2.2f, 8);

        if (look.HasNoData)
        {
            canvas.Outline(area, tone, 2.2f, isDashed: true, 8);
            canvas.Text("?", area, 18, isBold: true, tone);
            return;
        }

        float middle = area.Left + (area.Width / 2);
        int beside = Palette.Design == Design.Station ? 1 : 0;

        for (int i = -beside; i <= beside; i++)
            canvas.Line(tone, Palette.Design == Design.Amber ? 4 : 2, new PointF(middle + (i * 6), area.Top + 7), new PointF(middle + (i * 6), area.Bottom - 7));
    }
}
