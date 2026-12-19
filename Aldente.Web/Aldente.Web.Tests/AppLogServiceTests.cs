using Aldente.Web.Services;
using Microsoft.JSInterop;

namespace Aldente.Web.Tests;

/// Neppe IJSRuntime die enkel de twee localStorage-aanroepen van AppLogService ondersteunt,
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

public class AppLogServiceTests
{
    /// Bevinding 15 van de audit van 2026-12-18: een regel die logInterop.js (JS-kant, bv. na een crash)
    /// rechtstreeks in localStorage schreef, ging voorheen verloren zodra C# daarna nog een keer Log() aanriep -
    /// die aanroep overschreef de hele opslag met de verouderde momentopname uit het .NET-geheugen.
    [Fact]
    public async Task Log_overschrijft_geen_regel_die_JS_ondertussen_rechtstreeks_in_de_opslag_zette()
    {
        var js = new FakeLocalStorageJsRuntime();
        var appLog = new AppLogService(js);
        appLog.Log("Eerste regel vanuit .NET");
        await Task.Delay(10); // laat de fire-and-forget Log() hierboven echt voltooien

        // Simuleert logInterop.js die rechtstreeks (buiten AppLogService om) een regel toevoegt.
        var huidig = System.Text.Json.JsonSerializer.Deserialize<List<string>>(js.Storage["aldente.log"])!;
        huidig.Add("JS-fout, rechtstreeks door logInterop.js geschreven");
        js.Storage["aldente.log"] = System.Text.Json.JsonSerializer.Serialize(huidig);

        appLog.Log("Tweede regel vanuit .NET");
        await Task.Delay(10);

        var opnieuwGeladen = new AppLogService(js);
        await opnieuwGeladen.EnsureLoadedAsync();

        Assert.Contains(opnieuwGeladen.Entries, e => e.Contains("JS-fout, rechtstreeks door logInterop.js geschreven"));
        Assert.Contains(opnieuwGeladen.Entries, e => e.Contains("Eerste regel vanuit .NET"));
        Assert.Contains(opnieuwGeladen.Entries, e => e.Contains("Tweede regel vanuit .NET"));
    }
}
