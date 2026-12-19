using System.Text.Json;
using Aldente.Web.Models;
using Microsoft.JSInterop;

namespace Aldente.Web.Services;

/// <summary>
/// Vangnet tegen stil dataverlies (bevinding H1 van de audit van 2026-12-19): opgeslagen gegevens die niet
/// gelezen kunnen worden (bv. door een beschadigde of onverwachte waarde) werden voorheen stil genegeerd, en bij
/// de volgende bewaaractie overschreven - één onleesbare offerte kon zo alle offertes doen verdwijnen. Nu wordt
/// zo'n onleesbaar stuk eerst ongewijzigd apart bewaard (onder <see cref="Key"/>) vóór er ooit iets over
/// geschreven wordt. Lukt zelfs dat niet (opslag vol), dan weigert de bewaaractie liever dan te overschrijven.
/// </summary>
public static class Veiligheidskopie
{
    public const string Key = "aldente.onleesbaar";

    /// Melding voor de gebruiker zodra er iets apart gezet werd (zie QuoteEditor).
    public const string Melding =
        "Een deel van de opgeslagen gegevens kon niet gelezen worden. Het is niet verloren: het is apart bewaard " +
        "en gaat mee in elke back-up. Maak een back-up via \"Mijn offertes\" en geef dit door, zodat het hersteld kan worden.";

    private const string GeenRuimteMelding =
        "Er staan opgeslagen gegevens die niet gelezen konden worden, en de opslag van de browser is te vol om er " +
        "eerst een veiligheidskopie van te maken. Om ze niet te overschrijven wordt er nu niets bewaard. Maak een " +
        "back-up via \"Mijn offertes\" en geef dit door.";

    /// Bewaart <paramref name="inhoud"/> (ongewijzigd) als onleesbaar stuk van <paramref name="bron"/>. Doet niets
    /// als exact dit stuk er al staat (bv. bij elke herlezing van dezelfde opslag). Gooit een
    /// <see cref="InvalidOperationException"/> met een Nederlandstalige melding als het niet bewaard kan worden.
    public static async Task BewaarAsync(IJSRuntime js, string bron, string inhoud)
    {
        var lijst = await LeesAllesAsync(js);
        if (lijst.Any(s => s.Bron == bron && s.Inhoud == inhoud))
        {
            return;
        }

        lijst.Add(new OnleesbaarStuk { Bron = bron, Tijdstip = DateTime.UtcNow.ToString("o"), Inhoud = inhoud });
        try
        {
            await js.InvokeVoidAsync("localStorage.setItem", Key, JsonSerializer.Serialize(lijst));
        }
        catch (JSDisconnectedException)
        {
            // Pagina is ondertussen weg: er wordt dan sowieso niets meer overschreven.
        }
        catch (JSException)
        {
            throw new InvalidOperationException(GeenRuimteMelding);
        }
    }

    /// Bewaart alle <paramref name="stukken"/> van <paramref name="bron"/> apart (zie <see cref="BewaarAsync"/>) en
    /// geeft de melding voor de gebruiker terug (null als er niets apart te zetten was). Lukt het apart bewaren
    /// niet: gooit de fout door als <paramref name="voorSchrijven"/> (er mag dan niets overschreven worden),
    /// anders komt de foutmelding gewoon als melding terug (enkel lezen kan geen kwaad).
    public static async Task<string?> BewaarAllesAsync(IJSRuntime js, string bron, IReadOnlyCollection<string> stukken, bool voorSchrijven)
    {
        if (stukken.Count == 0)
        {
            return null;
        }

        try
        {
            foreach (var stuk in stukken)
            {
                await BewaarAsync(js, bron, stuk);
            }

            return Melding;
        }
        catch (InvalidOperationException ex)
        {
            if (voorSchrijven)
            {
                throw;
            }

            return ex.Message;
        }
    }

    /// Leest de ruwe tekst onder <paramref name="key"/>; null als er niets staat, of als de pagina ondertussen weg
    /// is (dan valt er sowieso niets meer te bewaren of te tonen).
    public static async Task<string?> LeesRuwAsync(IJSRuntime js, string key)
    {
        try
        {
            return await js.InvokeAsync<string?>("localStorage.getItem", key);
        }
        catch (JSDisconnectedException)
        {
            return null;
        }
    }

    /// Alle apart bewaarde stukken (voor de back-up). Is de veiligheidskopie zelf onleesbaar, dan komt ze als
    /// één stuk terug - ook dan gaat er niets verloren.
    public static async Task<List<OnleesbaarStuk>> LeesAllesAsync(IJSRuntime js)
    {
        var bestaand = await LeesRuwAsync(js, Key);
        if (string.IsNullOrWhiteSpace(bestaand))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<OnleesbaarStuk>>(bestaand) ?? [];
        }
        catch (JsonException)
        {
            return [new OnleesbaarStuk { Bron = Key, Tijdstip = DateTime.UtcNow.ToString("o"), Inhoud = bestaand }];
        }
    }

    /// Leest een JSON-lijst element per element: elk leesbaar (en geldig) element komt in Leesbaar, elk ander
    /// element als ruwe tekst in Onleesbaar. Zo maakt één beschadigd element de rest niet onbruikbaar.
    /// Geeft null als de tekst helemaal geen JSON-lijst is.
    public static (List<T> Leesbaar, List<string> Onleesbaar)? LeesLijst<T>(string json, Func<T, bool>? isGeldig = null)
    {
        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(json);
        }
        catch (JsonException)
        {
            return null;
        }

        using (doc)
        {
            if (doc.RootElement.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            var leesbaar = new List<T>();
            var onleesbaar = new List<string>();
            foreach (var element in doc.RootElement.EnumerateArray())
            {
                try
                {
                    var item = element.Deserialize<T>();
                    if (item is not null && (isGeldig is null || isGeldig(item)))
                    {
                        leesbaar.Add(item);
                        continue;
                    }
                }
                catch (JsonException)
                {
                }

                onleesbaar.Add(element.GetRawText());
            }

            return (leesbaar, onleesbaar);
        }
    }
}
