using Aldente.Web.Models;

namespace Aldente.Web.Tests;

public class QuoteCalculationsTests
{
    [Theory]
    [InlineData("2024-07-29", "Kim & Danny De vogel", "20240729_KimDannyDeVogel")]
    [InlineData("2024-01-05", "Jean-Pierre Vandël", "20240105_JeanPierreVandel")]
    public void BuildQuoteNumber_geeft_datum_en_naam_in_camelcase(string isoDate, string customerName, string expected)
    {
        Assert.Equal(expected, QuoteCalculations.BuildQuoteNumber(isoDate, customerName));
    }

    [Theory]
    [InlineData("0487878727", "04 87/87 87 27")]
    [InlineData("04878787", "04 87/87 87")]
    [InlineData("0487", "04 87")]
    [InlineData("04", "04")]
    [InlineData("", "")]
    [InlineData("048 787 87 27 extra cijfers genegeerd 999", "04 87/87 87 27")]
    public void FormatPhone_bouwt_het_nummer_op_tijdens_het_typen(string raw, string expected)
    {
        Assert.Equal(expected, QuoteCalculations.FormatPhone(raw));
    }

    [Fact]
    public void FormatDimensions_toont_enkel_ingevulde_velden_met_x_ertussen()
    {
        var line = QuoteFactory.NewLine();
        line.Dim = [12, 7, 8];

        Assert.Equal("12 cm x 7 cm x 8 cm", QuoteCalculations.FormatDimensions(line));
    }

    [Fact]
    public void FormatDimensions_laat_lege_velden_weg_en_gebruikt_komma_als_decimaalteken()
    {
        var line = QuoteFactory.NewLine();
        line.Dim = [174, 28.5m, null];

        Assert.Equal("174 cm x 28,5 cm", QuoteCalculations.FormatDimensions(line));
    }

    [Fact]
    public void FormatDimensions_gebruikt_de_gekozen_eenheid()
    {
        var line = QuoteFactory.NewLine();
        line.Dim = [295, null, null];
        line.DimUnit = DimUnit.Mm;

        Assert.Equal("295 mm", QuoteCalculations.FormatDimensions(line));
    }

    [Fact]
    public void ComputeTotals_telt_regels_en_extra_regels_samen()
    {
        var quote = QuoteFactory.EmptyQuote();
        quote.Groups =
        [
            new QuoteGroup
            {
                Name = "Tafel",
                Lines =
                [
                    new QuoteLine { Qty = 1, UnitPrice = 3669 },
                    new QuoteLine { Qty = 2, UnitPrice = 168 },
                ],
            },
        ];
        quote.ExtraLines = [new QuoteExtraLine { Label = "Levering", Amount = 100 }, new QuoteExtraLine { Label = "Korting", Amount = -50 }];

        var totals = QuoteCalculations.ComputeTotals(quote);

        Assert.Equal(4005m, totals.TotalExclVat);
        Assert.Equal(4055m, totals.NetExclVat);
    }

    [Fact]
    public void LineTotal_is_nul_zolang_er_geen_prijs_is()
    {
        var line = new QuoteLine { Qty = 3, UnitPrice = null };

        Assert.Equal(0m, QuoteCalculations.LineTotal(line));
    }

    [Fact]
    public void DiscountedUnitPrice_zonder_korting_is_de_gewone_prijs()
    {
        var line = new QuoteLine { UnitPrice = 100 };

        Assert.Equal(100m, QuoteCalculations.DiscountedUnitPrice(line));
    }

    [Fact]
    public void DiscountedUnitPrice_percentage_trekt_het_percentage_af()
    {
        var line = new QuoteLine { UnitPrice = 200, Discount = 10, DiscountKind = PercentOrAmount.Percentage };

        Assert.Equal(180m, QuoteCalculations.DiscountedUnitPrice(line));
    }

    [Fact]
    public void DiscountedUnitPrice_vast_bedrag_trekt_het_bedrag_af()
    {
        var line = new QuoteLine { UnitPrice = 200, Discount = 30, DiscountKind = PercentOrAmount.Amount };

        Assert.Equal(170m, QuoteCalculations.DiscountedUnitPrice(line));
    }

    [Fact]
    public void DiscountedUnitPrice_gaat_nooit_onder_nul()
    {
        var line = new QuoteLine { UnitPrice = 50, Discount = 1000, DiscountKind = PercentOrAmount.Amount };

        Assert.Equal(0m, QuoteCalculations.DiscountedUnitPrice(line));
    }

    [Fact]
    public void LineTotal_houdt_rekening_met_de_korting_per_stuk()
    {
        var line = new QuoteLine { Qty = 3, UnitPrice = 100, Discount = 10, DiscountKind = PercentOrAmount.Percentage };

        Assert.Equal(270m, QuoteCalculations.LineTotal(line));
    }

    [Fact]
    public void CostPrice_is_null_zonder_verkoopprijs()
    {
        var line = new QuoteLine { UnitPrice = null, Margin = 10 };

        Assert.Null(QuoteCalculations.CostPrice(line));
    }

    [Fact]
    public void CostPrice_is_de_verkoopprijs_zolang_er_geen_marge_is()
    {
        var line = new QuoteLine { UnitPrice = 150 };

        Assert.Equal(150m, QuoteCalculations.CostPrice(line));
    }

    [Fact]
    public void CostPrice_percentage_trekt_de_marge_af_van_de_verkoopprijs()
    {
        var line = new QuoteLine { UnitPrice = 200, Margin = 25, MarginKind = PercentOrAmount.Percentage };

        Assert.Equal(150m, QuoteCalculations.CostPrice(line));
    }

    [Fact]
    public void CostPrice_vast_bedrag_trekt_de_marge_af_van_de_verkoopprijs()
    {
        var line = new QuoteLine { UnitPrice = 200, Margin = 60, MarginKind = PercentOrAmount.Amount };

        Assert.Equal(140m, QuoteCalculations.CostPrice(line));
    }

    [Fact]
    public void PriceInclVat_is_null_zonder_verkoopprijs()
    {
        var line = new QuoteLine { UnitPrice = null, VatPercent = 21 };

        Assert.Null(QuoteCalculations.PriceInclVat(line));
    }

    [Fact]
    public void PriceInclVat_is_de_verkoopprijs_zolang_er_geen_btw_percentage_is()
    {
        var line = new QuoteLine { UnitPrice = 100 };

        Assert.Equal(100m, QuoteCalculations.PriceInclVat(line));
    }

    [Fact]
    public void PriceInclVat_telt_het_btw_percentage_op_bij_de_verkoopprijs()
    {
        var line = new QuoteLine { UnitPrice = 100, VatPercent = 21 };

        Assert.Equal(121m, QuoteCalculations.PriceInclVat(line));
    }
}
