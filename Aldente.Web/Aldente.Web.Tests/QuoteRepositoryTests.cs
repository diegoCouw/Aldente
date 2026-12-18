using Aldente.Web.Models;
using Aldente.Web.Services;
using Microsoft.JSInterop;

namespace Aldente.Web.Tests;

/// Neppe IJSRuntime die enkel de twee localStorage-aanroepen van QuoteRepository ondersteunt,
/// met een gedeeld woordenboek i.p.v. een echte browser-opslag. Kan desgewenst doen alsof de opslag vol is.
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

public class QuoteRepositoryTests
{
    private static Quote MakeQuote(string customerName = "Jan Janssens") =>
        new() { CustomerName = customerName, Date = "2026-01-01" };

    [Fact]
    public async Task EnsureLoadedAsync_zonder_opgeslagen_data_begint_met_een_lege_lijst()
    {
        var repo = new QuoteRepository(new FakeLocalStorageJsRuntime());

        await repo.EnsureLoadedAsync();

        Assert.Empty(repo.Items);
    }

    [Fact]
    public async Task SaveAsync_kent_een_nieuw_id_toe_als_de_offerte_er_nog_geen_heeft()
    {
        var repo = new QuoteRepository(new FakeLocalStorageJsRuntime());
        var quote = MakeQuote();

        var record = await repo.SaveAsync(quote);

        Assert.False(string.IsNullOrWhiteSpace(record.Id));
        Assert.Equal(record.Id, quote.Id);
        Assert.Single(repo.Items);
    }

    [Fact]
    public async Task SaveAsync_met_een_bestaand_id_overschrijft_i_p_v_te_verdubbelen()
    {
        var repo = new QuoteRepository(new FakeLocalStorageJsRuntime());
        var quote = MakeQuote();
        await repo.SaveAsync(quote);

        quote.Subject = "Aangepast";
        await repo.SaveAsync(quote);

        Assert.Single(repo.Items);
        Assert.Equal("Aangepast", repo.Items[0].Quote.Subject);
    }

    [Fact]
    public async Task SaveAsync_bewaart_een_kopie_latere_wijzigingen_aan_de_offerte_raken_de_opgeslagen_versie_niet()
    {
        var repo = new QuoteRepository(new FakeLocalStorageJsRuntime());
        var quote = MakeQuote();

        var record = await repo.SaveAsync(quote);
        quote.CustomerName = "Iemand anders";

        Assert.Equal("Jan Janssens", record.Quote.CustomerName);
        Assert.Equal("Jan Janssens", repo.Items[0].Quote.CustomerName);
    }

    [Fact]
    public async Task SaveAsync_gevolgd_door_EnsureLoadedAsync_op_een_nieuwe_instantie_geeft_de_bewaarde_offerte_terug()
    {
        var js = new FakeLocalStorageJsRuntime();
        var repo = new QuoteRepository(js);
        await repo.SaveAsync(MakeQuote("Marie Peeters"));

        var reloaded = new QuoteRepository(js);
        await reloaded.EnsureLoadedAsync();

        Assert.Single(reloaded.Items);
        Assert.Equal("Marie Peeters", reloaded.Items[0].Quote.CustomerName);
    }

    [Fact]
    public async Task Items_staan_met_de_laatst_opgeslagen_eerst()
    {
        var repo = new QuoteRepository(new FakeLocalStorageJsRuntime());
        await repo.SaveAsync(MakeQuote("Eerste"));
        await Task.Delay(5); // garandeert een latere SavedAt-tijdstempel
        await repo.SaveAsync(MakeQuote("Tweede"));

        Assert.Equal("Tweede", repo.Items[0].Quote.CustomerName);
        Assert.Equal("Eerste", repo.Items[1].Quote.CustomerName);
    }

    [Fact]
    public async Task RemoveAsync_verwijdert_de_offerte()
    {
        var repo = new QuoteRepository(new FakeLocalStorageJsRuntime());
        var record = await repo.SaveAsync(MakeQuote());

        await repo.RemoveAsync(record.Id);

        Assert.Empty(repo.Items);
    }

    [Fact]
    public async Task MergeAsync_voegt_een_nieuwe_offerte_toe()
    {
        var repo = new QuoteRepository(new FakeLocalStorageJsRuntime());
        var incoming = new SavedQuote { Id = "x1", SavedAt = "2026-01-01T00:00:00Z", Quote = MakeQuote("Nieuw") };

        var (added, updated) = await repo.MergeAsync([incoming]);

        Assert.Equal(1, added);
        Assert.Equal(0, updated);
        Assert.Single(repo.Items);
    }

    [Fact]
    public async Task MergeAsync_bij_dezelfde_id_wint_de_recentste()
    {
        var repo = new QuoteRepository(new FakeLocalStorageJsRuntime());
        var existing = new SavedQuote { Id = "x1", SavedAt = "2026-01-01T00:00:00Z", Quote = MakeQuote("Oud") };
        await repo.MergeAsync([existing]);

        var older = new SavedQuote { Id = "x1", SavedAt = "2025-01-01T00:00:00Z", Quote = MakeQuote("Ouder") };
        var (added1, updated1) = await repo.MergeAsync([older]);
        Assert.Equal(0, added1);
        Assert.Equal(0, updated1);
        Assert.Equal("Oud", repo.Items[0].Quote.CustomerName);

        var newer = new SavedQuote { Id = "x1", SavedAt = "2027-01-01T00:00:00Z", Quote = MakeQuote("Nieuwer") };
        var (added2, updated2) = await repo.MergeAsync([newer]);
        Assert.Equal(0, added2);
        Assert.Equal(1, updated2);
        Assert.Equal("Nieuwer", repo.Items[0].Quote.CustomerName);
    }

    [Fact]
    public async Task QuoteNumbersUsing_vindt_de_offerte_die_dit_merk_en_meubel_gebruikt()
    {
        var repo = new QuoteRepository(new FakeLocalStorageJsRuntime());
        var quote = MakeQuote();
        quote.Number = "2026-001";
        var group = QuoteFactory.NewGroup("Tafel");
        group.Lines[0].Brand = "Zeus";
        group.Lines[0].Description = "Tavolo";
        quote.Groups.Add(group);
        await repo.SaveAsync(quote);

        var result = repo.QuoteNumbersUsing("zeus", "tavolo");

        Assert.Equal(["2026-001"], result);
    }

    [Fact]
    public async Task QuoteNumbersUsing_sluit_de_opgegeven_offerte_uit()
    {
        var repo = new QuoteRepository(new FakeLocalStorageJsRuntime());
        var quote = MakeQuote();
        quote.Number = "2026-001";
        var group = QuoteFactory.NewGroup("Tafel");
        group.Lines[0].Brand = "Zeus";
        group.Lines[0].Description = "Tavolo";
        quote.Groups.Add(group);
        var record = await repo.SaveAsync(quote);

        var result = repo.QuoteNumbersUsing("Zeus", "Tavolo", excludeId: record.Id);

        Assert.Empty(result);
    }

    [Fact]
    public void QuoteNumbersUsing_geeft_niets_terug_zonder_merk_of_omschrijving()
    {
        var repo = new QuoteRepository(new FakeLocalStorageJsRuntime());

        Assert.Empty(repo.QuoteNumbersUsing(null, "Tavolo"));
        Assert.Empty(repo.QuoteNumbersUsing("Zeus", null));
    }

    [Fact]
    public async Task SaveAsync_bij_een_volle_opslag_geeft_een_duidelijke_foutmelding_en_laat_Items_ongemoeid()
    {
        var js = new FakeLocalStorageJsRuntime { ThrowOnSetItem = true };
        var repo = new QuoteRepository(js);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => repo.SaveAsync(MakeQuote()));

        Assert.Contains("niet beschikbaar of vol", ex.Message);
        Assert.Empty(repo.Items);
    }

    /// Reproductie van bevinding 6 van de audit van 2026-12-18: twee open vensters/tabbladen (elk met een eigen
    /// QuoteRepository-instantie, maar dezelfde onderliggende opslag) mochten elkaars offertes niet overschrijven.
    [Fact]
    public async Task Twee_vensters_op_dezelfde_opslag_verliezen_elkaars_offertes_niet()
    {
        var gedeeldeOpslag = new FakeLocalStorageJsRuntime();
        var vensterA = new QuoteRepository(gedeeldeOpslag);
        var vensterB = new QuoteRepository(gedeeldeOpslag);
        await vensterA.EnsureLoadedAsync();
        await vensterB.EnsureLoadedAsync();

        var x = await vensterA.SaveAsync(MakeQuote("Offerte X"));
        var y = await vensterB.SaveAsync(MakeQuote("Offerte Y"));

        var opnieuwGeladen = new QuoteRepository(gedeeldeOpslag);
        await opnieuwGeladen.EnsureLoadedAsync();

        Assert.Equal(2, opnieuwGeladen.Items.Count);
        Assert.Contains(opnieuwGeladen.Items, r => r.Id == x.Id);
        Assert.Contains(opnieuwGeladen.Items, r => r.Id == y.Id);
    }

    /// Als ditzelfde venster eerst verwijdert en dan zelf nog iets bewaart, blijft de verwijdering staan (geen
    /// regressie door de samenvoeging-met-opslag in SaveAsync/RemoveAsync, zie bevinding 6 van de audit van
    /// 2026-12-18). De bredere garantie - een verwijdering in venster A overleeft een latere bewaaractie door
    /// een venster B dat de verwijdering nog niet kent - vraagt een stevigere oplossing (bv. tombstones of het
    /// "storage"-event) en is bewust (nog) niet geïmplementeerd; dat venster B herschrijft dan gewoon zijn eigen,
    /// nog-stale momentopname, zoals voorheen.
    [Fact]
    public async Task Verwijderen_blijft_verwijderd_na_nog_een_bewaaractie_in_hetzelfde_venster()
    {
        var gedeeldeOpslag = new FakeLocalStorageJsRuntime();
        var repo = new QuoteRepository(gedeeldeOpslag);
        var x = await repo.SaveAsync(MakeQuote("Offerte X"));

        await repo.RemoveAsync(x.Id);
        await repo.SaveAsync(MakeQuote("Offerte Y"));

        var opnieuwGeladen = new QuoteRepository(gedeeldeOpslag);
        await opnieuwGeladen.EnsureLoadedAsync();

        Assert.DoesNotContain(opnieuwGeladen.Items, r => r.Id == x.Id);
        Assert.Single(opnieuwGeladen.Items);
    }
}
