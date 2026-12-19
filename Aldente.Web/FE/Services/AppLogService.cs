using System.Text.Json;
using Microsoft.JSInterop;

namespace Aldente.Web.Services;

/// <summary>
/// Licht logboek voor diagnose (zie "Logboek" onder Meer opties). Schrijft rechtstreeks naar localStorage
/// (niet enkel naar het geheugen), zodat een regel nog te raadplegen is zelfs na een crash/herlading - het
/// .NET-geheugen is dan weg, localStorage niet. `js/logInterop.js` schrijft in dezelfde sleutel/structuur,
/// voor fouten die zich voordoen vóór of buiten Blazor om (bv. als de hele app crasht).
/// </summary>
public sealed class AppLogService
{
    private const string Key = "aldente.log";
    private const int MaxEntries = 200;

    private readonly IJSRuntime _js;
    private List<string> _entries = new();
    private Task? _loadTask;

    public AppLogService(IJSRuntime js)
    {
        _js = js;
    }

    public IReadOnlyList<string> Entries => _entries;

    public event Action? Changed;

    /// <summary>Idempotent en race-vrij: bij gelijktijdige aanroepen (bv. twee Log()-oproepen vlak na elkaar
    /// bij opstart) wacht iedereen op dezelfde, ene laad-taak i.p.v. elkaars inlading te missen/overschrijven.</summary>
    public Task EnsureLoadedAsync()
    {
        return _loadTask ??= LoadAsync();
    }

    private async Task LoadAsync()
    {
        _entries = await ReadFromStorageAsync();
    }

    private async Task<List<string>> ReadFromStorageAsync()
    {
        try
        {
            var json = await _js.InvokeAsync<string?>("localStorage.getItem", Key);
            if (!string.IsNullOrWhiteSpace(json))
            {
                return JsonSerializer.Deserialize<List<string>>(json) ?? new List<string>();
            }
        }
        catch
        {
            // Het logboek zelf mag nooit de app breken.
        }

        return new List<string>();
    }

    /// Alle schrijfacties naar het logboek, netjes na elkaar: twee Log()-aanroepen vlak na elkaar lazen voorheen
    /// allebei dezelfde opslag, voegden elk hun eigen regel toe en bewaarden - de laatste overschreef dan de regel
    /// van de eerste (bevinding L13 van de audit van 2026-12-19). Ook bruikbaar in tests om te wachten tot alles
    /// weggeschreven is.
    public Task Wachtrij { get; private set; } = Task.CompletedTask;

    public void Log(string message)
    {
        Wachtrij = NaVorigeAsync(Wachtrij, () => LogAsync(message));
    }

    private static async Task NaVorigeAsync(Task vorige, Func<Task> volgende)
    {
        try
        {
            await vorige;
        }
        catch
        {
            // Een mislukte vorige regel mag de volgende niet tegenhouden.
        }

        await volgende();
    }

    private async Task LogAsync(string message)
    {
        // Vlak voor het schrijven altijd opnieuw inlezen (niet enkel de ene keer via EnsureLoadedAsync): anders
        // overschrijft deze aanroep een regel die logInterop.js ondertussen al rechtstreeks in localStorage had
        // gezet, met de verouderde momentopname uit het .NET-geheugen (bevinding 15 van de audit van
        // 2026-12-18).
        _entries = await ReadFromStorageAsync();

        _entries.Add($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} - {message}");
        while (_entries.Count > MaxEntries)
        {
            _entries.RemoveAt(0);
        }

        Changed?.Invoke();
        await SaveAsync();
    }

    public Task ClearAsync()
    {
        Wachtrij = NaVorigeAsync(Wachtrij, async () =>
        {
            _entries.Clear();
            Changed?.Invoke();
            await SaveAsync();
        });
        return Wachtrij;
    }

    private async Task SaveAsync()
    {
        try
        {
            var json = JsonSerializer.Serialize(_entries);
            await _js.InvokeVoidAsync("localStorage.setItem", Key, json);
        }
        catch
        {
            // Best effort: als bewaren faalt, is er niets aan te doen.
        }
    }
}
