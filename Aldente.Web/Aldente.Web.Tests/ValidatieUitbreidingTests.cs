using Aldente.Web.Models;

namespace Aldente.Web.Tests;

/// Bevinding M11 van de audit van 2026-12-19, beslist met Diego: de controle vóór afdrukken blokkeert ook een
/// dienst zonder omschrijving, een uurtarief zonder uren, een regel zonder omschrijving, en een negatieve
/// kostprijs/korting of een korting die de prijs volledig wegneemt.
public class ValidatieUitbreidingTests
{
    private static Quote Volledig()
    {
        var quote = QuoteFactory.EmptyQuote();
        quote.CustomerName = "Jan";
        quote.Street = "Straat 1";
        quote.PostalCode = "1700";
        quote.City = "Dilbeek";
        quote.Phone = "02/123.45.67";
        quote.DeliveryTerm = "6 weken";
        var group = QuoteFactory.NewGroup("Tafel");
        group.Lines[0].Brand = "Zeus";
        group.Lines[0].Description = "Tavolo";
        group.Lines[0].UnitPrice = 100;
        quote.Groups.Add(group);
        return quote;
    }

    private static QuoteLine Regel(Quote q) => q.Groups[0].Lines[0];

    [Fact]
    public void Het_vertrekpunt_is_volledig()
    {
        Assert.Empty(QuoteValidation.Validate(Volledig()));
    }

    [Fact]
    public void Een_dienst_zonder_omschrijving_wordt_gemeld()
    {
        var q = Volledig();
        q.Services.Add(new ServiceLine { Description = " ", Price = 50 });

        var issue = Assert.Single(QuoteValidation.Validate(q));
        Assert.Equal(("Dienst 1", "omschrijving ontbreekt"), (issue.Where, issue.Message));
    }

    [Fact]
    public void Een_uurtarief_zonder_aantal_uur_wordt_gemeld_maar_een_vast_bedrag_niet()
    {
        var q = Volledig();
        q.Services.Add(new ServiceLine { Description = "Plaatsing", PriceKind = ServicePriceKind.Hourly, Price = 45 });
        q.Services.Add(new ServiceLine { Description = "Levering", PriceKind = ServicePriceKind.Flat, Price = 80 });

        var issue = Assert.Single(QuoteValidation.Validate(q));
        Assert.Equal(("Dienst 1 (Plaatsing)", "aantal uur ontbreekt"), (issue.Where, issue.Message));
    }

    [Fact]
    public void Een_regel_zonder_omschrijving_wordt_gemeld()
    {
        var q = Volledig();
        Regel(q).Description = "";

        Assert.Contains(QuoteValidation.Validate(q), i => i.Message == "omschrijving (meubel/model) ontbreekt");
    }

    [Fact]
    public void Een_negatieve_kostprijs_wordt_gemeld()
    {
        var q = Volledig();
        Regel(q).UnitPrice = -5;

        Assert.Contains(QuoteValidation.Validate(q), i => i.Message == "de kostprijs is negatief");
    }

    [Theory]
    [InlineData(100, PercentOrAmount.Percentage)]
    [InlineData(150, PercentOrAmount.Percentage)]
    [InlineData(100, PercentOrAmount.Amount)]
    public void Een_korting_die_de_prijs_volledig_wegneemt_wordt_gemeld(decimal korting, PercentOrAmount soort)
    {
        var q = Volledig();
        Regel(q).Discount = korting;
        Regel(q).DiscountKind = soort;

        Assert.Contains(QuoteValidation.Validate(q), i => i.Message == "de korting is even groot als of groter dan de prijs");
    }

    [Fact]
    public void Een_negatieve_korting_wordt_gemeld_een_gewone_korting_niet()
    {
        var q = Volledig();
        Regel(q).Discount = -10;
        Assert.Contains(QuoteValidation.Validate(q), i => i.Message == "de korting is negatief");

        Regel(q).Discount = 10;
        Assert.Empty(QuoteValidation.Validate(q));
    }

    [Fact]
    public void Een_regel_in_afwachting_wordt_niet_op_zijn_bedragen_gecontroleerd()
    {
        var q = Volledig();
        Regel(q).UnitPrice = -5;
        Regel(q).IsPricePending = true;

        Assert.Empty(QuoteValidation.Validate(q));
    }
}
