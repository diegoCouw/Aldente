namespace Aldente.Web.Models;

/// Extra regel onderaan de offerte (bv. levering, of een korting als negatief bedrag).
public class QuoteExtraLine
{
    public string Label { get; set; } = "";

    /// Negatief = korting.
    public decimal Amount { get; set; }

    /// Btw-percentage van deze regel - zelf in te vullen, net als bij een dienst (zie ServiceLine.VatPercent).
    public decimal? VatPercent { get; set; }
}
