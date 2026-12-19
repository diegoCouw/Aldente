using System.Text.Json;
using Aldente.Web.Models;
using Aldente.Web.Services;

namespace Aldente.Web.Tests;

/// Bevinding H1 van de audit van 2026-12-19: één onleesbare waarde in de opslag liet een store met een lege
/// (of de standaard-)lijst starten, en de volgende bewaaractie overschreef dan alles. Nu wordt het onleesbare
/// eerst apart bewaard, en blijft de rest gewoon bruikbaar.
public class VeiligheidskopieTests
{
    private const string GoedeOfferte = """{"Id":"goed","SavedAt":"2026-01-01","Quote":{"CustomerName":"Goed"}}""";
    private const string KapotteOfferte = """{"Id":"kapot","SavedAt":"2026-01-02","Quote":{"CustomerName":"Kapot","Groups":[{"Name":"T","Lines":[{"Qty":"twee"}]}]}}""";

    private static List<OnleesbaarStuk> Apart(FakeLocalStorageJsRuntime js) =>
        js.Storage.TryGetValue(Veiligheidskopie.Key, out var json)
            ? JsonSerializer.Deserialize<List<OnleesbaarStuk>>(json)!
            : [];

    [Fact]
    public async Task Een_onleesbare_offerte_wordt_apart_bewaard_en_de_andere_blijven_bruikbaar()
    {
        var js = new FakeLocalStorageJsRuntime();
        js.Storage["aldente.quotes"] = $"[{GoedeOfferte},{KapotteOfferte}]";
        var repo = new QuoteRepository(js);

        await repo.EnsureLoadedAsync();

        Assert.Single(repo.Items);
        Assert.Equal("goed", repo.Items[0].Id);
        Assert.Equal(Veiligheidskopie.Melding, repo.LaadProbleem);
        var stuk = Assert.Single(Apart(js));
        Assert.Equal("aldente.quotes", stuk.Bron);
        Assert.Contains("Kapot", stuk.Inhoud);
    }

    [Fact]
    public async Task Bewaren_na_een_onleesbare_offerte_overschrijft_de_rest_niet_en_houdt_de_kopie()
    {
        var js = new FakeLocalStorageJsRuntime();
        js.Storage["aldente.quotes"] = $"[{GoedeOfferte},{KapotteOfferte}]";
        var repo = new QuoteRepository(js);
        await repo.EnsureLoadedAsync();

        await repo.SaveAsync(new Quote { CustomerName = "Nieuw" });

        Assert.Contains("Goed", js.Storage["aldente.quotes"]);
        Assert.Contains("Nieuw", js.Storage["aldente.quotes"]);
        Assert.Contains(Apart(js), s => s.Inhoud.Contains("Kapot"));
    }

    [Fact]
    public async Task Een_volledig_onleesbare_offertelijst_wordt_eerst_apart_bewaard_voor_er_iets_overschreven_wordt()
    {
        var js = new FakeLocalStorageJsRuntime();
        js.Storage["aldente.quotes"] = "{ dit is geen lijst";
        var repo = new QuoteRepository(js);
        await repo.EnsureLoadedAsync();

        await repo.SaveAsync(new Quote { CustomerName = "Nieuw" });

        Assert.Contains(Apart(js), s => s.Inhoud == "{ dit is geen lijst");
    }

    [Fact]
    public async Task Lukt_de_veiligheidskopie_niet_dan_wordt_er_niets_overschreven()
    {
        var js = new FakeLocalStorageJsRuntime { ThrowOnSetItemKey = Veiligheidskopie.Key };
        js.Storage["aldente.quotes"] = $"[{GoedeOfferte},{KapotteOfferte}]";
        var repo = new QuoteRepository(js);
        await repo.EnsureLoadedAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() => repo.SaveAsync(new Quote { CustomerName = "Nieuw" }));

        Assert.Contains("Kapot", js.Storage["aldente.quotes"]);
        Assert.Single(repo.Items); // de leesbare offerte is wel ingeladen
        Assert.NotNull(repo.LaadProbleem);
    }

    [Fact]
    public async Task Dezelfde_onleesbare_offerte_komt_maar_een_keer_in_de_veiligheidskopie()
    {
        var js = new FakeLocalStorageJsRuntime();
        js.Storage["aldente.quotes"] = $"[{GoedeOfferte},{KapotteOfferte}]";

        await new QuoteRepository(js).EnsureLoadedAsync();
        await new QuoteRepository(js).EnsureLoadedAsync();

        Assert.Single(Apart(js));
    }

    [Fact]
    public async Task Een_offerte_met_ontbrekende_velden_wordt_aangevuld_i_p_v_de_app_te_laten_crashen()
    {
        var js = new FakeLocalStorageJsRuntime();
        js.Storage["aldente.quotes"] = """[{"Id":"x","SavedAt":"2026","Quote":{"CustomerName":"X","Groups":[{"Name":"T","Lines":[{"Qty":1,"Dim":[10]}]}],"Services":null,"ExtraLines":null}}]""";
        var repo = new QuoteRepository(js);

        await repo.EnsureLoadedAsync();

        var quote = repo.Items[0].Quote;
        Assert.NotNull(quote.Services);
        Assert.NotNull(quote.ExtraLines);
        Assert.Equal(3, quote.Groups[0].Lines[0].Dim.Length);
        Assert.Null(repo.LaadProbleem);
        QuoteCalculations.ComputeTotals(quote); // mag niet crashen
    }

    [Fact]
    public async Task Een_onleesbaar_meubel_laat_de_rest_van_de_stock_intact()
    {
        var js = new FakeLocalStorageJsRuntime();
        js.Storage["aldente.brands"] = """{"Brands":{"Durlet":[{"Name":"Como","Price":1200},{"Name":"Kapot","Price":"duur"}],"Merkloos":[]}}""";
        var store = new CatalogStore(js);
        await store.EnsureLoadedAsync();

        await store.AddBrandAsync("Nieuw merk");

        Assert.Contains(store.BrandCatalog["Durlet"], i => i.Name == "Como");
        Assert.Contains("Como", js.Storage["aldente.brands"]);
        Assert.DoesNotContain("Zeus", js.Storage["aldente.brands"]); // niet vervangen door de standaardlijst
        Assert.Contains(Apart(js), s => s.Bron == "aldente.brands" && s.Inhoud.Contains("duur") && s.Inhoud.Contains("Durlet"));
        Assert.NotNull(store.LaadProbleem);
    }

    [Fact]
    public async Task Een_volledig_onleesbare_stock_wordt_apart_bewaard_voor_ze_overschreven_wordt()
    {
        var js = new FakeLocalStorageJsRuntime();
        js.Storage["aldente.brands"] = "{ kapot";
        js.Storage["aldente.groups"] = "{ ook kapot";
        var store = new CatalogStore(js);
        await store.EnsureLoadedAsync();

        await store.AddBrandAsync("Nieuw merk");
        await store.AddGroupAsync("Zetel");

        Assert.Contains(Apart(js), s => s.Inhoud == "{ kapot");
        Assert.Contains(Apart(js), s => s.Inhoud == "{ ook kapot");
    }

    [Fact]
    public async Task Een_onleesbare_klant_wordt_apart_bewaard_en_de_andere_blijven()
    {
        var js = new FakeLocalStorageJsRuntime();
        js.Storage["aldente.clients"] = """[{"Id":"1","Name":"Jan"},{"Id":"2","Name":"Kapot","Phone":12}]""";
        var store = new ClientStore(js);
        await store.EnsureLoadedAsync();

        await store.AddClientAsync("Piet", "", "", "", null, null);

        Assert.Contains("Jan", js.Storage["aldente.clients"]);
        Assert.Contains("Piet", js.Storage["aldente.clients"]);
        Assert.Contains(Apart(js), s => s.Bron == "aldente.clients" && s.Inhoud.Contains("Kapot"));
    }

    [Fact]
    public void LeesMerken_leest_alle_drie_de_opslagformaten()
    {
        var huidig = CatalogStore.LeesMerken("""{"Brands":{"A":[{"Name":"x"}]}}""");
        var kaal = CatalogStore.LeesMerken("""{"A":[{"Name":"x"}]}""");
        var oud = CatalogStore.LeesMerken("""{"A":["x"]}""");

        Assert.False(huidig.Verouderd);
        Assert.True(kaal.Verouderd);
        Assert.True(oud.Verouderd);
        foreach (var r in new[] { huidig, kaal, oud })
        {
            Assert.Equal("x", Assert.Single(r.Catalogus!["A"]).Name);
            Assert.Empty(r.Onleesbaar);
        }
    }

    [Fact]
    public void LeesLijst_geeft_null_voor_iets_dat_geen_lijst_is()
    {
        Assert.Null(Veiligheidskopie.LeesLijst<string>("{}"));
        Assert.Null(Veiligheidskopie.LeesLijst<string>("geen json"));
    }
}
