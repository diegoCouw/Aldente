using Aldente.Web.Models;
using Aldente.Web.Services;

namespace Aldente.Web.Tests;

/// Bevinding H2 (en L4) van de audit van 2026-12-19: met twee vensters/tabbladen open gingen een bewerking of
/// verwijdering in het ene venster stil verloren zodra het andere venster (met een oudere momentopname) iets
/// bewaarde. Nu is de opslag leidend: elke bewaaractie past haar wijziging toe op de actuele opslag. Twee stores
/// op dezelfde FakeLocalStorageJsRuntime gedragen zich als twee vensters.
public class TweeVenstersTests
{
    [Fact]
    public async Task Een_bewerkte_offerte_in_venster_B_overleeft_een_bewaaractie_in_venster_A()
    {
        var opslag = new FakeLocalStorageJsRuntime();
        var a = new QuoteRepository(opslag);
        var b = new QuoteRepository(opslag);
        var jan = await a.SaveAsync(new Quote { CustomerName = "Jan", Subject = "v1" });
        await b.EnsureLoadedAsync();

        var bewerkt = b.Items.Single(r => r.Id == jan.Id).Quote;
        bewerkt.Subject = "v2 uit venster B";
        await b.SaveAsync(bewerkt);
        await a.SaveAsync(new Quote { CustomerName = "Piet" });

        var opnieuw = new QuoteRepository(opslag);
        await opnieuw.EnsureLoadedAsync();
        Assert.Equal("v2 uit venster B", opnieuw.Items.Single(r => r.Id == jan.Id).Quote.Subject);
        Assert.Equal(2, opnieuw.Items.Count);
    }

    [Fact]
    public async Task Een_verwijderde_offerte_in_venster_A_komt_niet_terug_na_een_bewaaractie_in_venster_B()
    {
        var opslag = new FakeLocalStorageJsRuntime();
        var a = new QuoteRepository(opslag);
        var b = new QuoteRepository(opslag);
        var x = await a.SaveAsync(new Quote { CustomerName = "X" });
        await b.EnsureLoadedAsync();

        await a.RemoveAsync(x.Id);
        await b.SaveAsync(new Quote { CustomerName = "Y" });

        var opnieuw = new QuoteRepository(opslag);
        await opnieuw.EnsureLoadedAsync();
        Assert.DoesNotContain(opnieuw.Items, r => r.Id == x.Id);
        Assert.Single(opnieuw.Items);
    }

    [Fact]
    public async Task Een_back_up_inlezen_in_venster_A_behoudt_wat_venster_B_ondertussen_bewaarde()
    {
        var opslag = new FakeLocalStorageJsRuntime();
        var a = new QuoteRepository(opslag);
        var b = new QuoteRepository(opslag);
        await a.EnsureLoadedAsync();
        var vanB = await b.SaveAsync(new Quote { CustomerName = "Uit venster B" });

        await a.MergeAsync([new SavedQuote { Id = "backup", SavedAt = "2026-01-01", Quote = new Quote { CustomerName = "Uit back-up" } }]);

        Assert.Contains(a.Items, r => r.Id == vanB.Id);
        Assert.Contains(a.Items, r => r.Id == "backup");
    }

    [Fact]
    public async Task Een_bewerkte_klant_in_venster_B_overleeft_een_bewaaractie_in_venster_A()
    {
        var opslag = new FakeLocalStorageJsRuntime();
        var a = new ClientStore(opslag);
        var b = new ClientStore(opslag);
        await a.AddClientAsync("Jan", "Oude straat 1", "1000", "Brussel", null, null);
        await b.EnsureLoadedAsync();

        var jan = b.Clients.Single();
        await b.UpdateClientAsync(jan.Id, "Jan", "Nieuwe straat 2", "1000", "Brussel", null, null);
        await a.AddClientAsync("Piet", "", "", "", null, null);

        var opnieuw = new ClientStore(opslag);
        await opnieuw.EnsureLoadedAsync();
        Assert.Equal("Nieuwe straat 2", opnieuw.Clients.Single(c => c.Name == "Jan").Street);
        Assert.Equal(2, opnieuw.Clients.Count);
    }

    [Fact]
    public async Task Een_verwijderde_klant_in_venster_A_komt_niet_terug_na_een_bewaaractie_in_venster_B()
    {
        var opslag = new FakeLocalStorageJsRuntime();
        var a = new ClientStore(opslag);
        var b = new ClientStore(opslag);
        await a.AddClientAsync("Jan", "", "", "", null, null);
        await b.EnsureLoadedAsync();

        await a.RemoveAsync(a.Clients.Single().Id);
        await b.AddClientAsync("Piet", "", "", "", null, null);

        var opnieuw = new ClientStore(opslag);
        await opnieuw.EnsureLoadedAsync();
        Assert.Equal(["Piet"], opnieuw.Clients.Select(c => c.Name));
    }

    [Fact]
    public async Task Een_hernoemd_merk_in_venster_A_komt_niet_dubbel_terug_na_een_bewaaractie_in_venster_B()
    {
        var opslag = new FakeLocalStorageJsRuntime();
        var a = new CatalogStore(opslag);
        var b = new CatalogStore(opslag);
        await a.EnsureLoadedAsync();
        await b.EnsureLoadedAsync();

        await a.RenameBrandAsync("Zeus", "ZEUS");
        await b.AddBrandItemAsync("Arper", "Catifa 53");

        var opnieuw = new CatalogStore(opslag);
        await opnieuw.EnsureLoadedAsync();
        Assert.Contains("ZEUS", opnieuw.BrandCatalog.Keys);
        Assert.DoesNotContain("Zeus", opnieuw.BrandCatalog.Keys);
        Assert.Contains(opnieuw.BrandCatalog["Arper"], i => i.Name == "Catifa 53");
    }

    [Fact]
    public async Task Een_verwijderde_groep_in_venster_A_komt_niet_terug_na_een_toevoeging_in_venster_B()
    {
        var opslag = new FakeLocalStorageJsRuntime();
        var a = new CatalogStore(opslag);
        var b = new CatalogStore(opslag);
        await a.EnsureLoadedAsync();
        await a.AddGroupAsync("Zetel");
        await b.EnsureLoadedAsync();

        await a.RemoveGroupAsync("Tafel");
        await b.AddGroupAsync("Kast");

        var opnieuw = new CatalogStore(opslag);
        await opnieuw.EnsureLoadedAsync();
        Assert.DoesNotContain("Tafel", opnieuw.GroupCatalog);
        Assert.Contains("Zetel", opnieuw.GroupCatalog);
        Assert.Contains("Kast", opnieuw.GroupCatalog);
    }

    [Fact]
    public async Task Een_bewerkt_meubel_in_venster_B_overleeft_een_bewaaractie_in_venster_A()
    {
        var opslag = new FakeLocalStorageJsRuntime();
        var a = new CatalogStore(opslag);
        var b = new CatalogStore(opslag);
        await a.EnsureLoadedAsync();
        await a.AddBrandItemAsync("Arper", "Catifa 53");
        await b.EnsureLoadedAsync();

        await b.UpdateBrandItemAsync("Arper", "Catifa 53", new CatalogItem { Name = "Catifa 53", Price = 300, Margin = 40 });
        await a.AddBrandAsync("Vitra");

        var opnieuw = new CatalogStore(opslag);
        await opnieuw.EnsureLoadedAsync();
        Assert.Equal(40, opnieuw.BrandCatalog["Arper"].Single(i => i.Name == "Catifa 53").Margin);
    }
}
