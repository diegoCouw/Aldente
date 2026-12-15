namespace Aldente.Web.Models;

/// Hoe een dienst geprijsd wordt: een vast bedrag, of een uurtarief x aantal uur.
public enum ServicePriceKind
{
    Flat,
    Hourly,
}
