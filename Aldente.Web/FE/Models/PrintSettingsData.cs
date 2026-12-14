namespace Aldente.Web.Models;

/// Marges en kalibratie voor het afdrukken (mm). De standaardwaarden passen bij Aldente's voorgedrukt papier.
public class PrintSettingsData
{
    public double Top { get; set; } = 55;
    public double Bottom { get; set; } = 25;
    public double Side { get; set; } = 20;
    public double FrontX { get; set; }
    public double FrontY { get; set; }
    public double BackX { get; set; }
    public double BackY { get; set; }
}
