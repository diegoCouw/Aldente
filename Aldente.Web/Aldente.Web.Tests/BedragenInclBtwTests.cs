using Aldente.Web.Models;

namespace Aldente.Web.Tests;

/// Bevindingen H3 en M1 van de audit van 2026-12-19: op een offerte incl. btw moeten de getoonde bedragen exact
/// optellen - eenheidsprijs × aantal = lijntotaal, en de som van de getoonde regels = het totaal.
public class BedragenInclBtwTests
{
    [Fact]
    public void Eenheidsprijs_incl_btw_maal_aantal_is_exact_het_lijntotaal_incl_btw()
    {
        // Het voorbeeld uit de audit: € 99,99 + 33% marge = € 132,99, incl. 21% btw € 160,92 - × 3 moet € 482,76 geven.
        var line = new QuoteLine { Qty = 3, UnitPrice = 99.99m, Margin = 33, VatPercent = 21 };

        Assert.Equal(160.92m, QuoteCalculations.PriceInclVat(line));
        Assert.Equal(482.76m, QuoteCalculations.LineTotalInclVat(line));
    }

    [Theory]
    [InlineData(6)]
    [InlineData(12)]
    [InlineData(21)]
    public void Elke_eenheidsprijs_incl_btw_staat_op_centen_en_klopt_met_het_lijntotaal(int btw)
    {
        for (var cent = 1; cent < 2000; cent += 7)
        {
            var line = new QuoteLine { Qty = 7, UnitPrice = cent / 100m + 13.37m, Margin = 17.5m, VatPercent = btw };
            var eenheid = QuoteCalculations.PriceInclVat(line)!.Value;

            Assert.Equal(Math.Round(eenheid, 2), eenheid);
            Assert.Equal(eenheid * 7, QuoteCalculations.LineTotalInclVat(line));
        }
    }

    [Fact]
    public void Een_dienst_incl_btw_staat_op_centen()
    {
        var dienst = new ServiceLine { PriceKind = ServicePriceKind.Hourly, Price = 45.55m, Hours = 1.25m, VatPercent = 21 };

        Assert.Equal(56.94m, QuoteCalculations.ServiceLineTotal(dienst)); // 56,9375 afgerond
        Assert.Equal(68.90m, QuoteCalculations.ServiceLineTotalInclVat(dienst)); // 56,94 × 1,21 = 68,8974
    }

    [Fact]
    public void Het_totaal_incl_btw_is_exact_de_som_van_de_getoonde_bedragen()
    {
        var quote = new Quote
        {
            Groups = [new QuoteGroup { Name = "T", Lines = [
                new QuoteLine { Qty = 3, UnitPrice = 99.99m, Margin = 33, VatPercent = 21 },
                new QuoteLine { Qty = 2, UnitPrice = 10.01m, VatPercent = 6 },
            ] }],
            Services = [new ServiceLine { Price = 33.33m, VatPercent = 21 }],
            ExtraLines = [new QuoteExtraLine { Label = "Korting", Amount = -12.34m, VatPercent = 21 }],
        };

        var totals = QuoteCalculations.ComputeTotals(quote);
        var getoondeRegels = quote.Groups[0].Lines.Sum(QuoteCalculations.LineTotalInclVat)
            + QuoteCalculations.ServiceLineTotalInclVat(quote.Services[0]);

        Assert.Equal(getoondeRegels, totals.TotalInclVat);
        Assert.Equal(getoondeRegels + QuoteCalculations.ExtraLineInclVat(quote.ExtraLines[0]), totals.NetInclVat);
        Assert.Equal(40.33m, QuoteCalculations.ServiceLineTotalInclVat(quote.Services[0]));
        Assert.Equal(-14.93m, QuoteCalculations.ExtraLineInclVat(quote.ExtraLines[0]));
    }

    [Fact]
    public void Een_vast_kortingsbedrag_incl_btw_is_het_verschil_tussen_oude_en_nieuwe_prijs_incl_btw()
    {
        var line = new QuoteLine { Qty = 3, UnitPrice = 100m, Discount = 9.99m, DiscountKind = PercentOrAmount.Amount, VatPercent = 21 };
        static string Money(decimal n) => n.ToString("0.00");

        var oud = QuoteCalculations.SalePriceInclVat(line)!.Value;   // 121,00
        var nieuw = QuoteCalculations.PriceInclVat(line)!.Value;     // 90,01 × 1,21 = 108,91
        Assert.Equal($"-{Money(oud - nieuw)}", QuoteCalculations.DiscountLabel(line, Money, inclVat: true));
        Assert.Equal($"-{Money((oud - nieuw) * 3)}", QuoteCalculations.DiscountLabel(line, Money, total: true, inclVat: true));
    }
}
