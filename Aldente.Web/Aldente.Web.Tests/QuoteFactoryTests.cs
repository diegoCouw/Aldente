using Aldente.Web.Models;

namespace Aldente.Web.Tests;

public class QuoteFactoryTests
{
    [Fact]
    public void SampleQuote_heeft_het_verwachte_offertenummer_en_totaal()
    {
        var quote = QuoteFactory.SampleQuote();

        Assert.Equal("20240729_KimDannyDeVogel", quote.Number);

        var totals = QuoteCalculations.ComputeTotals(quote);
        Assert.Equal(14624m, totals.TotalExclVat);
        Assert.Equal(12756m, totals.NetExclVat);
    }

    [Fact]
    public void EmptyQuote_heeft_de_standaard_extra_regel_en_voorwaarden_al_ingevuld()
    {
        var quote = QuoteFactory.EmptyQuote();

        Assert.Equal("Dilbeek", quote.Place);
        Assert.Single(quote.ExtraLines);
        Assert.Equal("Opmeting, tekening, levering en plaatsing", quote.ExtraLines[0].Label);
        Assert.Empty(quote.Groups);
    }

    [Fact]
    public void NewLine_heeft_aantal_1_en_drie_lege_afmetingsvelden()
    {
        var line = QuoteFactory.NewLine();

        Assert.Equal(1, line.Qty);
        Assert.Equal(3, line.Dim.Length);
        Assert.All(line.Dim, v => Assert.Null(v));
    }
}
