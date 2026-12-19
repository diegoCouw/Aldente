using Aldente.Web.Services;

namespace Aldente.Web.Tests;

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
