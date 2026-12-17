namespace Aldente.Web.Models;

/// Marges en kalibratie voor het afdrukken (mm), en de voorkeur voor afdrukmodus/achterzijde-op-het-scherm
/// waarmee een nieuwe offerte start. De standaardwaarden passen bij Aldente's voorgedrukt papier.
/// <see cref="ShowBackOnScreen"/> is puur een scherm-gemak (zie QuotePreview): wat er effectief afgedrukt/als
/// PDF bewaard wordt, volgt altijd rechtstreeks uit <see cref="Mode"/>, nooit uit dit veld.
public class PrintSettingsData
{
    public double Top { get; set; } = 55;
    public double Bottom { get; set; } = 25;
    public double Side { get; set; } = 20;
    public double FrontX { get; set; }
    public double FrontY { get; set; }
    public double BackX { get; set; }
    public double BackY { get; set; }
    public PrintMode Mode { get; set; } = PrintMode.Preprinted;
    public bool ShowBackOnScreen { get; set; } = true;

    /// Toont de offerte (scherm én afdruk/PDF) incl. btw i.p.v. excl. btw (roadmap-stap 18). In tegenstelling
    /// tot <see cref="ShowBackOnScreen"/> heeft dit dus wel degelijk invloed op wat er afgedrukt wordt.
    public bool ShowInclVat { get; set; }
}
