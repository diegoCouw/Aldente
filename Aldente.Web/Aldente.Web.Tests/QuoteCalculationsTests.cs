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

    [Theory]
    [InlineData("022345678", "02/234.56.78")] // Brussel (2-cijferige zone)
    [InlineData("096123456", "09/612.34.56")] // Gent (2-cijferige zone)
    [InlineData("043123456", "04/312.34.56")] // Luik (zone "04", vast: 3e cijfer 0-4)
    [InlineData("011234567", "011/23.45.67")] // Leuven (3-cijferige zone)
    [InlineData("016123456", "016/12.34.56")] // Leuven-variant (3-cijferige zone)
    [InlineData("0112", "011/2")] // tijdens het typen: zone nog niet volledig
    public void FormatPhone_herkent_een_vast_nummer_negen_cijfers(string raw, string expected)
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
    public void ComputeTotals_telt_variant_regels_niet_mee()
    {
        var quote = QuoteFactory.EmptyQuote();
        quote.Groups =
        [
            new QuoteGroup
            {
                Name = "Tafel",
                Lines =
                [
                    new QuoteLine { Qty = 1, UnitPrice = 100 },
                    new QuoteLine { Qty = 1, UnitPrice = 500, IsVariant = true },
                ],
            },
        ];
        quote.ExtraLines = [];

        var totals = QuoteCalculations.ComputeTotals(quote);

        Assert.Equal(100m, totals.TotalExclVat);
    }

    [Fact]
    public void ComputeTotals_telt_diensten_mee()
    {
        var quote = QuoteFactory.EmptyQuote();
        quote.Groups = [];
        quote.ExtraLines = [];
        quote.Services =
        [
            new ServiceLine { Description = "Opmeting", PriceKind = ServicePriceKind.Flat, Price = 75 },
            new ServiceLine { Description = "Plaatsing", PriceKind = ServicePriceKind.Hourly, Price = 40, Hours = 3 },
        ];

        var totals = QuoteCalculations.ComputeTotals(quote);

        Assert.Equal(195m, totals.TotalExclVat);
    }

    [Fact]
    public void ServiceLineTotal_vast_bedrag_is_gewoon_de_prijs()
    {
        var service = new ServiceLine { PriceKind = ServicePriceKind.Flat, Price = 75 };

        Assert.Equal(75m, QuoteCalculations.ServiceLineTotal(service));
    }

    [Fact]
    public void ServiceLineTotal_per_uur_vermenigvuldigt_prijs_met_aantal_uur()
    {
        var service = new ServiceLine { PriceKind = ServicePriceKind.Hourly, Price = 40, Hours = 3 };

        Assert.Equal(120m, QuoteCalculations.ServiceLineTotal(service));
    }

    [Fact]
    public void ServiceLineTotal_is_nul_zonder_prijs_of_uren()
    {
        var service = new ServiceLine { PriceKind = ServicePriceKind.Hourly };

        Assert.Equal(0m, QuoteCalculations.ServiceLineTotal(service));
    }

    [Fact]
    public void LineTotal_is_nul_zolang_er_geen_prijs_is()
    {
        var line = new QuoteLine { Qty = 3, UnitPrice = null };

        Assert.Equal(0m, QuoteCalculations.LineTotal(line));
    }

    [Fact]
    public void SalePriceExclVat_is_null_zonder_kostprijs()
    {
        var line = new QuoteLine { UnitPrice = null, Margin = 10 };

        Assert.Null(QuoteCalculations.SalePriceExclVat(line));
    }

    [Fact]
    public void SalePriceExclVat_is_de_kostprijs_zolang_er_geen_marge_is()
    {
        var line = new QuoteLine { UnitPrice = 150 };

        Assert.Equal(150m, QuoteCalculations.SalePriceExclVat(line));
    }

    [Fact]
    public void SalePriceExclVat_telt_marge_percentage_op_bij_de_kostprijs()
    {
        var line = new QuoteLine { UnitPrice = 100, Margin = 25, MarginKind = PercentOrAmount.Percentage };

        Assert.Equal(125m, QuoteCalculations.SalePriceExclVat(line));
    }

    [Fact]
    public void SalePriceExclVat_telt_marge_als_vast_bedrag_op_bij_de_kostprijs()
    {
        var line = new QuoteLine { UnitPrice = 100, Margin = 40, MarginKind = PercentOrAmount.Amount };

        Assert.Equal(140m, QuoteCalculations.SalePriceExclVat(line));
    }

    [Fact]
    public void DiscountedUnitPrice_zonder_korting_is_de_verkoopprijs_excl_btw()
    {
        var line = new QuoteLine { UnitPrice = 100, Margin = 25, MarginKind = PercentOrAmount.Percentage };

        Assert.Equal(125m, QuoteCalculations.DiscountedUnitPrice(line));
    }

    [Fact]
    public void DiscountedUnitPrice_percentage_trekt_het_percentage_af_van_de_verkoopprijs()
    {
        // Kostprijs € 200, geen marge -> verkoopprijs excl. btw € 200, korting 10% -> € 180.
        var line = new QuoteLine { UnitPrice = 200, Discount = 10, DiscountKind = PercentOrAmount.Percentage };

        Assert.Equal(180m, QuoteCalculations.DiscountedUnitPrice(line));
    }

    [Fact]
    public void DiscountedUnitPrice_vast_bedrag_trekt_het_bedrag_af_van_de_verkoopprijs()
    {
        var line = new QuoteLine { UnitPrice = 200, Discount = 30, DiscountKind = PercentOrAmount.Amount };

        Assert.Equal(170m, QuoteCalculations.DiscountedUnitPrice(line));
    }

    /// Bevinding 10 van de audit van 2026-12-18: kostprijs €99,99 + marge 33% gaf onafgerond €132,9867; de
    /// offerte toonde €132,99, maar de totalen rekenden verder met het onafgeronde bedrag, waardoor
    /// "eenheidsprijs × aantal" niet klopte met het getoonde lijntotaal (€398,96 i.p.v. de verwachte €398,97).
    [Fact]
    public void DiscountedUnitPrice_rondt_af_op_centen_zodat_lijntotaal_klopt_met_eenheidsprijs_keer_aantal()
    {
        var line = new QuoteLine { UnitPrice = 99.99m, Margin = 33, MarginKind = PercentOrAmount.Percentage, Qty = 3 };

        var eenheidsprijs = QuoteCalculations.DiscountedUnitPrice(line);

        Assert.Equal(132.99m, eenheidsprijs);
        Assert.Equal(eenheidsprijs * line.Qty, QuoteCalculations.LineTotal(line));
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
    public void HasDiscount_is_false_zonder_prijs_of_zonder_korting()
    {
        Assert.False(QuoteCalculations.HasDiscount(new QuoteLine { UnitPrice = null, Discount = 10 }));
        Assert.False(QuoteCalculations.HasDiscount(new QuoteLine { UnitPrice = 100, Discount = null }));
        Assert.False(QuoteCalculations.HasDiscount(new QuoteLine { UnitPrice = 100, Discount = 0 }));
    }

    [Fact]
    public void HasDiscount_is_true_met_prijs_en_korting()
    {
        Assert.True(QuoteCalculations.HasDiscount(new QuoteLine { UnitPrice = 100, Discount = 10 }));
    }

    [Fact]
    public void PriceInclVat_is_null_zonder_kostprijs()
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
    public void PriceInclVat_telt_het_btw_percentage_op_bij_de_verkoopprijs_na_korting()
    {
        // Kostprijs € 100, marge 25% -> verkoopprijs € 125, korting 20% -> € 100, btw 21% -> € 121.
        var line = new QuoteLine
        {
            UnitPrice = 100,
            Margin = 25,
            MarginKind = PercentOrAmount.Percentage,
            Discount = 20,
            DiscountKind = PercentOrAmount.Percentage,
            VatPercent = 21,
        };

        Assert.Equal(121m, QuoteCalculations.PriceInclVat(line));
    }

    [Fact]
    public void VatAmount_is_het_verschil_tussen_incl_en_excl_btw()
    {
        var line = new QuoteLine { UnitPrice = 100, VatPercent = 21 };

        Assert.Equal(21m, QuoteCalculations.VatAmount(line));
    }

    [Fact]
    public void VatAmount_is_nul_zonder_kostprijs()
    {
        var line = new QuoteLine { UnitPrice = null, VatPercent = 21 };

        Assert.Equal(0m, QuoteCalculations.VatAmount(line));
    }

    [Fact]
    public void DiscountAmount_is_nul_zonder_korting()
    {
        var line = new QuoteLine { UnitPrice = 100 };

        Assert.Equal(0m, QuoteCalculations.DiscountAmount(line));
    }

    [Fact]
    public void DiscountAmount_is_het_verschil_tussen_verkoopprijs_en_prijs_na_korting()
    {
        var line = new QuoteLine { UnitPrice = 100, Discount = 10, DiscountKind = PercentOrAmount.Percentage };

        Assert.Equal(10m, QuoteCalculations.DiscountAmount(line));
    }

    [Fact]
    public void DiscountLabel_is_null_zonder_korting()
    {
        var line = new QuoteLine { UnitPrice = 100 };

        Assert.Null(QuoteCalculations.DiscountLabel(line, Money));
    }

    [Fact]
    public void DiscountLabel_toont_percentage_ongeacht_total()
    {
        var line = new QuoteLine { UnitPrice = 100, Qty = 3, Discount = 10, DiscountKind = PercentOrAmount.Percentage };

        Assert.Equal("-10%", QuoteCalculations.DiscountLabel(line, Money));
        Assert.Equal("-10%", QuoteCalculations.DiscountLabel(line, Money, total: true));
    }

    [Fact]
    public void DiscountLabel_vast_bedrag_telt_op_met_aantal_als_total()
    {
        var line = new QuoteLine { UnitPrice = 100, Qty = 3, Discount = 15, DiscountKind = PercentOrAmount.Amount };

        Assert.Equal("-€15", QuoteCalculations.DiscountLabel(line, Money));
        Assert.Equal("-€45", QuoteCalculations.DiscountLabel(line, Money, total: true));
    }

    [Fact]
    public void MarginLabel_is_null_zonder_marge()
    {
        var line = new QuoteLine { UnitPrice = 100 };

        Assert.Null(QuoteCalculations.MarginLabel(line, Money));
    }

    [Fact]
    public void MarginLabel_toont_percentage_of_bedrag()
    {
        var percentLine = new QuoteLine { UnitPrice = 100, Margin = 25, MarginKind = PercentOrAmount.Percentage };
        var amountLine = new QuoteLine { UnitPrice = 100, Margin = 40, MarginKind = PercentOrAmount.Amount };

        Assert.Equal("25%", QuoteCalculations.MarginLabel(percentLine, Money));
        Assert.Equal("€40", QuoteCalculations.MarginLabel(amountLine, Money));
    }

    [Fact]
    public void RealizedMarginPerUnit_is_nul_zonder_kostprijs()
    {
        var line = new QuoteLine { UnitPrice = null, Margin = 25 };

        Assert.Equal(0m, QuoteCalculations.RealizedMarginPerUnit(line));
    }

    [Fact]
    public void RealizedMarginPerUnit_is_verkoopprijs_na_korting_min_kostprijs()
    {
        // Kostprijs € 100, marge 25% -> verkoopprijs € 125, korting 20% -> € 100 -> marge wordt 0.
        var line = new QuoteLine
        {
            UnitPrice = 100,
            Margin = 25,
            MarginKind = PercentOrAmount.Percentage,
            Discount = 20,
            DiscountKind = PercentOrAmount.Percentage,
        };

        Assert.Equal(0m, QuoteCalculations.RealizedMarginPerUnit(line));
    }

    [Fact]
    public void RealizedMarginTotal_vermenigvuldigt_met_het_aantal_stuks()
    {
        var line = new QuoteLine { Qty = 3, UnitPrice = 100, Margin = 25, MarginKind = PercentOrAmount.Percentage };

        Assert.Equal(75m, QuoteCalculations.RealizedMarginTotal(line));
    }

    [Fact]
    public void SalePriceInclVat_is_null_zonder_kostprijs()
    {
        var line = new QuoteLine { UnitPrice = null, VatPercent = 21 };

        Assert.Null(QuoteCalculations.SalePriceInclVat(line));
    }

    [Fact]
    public void SalePriceInclVat_telt_het_btw_percentage_op_bij_de_verkoopprijs_voor_korting()
    {
        // Kostprijs € 100, marge 25% -> verkoopprijs € 125, btw 21% -> € 151,25.
        var line = new QuoteLine { UnitPrice = 100, Margin = 25, MarginKind = PercentOrAmount.Percentage, VatPercent = 21 };

        Assert.Equal(151.25m, QuoteCalculations.SalePriceInclVat(line));
    }

    [Fact]
    public void LineTotalInclVat_is_nul_zonder_kostprijs()
    {
        var line = new QuoteLine { Qty = 3, UnitPrice = null, VatPercent = 21 };

        Assert.Equal(0m, QuoteCalculations.LineTotalInclVat(line));
    }

    [Fact]
    public void LineTotalInclVat_telt_btw_op_en_vermenigvuldigt_met_het_aantal_stuks()
    {
        // Kostprijs € 100, geen marge/korting -> € 100 per stuk, btw 21% -> € 121, x 2 stuks -> € 242.
        var line = new QuoteLine { Qty = 2, UnitPrice = 100, VatPercent = 21 };

        Assert.Equal(242m, QuoteCalculations.LineTotalInclVat(line));
    }

    [Fact]
    public void ComputeTotals_incl_btw_gebruikt_het_btw_percentage_per_regel()
    {
        var quote = QuoteFactory.EmptyQuote();
        quote.Groups =
        [
            new QuoteGroup
            {
                Name = "Tafel",
                Lines =
                [
                    new QuoteLine { Qty = 1, UnitPrice = 100, VatPercent = 21 },
                    new QuoteLine { Qty = 1, UnitPrice = 100, VatPercent = 6 },
                ],
            },
        ];
        quote.ExtraLines = [];

        var totals = QuoteCalculations.ComputeTotals(quote);

        Assert.Equal(200m, totals.TotalExclVat);
        Assert.Equal(227m, totals.TotalInclVat);
    }

    [Fact]
    public void ComputeTotals_incl_btw_gebruikt_het_eigen_btw_percentage_van_diensten_en_extra_regels()
    {
        var quote = QuoteFactory.EmptyQuote();
        quote.Groups = [];
        // Sinds de audit van 2026-12-19 (L9) geen vast percentage van 21% meer: elk zijn eigen VatPercent.
        quote.Services = [new ServiceLine { PriceKind = ServicePriceKind.Flat, Price = 100, VatPercent = 6 }];
        quote.ExtraLines = [new QuoteExtraLine { Label = "Levering", Amount = 50, VatPercent = 21 }];

        var totals = QuoteCalculations.ComputeTotals(quote);

        Assert.Equal(106m, totals.TotalInclVat);
        Assert.Equal(166.5m, totals.NetInclVat);
    }

    private static string Money(decimal n) => $"€{n:0.##}";

    [Theory]
    [InlineData("0487878727", "04 87/87 87 27")]
    [InlineData("016123456", "016/12.34.56")]
    // Internationaal Belgisch formaat: moet naar hetzelfde nationale formaat omgezet worden, niet verminkt
    // (bevinding 4 van de audit van 2026-12-18 - voorheen werd de "+" weggegooid en op 10 cijfers afgekapt).
    [InlineData("+32 487 87 87 27", "04 87/87 87 27")]
    [InlineData("0032487878727", "04 87/87 87 27")]
    [InlineData("+32 16 12 34 56", "016/12.34.56")]
    public void FormatPhone_zet_belgische_internationale_formaten_om_naar_het_nationale_formaat(string raw, string expected)
    {
        Assert.Equal(expected, QuoteCalculations.FormatPhone(raw));
    }

    [Theory]
    [InlineData("+31 6 12345678", "+31612345678")]
    [InlineData("0031612345678", "+31612345678")]
    public void FormatPhone_herschikt_een_niet_belgisch_nummer_niet_naar_het_belgische_patroon(string raw, string expected)
    {
        Assert.Equal(expected, QuoteCalculations.FormatPhone(raw));
    }

    [Fact]
    public void FormatPhone_met_lege_of_null_invoer_geeft_lege_string()
    {
        Assert.Equal("", QuoteCalculations.FormatPhone(null));
        Assert.Equal("", QuoteCalculations.FormatPhone(""));
    }

    /// Bevinding 10 van de audit van 2026-12-18: FormatMoney toonde voorheen "€ 112,5" i.p.v. "€ 112,50"
    /// (afgekapte triling nul bij "#,0.##") - altijd exact 2 decimalen, nooit afgerond op een heel getal (zoals
    /// de vroegere "C0"-kopieën in enkele dialogen deden).
    [Theory]
    [InlineData(112.5, "€ 112,50")]
    [InlineData(132.99, "€ 132,99")]
    [InlineData(100, "€ 100,00")]
    [InlineData(-45.5, "- € 45,50")]
    public void FormatMoney_toont_altijd_exact_twee_decimalen(double bedrag, string verwacht)
    {
        Assert.Equal(verwacht, QuoteCalculations.FormatMoney((decimal)bedrag));
    }

    /// Bevinding M2 van de audit van 2026-12-19 (beslist met Diego): "Merkloos" komt nooit op de offerte.
    [Fact]
    public void LineTitle_toont_merk_en_model_maar_nooit_Merkloos()
    {
        Assert.Equal("Zeus - Tavolo", QuoteCalculations.LineTitle(new QuoteLine { Brand = "Zeus", Description = "Tavolo" }));
        Assert.Equal("Tafelblad", QuoteCalculations.LineTitle(new QuoteLine { Brand = "Merkloos", IsBrandless = true, Description = "Tafelblad" }));
        Assert.Equal("Tavolo", QuoteCalculations.LineTitle(new QuoteLine { Brand = "  ", Description = " Tavolo " }));
    }
}
