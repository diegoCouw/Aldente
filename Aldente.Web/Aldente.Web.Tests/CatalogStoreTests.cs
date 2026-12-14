using Aldente.Web.Models;
using Aldente.Web.Services;
using Microsoft.JSInterop;

namespace Aldente.Web.Tests;

/// Neppe IJSRuntime die enkel de twee localStorage-aanroepen van CatalogStore ondersteunt,
/// met een gedeeld woordenboek i.p.v. een echte browser-opslag.
file sealed class FakeLocalStorageJsRuntime : IJSRuntime
{
    public Dictionary<string, string> Storage { get; } = new();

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

        Assert.Contains("Nieuwe tafel", store.BrandCatalog["Zeus"]);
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

        Assert.DoesNotContain("Tavolo", store.BrandCatalog["Zeus"]);
        Assert.Contains("Tweede tafel", store.BrandCatalog["Zeus"]);
    }

    [Fact]
    public async Task ResetBrandCatalogAsync_zet_de_merkenlijst_terug_naar_de_standaardlijst()
    {
        var store = new CatalogStore(new FakeLocalStorageJsRuntime());
        await store.EnsureLoadedAsync();
        await store.AddBrandAsync("Vitra");
        await store.RemoveBrandAsync("Zeus");

        await store.ResetBrandCatalogAsync();

        Assert.Equal(QuoteFactory.DefaultBrandCatalog.Keys, store.BrandCatalog.Keys);
    }

    [Fact]
    public async Task ItemsFor_geeft_de_meubels_van_een_merk_terug_ongeacht_hoofdletters()
    {
        var store = new CatalogStore(new FakeLocalStorageJsRuntime());
        await store.EnsureLoadedAsync();

        var items = store.ItemsFor("ZEUS");

        Assert.Contains("Tavolo", items);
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

        Assert.Contains("Eames chair", store.BrandCatalog["Vitra"]);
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
        Assert.Contains("Tweede tafel", store.BrandCatalog["Zeus"]);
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

        Assert.Contains("Eames chair", reloaded.BrandCatalog["Vitra"]);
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

        await store.MergeBrandsAsync(new Dictionary<string, List<string>>
        {
            ["Vitra"] = ["Eames chair"],
            ["zeus"] = ["tavolo", "Nieuwe tafel"], // "Zeus"/"Tavolo" bestaan al (ongeacht hoofdletters)
        });

        Assert.Contains("Eames chair", store.BrandCatalog["Vitra"]);
        Assert.Equal(["Tavolo", "Nieuwe tafel"], store.BrandCatalog["Zeus"]);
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
}
