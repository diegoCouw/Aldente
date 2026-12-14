namespace Aldente.Web.Models;

/// Extra regel onderaan de offerte (bv. levering, of een korting als negatief bedrag).
public class QuoteExtraLine
{
    public string Label { get; set; } = "";

    /// Negatief = korting.
    public decimal Amount { get; set; }
}
