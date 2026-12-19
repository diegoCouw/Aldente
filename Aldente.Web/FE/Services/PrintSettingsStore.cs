using System.Text.Json;
using Aldente.Web.Models;
using Microsoft.JSInterop;

namespace Aldente.Web.Services;

/// Bewaart de afdrukinstellingen (marges + kalibratie) in de browseropslag. Enkel lokaal per toestel,
/// zoals het concept van de offerte zelf (zie QuoteEditor): geen sync tussen toestellen.
public sealed class PrintSettingsStore
{
    private const string Key = "aldente.print";
    private readonly IJSRuntime _js;
    private bool _loaded;

    public PrintSettingsStore(IJSRuntime js)
    {
        _js = js;
    }

    public PrintSettingsData Current { get; private set; } = new();

    /// Na elke bewaarde wijziging, zodat bv. de offerteweergave opnieuw kan pagineren.
    public event Action? Changed;

    public async Task EnsureLoadedAsync()
    {
        if (_loaded)
        {
            return;
        }

        _loaded = true;

        try
        {
            var json = await _js.InvokeAsync<string?>("localStorage.getItem", Key);
            if (!string.IsNullOrWhiteSpace(json))
            {
                var data = JsonSerializer.Deserialize<PrintSettingsData>(json);
                if (data is not null)
                {
                    Current = data;
                }
            }
        }
        catch (Exception ex) when (ex is JSDisconnectedException or JsonException)
        {
            // Opslag niet beschikbaar, of verouderde/corrupte data erin: bij de standaardwaarden blijven.
        }
    }

    /// Aanroepen na elke wijziging aan <see cref="Current"/>: bewaart en verwittigt abonnees.
    public async Task SaveAsync()
    {
        try
        {
            var json = JsonSerializer.Serialize(Current);
            await _js.InvokeVoidAsync("localStorage.setItem", Key, json);
        }
        catch (JSDisconnectedException)
        {
            // Pagina is ondertussen weg: niets meer te bewaren.
            return;
        }
        catch (JSException)
        {
            // Zelfde nette melding als QuoteRepository - voorheen liet dit hier een rauwe JSException door, met
            // een Engelstalig crashscherm tot gevolg (bevinding 7 van de audit van 2026-12-18).
            throw new InvalidOperationException(
                "De afdrukinstellingen konden niet bewaard worden: de opslag van de browser is niet beschikbaar of vol.");
        }

        Changed?.Invoke();
    }

    public Task ResetMarginsAsync()
    {
        var defaults = new PrintSettingsData();
        Current.Top = defaults.Top;
        Current.Bottom = defaults.Bottom;
        Current.Side = defaults.Side;
        return SaveAsync();
    }

    public Task ResetCalibrationAsync()
    {
        Current.FrontX = 0;
        Current.FrontY = 0;
        Current.BackX = 0;
        Current.BackY = 0;
        return SaveAsync();
    }

    /// Zet marges en kalibratie terug naar de standaard, maar laat de schermvoorkeuren (papiersoort, incl. btw,
    /// achterzijde tonen) ongemoeid: die staan in de werkbalk, niet in de afdrukinstellingen - voorheen werden ze
    /// hier ook teruggezet terwijl de werkbalk nog de oude keuze toonde (bevinding L6 van de audit van 2026-12-19).
    public Task ResetAllAsync()
    {
        var standaard = new PrintSettingsData
        {
            Mode = Current.Mode,
            ShowInclVat = Current.ShowInclVat,
            ShowBackOnScreen = Current.ShowBackOnScreen,
        };
        Current = standaard;
        return SaveAsync();
    }

    /// Past de kalibratie (marges + printer-/kalibratieafwijking) uit een back-upbestand toe (zie "Mijn
    /// offertes" - back-up inlezen): overschrijft bewust die velden van dit toestel (i.t.t. de additieve merge
    /// van bv. klanten/catalogus) - het is net de bedoeling om een al afgestelde kalibratie over te nemen.
    /// Neemt bewust NIET Mode/ShowBackOnScreen/ShowInclVat over: dat zijn schermvoorkeuren van dit toestel zelf,
    /// geen kalibratiegegevens - zonder deze uitzondering drukte dit toestel na een back-up-herstel soms
    /// plots in een andere papiersoort of incl./excl. btw af, puur omdat het andere toestel dat zo had staan
    /// (bevinding 16 van de audit van 2026-12-18).
    public Task ApplyAsync(PrintSettingsData data)
    {
        Current.Top = data.Top;
        Current.Bottom = data.Bottom;
        Current.Side = data.Side;
        Current.FrontX = data.FrontX;
        Current.FrontY = data.FrontY;
        Current.BackX = data.BackX;
        Current.BackY = data.BackY;
        return SaveAsync();
    }
}
