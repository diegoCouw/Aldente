namespace Aldente.Web.Models;

/// Eén meubel in de stockdatabank, bij een merk (zie <see cref="Services.CatalogStore"/>).
public class CatalogItem
{
    public string Name { get; set; } = "";

    /// Categorie binnen het merk (optioneel), bv. "Zetels" of "Tafels".
    public string? Category { get; set; }

    /// Standaard kostprijs per stuk (optioneel): wordt bij het kiezen van dit meubel op een offerteregel
    /// overgenomen in <see cref="QuoteLine.UnitPrice"/> (blijft nadien gewoon aanpasbaar op die regel).
    public decimal? Price { get; set; }

    /// Standaardafmetingen (optioneel, tot 3 maten): worden net als de prijs overgenomen bij het kiezen.
    public decimal?[] Dim { get; set; } = new decimal?[3];

    public DimUnit DimUnit { get; set; } = DimUnit.Cm;
}
