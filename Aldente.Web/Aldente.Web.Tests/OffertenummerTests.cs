using Aldente.Web.Components;
using Aldente.Web.Models;
using Aldente.Web.Pages;
using Aldente.Web.Services;
using Aldente.Web.Tests.Componenten;
using Bunit;
using Microsoft.Extensions.DependencyInjection;

namespace Aldente.Web.Tests;

/// Bevinding L8 van de audit van 2026-12-19 (Diego: "extra nummer of dergelijke"): twee offertes voor dezelfde
/// klant op dezelfde dag (typisch na "Dupliceren") kregen hetzelfde offertenummer.
public class OffertenummerTests
{
    private const string Datum = "2026-12-19";

    [Fact]
    public void Een_vrij_nummer_blijft_het_gewone_nummer()
    {
        Assert.Equal("20261219_JanPeeters", QuoteCalculations.UniekOffertenummer("", Datum, "Jan Peeters", ["20261219_PietJanssens"]));
    }

    [Fact]
    public void Een_bezet_nummer_krijgt_het_eerste_vrije_volgnummer()
    {
        Assert.Equal("20261219_JanPeeters_2", QuoteCalculations.UniekOffertenummer("", Datum, "Jan Peeters", ["20261219_JanPeeters"]));
        Assert.Equal("20261219_JanPeeters_3", QuoteCalculations.UniekOffertenummer("", Datum, "Jan Peeters", ["20261219_janpeeters", "20261219_JanPeeters_2"]));
    }

    [Fact]
    public void Een_toegekend_nummer_blijft_stabiel_zolang_datum_en_naam_gelijk_blijven()
    {
        // Ook als de offerte zonder volgnummer ondertussen verwijderd werd: het verstuurde nummer verandert niet.
        Assert.Equal("20261219_JanPeeters_2", QuoteCalculations.UniekOffertenummer("20261219_JanPeeters_2", Datum, "Jan Peeters", []));
        Assert.Equal("20261219_JanPeeters", QuoteCalculations.UniekOffertenummer("20261219_JanPeeters", Datum, "Jan Peeters", ["20261219_JanPeeters"]));
    }

    [Fact]
    public void Een_andere_naam_of_datum_geeft_een_nieuw_nummer()
    {
        Assert.Equal("20261220_JanPeeters", QuoteCalculations.UniekOffertenummer("20261219_JanPeeters_2", "2026-12-20", "Jan Peeters", []));
        Assert.Equal("20261219_Jan_2", QuoteCalculations.UniekOffertenummer("20261219_JanPeeters", Datum, "Jan", ["20261219_Jan"]));
    }

    public class ViaDeEditor : ComponentTestBasis
    {
        [Fact]
        public async Task Dupliceren_op_dezelfde_dag_geeft_een_volgnummer()
        {
            ComponentFactories.AddStub<QuotePreview>();
            var repo = Services.GetRequiredService<QuoteRepository>();
            var origineel = new Quote { CustomerName = "Jan Peeters", Date = DateTime.Today.ToString("yyyy-MM-dd") };
            origineel.Number = QuoteCalculations.BuildQuoteNumber(origineel.Date, origineel.CustomerName);
            var record = await repo.SaveAsync(origineel);
            var cut = Render<QuoteEditor>();

            var bibliotheek = cut.FindComponent<QuoteLibraryDialog>();
            await cut.InvokeAsync(() => bibliotheek.Instance.OnDuplicateQuote.InvokeAsync(record));

            Assert.Equal([origineel.Number, origineel.Number + "_2"], repo.Items.Select(r => r.Quote.Number).Order());
        }
    }
}
