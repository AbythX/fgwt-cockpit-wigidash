using System.Drawing;
using FgwtCockpit.Widget.Catalogs;
using FgwtCockpit.Widget.Drawing;
using WigiDashWidgetFramework;
using WigiDashWidgetFramework.WidgetUtility;

namespace FgwtCockpit.Widget;

/// <summary>What WigiDash Manager loads: describes the widget and creates its instances.</summary>
public sealed class CockpitWidget : IWidgetObject
{
    /// <inheritdoc />
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1720:Identifier contains type name", Justification = "IWidgetObject names it so.")]
    public Guid Guid => new("05657287-E261-4365-9647-C1DFB4F12B67");

    /// <inheritdoc />
    public string Name => "FGWT Cockpit";

    /// <inheritdoc />
    public string Author => "FGWT";

    /// <inheritdoc />
    public string Website => "https://fgwt.pforge.de/";

    /// <inheritdoc />
    public string Description => Catalog.T("Mein Cockpit über die FGWT Companion App, ohne eigene Anmeldung.");

    /// <inheritdoc />
    public Version Version { get; } = typeof(CockpitWidget).Assembly.GetName().Version;

    /// <inheritdoc />
    public SdkVersion TargetSdk => WidgetUtility.CurrentSdkVersion;

    /// <inheritdoc />
    public List<WidgetSize> SupportedSizes => [new WidgetSize(5, 4)];

    /// <inheritdoc />
    public Bitmap PreviewImage => GetWidgetPreview(new WidgetSize(5, 4));

    /// <inheritdoc />
    public Bitmap WidgetThumbnail => GetWidgetPreview(new WidgetSize(5, 4));

    /// <inheritdoc />
    public IWidgetManager? WidgetManager { get; set; }

    /// <inheritdoc />
    public string? LastErrorMessage { get; set; }

    /// <inheritdoc />
    public Bitmap GetWidgetPreview(WidgetSize widgetSize) => DeckRenderer.Preview(widgetSize.ToSize());

    /// <inheritdoc />
    public IWidgetInstance CreateWidgetInstance(WidgetSize widgetSize, Guid instanceGuid) =>
        new CockpitInstance(this, widgetSize, instanceGuid);

    /// <inheritdoc />
    public bool RemoveWidgetInstance(Guid instanceGuid) => true;

    /// <inheritdoc />
    public WidgetError Load(string ResourcePath) => WidgetError.NO_ERROR;

    /// <inheritdoc />
    public WidgetError Unload() => WidgetError.NO_ERROR;
}
