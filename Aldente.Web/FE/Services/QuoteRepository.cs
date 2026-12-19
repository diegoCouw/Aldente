using System.Text.Json;
using Aldente.Web.Models;
using Microsoft.JSInterop;

namespace Aldente.Web.Services;

/// Bewaart de opgeslagen offertes ("Mijn offertes") in de browseropslag. De methodes zijn bewust asynchroon
/// zodat hier later een .NET API (gedeeld tussen pc's en gsm's, roadmap-stap 19) achter kan zonder dat de
/// rest van de app verandert.
public sealed class QuoteRepository
{
    private const string Key = "aldente.quotes";
    private readonly IJSRuntime _js;
    private bool _loaded;

    public QuoteRepository(IJSRuntime js)
    {
        _js = js;
    }

    /// Alle opgeslagen offertes, laatst opgeslagen eerst.
    public List<SavedQuote> Items { get; private set; } = new();

    /// Melding voor de gebruiker als er bij het inlezen iets niet gelezen kon worden (zie Veiligheidskopie).
    public string? LaadProbleem { get; private set; }

    public async Task EnsureLoadedAsync()
    {
        if (_loaded)
        {
            return;
        }

        _loaded = true;

        try
        {
            var opgeslagen = await LeesOpslagAsync(voorSchrijven: false);
            if (opgeslagen is not null)
            {
                Items = opgeslagen;
            }
        }
        catch (JSDisconnectedException)
        {
            // Opslag niet beschikbaar: met een lege lijst starten.
        }
    }

    /// Bewaart (of overschrijft) een offerte; kent een id toe als die er nog niet is. Geeft de nieuwe record terug.
    public async Task<SavedQuote> SaveAsync(Quote quote)
    {
        quote.Id ??= Guid.NewGuid().ToString();
        var record = new SavedQuote
        {
            Id = quote.Id,
            SavedAt = DateTime.UtcNow.ToString("o"),
            Quote = Clone(quote),
        };

        var fresh = await MergedWithStorageAsync();
        await PersistAsync(fresh.Where(r => r.Id != record.Id).Prepend(record).ToList());
        return record;
    }

    public async Task RemoveAsync(string id)
    {
        // Eerst samenvoegen met de opslag, dan pas verwijderen - anders zou de net verwijderde offerte alsnog
        // terugkomen uit een niet-gewiste kopie in de opslag (bevinding 6 van de audit van 2026-12-18).
        var fresh = await MergedWithStorageAsync();
        await PersistAsync(fresh.Where(r => r.Id != id).ToList());
    }

    /// Leest de opgeslagen offertes in, offerte per offerte: een onleesbare offerte wordt eerst apart bewaard
    /// (zie Veiligheidskopie) i.p.v. ze - en voorheen alle andere mee - bij de volgende bewaaractie stil te
    /// overschrijven (bevinding H1 van de audit van 2026-12-19). null = er is nog nooit iets bewaard.
    /// Met <paramref name="voorSchrijven"/> gooit dit een InvalidOperationException als het apart bewaren
    /// niet lukt: dan mag er niets overschreven worden.
    private async Task<List<SavedQuote>?> LeesOpslagAsync(bool voorSchrijven)
    {
        var json = await Veiligheidskopie.LeesRuwAsync(_js, Key);
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        var gelezen = Veiligheidskopie.LeesLijst<SavedQuote>(json, r => !string.IsNullOrWhiteSpace(r.Id) && r.Quote is not null);
        List<string> onleesbaar = gelezen is null ? [json] : gelezen.Value.Onleesbaar;
        LaadProbleem = await Veiligheidskopie.BewaarAllesAsync(_js, Key, onleesbaar, voorSchrijven) ?? LaadProbleem;

        var lijst = gelezen?.Leesbaar ?? [];
        foreach (var r in lijst)
        {
            QuoteHerstel.MaakVolledig(r.Quote);
        }

        return lijst;
    }

    /// Leest de opslag opnieuw in en voegt elke offerte die enkel daar staat (door een ander venster/tabblad
    /// bewaard, nog niet in dit venster z'n geheugen) toe aan een momentopname van <see cref="Items"/> - anders
    /// overschrijft dit venster zo'n offerte stilletjes bij de volgende keer bewaren.
    private async Task<List<SavedQuote>> MergedWithStorageAsync()
    {
        var merged = new List<SavedQuote>(Items);
        List<SavedQuote>? opgeslagen;
        try
        {
            opgeslagen = await LeesOpslagAsync(voorSchrijven: true);
        }
        catch (JSDisconnectedException)
        {
            return merged;
        }

        if (opgeslagen is not null)
        {
            var bekendeIds = new HashSet<string>(merged.Select(r => r.Id));
            foreach (var r in opgeslagen)
            {
                if (!bekendeIds.Contains(r.Id))
                {
                    merged.Add(r);
                }
            }
        }

        return merged;
    }

    /// Nummers van de opgeslagen offertes die dit merk+meubel al gebruiken (voor de stockdatabank-waarschuwing
    /// "wordt reeds gebruikt" - zie StockDatabasePage en GroupEditDialog). `excludeId` laat toe de offerte die
    /// je zelf aan het bewerken bent over te slaan.
    public IReadOnlyList<string> QuoteNumbersUsing(string? brand, string? description, string? excludeId = null)
    {
        if (string.IsNullOrWhiteSpace(brand) || string.IsNullOrWhiteSpace(description))
        {
            return [];
        }

        return Items
            .Where(r => r.Id != excludeId)
            .Where(r => r.Quote.Groups.SelectMany(g => g.Lines).Any(l =>
                (l.Brand ?? "").Equals(brand, StringComparison.OrdinalIgnoreCase) &&
                (l.Description ?? "").Equals(description, StringComparison.OrdinalIgnoreCase)))
            .Select(r => r.Quote.Number)
            .Distinct()
            .ToList();
    }

    /// Voegt offertes uit een back-upbestand samen met de bestaande; bij dezelfde id wint de recentste.
    public async Task<(int Added, int Updated)> MergeAsync(List<SavedQuote> records)
    {
        var byId = Items.ToDictionary(r => r.Id);
        var added = 0;
        var updated = 0;
        foreach (var r in records)
        {
            if (!byId.TryGetValue(r.Id, out var existing))
            {
                byId[r.Id] = r;
                added++;
            }
            else if (string.CompareOrdinal(r.SavedAt, existing.SavedAt) > 0)
            {
                byId[r.Id] = r;
                updated++;
            }
        }

        await PersistAsync([.. byId.Values]);
        return (added, updated);
    }

    private async Task PersistAsync(List<SavedQuote> list)
    {
        var sorted = list.OrderByDescending(r => r.SavedAt, StringComparer.Ordinal).ToList();
        var json = JsonSerializer.Serialize(sorted);

        try
        {
            await _js.InvokeVoidAsync("localStorage.setItem", Key, json);
        }
        catch (JSDisconnectedException)
        {
            // Pagina is ondertussen weg: niets meer te bewaren.
            return;
        }
        catch (JSException)
        {
            throw new InvalidOperationException(
                "De offerte kon niet bewaard worden: de opslag van de browser is niet beschikbaar of vol.");
        }

        Items = sorted;
    }

    private static Quote Clone(Quote quote) =>
        JsonSerializer.Deserialize<Quote>(JsonSerializer.Serialize(quote))!;
}
