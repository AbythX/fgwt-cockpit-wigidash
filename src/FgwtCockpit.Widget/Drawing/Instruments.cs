using System.Drawing;
using FgwtCockpit.Widget.Catalogs;
using FgwtCockpit.Widget.State;
using static FgwtCockpit.Widget.Drawing.ValueText;

namespace FgwtCockpit.Widget.Drawing;

/// <summary>The ready-made instruments of the website, drawn into the room below a cell's label.</summary>
internal sealed class Instruments
{
    private const float LabelSize = 15;

    private const float ValueSize = 20;

    private const float BarHeight = 11;

    private readonly Canvas _canvas;

    private readonly Dictionary<string, Action<DeckState, RectangleF>> _byName;

    public Instruments(Canvas canvas)
    {
        _canvas = canvas;
        _byName = new(StringComparer.Ordinal)
        {
            ["flight"] = Flight,
            ["reserves"] = Reserves,
            ["vitalRings"] = VitalRings,
            ["vitals"] = Vitals,
            ["vehicle"] = Vehicle,
            ["environment"] = Air,
            ["shields"] = Shields,
            ["contract"] = Contract,
            ["warnings"] = Warnings,
            ["location"] = (state, area) => _canvas.Text(Of(state, "location"), area, 22, isBold: true, Palette.Foreground),
            ["clock"] = (_, area) => _canvas.Text(Time(DateTime.Now), area, 38, isBold: true, Palette.Foreground),
        };
    }

    /// <summary>Draws an instrument; one without a source says so (the body's injuries come from the website's live view).</summary>
    public void Draw(string? name, DeckState state, RectangleF area)
    {
        if (name is not null && _byName.TryGetValue(name, out var draw))
            draw(state, area);
        else
            _canvas.Text("Keine Daten", area, 19, isBold: false, Palette.Muted);
    }

    private static RectangleF Part(RectangleF area, float from, float to) =>
        new(area.Left, area.Top + (area.Height * from), area.Width, area.Height * (to - from));

    private void Flight(DeckState state, RectangleF area)
    {
        _canvas.Text(Number(state, "speed") + " m/s", Part(area, 0, 0.42f), 60, isBold: true, Palette.Foreground);
        Rows(Part(area, 0.42f, 1), ("Höhe", Number(state, "altitude", " m")), ("Radarhöhe", Number(state, "radarAltitude", " m")), ("Kurs", Number(state, "heading", "°")));
    }

    private void Vehicle(DeckState state, RectangleF area)
    {
        _canvas.Text(Of(state, "ship"), Part(area, 0, 0.3f), 22, isBold: true, Palette.Foreground);
        Rows(
            Part(area, 0.3f, 1),
            ("Tempo", Number(state, "speed", " m/s")),
            ("Fahrwerk", Of(state, "gear")),
            ("Wasserstoff", Number(state, "hydrogenFuel", " %")),
            ("Quantum", Number(state, "quantumFuel", " %")));
    }

    private void Air(DeckState state, RectangleF area)
    {
        var (text, color) = state.Value("telemetry.breathable") switch
        {
            true => ("Atembar", Palette.Green),
            false => ("Keine Atemluft", Palette.Red),
            _ => (None, Palette.Foreground),
        };
        _canvas.Text(text, Part(area, 0, 0.4f), 24, isBold: true, color);
        Rows(Part(area, 0.4f, 1), ("Temperatur", Number(state, "outsideTemperature", " °C", 1)), ("Schwerkraft", Number(state, "gravity", " g", 2)));
    }

    private void Warnings(DeckState state, RectangleF area)
    {
        string? warnings = state.Value("telemetry.warnings") as string;
        bool isQuiet = string.IsNullOrEmpty(warnings);
        _canvas.Text(isQuiet ? None : warnings, area, 22, isBold: true, isQuiet ? Palette.Foreground : Palette.Red);
    }

    private void Vitals(DeckState state, RectangleF area)
    {
        (string Name, string Value)[] columns = [("Gesundheit", Number(state, "health", " %")), ("Sauerstoff", Number(state, "oxygen", " %")), ("Puls", Number(state, "heartRate"))];
        float width = area.Width / columns.Length;

        for (int i = 0; i < columns.Length; i++)
        {
            var column = new RectangleF(area.Left + (i * width), area.Top, width, area.Height);
            _canvas.Text(columns[i].Value, Part(column, 0, 0.6f), 28, isBold: true, Palette.Foreground);
            _canvas.Text(columns[i].Name, Part(column, 0.6f, 0.95f), LabelSize, isBold: true, Palette.Muted);
        }
    }

    private void Reserves(DeckState state, RectangleF area)
    {
        (string Field, string Name)[] bars = [("hydrogenFuel", "Wasserstoff"), ("quantumFuel", "Quantum"), ("boost", "Boost")];

        for (int i = 0; i < bars.Length; i++)
        {
            float middle = area.Top + (area.Height / bars.Length * (i + 0.5f));
            Gauge(state, bars[i].Field, bars[i].Name, new RectangleF(area.Left, middle + 4, area.Width, BarHeight), low: 20);
        }
    }

    private void Shields(DeckState state, RectangleF area)
    {
        double? shields = NumberOf(state, "shields");
        float size = Math.Min(area.Width, area.Height - _canvas.Scaled(24) - 20);
        var ring = new RectangleF(area.Left + ((area.Width - size) / 2) + 4, area.Top + 4, size - 8, size - 8);
        _canvas.Ring(shields < 25 ? Palette.Red : Palette.Blue, ring, 9, shields);
        _canvas.Text(
            shields is null ? Catalog.T("noShields") : Number(state, "shields", " %"), RectangleF.Inflate(ring, -12, -12), shields is null ? 16 : 34, isBold: true, Palette.Foreground);
        Gauge(state, "hull", Catalog.T("hull"), new RectangleF(area.Left, area.Bottom - BarHeight - 1, area.Width, BarHeight), low: 30);
    }

    /// <summary>A bar with its name and percentage above it, red when it is low.</summary>
    private void Gauge(DeckState state, string field, string name, RectangleF bar, double low)
    {
        double? value = NumberOf(state, field);
        float height = _canvas.Scaled(24);
        var above = new RectangleF(bar.Left, bar.Top - height - 4, bar.Width, height);
        _canvas.Text(name, new RectangleF(above.Left, above.Top, above.Width * 0.6f, height), LabelSize, isBold: true, Palette.Muted, StringAlignment.Near);
        _canvas.Text(
            Number(state, field, " %"), new RectangleF(above.Left + (above.Width * 0.6f), above.Top, above.Width * 0.4f, height), ValueSize, isBold: true, Palette.Foreground, StringAlignment.Far);
        _canvas.Bar(value < low ? Palette.Red : Palette.Blue, bar, value);
    }

    private void VitalRings(DeckState state, RectangleF area)
    {
        (string Field, string Name)[] rings = [("health", "Gesundheit"), ("oxygen", "Sauerstoff"), ("hunger", "Hunger"), ("thirst", "Durst")];
        float width = area.Width / (rings.Length + 1), label = _canvas.Scaled(20);
        float size = Math.Min(width - 14, area.Height - label - 10), top = area.Top + ((area.Height - size - label - 6) / 2);

        for (int i = 0; i < rings.Length; i++)
        {
            float x = area.Left + (i * width);
            var ring = new RectangleF(x + ((width - size) / 2), top, size, size);
            _canvas.Ring(Palette.Blue, ring, 7, NumberOf(state, rings[i].Field));
            _canvas.Text(Number(state, rings[i].Field, " %"), RectangleF.Inflate(ring, -8, -8), ValueSize, isBold: true, Palette.Foreground);
            _canvas.Text(rings[i].Name, new RectangleF(x, ring.Bottom + 6, width, label), 14, isBold: true, Palette.Muted);
        }

        float pulse = area.Left + (rings.Length * width), number = _canvas.Scaled(32);
        _canvas.Icon("HeartPulse", new RectangleF(pulse + (width / 2) - 15, top + 2, 30, 30), Palette.Red);
        _canvas.Text(Number(state, "heartRate"), new RectangleF(pulse, top + 34, width, number), 28, isBold: true, Palette.Foreground);
        _canvas.Text("BPM", new RectangleF(pulse, top + 34 + number, width, _canvas.Scaled(18)), 14, isBold: true, Palette.Muted);
    }

    private void Contract(DeckState state, RectangleF area)
    {
        if (state.Value("telemetry.contractTitle") is not string title)
        {
            _canvas.Paragraph(Catalog.T("noContract"), area, 19, isBold: false, Palette.Muted);
            return;
        }

        string progress = NumberOf(state, "contractTotal") > 0 ? $" ({Number(state, "contractCompleted")}/{Number(state, "contractTotal")})" : "";
        _canvas.Paragraph(title, Part(area, 0, 0.36f), ValueSize, isBold: true, Palette.Foreground);
        _canvas.Text(Of(state, "contractGiver"), Part(area, 0.36f, 0.52f), LabelSize, isBold: true, Palette.Muted, StringAlignment.Near);
        _canvas.Paragraph(Of(state, "contractObjective") + progress, Part(area, 0.54f, 1), 17, isBold: false, Palette.Foreground);
    }

    private void Rows(RectangleF area, params (string Name, string Value)[] rows)
    {
        for (int i = 0; i < rows.Length; i++)
        {
            var row = Part(area, i / (float)rows.Length, (i + 1) / (float)rows.Length);
            _canvas.Fill(Palette.Track, new RectangleF(row.Left, row.Top, row.Width, 1));
            _canvas.Text(rows[i].Name, new RectangleF(row.Left, row.Top, row.Width * 0.54f, row.Height), LabelSize, isBold: true, Palette.Muted, StringAlignment.Near);
            _canvas.Text(
                rows[i].Value, new RectangleF(row.Left + (row.Width * 0.54f), row.Top, row.Width * 0.46f, row.Height), ValueSize, isBold: true, Palette.Foreground, StringAlignment.Far);
        }
    }
}
