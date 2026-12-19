using Microsoft.JSInterop;

namespace Aldente.Web.Services;

/// <summary>
/// Registreert de service worker en laat weten wanneer er een nieuwe versie van de app klaarstaat
/// (automatisch bij opstart, en op aanvraag via "Controleer op updates"). Herlaadt nooit uit zichzelf:
/// dat zou onopgeslagen werk in de offerte kunnen wegsturen - de gebruiker klikt zelf op "Vernieuwen".
/// Elke JS-interop-aanroep hier is bewust breed afgevangen (niet enkel JSDisconnectedException): dit is een
/// best-effort functie die de rest van de app nooit mag laten crashen (zie het logboek, AppLogService, voor
/// wat er precies misliep als iets toch faalt).
/// </summary>
public sealed class UpdateCheckService : IAsyncDisposable, IDisposable
{
    private readonly IJSRuntime _js;
    private readonly AppLogService _log;
    private DotNetObjectReference<UpdateCheckService>? _selfRef;
    private bool _registered;

    public UpdateCheckService(IJSRuntime js, AppLogService log)
    {
        _js = js;
        _log = log;
    }

    public bool UpdateAvailable { get; private set; }

    public event Action? Changed;

    public async Task EnsureRegisteredAsync()
    {
        if (_registered)
        {
            return;
        }

        _registered = true;
        _selfRef = DotNetObjectReference.Create(this);
        try
        {
            await _js.InvokeVoidAsync("updateInterop.register", _selfRef);
            _log.Log("Service worker geregistreerd.");
        }
        catch (Exception ex)
        {
            _log.Log($"Registreren van de service worker mislukt: {ex.Message}");
        }
    }

    [JSInvokable]
    public void OnUpdateAvailable()
    {
        UpdateAvailable = true;
        _log.Log("Nieuwe versie gevonden (automatisch bij opstart).");
        Changed?.Invoke();
    }

    /// <summary>Voor de "Controleer op updates"-knop. Geeft een korte Nederlandstalige statusmelding terug.</summary>
    public async Task<string> CheckNowAsync()
    {
        string resultaat;
        try
        {
            resultaat = await _js.InvokeAsync<string>("updateInterop.checkNow");
        }
        catch (Exception ex)
        {
            _log.Log($"Controleren op updates mislukt: {ex.Message}");
            return "Kan niet controleren op updates.";
        }

        _log.Log($"Controleren op updates: {resultaat}.");
        if (resultaat == "gevonden")
        {
            // Zonder dit bleef de "Vernieuwen"-balk uit (bevinding 2 van de audit van 2026-12-18): de tekst
            // hieronder verwees ernaar, maar niets had UpdateAvailable ooit op "true" gezet voor dit geval.
            UpdateAvailable = true;
            Changed?.Invoke();
        }

        return resultaat switch
        {
            "gevonden" => "Er is een nieuwe versie gevonden en klaargezet. Klik op \"Vernieuwen\" in de balk bovenaan, of sluit de app volledig en open ze opnieuw, om de nieuwste versie te gebruiken.",
            "bezig" => "Er is een nieuwe versie gevonden en wordt op de achtergrond klaargezet. Zodra ze klaar is, verschijnt bovenaan vanzelf een balk om te vernieuwen.",
            "actueel" => "Je gebruikt de meest recente versie van de app.",
            _ => "Kan niet controleren op updates (geen service worker beschikbaar).",
        };
    }

    /// <summary>Meldt (en wist meteen) of deze opstart het gevolg is van een zonet toegepaste update, zodat de
    /// UI daarna alsnog een bevestiging kan tonen in plaats van stilzwijgend te verversen.</summary>
    public async Task<bool> ConsumeJustUpdatedAsync()
    {
        try
        {
            return await _js.InvokeAsync<bool>("updateInterop.consumeJustUpdated");
        }
        catch (Exception ex)
        {
            _log.Log($"Nagaan of de app zonet bijgewerkt werd, mislukt: {ex.Message}");
            return false;
        }
    }

    public async Task ApplyUpdateAsync()
    {
        try
        {
            await _js.InvokeVoidAsync("updateInterop.applyUpdate");
            _log.Log("Update toegepast (Vernieuwen aangeklikt).");
        }
        catch (Exception ex)
        {
            _log.Log($"Update toepassen mislukt: {ex.Message}");
        }
    }

    /// <summary>Voor de Help-tip bij een update die niet lijkt door te komen: schrijft enkel de service worker
    /// uit en herlaadt, zonder de opgeslagen offertes/klanten/stock aan te raken (i.p.v. de vroegere tip om de
    /// site-gegevens te wissen, zie bevinding 1 van de audit van 2026-12-18).</summary>
    public async Task UnregisterAndReloadAsync()
    {
        try
        {
            await _js.InvokeVoidAsync("updateInterop.unregisterAndReload");
        }
        catch (Exception ex)
        {
            _log.Log($"Service worker uitschrijven mislukt: {ex.Message}");
        }
    }

    /// Ook synchroon op te ruimen (het vrijgeven van de .NET-verwijzing is van nature synchroon), zodat een
    /// DI-container die synchroon opgeruimd wordt (bv. in de componenttests) niet faalt.
    public void Dispose() => _selfRef?.Dispose();

    public ValueTask DisposeAsync()
    {
        Dispose();
        return ValueTask.CompletedTask;
    }
}
