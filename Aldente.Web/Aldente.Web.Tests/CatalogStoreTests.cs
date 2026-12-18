using Aldente.Web.Models;
using Aldente.Web.Services;
using Microsoft.JSInterop;

namespace Aldente.Web.Tests;

/// Neppe IJSRuntime die enkel de twee localStorage-aanroepen van CatalogStore ondersteunt,
/// met een gedeeld woordenboek i.p.v. een echte browser-opslag.
file sealed class FakeLocalStorageJsRuntime : IJSRuntime
{
    public Dictionary<string, string> Storage { get; } = new();
    public bool ThrowOnSetItem;

#pragma warning disable BL0016 // dit is de neppe implementatie zelf, geen aanroep die beveiligd moet worden
    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
        InvokeAsync<TValue>(identifier, CancellationToken.None, args);
#pragma warning restore BL0016

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
        switch (identifier)
        {
            case "localStorage.getItem":
                var key = (string)args![0]!;
                var value = Storage.TryGetValue(key, out var v) ? v : null;
                return ValueTask.FromResult((TValue)(object?)value!);
            case "localStorage.setItem":
                if (ThrowOnSetItem)
                {
                    throw new JSException("QuotaExceededError");
                }

                Storage[(string)args![0]!] = (string)args[1]!;
                return ValueTask.FromResult(default(TValue)!);
            default:
                throw new NotSupportedException($"Onverwachte JS-aanroep in test: {identifier}");
        }
    }
}

public class CatalogStoreTests
{
    [Fact]
    public async Task EnsureLoadedAsync_zonder_opgeslagen_data_houdt_de_standaardlijsten()
    {
        var store = new CatalogStore(new FakeLocalStorageJsRuntime());

        await store.EnsureLoadedAsync();

        Assert.Equal(QuoteFactory.DefaultGroupCatalog, store.GroupCatalog);
        Assert.Equal(QuoteFactory.DefaultBrandCatalog.Keys, store.BrandCatalog.Keys);
    }

    [Fact]
    public async Task AddGroupAsync_gevolgd_door_EnsureLoadedAsync_op_een_nieuwe_store_geeft_de_bewaarde_lijst_terug()
    {
        var js = new FakeLocalStorageJsRuntime();
        var store = new CatalogStore(js);
        await store.EnsureLoadedAsync();

        await store.AddGroupAsync("Zetel");

        var reloaded = new CatalogStore(js);
        await reloaded.EnsureLoadedAsync();

        Assert.Contains("Zetel", reloaded.GroupCatalog);
    }

    [Fact]
    public async Task AddGroupAsync_negeert_een_naam_die_al_in_de_lijst_staat_ongeacht_hoofdletters()
    {
        var store = new CatalogStore(new FakeLocalStorageJsRuntime());
        await store.EnsureLoadedAsync();
        var before = store.GroupCatalog.Count;

        await store.AddGroupAsync("tafel"); // "Tafel" staat al in de standaardlijst

        Assert.Equal(before, store.GroupCatalog.Count);
    }

    [Fact]
    public async Task AddGroupAsync_negeert_een_lege_naam()
    {
        var store = new CatalogStore(new FakeLocalStorageJsRuntime());
        await store.EnsureLoadedAsync();
        var before = store.GroupCatalog.Count;

        await store.AddGroupAsync("   ");

        Assert.Equal(before, store.GroupCatalog.Count);
    }

    [Fact]
    public async Task RemoveGroupAsync_verwijdert_de_naam_uit_de_lijst()
    {
        var store = new CatalogStore(new FakeLocalStorageJsRuntime());
        await store.EnsureLoadedAsync();

        await store.RemoveGroupAsync("Tafel");

        Assert.DoesNotContain("Tafel", store.GroupCatalog);
    }

    [Fact]
    public async Task ResetGroupCatalogAsync_zet_de_groepenlijst_terug_naar_de_standaardlijst()
    {
        var store = new CatalogStore(new FakeLocalStorageJsRuntime());
        await store.EnsureLoadedAsync();
        await store.AddGroupAsync("Zetel");
        await store.RemoveGroupAsync("Tafel");

        await store.ResetGroupCatalogAsync();

        Assert.Equal(QuoteFactory.DefaultGroupCatalog, store.GroupCatalog);
    }

    [Fact]
    public async Task AddBrandAsync_voegt_een_nieuw_merk_zonder_meubels_toe()
    {
        var store = new CatalogStore(new FakeLocalStorageJsRuntime());
        await store.EnsureLoadedAsync();

        await store.AddBrandAsync("Vitra");

        Assert.True(store.BrandCatalog.ContainsKey("Vitra"));
        Assert.Empty(store.BrandCatalog["Vitra"]);
    }

    [Fact]
    public async Task AddBrandAsync_negeert_een_merk_dat_al_bestaat_ongeacht_hoofdletters()
    {
        var store = new CatalogStore(new FakeLocalStorageJsRuntime());
        await store.EnsureLoadedAsync();
        var before = store.BrandCatalog.Count;

        await store.AddBrandAsync("zeus"); // "Zeus" staat al in de standaardlijst

        Assert.Equal(before, store.BrandCatalog.Count);
    }

    [Fact]
    public async Task AddBrandItemAsync_voegt_een_meubel_toe_bij_een_bestaand_merk_ongeacht_hoofdletters()
    {
        var store = new CatalogStore(new FakeLocalStorageJsRuntime());
        await store.EnsureLoadedAsync();

        await store.AddBrandItemAsync("zeus", "Nieuwe tafel");

        Assert.Contains(store.BrandCatalog["Zeus"], i => i.Name == "Nieuwe tafel");
    }

    [Fact]
    public async Task AddBrandItemAsync_negeert_een_meubel_dat_al_bestaat_ongeacht_hoofdletters()
    {
        var store = new CatalogStore(new FakeLocalStorageJsRuntime());
        await store.EnsureLoadedAsync();

        await store.AddBrandItemAsync("Zeus", "tavolo"); // "Tavolo" bestaat al

        Assert.Single(store.BrandCatalog["Zeus"]);
    }

    [Fact]
    public async Task AddBrandItemAsync_doet_niets_voor_een_onbekend_merk()
    {
        var store = new CatalogStore(new FakeLocalStorageJsRuntime());
        await store.EnsureLoadedAsync();

        await store.AddBrandItemAsync("Onbekend", "Iets");

        Assert.False(store.BrandCatalog.ContainsKey("Onbekend"));
    }

    [Fact]
    public async Task RemoveBrandAsync_verwijdert_het_merk_met_al_zijn_meubels()
    {
        var store = new CatalogStore(new FakeLocalStorageJsRuntime());
        await store.EnsureLoadedAsync();

        await store.RemoveBrandAsync("Zeus");

        Assert.False(store.BrandCatalog.ContainsKey("Zeus"));
    }

    [Fact]
    public async Task RemoveBrandItemAsync_verwijdert_enkel_dat_ene_meubel()
    {
        var store = new CatalogStore(new FakeLocalStorageJsRuntime());
        await store.EnsureLoadedAsync();
        await store.AddBrandItemAsync("Zeus", "Tweede tafel");

        await store.RemoveBrandItemAsync("Zeus", "Tavolo");

        Assert.DoesNotContain(store.BrandCatalog["Zeus"], i => i.Name == "Tavolo");
        Assert.Contains(store.BrandCatalog["Zeus"], i => i.Name == "Tweede tafel");
    }

    [Fact]
    public async Task RenameBrandAsync_hernoemt_het_merk_met_behoud_van_zijn_meubels()
    {
        var store = new CatalogStore(new FakeLocalStorageJsRuntime());
        await store.EnsureLoadedAsync();

        await store.RenameBrandAsync("Zeus", "Zeus Noto");

        Assert.False(store.BrandCatalog.ContainsKey("Zeus"));
        Assert.Contains(store.BrandCatalog["Zeus Noto"], i => i.Name == "Tavolo");
    }

    [Fact]
    public async Task RenameBrandAsync_doet_niets_als_de_nieuwe_naam_al_een_ander_merk_is()
    {
        var store = new CatalogStore(new FakeLocalStorageJsRuntime());
        await store.EnsureLoadedAsync();

        await store.RenameBrandAsync("Zeus", "rimadesio"); // bestaat al als "Rimadesio"

        Assert.True(store.BrandCatalog.ContainsKey("Zeus"));
    }

    [Fact]
    public async Task UpdateBrandItemAsync_werkt_naam_prijs_marge_en_afmetingen_bij_als_de_prijs_nog_niet_ingevuld_was()
    {
        var store = new CatalogStore(new FakeLocalStorageJsRuntime());
        await store.EnsureLoadedAsync();

        await store.UpdateBrandItemAsync("Zeus", "Tavolo", new CatalogItem
        {
            Name = "Tavolo XL",
            Price = 450,
            Margin = 20,
            MarginKind = PercentOrAmount.Percentage,
            Dim = [200, 100, null],
            DimUnit = DimUnit.Cm,
        });

        var item = Assert.Single(store.BrandCatalog["Zeus"]);
        Assert.Equal("Tavolo XL", item.Name);
        Assert.Equal(450m, item.Price);
        Assert.Equal(20m, item.Margin);
        Assert.Equal([200, 100, null], item.Dim);
    }

    [Fact]
    public async Task UpdateBrandItemAsync_laat_een_al_ingevulde_aankoopprijs_ongewijzigd()
    {
        var store = new CatalogStore(new FakeLocalStorageJsRuntime());
        await store.EnsureLoadedAsync();
        await store.UpdateBrandItemAsync("Zeus", "Tavolo", new CatalogItem { Name = "Tavolo", Price = 450 });

        await store.UpdateBrandItemAsync("Zeus", "Tavolo", new CatalogItem { Name = "Tavolo", Price = 999 });

        var item = Assert.Single(store.BrandCatalog["Zeus"]);
        Assert.Equal(450m, item.Price);
    }

    [Fact]
    public async Task UpdateBrandItemAsync_mag_de_marge_wel_blijven_wijzigen_na_het_vastzetten_van_de_prijs()
    {
        var store = new CatalogStore(new FakeLocalStorageJsRuntime());
        await store.EnsureLoadedAsync();
        await store.UpdateBrandItemAsync("Zeus", "Tavolo", new CatalogItem { Name = "Tavolo", Price = 450, Margin = 10 });

        await store.UpdateBrandItemAsync("Zeus", "Tavolo", new CatalogItem { Name = "Tavolo", Price = 999, Margin = 25 });

        var item = Assert.Single(store.BrandCatalog["Zeus"]);
        Assert.Equal(450m, item.Price);
        Assert.Equal(25m, item.Margin);
    }

    [Fact]
    public async Task UpdateBrandItemAsync_doet_niets_als_de_nieuwe_naam_al_een_ander_meubel_is()
    {
        var store = new CatalogStore(new FakeLocalStorageJsRuntime());
        await store.EnsureLoadedAsync();
        await store.AddBrandItemAsync("Zeus", "Tweede tafel");

        await store.UpdateBrandItemAsync("Zeus", "Tavolo", new CatalogItem { Name = "tweede tafel" });

        Assert.Contains(store.BrandCatalog["Zeus"], i => i.Name == "Tavolo");
    }

    [Fact]
    public async Task ItemsFor_geeft_de_meubels_van_een_merk_terug_ongeacht_hoofdletters()
    {
        var store = new CatalogStore(new FakeLocalStorageJsRuntime());
        await store.EnsureLoadedAsync();

        var items = store.ItemsFor("ZEUS");

        Assert.Contains(items, i => i.Name == "Tavolo");
    }

    [Fact]
    public async Task ItemsFor_geeft_een_lege_lijst_voor_een_onbekend_of_leeg_merk()
    {
        var store = new CatalogStore(new FakeLocalStorageJsRuntime());
        await store.EnsureLoadedAsync();

        Assert.Empty(store.ItemsFor("Onbekend"));
        Assert.Empty(store.ItemsFor(null));
    }

    [Fact]
    public async Task LearnFromQuoteAsync_onthoudt_een_nieuw_merk_en_meubel_van_de_offerte()
    {
        var store = new CatalogStore(new FakeLocalStorageJsRuntime());
        await store.EnsureLoadedAsync();
        var quote = QuoteFactory.EmptyQuote();
        var group = QuoteFactory.NewGroup("Tafel");
        group.Lines[0].Brand = "Vitra";
        group.Lines[0].Description = "Eames chair";
        quote.Groups.Add(group);

        await store.LearnFromQuoteAsync(quote);

        Assert.Contains(store.BrandCatalog["Vitra"], i => i.Name == "Eames chair");
    }

    [Fact]
    public async Task LearnFromQuoteAsync_hergebruikt_een_bestaand_merk_ongeacht_hoofdletters_i_p_v_een_dubbel_aan_te_maken()
    {
        var store = new CatalogStore(new FakeLocalStorageJsRuntime());
        await store.EnsureLoadedAsync();
        var quote = QuoteFactory.EmptyQuote();
        var group = QuoteFactory.NewGroup("Tafel");
        group.Lines[0].Brand = "zeus"; // bestaat al als "Zeus"
        group.Lines[0].Description = "Tweede tafel";
        quote.Groups.Add(group);

        await store.LearnFromQuoteAsync(quote);

        Assert.False(store.BrandCatalog.ContainsKey("zeus"));
        Assert.Contains(store.BrandCatalog["Zeus"], i => i.Name == "Tweede tafel");
    }

    [Fact]
    public async Task LearnFromQuoteAsync_voegt_geen_dubbel_meubel_toe_en_slaat_regels_zonder_merk_over()
    {
        var store = new CatalogStore(new FakeLocalStorageJsRuntime());
        await store.EnsureLoadedAsync();
        var quote = QuoteFactory.EmptyQuote();
        var g1 = QuoteFactory.NewGroup("Tafel");
        g1.Lines[0].Brand = "Zeus";
        g1.Lines[0].Description = "tavolo"; // bestaat al als "Tavolo"
        var g2 = QuoteFactory.NewGroup("Ladeblok");
        g2.Lines[0].Brand = "";
        g2.Lines[0].Description = "Zonder merk";
        quote.Groups.Add(g1);
        quote.Groups.Add(g2);
        var before = store.BrandCatalog.Count;

        await store.LearnFromQuoteAsync(quote);

        Assert.Single(store.BrandCatalog["Zeus"]);
        Assert.Equal(before, store.BrandCatalog.Count);
    }

    [Fact]
    public async Task LearnFromQuoteAsync_bewaart_de_geleerde_merken_voor_een_volgende_paginalading()
    {
        var js = new FakeLocalStorageJsRuntime();
        var store = new CatalogStore(js);
        await store.EnsureLoadedAsync();
        var quote = QuoteFactory.EmptyQuote();
        var group = QuoteFactory.NewGroup("Tafel");
        group.Lines[0].Brand = "Vitra";
        group.Lines[0].Description = "Eames chair";
        quote.Groups.Add(group);
        await store.LearnFromQuoteAsync(quote);

        var reloaded = new CatalogStore(js);
        await reloaded.EnsureLoadedAsync();

        Assert.Contains(reloaded.BrandCatalog["Vitra"], i => i.Name == "Eames chair");
    }

    [Fact]
    public async Task EnsureLoadedAsync_met_corrupte_data_valt_terug_op_de_standaardlijsten()
    {
        var js = new FakeLocalStorageJsRuntime();
        js.Storage["aldente.groups"] = "{ dit is geen geldige JSON";
        js.Storage["aldente.brands"] = "{ dit is geen geldige JSON";
        var store = new CatalogStore(js);

        await store.EnsureLoadedAsync();

        Assert.Equal(QuoteFactory.DefaultGroupCatalog, store.GroupCatalog);
        Assert.Equal(QuoteFactory.DefaultBrandCatalog.Keys, store.BrandCatalog.Keys);
    }

    [Fact]
    public async Task MergeGroupCatalogAsync_voegt_enkel_de_nog_onbekende_namen_toe_ongeacht_hoofdletters()
    {
        var store = new CatalogStore(new FakeLocalStorageJsRuntime());
        await store.EnsureLoadedAsync();
        var before = store.GroupCatalog.Count;

        await store.MergeGroupCatalogAsync(["tafel", "Zetel"]); // "Tafel" bestaat al

        Assert.Equal(before + 1, store.GroupCatalog.Count);
        Assert.Contains("Zetel", store.GroupCatalog);
    }

    [Fact]
    public async Task MergeBrandsAsync_voegt_een_nieuw_merk_toe_en_vult_een_bestaand_merk_aan_zonder_dubbels()
    {
        var store = new CatalogStore(new FakeLocalStorageJsRuntime());
        await store.EnsureLoadedAsync();

        await store.MergeBrandsAsync(new Dictionary<string, List<CatalogItem>>
        {
            ["Vitra"] = [new() { Name = "Eames chair" }],
            ["zeus"] = [new() { Name = "tavolo" }, new() { Name = "Nieuwe tafel" }], // "Zeus"/"Tavolo" bestaan al
        });

        Assert.Contains(store.BrandCatalog["Vitra"], i => i.Name == "Eames chair");
        Assert.Equal(["Tavolo", "Nieuwe tafel"], store.BrandCatalog["Zeus"].Select(i => i.Name));
    }

    [Fact]
    public void ConvertLegacyBrandCatalog_zet_platte_meubelnamen_om_naar_catalogusitems()
    {
        var legacy = new Dictionary<string, List<string>> { ["Vitra"] = ["Eames chair", "Panton chair"] };

        var converted = CatalogStore.ConvertLegacyBrandCatalog(legacy);

        Assert.Equal(["Eames chair", "Panton chair"], converted["Vitra"].Select(i => i.Name));
        Assert.All(converted["Vitra"], i => Assert.Null(i.Price));
    }

    [Fact]
    public async Task EnsureLoadedAsync_zet_een_oude_opslag_van_vóór_de_stockdatabank_automatisch_om()
    {
        var js = new FakeLocalStorageJsRuntime();
        js.Storage["aldente.brands"] = """{"Vitra":["Eames chair"]}""";
        var store = new CatalogStore(js);

        await store.EnsureLoadedAsync();

        Assert.Contains(store.BrandCatalog["Vitra"], i => i.Name == "Eames chair");

        // Meteen in het nieuwe formaat teruggeschreven: een volgende laadbeurt moet niet opnieuw omzetten.
        var reloaded = new CatalogStore(js);
        await reloaded.EnsureLoadedAsync();
        Assert.Contains(reloaded.BrandCatalog["Vitra"], i => i.Name == "Eames chair");
    }

    [Fact]
    public async Task EnsureLoadedAsync_zet_altijd_het_vast_merk_Merkloos_klaar()
    {
        var store = new CatalogStore(new FakeLocalStorageJsRuntime());

        await store.EnsureLoadedAsync();

        Assert.True(store.BrandCatalog.ContainsKey(CatalogStore.BrandlessBrand));
    }

    [Fact]
    public async Task EnsureLoadedAsync_voegt_Merkloos_toe_aan_een_oude_opslag_van_vóór_dit_vast_merk_bestond()
    {
        var js = new FakeLocalStorageJsRuntime();
        js.Storage["aldente.brands"] = """{"Vitra":[{"Name":"Eames chair"}]}""";
        var store = new CatalogStore(js);

        await store.EnsureLoadedAsync();

        Assert.True(store.BrandCatalog.ContainsKey(CatalogStore.BrandlessBrand));
    }

    [Fact]
    public async Task RemoveBrandAsync_weigert_Merkloos_te_verwijderen()
    {
        var store = new CatalogStore(new FakeLocalStorageJsRuntime());
        await store.EnsureLoadedAsync();

        await store.RemoveBrandAsync(CatalogStore.BrandlessBrand);

        Assert.True(store.BrandCatalog.ContainsKey(CatalogStore.BrandlessBrand));
    }

    [Fact]
    public async Task RenameBrandAsync_weigert_Merkloos_te_hernoemen()
    {
        var store = new CatalogStore(new FakeLocalStorageJsRuntime());
        await store.EnsureLoadedAsync();

        await store.RenameBrandAsync(CatalogStore.BrandlessBrand, "Iets anders");

        Assert.True(store.BrandCatalog.ContainsKey(CatalogStore.BrandlessBrand));
    }

    [Fact]
    public async Task EnsureLoadedAsync_laadt_maar_één_keer()
    {
        var js = new FakeLocalStorageJsRuntime();
        js.Storage["aldente.groups"] = """["Zetel"]""";
        var store = new CatalogStore(js);

        await store.EnsureLoadedAsync();
        js.Storage["aldente.groups"] = """["Andere lijst"]""";
        await store.EnsureLoadedAsync();

        Assert.Equal(["Zetel"], store.GroupCatalog);
    }

    /// Reproductie van bevinding 6 van de audit van 2026-12-18: twee open vensters/tabbladen mochten elkaars
    /// stockdatabank-toevoegingen niet overschrijven.
    [Fact]
    public async Task Twee_vensters_op_dezelfde_opslag_verliezen_elkaars_meubels_niet()
    {
        var gedeeldeOpslag = new FakeLocalStorageJsRuntime();
        var vensterA = new CatalogStore(gedeeldeOpslag);
        var vensterB = new CatalogStore(gedeeldeOpslag);
        await vensterA.EnsureLoadedAsync();
        await vensterB.EnsureLoadedAsync();

        await vensterA.AddBrandItemAsync("Zeus", "Poltrona");
        await vensterB.AddBrandItemAsync("Zeus", "Sedia");

        var opnieuwGeladen = new CatalogStore(gedeeldeOpslag);
        await opnieuwGeladen.EnsureLoadedAsync();

        Assert.Contains(opnieuwGeladen.ItemsFor("Zeus"), i => i.Name == "Poltrona");
        Assert.Contains(opnieuwGeladen.ItemsFor("Zeus"), i => i.Name == "Sedia");
    }

    /// Als ditzelfde venster eerst verwijdert en dan zelf nog een meubel toevoegt, blijft de verwijdering staan
    /// (geen regressie door de samenvoeging-met-opslag, zie bevinding 6 van de audit van 2026-12-18). Een
    /// verwijdering die een ANDER, nog-stale venster overleeft is een stevigere garantie (tombstones of het
    /// "storage"-event) en bewust (nog) niet geïmplementeerd.
    [Fact]
    public async Task Verwijderen_blijft_verwijderd_na_nog_een_toevoeging_in_hetzelfde_venster()
    {
        var gedeeldeOpslag = new FakeLocalStorageJsRuntime();
        var store = new CatalogStore(gedeeldeOpslag);
        await store.AddBrandItemAsync("Zeus", "Poltrona");

        await store.RemoveBrandItemAsync("Zeus", "Poltrona");
        await store.AddBrandItemAsync("Zeus", "Sedia");

        var opnieuwGeladen = new CatalogStore(gedeeldeOpslag);
        await opnieuwGeladen.EnsureLoadedAsync();

        Assert.DoesNotContain(opnieuwGeladen.ItemsFor("Zeus"), i => i.Name == "Poltrona");
        Assert.Contains(opnieuwGeladen.ItemsFor("Zeus"), i => i.Name == "Sedia");
    }

    /// Bevinding 7 van de audit van 2026-12-18: een volle opslag liet hier voorheen een rauwe JSException door
    /// (met een Engelstalig crashscherm tot gevolg) i.p.v. een duidelijke Nederlandstalige melding.
    [Fact]
    public async Task AddBrandItemAsync_bij_een_volle_opslag_geeft_een_duidelijke_foutmelding()
    {
        var js = new FakeLocalStorageJsRuntime { ThrowOnSetItem = true };
        var store = new CatalogStore(js);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => store.AddBrandItemAsync("Zeus", "Poltrona"));

        Assert.Contains("niet beschikbaar of vol", ex.Message);
    }

    /// Bevinding 11 van de audit van 2026-12-18: CatalogStore weigert zelf al stil een dubbele naam (de
    /// eigenlijke fix zat in StockDatabasePage.AddItem, die voorheen UpdateBrandItemAsync toch aanriep ook al
    /// faalde AddBrandItemAsync stil) - deze test legt vast dat die onderliggende weigering blijft werken.
    [Fact]
    public async Task AddBrandItemAsync_doet_niets_als_de_naam_al_bestaat_bij_dat_merk()
    {
        var store = new CatalogStore(new FakeLocalStorageJsRuntime());
        await store.AddBrandItemAsync("Zeus", "Poltrona");
        await store.UpdateBrandItemAsync("Zeus", "Poltrona",
            new CatalogItem { Name = "Poltrona", Price = 1000, Margin = 20 });

        await store.AddBrandItemAsync("Zeus", "Poltrona");

        var item = store.ItemsFor("Zeus").Single(i => i.Name == "Poltrona");
        Assert.Equal(1000, item.Price);
        Assert.Equal(20, item.Margin);
    }
}
