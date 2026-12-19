using Aldente.Web.Models;
using Aldente.Web.Services;
using Microsoft.JSInterop;

namespace Aldente.Web.Tests;

/// Neppe IJSRuntime die enkel de twee localStorage-aanroepen van PrintSettingsStore ondersteunt,
/// met een gedeeld woordenboek i.p.v. een echte browser-opslag.
file sealed class FakeLocalStorageJsRuntime : IJSRuntime
{
    public Dictionary<string, string> Storage { get; } = new();
    public string? NextGetItemResult; // override voor corrupte/ontbrekende data-tests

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
                var value = NextGetItemResult ?? (Storage.TryGetValue(key, out var v) ? v : null);
                return ValueTask.FromResult((TValue)(object?)value!);
            case "localStorage.setItem":
                Storage[(string)args![0]!] = (string)args[1]!;
                return ValueTask.FromResult(default(TValue)!);
            default:
                throw new NotSupportedException($"Onverwachte JS-aanroep in test: {identifier}");
        }
    }
}

public class PrintSettingsStoreTests
{
    [Fact]
    public async Task EnsureLoadedAsync_zonder_opgeslagen_data_houdt_de_standaardwaarden()
    {
        var store = new PrintSettingsStore(new FakeLocalStorageJsRuntime());

        await store.EnsureLoadedAsync();

        Assert.Equal(55, store.Current.Top);
        Assert.Equal(25, store.Current.Bottom);
        Assert.Equal(20, store.Current.Side);
        Assert.Equal(0, store.Current.FrontX);
        Assert.Equal(0, store.Current.FrontY);
        Assert.Equal(0, store.Current.BackX);
        Assert.Equal(0, store.Current.BackY);
    }

    [Fact]
    public async Task SaveAsync_gevolgd_door_EnsureLoadedAsync_op_een_nieuwe_store_geeft_de_bewaarde_waarden_terug()
    {
        var js = new FakeLocalStorageJsRuntime();
        var store = new PrintSettingsStore(js);
        await store.EnsureLoadedAsync();
        store.Current.Top = 70;
        store.Current.FrontX = 1.5;
        await store.SaveAsync();

        // Simuleert een nieuwe paginalading (nieuwe store-instantie, zelfde "browseropslag").
        var reloaded = new PrintSettingsStore(js);
        await reloaded.EnsureLoadedAsync();

        Assert.Equal(70, reloaded.Current.Top);
        Assert.Equal(1.5, reloaded.Current.FrontX);
        Assert.Equal(25, reloaded.Current.Bottom);
    }

    [Fact]
    public async Task EnsureLoadedAsync_met_corrupte_data_valt_terug_op_de_standaardwaarden()
    {
        var js = new FakeLocalStorageJsRuntime { NextGetItemResult = "{ dit is geen geldige JSON" };
        var store = new PrintSettingsStore(js);

        await store.EnsureLoadedAsync();

        Assert.Equal(55, store.Current.Top);
    }

    [Fact]
    public async Task EnsureLoadedAsync_laadt_maar_één_keer()
    {
        var js = new FakeLocalStorageJsRuntime();
        js.Storage["aldente.print"] = """{"Top":70,"Bottom":25,"Side":20,"FrontX":0,"FrontY":0,"BackX":0,"BackY":0}""";
        var store = new PrintSettingsStore(js);

        await store.EnsureLoadedAsync();
        js.Storage["aldente.print"] = """{"Top":99,"Bottom":25,"Side":20,"FrontX":0,"FrontY":0,"BackX":0,"BackY":0}""";
        await store.EnsureLoadedAsync();

        Assert.Equal(70, store.Current.Top);
    }

    [Fact]
    public async Task ResetMarginsAsync_zet_enkel_de_marges_terug_en_laat_de_kalibratie_ongemoeid()
    {
        var store = new PrintSettingsStore(new FakeLocalStorageJsRuntime());
        await store.EnsureLoadedAsync();
        store.Current.Top = 70;
        store.Current.Bottom = 40;
        store.Current.Side = 30;
        store.Current.FrontX = 1.2;
        store.Current.BackY = -0.5;

        await store.ResetMarginsAsync();

        Assert.Equal(55, store.Current.Top);
        Assert.Equal(25, store.Current.Bottom);
        Assert.Equal(20, store.Current.Side);
        Assert.Equal(1.2, store.Current.FrontX);
        Assert.Equal(-0.5, store.Current.BackY);
    }

    [Fact]
    public async Task ResetCalibrationAsync_zet_enkel_de_verschuiving_terug_en_laat_de_marges_ongemoeid()
    {
        var store = new PrintSettingsStore(new FakeLocalStorageJsRuntime());
        await store.EnsureLoadedAsync();
        store.Current.Top = 70;
        store.Current.FrontX = 1.2;
        store.Current.FrontY = -0.8;
        store.Current.BackX = 0.3;
        store.Current.BackY = -0.5;

        await store.ResetCalibrationAsync();

        Assert.Equal(70, store.Current.Top);
        Assert.Equal(0, store.Current.FrontX);
        Assert.Equal(0, store.Current.FrontY);
        Assert.Equal(0, store.Current.BackX);
        Assert.Equal(0, store.Current.BackY);
    }

    [Fact]
    public async Task ResetAllAsync_zet_alles_terug_naar_de_standaardwaarden()
    {
        var store = new PrintSettingsStore(new FakeLocalStorageJsRuntime());
        await store.EnsureLoadedAsync();
        store.Current.Top = 70;
        store.Current.FrontX = 1.2;

        await store.ResetAllAsync();

        Assert.Equal(55, store.Current.Top);
        Assert.Equal(0, store.Current.FrontX);
    }

    [Fact]
    public async Task SaveAsync_verwittigt_abonnees_via_Changed()
    {
        var store = new PrintSettingsStore(new FakeLocalStorageJsRuntime());
        var raised = false;
        store.Changed += () => raised = true;

        await store.SaveAsync();

        Assert.True(raised);
    }

    /// Bevinding 16 van de audit van 2026-12-18: een back-up inlezen nam voorheen ook Mode/ShowBackOnScreen/
    /// ShowInclVat over van het andere toestel - dit toestel kon zo plots incl. btw of in de verkeerde
    /// papiersoort afdrukken, puur omdat het andere toestel dat zo had staan. ApplyAsync neemt nu enkel de
    /// kalibratie (marges + afwijking) over, niet de schermvoorkeuren van dit toestel zelf.
    [Fact]
    public async Task ApplyAsync_neemt_enkel_de_kalibratie_over_en_laat_schermvoorkeuren_van_dit_toestel_ongemoeid()
    {
        var store = new PrintSettingsStore(new FakeLocalStorageJsRuntime());
        store.Current.Mode = PrintMode.Blank;
        store.Current.ShowBackOnScreen = false;
        store.Current.ShowInclVat = true;

        await store.ApplyAsync(new PrintSettingsData
        {
            Top = 60,
            FrontX = 2.5,
            Mode = PrintMode.Preprinted,
            ShowBackOnScreen = true,
            ShowInclVat = false,
        });

        Assert.Equal(60, store.Current.Top);
        Assert.Equal(2.5, store.Current.FrontX);
        Assert.Equal(PrintMode.Blank, store.Current.Mode);
        Assert.False(store.Current.ShowBackOnScreen);
        Assert.True(store.Current.ShowInclVat);
    }
}
