namespace Aldente.Web.Models;

/// Marges en kalibratie voor het afdrukken (mm), en de voorkeur voor afdrukmodus/achterzijde waarmee een
/// nieuwe offerte start. De standaardwaarden passen bij Aldente's voorgedrukt papier.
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
    public bool ShowBack { get; set; }
}
