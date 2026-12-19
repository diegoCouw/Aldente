using Aldente.Web.Models;
using Aldente.Web.Services;

namespace Aldente.Web.Tests;

/// Bevinding M6 van de audit van 2026-12-19: toevoegen/bijwerken faalde stil bij een lege of al bestaande naam,
/// waarna de schermen de ingetypte gegevens toch wegveegden. Nu geven de stores een Nederlandstalige reden terug
/// (null = gelukt), die de schermen tonen terwijl de invoer blijft staan.
public class GeenStilleMislukkingenTests
{
    [Fact]
    public async Task Een_klant_met_een_bestaande_of_lege_naam_geeft_een_reden_en_verandert_niets()
    {
        var store = new ClientStore(new FakeLocalStorageJsRuntime());
        Assert.Null(await store.AddClientAsync("Jan Peeters", "Straat 1", "1000", "Brussel", null, null));

        Assert.Contains("bestaat al", await store.AddClientAsync("jan peeters", "Andere straat", "", "", null, null));
        Assert.Equal("Vul een naam in.", await store.AddClientAsync("  ", "", "", "", null, null));
        Assert.Equal("Straat 1", store.Clients.Single().Street);
    }

    [Fact]
    public async Task Een_klant_hernoemen_naar_de_naam_van_een_andere_klant_wordt_geweigerd()
    {
        var store = new ClientStore(new FakeLocalStorageJsRuntime());
        await store.AddClientAsync("Jan", "", "", "", null, null);
        await store.AddClientAsync("Piet", "", "", "", null, null);
        var piet = store.Clients.Single(c => c.Name == "Piet");

        Assert.Contains("andere klant", await store.UpdateClientAsync(piet.Id, "JAN", "", "", "", null, null));
        Assert.Equal("Vul een naam in.", await store.UpdateClientAsync(piet.Id, "", "", "", "", null, null));
        Assert.Null(await store.UpdateClientAsync(piet.Id, "piet", "Nieuwe straat", "", "", null, null)); // enkel hoofdletters anders = mag
        Assert.Contains("bestaat niet meer", await store.UpdateClientAsync("onbestaand", "X", "", "", "", null, null));
    }

    [Fact]
    public async Task Groepen_en_merken_geven_een_reden_bij_een_lege_of_bestaande_naam()
    {
        var store = new CatalogStore(new FakeLocalStorageJsRuntime());
        await store.EnsureLoadedAsync();

        Assert.Contains("staat al in de lijst", await store.AddGroupAsync("tafel"));
        Assert.Equal("Vul een groepsnaam in.", await store.AddGroupAsync(" "));
        Assert.Null(await store.AddGroupAsync("Zetel"));
        Assert.Contains("bestaat al", await store.AddBrandAsync("zeus"));
        Assert.Null(await store.AddBrandAsync("Durlet"));
        Assert.Contains("bestaat al", await store.RenameBrandAsync("Durlet", "ARPER"));
        Assert.Contains("kan niet hernoemd", await store.RenameBrandAsync(CatalogStore.BrandlessBrand, "Iets"));
    }

    [Fact]
    public async Task Een_meubel_toevoegen_bewaart_alles_in_een_keer_en_weigert_een_bestaande_naam()
    {
        var js = new FakeLocalStorageJsRuntime();
        var store = new CatalogStore(js);
        await store.EnsureLoadedAsync();

        Assert.Null(await store.AddBrandItemAsync("Arper", new CatalogItem { Name = "Catifa 53", Price = 250, Margin = 30, Dim = [50] }));
        Assert.Contains("bestaat al", await store.AddBrandItemAsync("Arper", new CatalogItem { Name = "catifa 53", Price = 1 }));

        var opnieuw = new CatalogStore(js);
        await opnieuw.EnsureLoadedAsync();
        var item = opnieuw.BrandCatalog["Arper"].Single(i => i.Name == "Catifa 53");
        Assert.Equal(250m, item.Price);
        Assert.Equal(30m, item.Margin);
        Assert.Equal(3, item.Dim.Length);
    }

    [Fact]
    public async Task Een_meubel_hernoemen_naar_een_bestaande_naam_geeft_een_reden()
    {
        var store = new CatalogStore(new FakeLocalStorageJsRuntime());
        await store.EnsureLoadedAsync();
        await store.AddBrandItemAsync("Arper", "Catifa 53");

        Assert.Contains("Catifa 46", await store.UpdateBrandItemAsync("Arper", "Catifa 53", new CatalogItem { Name = "catifa 46" }));
        Assert.Equal("Vul een naam in voor het meubel.", await store.UpdateBrandItemAsync("Arper", "Catifa 53", new CatalogItem { Name = "" }));
        Assert.Contains("bestaat niet meer", await store.UpdateBrandItemAsync("Arper", "Onbestaand", new CatalogItem { Name = "X" }));
    }

    [Fact]
    public async Task Het_klantenscherm_kan_het_klantenbestand_zelf_laden_en_herladen()
    {
        // Bevinding M4: het klantenscherm laadde het klantenbestand niet zelf. Het roept nu EnsureLoadedAsync en
        // HerlaadAsync aan; HerlaadAsync toont ook wat een ander venster ondertussen bewaarde.
        var js = new FakeLocalStorageJsRuntime();
        var anderVenster = new ClientStore(js);
        await anderVenster.AddClientAsync("Jan", "", "", "", null, null);

        var store = new ClientStore(js);
        await store.EnsureLoadedAsync();
        await anderVenster.AddClientAsync("Piet", "", "", "", null, null);
        await store.HerlaadAsync();

        Assert.Equal(["Jan", "Piet"], store.Clients.Select(c => c.Name).Order());
    }
}
