using Aldente.Web.Models;
using Aldente.Web.Services;
using Microsoft.JSInterop;

namespace Aldente.Web.Tests;

/// Bevindingen L6, L12 en L13 van de audit van 2026-12-19.
public class KleineAuditPuntenTests
{
    [Fact]
    public async Task L6_alles_terugzetten_laat_de_schermvoorkeuren_van_de_werkbalk_ongemoeid()
    {
        var store = new PrintSettingsStore(new FakeLocalStorageJsRuntime());
        await store.EnsureLoadedAsync();
        store.Current.Top = 70;
        store.Current.FrontX = 1.2;
        store.Current.Mode = PrintMode.Blank;
        store.Current.ShowInclVat = true;
        store.Current.ShowBackOnScreen = false;

        await store.ResetAllAsync();

        Assert.Equal(55, store.Current.Top);
        Assert.Equal(0, store.Current.FrontX);
        Assert.Equal(PrintMode.Blank, store.Current.Mode);
        Assert.True(store.Current.ShowInclVat);
        Assert.False(store.Current.ShowBackOnScreen);
    }

    [Fact]
    public async Task L12_het_gebruiksoverzicht_wordt_bijgewerkt_na_elke_bewaaractie()
    {
        var repo = new QuoteRepository(new FakeLocalStorageJsRuntime());
        await repo.EnsureLoadedAsync();
        Quote MetMeubel(string klant) => new()
        {
            CustomerName = klant, Number = klant,
            Groups = [new QuoteGroup { Name = "T", Lines = [new QuoteLine { Brand = "Zeus", Description = "Tavolo" }] }],
        };

        var a = await repo.SaveAsync(MetMeubel("A"));
        Assert.Equal(["A"], repo.QuoteNumbersUsing("zeus", "TAVOLO"));

        await repo.SaveAsync(MetMeubel("B"));
        Assert.Equal(["A", "B"], repo.QuoteNumbersUsing("Zeus", "Tavolo").Order());
        Assert.Equal(["B"], repo.QuoteNumbersUsing("Zeus", "Tavolo", excludeId: a.Id));

        await repo.RemoveAsync(a.Id);
        Assert.Equal(["B"], repo.QuoteNumbersUsing("Zeus", "Tavolo"));
        Assert.Empty(repo.QuoteNumbersUsing("Zeus", "Ander meubel"));
    }

    /// Neppe opslag die bij elke aanroep echt "even wacht" (zoals de browser), zodat twee logregels vlak na
    /// elkaar door elkaar zouden kunnen lopen.
    private sealed class TrageOpslag : IJSRuntime
    {
        public Dictionary<string, string> Storage { get; } = new();

#pragma warning disable BL0016
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
            InvokeAsync<TValue>(identifier, CancellationToken.None, args);
#pragma warning restore BL0016

        public async ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
        {
            await Task.Delay(5, cancellationToken);
            var key = (string)args![0]!;
            if (identifier == "localStorage.getItem")
            {
                return (TValue)(object?)(Storage.TryGetValue(key, out var v) ? v : null)!;
            }

            Storage[key] = (string)args[1]!;
            return default!;
        }
    }

    [Fact]
    public async Task L13_twee_logregels_vlak_na_elkaar_blijven_allebei_bewaard()
    {
        var opslag = new TrageOpslag();
        var log = new AppLogService(opslag);

        log.Log("eerste");
        log.Log("tweede");
        log.Log("derde");
        await log.Wachtrij;

        var bewaard = System.Text.Json.JsonSerializer.Deserialize<List<string>>(opslag.Storage["aldente.log"])!;
        Assert.Equal(3, bewaard.Count);
        Assert.EndsWith("eerste", bewaard[0]);
        Assert.EndsWith("derde", bewaard[2]);
    }
}
