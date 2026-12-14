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
}
