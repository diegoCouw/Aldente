using Aldente.Web.Models;
using Aldente.Web.Services;

namespace Aldente.Web.Tests;

/// Bevinding M12 van de audit van 2026-12-19 (beslist met Diego): bewaren onder een bestaande klantnaam
/// overschreef stil de gegevens van die klant. De app vraagt nu eerst bevestiging als de gegevens verschillen;
/// hier wordt getest wanneer dat het geval is.
public class ZelfdeKlantnaamTests
{
    private static Client Jan() => new() { Id = "1", Name = "Jan Peeters", Street = "Kerkstraat 1", PostalCode = "1700", City = "Dilbeek", Phone = "02/123.45.67", Email = "jan@example.be" };

    [Fact]
    public void Dezelfde_gegevens_met_andere_opmaak_verschillen_niet()
    {
        Assert.False(ClientStore.VerschiltVan(Jan(), " kerkstraat 1 ", "1700", "DILBEEK", "021234567", "Jan@Example.be"));
    }

    [Theory]
    [InlineData("Andere straat 9", "1700", "Dilbeek", "02/123.45.67", "jan@example.be")]
    [InlineData("Kerkstraat 1", "3000", "Dilbeek", "02/123.45.67", "jan@example.be")]
    [InlineData("Kerkstraat 1", "1700", "Leuven", "02/123.45.67", "jan@example.be")]
    [InlineData("Kerkstraat 1", "1700", "Dilbeek", "04 87/87 87 27", "jan@example.be")]
    [InlineData("Kerkstraat 1", "1700", "Dilbeek", "02/123.45.67", null)]
    public void Een_ander_adres_telefoon_of_e_mail_verschilt_wel(string straat, string postcode, string gemeente, string? tel, string? mail)
    {
        Assert.True(ClientStore.VerschiltVan(Jan(), straat, postcode, gemeente, tel, mail));
    }

    [Fact]
    public async Task ZoekMetAndereGegevens_vindt_enkel_een_naamgenoot_met_andere_gegevens()
    {
        var store = new ClientStore(new FakeLocalStorageJsRuntime());
        await store.AddClientAsync("Jan Peeters", "Kerkstraat 1", "1700", "Dilbeek", null, null);

        Assert.Null(await store.ZoekMetAndereGegevensAsync("jan peeters", "Kerkstraat 1", "1700", "Dilbeek", null, null));
        Assert.Null(await store.ZoekMetAndereGegevensAsync("Piet", "Ergens", "", "", null, null));
        Assert.Equal("Jan Peeters", (await store.ZoekMetAndereGegevensAsync("JAN PEETERS", "Molenweg 3", "9000", "Gent", null, null))?.Name);
    }
}
