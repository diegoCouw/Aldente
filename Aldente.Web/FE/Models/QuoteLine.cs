namespace Aldente.Web.Models;

/// Een regel binnen een groep: aantal, merk, meubel/omschrijving, afmeting (optioneel),
/// afwerking (optioneel), details/opmerkingen (optioneel), prijs per stuk, tekst onder de prijs (optioneel).
public class QuoteLine
{
    public int Qty { get; set; } = 1;

    /// Merk, bv. "Rimadesio". Staat op de regel, niet op de groep.
    public string? Brand { get; set; }

    /// Meubel/model, bv. "Catifa 46".
    public string Description { get; set; } = "";

    /// Tot 3 maten in dezelfde eenheid; lege velden tellen niet mee.
    public decimal?[] Dim { get; set; } = new decimal?[3];

    public DimUnit DimUnit { get; set; } = DimUnit.Cm;

    /// Afwerking (optioneel), bv. "wit gelakt staal" - verschijnt als "afwerking: ...".
    public string? Finish { get; set; }

    /// Vrije opmerkingen onder de omschrijving, één per regel.
    public string? Details { get; set; }

    /// Eenheidsprijs excl. btw. null = nog geen prijs.
    public decimal? UnitPrice { get; set; }

    /// Vrije tekst die onder de prijs komt, bv. "in afwachting".
    public string? PriceNote { get; set; }

    /// Korting per stuk (optioneel): telt mee in de echte prijs/het totaal van de offerte.
    public decimal? Discount { get; set; }

    public PercentOrAmount DiscountKind { get; set; } = PercentOrAmount.Percentage;

    /// Enkel voor intern gebruik (nooit afgedrukt): btw-percentage, voor de informatieve prijs incl. btw.
    public decimal? VatPercent { get; set; }

    /// Enkel voor intern gebruik (nooit afgedrukt): marge t.o.v. de verkoopprijs excl. btw, waaruit de
    /// kostprijs berekend wordt (zie <see cref="QuoteCalculations.CostPrice"/>).
    public decimal? Margin { get; set; }

    public PercentOrAmount MarginKind { get; set; } = PercentOrAmount.Percentage;

    /// Variant: telt niet mee in het totaal van de offerte, maar wordt wel afgedrukt met een duidelijke
    /// "variant"-markering (bv. een alternatief dat de klant ter vergelijking ziet, niet betaalt).
    public bool IsVariant { get; set; }
}
