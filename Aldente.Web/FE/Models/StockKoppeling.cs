namespace Aldente.Web.Models;

/// Hoe een offerteregel aan een meubel uit de stockdatabank gekoppeld wordt (zie GroupEditDialog): los van de
/// dialoog zelf, zodat het zonder browser te testen is.
public static class StockKoppeling
{
    /// Het stockmeubel (van het merk van de regel) waarvan de naam exact de omschrijving is, als dat meubel iets
    /// over te nemen heeft (een aankoopprijs of een marge).
    public static CatalogItem? Zoek(IReadOnlyList<CatalogItem> meubelsVanHetMerk, QuoteLine line) =>
        meubelsVanHetMerk.FirstOrDefault(i =>
            i.Name.Equals(line.Description?.Trim() ?? "", StringComparison.OrdinalIgnoreCase)
            && (i.Price is not null || i.Margin is not null));

    /// Neemt prijs/marge/afmetingen van het stockmeubel over op de regel. Een (legacy) meubel zonder aankoopprijs
    /// overschrijft de prijs niet (bevinding 13 van de audit van 2026-12-18).
    public static void NeemOver(CatalogItem meubel, QuoteLine line)
    {
        if (meubel.Price is not null)
        {
            line.UnitPrice = meubel.Price;
        }

        line.Margin = meubel.Margin;
        line.MarginKind = meubel.MarginKind;
        line.Dim = QuoteHerstel.VolledigeAfmeting(meubel.Dim);
        line.DimUnit = meubel.DimUnit;
    }

    /// Het prijsveld ligt enkel vast als de regel ook echt de stockprijs heeft. Voorheen lag het al vast zodra
    /// merk+omschrijving een stockmeubel aanduidden, ook als de prijs op de regel (nog) een andere was - bv. na
    /// het wijzigen van het merk, of bij een meubel dat pas later aan de stock toegevoegd werd: dan zat de regel
    /// vast op een prijs die niet uit de stock kwam (bevinding L7 van de audit van 2026-12-19).
    public static bool PrijsLigtVast(CatalogItem? meubel, QuoteLine line) =>
        meubel?.Price is decimal stockPrijs && line.UnitPrice == stockPrijs;
}
