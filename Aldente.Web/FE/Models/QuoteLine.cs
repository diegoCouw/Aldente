namespace Aldente.Web.Models;

/// Een regel binnen een groep: aantal, merk, meubel/omschrijving, afmeting (optioneel),
/// afwerking (optioneel), details/opmerkingen (optioneel), prijs per stuk, tekst onder de prijs (optioneel).
public class QuoteLine
{
    public int Qty { get; set; } = 1;

    /// Merk, bv. "Rimadesio". Staat op de regel, niet op de groep.
    public string? Brand { get; set; }

    /// Merkloos: dit object heeft geen merk (bv. zelf gemaakt/onbekend) - maakt <see cref="Brand"/> niet
    /// verplicht voor deze regel bij de controle vóór afdrukken/PDF.
    public bool IsBrandless { get; set; }

    /// Meubel/model, bv. "Catifa 46".
    public string Description { get; set; } = "";

    /// Tot 3 maten in dezelfde eenheid; lege velden tellen niet mee.
    public decimal?[] Dim { get; set; } = new decimal?[3];

    public DimUnit DimUnit { get; set; } = DimUnit.Cm;

    /// Afwerking (optioneel), bv. "wit gelakt staal" - verschijnt als "afwerking: ...".
    public string? Finish { get; set; }

    /// Vrije opmerkingen onder de omschrijving, één per regel.
    public string? Details { get; set; }

    /// Kostprijs per stuk, excl. btw. null = nog geen prijs. De verkoopprijs (wat de klant ziet/betaalt) wordt
    /// hieruit berekend: kostprijs + marge, zie <see cref="QuoteCalculations.SalePriceExclVat"/>.
    public decimal? UnitPrice { get; set; }

    /// In afwachting: de prijs is nog niet gekend (bv. nog op te vragen bij de leverancier) - maakt
    /// <see cref="UnitPrice"/> niet verplicht voor deze regel bij de controle vóór afdrukken/PDF, en toont
    /// "in afwachting" op de offerte i.p.v. een prijs (tenzij <see cref="PriceNote"/> al iets anders zegt).
    public bool IsPricePending { get; set; }

    /// Vrije tekst die onder de prijs komt, bv. "levertijd 6 weken".
    public string? PriceNote { get; set; }

    /// Korting per stuk (optioneel), toegepast op de verkoopprijs excl. btw: telt mee in de echte prijs/het
    /// totaal van de offerte en wordt zichtbaar afgedrukt (doorgestreepte oude prijs + nieuwe prijs).
    public decimal? Discount { get; set; }

    public PercentOrAmount DiscountKind { get; set; } = PercentOrAmount.Percentage;

    /// Enkel voor intern gebruik (het percentage zelf wordt nooit afgedrukt): btw-percentage, voor de prijs
    /// incl. btw die enkel aan de gebruiker getoond wordt (nooit op de offerte/pdf).
    public decimal? VatPercent { get; set; }

    /// Enkel voor intern gebruik (het percentage/bedrag zelf wordt nooit afgedrukt): marge bovenop de
    /// kostprijs, waaruit de verkoopprijs excl. btw berekend wordt (zie
    /// <see cref="QuoteCalculations.SalePriceExclVat"/>) - die verkoopprijs komt wel op de offerte.
    public decimal? Margin { get; set; }

    public PercentOrAmount MarginKind { get; set; } = PercentOrAmount.Percentage;

    /// Variant: telt niet mee in het totaal van de offerte, maar wordt wel afgedrukt met een duidelijke
    /// "variant"-markering (bv. een alternatief dat de klant ter vergelijking ziet, niet betaalt).
    public bool IsVariant { get; set; }
}
