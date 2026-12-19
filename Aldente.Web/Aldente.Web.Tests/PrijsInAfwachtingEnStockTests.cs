using Aldente.Web.Models;

namespace Aldente.Web.Tests;

/// Bevindingen M8 en L7 van de audit van 2026-12-19.
public class PrijsInAfwachtingEnStockTests
{
    // ---- M8: "In afwachting" met een al ingevulde prijs ----

    [Fact]
    public void Een_regel_in_afwachting_telt_niet_mee_ook_als_er_al_een_prijs_ingevuld_was()
    {
        var line = new QuoteLine { Qty = 2, UnitPrice = 500, Margin = 20, IsPricePending = true, VatPercent = 21 };

        Assert.False(QuoteCalculations.HasPrice(line));
        Assert.Equal(0m, QuoteCalculations.LineTotal(line));
        Assert.Equal(0m, QuoteCalculations.LineTotalInclVat(line));
        Assert.Null(QuoteCalculations.PriceInclVat(line));
        Assert.Equal(0m, QuoteCalculations.RealizedMarginTotal(line));
        Assert.Null(QuoteCalculations.MarginLabel(line, n => n.ToString()));
        Assert.False(QuoteCalculations.HasDiscount(new QuoteLine { UnitPrice = 500, Discount = 10, IsPricePending = true }));
    }

    [Fact]
    public void Het_totaal_slaat_een_regel_in_afwachting_over()
    {
        var quote = new Quote
        {
            Groups = [new QuoteGroup { Name = "T", Lines = [
                new QuoteLine { Qty = 1, UnitPrice = 100 },
                new QuoteLine { Qty = 1, UnitPrice = 999, IsPricePending = true },
            ] }],
        };

        Assert.Equal(100m, QuoteCalculations.ComputeTotals(quote).TotalExclVat);
    }

    [Fact]
    public void De_ingevulde_prijs_blijft_bewaard_en_telt_weer_mee_zodra_het_vinkje_uitgaat()
    {
        var line = new QuoteLine { Qty = 1, UnitPrice = 500, IsPricePending = true };

        line.IsPricePending = false;

        Assert.Equal(500m, line.UnitPrice);
        Assert.Equal(500m, QuoteCalculations.LineTotal(line));
    }

    // ---- L7: vastgezette prijs uit de stockdatabank ----

    private static readonly CatalogItem Como = new() { Name = "Como", Price = 1200, Margin = 30, Dim = [200, 90, null] };

    [Fact]
    public void Zoek_vindt_het_stockmeubel_op_naam_ongeacht_hoofdletters()
    {
        Assert.Same(Como, StockKoppeling.Zoek([Como], new QuoteLine { Description = "como" }));
        Assert.Null(StockKoppeling.Zoek([Como], new QuoteLine { Description = "Comodo" }));
    }

    [Fact]
    public void NeemOver_zet_prijs_marge_en_afmetingen_van_de_stock_op_de_regel()
    {
        var line = new QuoteLine { Description = "Como", UnitPrice = 50 };

        StockKoppeling.NeemOver(Como, line);

        Assert.Equal(1200m, line.UnitPrice);
        Assert.Equal(30m, line.Margin);
        Assert.Equal([200m, 90m, null], line.Dim);
        Assert.NotSame(Como.Dim, line.Dim); // een kopie, geen gedeelde verwijzing naar de stock
    }

    [Fact]
    public void De_prijs_ligt_enkel_vast_als_de_regel_ook_echt_de_stockprijs_heeft()
    {
        Assert.True(StockKoppeling.PrijsLigtVast(Como, new QuoteLine { UnitPrice = 1200 }));
        Assert.False(StockKoppeling.PrijsLigtVast(Como, new QuoteLine { UnitPrice = 999 })); // bv. merk achteraf gewijzigd
        Assert.False(StockKoppeling.PrijsLigtVast(new CatalogItem { Name = "Oud", Margin = 10 }, new QuoteLine())); // legacy: enkel marge
        Assert.False(StockKoppeling.PrijsLigtVast(null, new QuoteLine { UnitPrice = 1200 }));
    }

    [Fact]
    public void Een_legacy_stockmeubel_zonder_prijs_overschrijft_de_prijs_op_de_regel_niet()
    {
        var line = new QuoteLine { UnitPrice = 75 };

        StockKoppeling.NeemOver(new CatalogItem { Name = "Oud", Margin = 10 }, line);

        Assert.Equal(75m, line.UnitPrice);
        Assert.Equal(10m, line.Margin);
    }
}
