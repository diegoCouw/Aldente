namespace Aldente.Web.Models;

/// Eén meubel in de stockdatabank, bij een merk (zie <see cref="Services.CatalogStore"/>).
public class CatalogItem
{
    public string Name { get; set; } = "";

    /// Aankoopprijs per stuk, verplicht bij het aanmaken van het meubel. Kan nadien **niet meer gewijzigd**
    /// worden (zie <see cref="Services.CatalogStore.UpdateBrandItemAsync"/>) - om ongelukken te vermijden: voor
    /// een andere aankoopprijs moet het meubel helemaal opnieuw toegevoegd worden. null = nog niet ingevuld
    /// (enkel mogelijk bij meubels van vóór deze regel).
    public decimal? Price { get; set; }

    /// Marge bovenop de aankoopprijs (optioneel, percentage of vast bedrag): wordt samen met de prijs
    /// overgenomen op een offerteregel (zie <see cref="QuoteLine.Margin"/>) - blijft nadien gewoon aanpasbaar.
    public decimal? Margin { get; set; }

    public PercentOrAmount MarginKind { get; set; } = PercentOrAmount.Percentage;

    /// Standaardafmetingen (optioneel, tot 3 maten): worden net als de prijs overgenomen bij het kiezen.
    public decimal?[] Dim { get; set; } = new decimal?[3];

    public DimUnit DimUnit { get; set; } = DimUnit.Cm;
}
