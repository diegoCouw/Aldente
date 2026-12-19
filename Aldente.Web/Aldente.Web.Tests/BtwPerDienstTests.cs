using Aldente.Web.Models;

namespace Aldente.Web.Tests;

/// Bevinding L9 van de audit van 2026-12-19 (Diego: "zelf btw bepalen, niet zomaar iets toekennen"): diensten en
/// extra regels rekenden altijd met 21% btw. Nu heeft elk een eigen btw-percentage, verplicht zodra de offerte
/// incl. btw getoond wordt - net als bij de offerteregels.
public class BtwPerDienstTests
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
        group.Lines[0].VatPercent = 21;
        quote.Groups.Add(group);
        return quote;
    }

    [Fact]
    public void Een_dienst_aan_6_procent_rekent_met_6_procent()
    {
        Assert.Equal(106m, QuoteCalculations.ServiceLineTotalInclVat(new ServiceLine { Price = 100, VatPercent = 6 }));
        Assert.Equal(121m, QuoteCalculations.ExtraLineInclVat(new QuoteExtraLine { Amount = 100, VatPercent = 21 }));
    }

    [Fact]
    public void Zonder_ingevuld_percentage_wordt_er_niets_automatisch_toegekend()
    {
        Assert.Equal(100m, QuoteCalculations.ServiceLineTotalInclVat(new ServiceLine { Price = 100 }));
        Assert.Equal(100m, QuoteCalculations.ExtraLineInclVat(new QuoteExtraLine { Amount = 100 }));
    }

    [Fact]
    public void Incl_btw_vereist_een_btw_percentage_voor_elke_dienst_en_extra_regel_met_een_bedrag()
    {
        var q = Volledig();
        q.Services.Add(new ServiceLine { Description = "Plaatsing", Price = 80 });
        q.ExtraLines = [new QuoteExtraLine { Label = "Levering", Amount = 50 }, new QuoteExtraLine { Label = "Opmeting", Amount = 0 }];

        var issues = QuoteValidation.Validate(q, requireVat: true);

        Assert.Contains(issues, i => i.Where == "Dienst 1 (Plaatsing)" && i.Message.StartsWith("btw ontbreekt"));
        Assert.Contains(issues, i => i.Where == "Extra regel 1 (Levering)" && i.Message.StartsWith("btw ontbreekt"));
        Assert.DoesNotContain(issues, i => i.Where.StartsWith("Extra regel 2")); // bedrag 0: geen btw nodig
        Assert.Empty(QuoteValidation.Validate(q, requireVat: false)); // excl. btw: niet nodig
    }

    [Fact]
    public void Met_ingevulde_percentages_is_de_offerte_incl_btw_volledig()
    {
        var q = Volledig();
        q.Services.Add(new ServiceLine { Description = "Plaatsing", Price = 80, VatPercent = 6 });
        q.ExtraLines = [new QuoteExtraLine { Label = "Levering", Amount = 50, VatPercent = 21 }];

        Assert.Empty(QuoteValidation.Validate(q, requireVat: true));
    }
}
