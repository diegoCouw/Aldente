namespace Aldente.Web.Models;

/// Een dienst (los van de meubel-groepen, bv. "opmeting" of "plaatsing"): omschrijving + optioneel een vast
/// bedrag of een uurtarief x aantal uur. Telt mee in het totaal van de offerte, net als de meubel-groepen.
public class ServiceLine
{
    public string Description { get; set; } = "";

    public ServicePriceKind PriceKind { get; set; } = ServicePriceKind.Flat;

    /// Vast bedrag, of het uurtarief als <see cref="PriceKind"/> Hourly is. null = nog geen prijs.
    public decimal? Price { get; set; }

    /// Aantal uur, enkel relevant als <see cref="PriceKind"/> Hourly is.
    public decimal? Hours { get; set; }
}
