using Microsoft.JSInterop;

namespace Aldente.Web.Services;

/// <summary>
/// Registreert de service worker en laat weten wanneer er een nieuwe versie van de app klaarstaat
/// (automatisch bij opstart, en op aanvraag via "Controleer op updates"). Herlaadt nooit uit zichzelf:
/// dat zou onopgeslagen werk in de offerte kunnen wegsturen - de gebruiker klikt zelf op "Vernieuwen".
/// </summary>
public sealed class UpdateCheckService : IAsyncDisposable
{
    private readonly IJSRuntime _js;
    private DotNetObjectReference<UpdateCheckService>? _selfRef;
    private bool _registered;

    public UpdateCheckService(IJSRuntime js)
    {
        _js = js;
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
        }
        catch (JSDisconnectedException)
        {
            // Pagina is ondertussen weg: niets meer te registreren.
        }
    }

    [JSInvokable]
    public void OnUpdateAvailable()
    {
        UpdateAvailable = true;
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
        catch (JSDisconnectedException)
        {
            return "Kan niet controleren op updates.";
        }

        return resultaat switch
        {
            "gevonden" => "Er is een nieuwe versie gevonden en wordt klaargezet. Even geduld, daarna verschijnt de melding om te vernieuwen.",
            "actueel" => "Je gebruikt de meest recente versie.",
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
        catch (JSDisconnectedException)
        {
            return false;
        }
    }

    public async Task ApplyUpdateAsync()
    {
        try
        {
            await _js.InvokeVoidAsync("updateInterop.applyUpdate");
        }
        catch (JSDisconnectedException)
        {
            // Pagina is ondertussen weg: niets meer toe te passen.
        }
    }

    public ValueTask DisposeAsync()
    {
        _selfRef?.Dispose();
        return ValueTask.CompletedTask;
    }
}
