using Aldente.Web.Models;
using Aldente.Web.Services;
using Microsoft.JSInterop;

namespace Aldente.Web.Tests;

/// Neppe IJSRuntime die enkel de twee localStorage-aanroepen van ClientStore ondersteunt,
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

public class ClientStoreTests
{
    [Fact]
    public async Task EnsureLoadedAsync_zonder_opgeslagen_data_houdt_een_lege_lijst()
    {
        var store = new ClientStore(new FakeLocalStorageJsRuntime());

        await store.EnsureLoadedAsync();

        Assert.Empty(store.Clients);
    }

    [Fact]
    public async Task SaveFromQuoteAsync_voegt_een_nieuwe_klant_toe()
    {
        var store = new ClientStore(new FakeLocalStorageJsRuntime());
        await store.EnsureLoadedAsync();
        var quote = QuoteFactory.EmptyQuote();
        quote.CustomerName = "Kim De Vogel";
        quote.Street = "Eeckelstraat 1";
        quote.PostalCode = "1755";
        quote.City = "Gooik";
        quote.Phone = "04 87/87 87 27";
        quote.Email = "kim@example.com";

        var client = await store.SaveFromQuoteAsync(quote);

        Assert.Single(store.Clients);
        Assert.Equal("Kim De Vogel", client.Name);
        Assert.Equal("Eeckelstraat 1", client.Street);
        Assert.Equal("Gooik", client.City);
    }

    [Fact]
    public async Task SaveFromQuoteAsync_werkt_een_bestaande_klant_bij_i_p_v_te_verdubbelen()
    {
        var store = new ClientStore(new FakeLocalStorageJsRuntime());
        await store.EnsureLoadedAsync();
        var quote = QuoteFactory.EmptyQuote();
        quote.CustomerName = "Kim De Vogel";
        quote.City = "Gooik";
        await store.SaveFromQuoteAsync(quote);

        quote.City = "Dilbeek"; // klant verhuisd
        await store.SaveFromQuoteAsync(quote);

        Assert.Single(store.Clients);
        Assert.Equal("Dilbeek", store.Clients[0].City);
    }

    [Fact]
    public async Task SaveFromQuoteAsync_herkent_eenzelfde_naam_ongeacht_hoofdletters()
    {
        var store = new ClientStore(new FakeLocalStorageJsRuntime());
        await store.EnsureLoadedAsync();
        var quote = QuoteFactory.EmptyQuote();
        quote.CustomerName = "Kim De Vogel";
        await store.SaveFromQuoteAsync(quote);

        quote.CustomerName = "kim de vogel";
        await store.SaveFromQuoteAsync(quote);

        Assert.Single(store.Clients);
    }

    [Fact]
    public async Task SaveFromQuoteAsync_gevolgd_door_EnsureLoadedAsync_op_een_nieuwe_store_geeft_de_klant_terug()
    {
        var js = new FakeLocalStorageJsRuntime();
        var store = new ClientStore(js);
        await store.EnsureLoadedAsync();
        var quote = QuoteFactory.EmptyQuote();
        quote.CustomerName = "Kim De Vogel";
        await store.SaveFromQuoteAsync(quote);

        var reloaded = new ClientStore(js);
        await reloaded.EnsureLoadedAsync();

        Assert.Single(reloaded.Clients);
        Assert.Equal("Kim De Vogel", reloaded.Clients[0].Name);
    }

    [Fact]
    public async Task RemoveAsync_verwijdert_de_klant()
    {
        var store = new ClientStore(new FakeLocalStorageJsRuntime());
        await store.EnsureLoadedAsync();
        var quote = QuoteFactory.EmptyQuote();
        quote.CustomerName = "Kim De Vogel";
        var client = await store.SaveFromQuoteAsync(quote);

        await store.RemoveAsync(client.Id);

        Assert.Empty(store.Clients);
    }

    [Fact]
    public async Task AddClientAsync_voegt_een_nieuwe_klant_rechtstreeks_toe()
    {
        var store = new ClientStore(new FakeLocalStorageJsRuntime());
        await store.EnsureLoadedAsync();

        await store.AddClientAsync("Kim De Vogel", "Eeckelstraat 1", "1755", "Gooik", "04 87/87 87 27", "kim@example.com");

        Assert.Single(store.Clients);
        Assert.Equal("Kim De Vogel", store.Clients[0].Name);
        Assert.Equal("Gooik", store.Clients[0].City);
    }

    [Fact]
    public async Task AddClientAsync_doet_niets_bij_een_lege_naam()
    {
        var store = new ClientStore(new FakeLocalStorageJsRuntime());
        await store.EnsureLoadedAsync();

        await store.AddClientAsync("   ", "", "", "", null, null);

        Assert.Empty(store.Clients);
    }

    [Fact]
    public async Task AddClientAsync_doet_niets_bij_een_naam_die_al_bestaat_ongeacht_hoofdletters()
    {
        var store = new ClientStore(new FakeLocalStorageJsRuntime());
        await store.EnsureLoadedAsync();
        await store.AddClientAsync("Kim De Vogel", "Eeckelstraat 1", "1755", "Gooik", null, null);

        await store.AddClientAsync("kim de vogel", "Andere straat 2", "1000", "Brussel", null, null);

        Assert.Single(store.Clients);
        Assert.Equal("Gooik", store.Clients[0].City);
    }

    [Fact]
    public async Task UpdateClientAsync_werkt_de_gegevens_van_de_klant_bij()
    {
        var store = new ClientStore(new FakeLocalStorageJsRuntime());
        await store.EnsureLoadedAsync();
        await store.AddClientAsync("Kim De Vogel", "Eeckelstraat 1", "1755", "Gooik", null, null);
        var id = store.Clients[0].Id;

        await store.UpdateClientAsync(id, "Kim De Vogel", "Eeckelstraat 1", "1755", "Dilbeek", "04 87/87 87 27", "kim@example.com");

        Assert.Single(store.Clients);
        Assert.Equal("Dilbeek", store.Clients[0].City);
        Assert.Equal("kim@example.com", store.Clients[0].Email);
    }

    [Fact]
    public async Task UpdateClientAsync_kan_de_klant_hernoemen_zonder_een_tweede_klant_aan_te_maken()
    {
        var store = new ClientStore(new FakeLocalStorageJsRuntime());
        await store.EnsureLoadedAsync();
        await store.AddClientAsync("Kim De Vogel", "Eeckelstraat 1", "1755", "Gooik", null, null);
        var id = store.Clients[0].Id;

        await store.UpdateClientAsync(id, "Kim Peeters", "Eeckelstraat 1", "1755", "Gooik", null, null);

        Assert.Single(store.Clients);
        Assert.Equal("Kim Peeters", store.Clients[0].Name);
    }

    [Fact]
    public async Task UpdateClientAsync_doet_niets_voor_een_onbestaand_id()
    {
        var store = new ClientStore(new FakeLocalStorageJsRuntime());
        await store.EnsureLoadedAsync();

        await store.UpdateClientAsync("onbestaand-id", "Kim De Vogel", "", "", "", null, null);

        Assert.Empty(store.Clients);
    }

    [Fact]
    public void ApplyToQuote_vult_de_klantgegevens_van_de_offerte()
    {
        var client = new Client
        {
            Id = "1",
            Name = "Kim De Vogel",
            Street = "Eeckelstraat 1",
            PostalCode = "1755",
            City = "Gooik",
            Phone = "04 87/87 87 27",
            Email = "kim@example.com",
        };
        var quote = QuoteFactory.EmptyQuote();

        ClientStore.ApplyToQuote(client, quote);

        Assert.Equal("Kim De Vogel", quote.CustomerName);
        Assert.Equal("Eeckelstraat 1", quote.Street);
        Assert.Equal("1755", quote.PostalCode);
        Assert.Equal("Gooik", quote.City);
        Assert.Equal("04 87/87 87 27", quote.Phone);
        Assert.Equal("kim@example.com", quote.Email);
    }
}
