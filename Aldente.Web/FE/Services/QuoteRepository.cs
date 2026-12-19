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
    public List<SavedQuote> Items
    {
        get => _items;
        private set
        {
            _items = value;
            _gebruik = null; // het overzicht hieronder is verouderd
        }
    }

    private List<SavedQuote> _items = new();

    /// Welke offertes (Id + nummer) elk merk+meubel gebruiken, één keer opgebouwd per versie van <see cref="Items"/>.
    /// Voorheen doorzocht <see cref="QuoteNumbersUsing"/> bij elke oproep alle regels van alle offertes - en de
    /// stockdatabank roept dat per meubel, bij elke toetsaanslag, op (bevinding L12 van de audit van 2026-12-19).
    private Dictionary<string, List<(string Id, string Number)>>? _gebruik;

    private static string GebruikSleutel(string brand, string description) => $"{brand}\u001F{description}";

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

    /// Leest de opslag opnieuw in (bv. vóór een back-up, zodat die ook bevat wat een ander venster/tabblad
    /// ondertussen bewaarde).
    public async Task HerlaadAsync()
    {
        var opgeslagen = await LeesOpslagAsync(voorSchrijven: false);
        if (opgeslagen is not null)
        {
            Items = opgeslagen.OrderByDescending(r => r.SavedAt, StringComparer.Ordinal).ToList();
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

        var fresh = await ActueleLijstAsync();
        await PersistAsync(fresh.Where(r => r.Id != record.Id).Prepend(record).ToList());
        return record;
    }

    public async Task RemoveAsync(string id)
    {
        var fresh = await ActueleLijstAsync();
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

    /// De actuele lijst om een wijziging op toe te passen: wat in de opslag staat is leidend (zoals een ander
    /// venster/tabblad het misschien ondertussen bewaarde). Voorheen werden enkel offertes met een onbekend Id
    /// uit de opslag toegevoegd, waardoor een bewerking of verwijdering in een ander venster bij de volgende
    /// bewaaractie hier stil ongedaan gemaakt werd - bevinding H2 van de audit van 2026-12-19. Niets bewaard
    /// (of de pagina is weg) = de lijst in het geheugen.
    private async Task<List<SavedQuote>> ActueleLijstAsync()
    {
        var opgeslagen = await LeesOpslagAsync(voorSchrijven: true);
        return opgeslagen ?? new List<SavedQuote>(Items);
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

        if (_gebruik is null)
        {
            _gebruik = new(StringComparer.OrdinalIgnoreCase);
            foreach (var r in Items)
            {
                foreach (var l in r.Quote.Groups.SelectMany(g => g.Lines))
                {
                    var sleutel = GebruikSleutel(l.Brand ?? "", l.Description ?? "");
                    if (!_gebruik.TryGetValue(sleutel, out var lijst))
                    {
                        _gebruik[sleutel] = lijst = [];
                    }

                    if (!lijst.Any(x => x.Id == r.Id))
                    {
                        lijst.Add((r.Id, r.Quote.Number));
                    }
                }
            }
        }

        return _gebruik.TryGetValue(GebruikSleutel(brand, description), out var gebruikt)
            ? gebruikt.Where(x => x.Id != excludeId).Select(x => x.Number).Distinct().ToList()
            : [];
    }

    /// Voegt offertes uit een back-upbestand samen met de bestaande; bij dezelfde id wint de recentste.
    public async Task<(int Added, int Updated)> MergeAsync(List<SavedQuote> records)
    {
        var byId = new Dictionary<string, SavedQuote>();
        foreach (var bestaand in await ActueleLijstAsync())
        {
            byId[bestaand.Id] = bestaand;
        }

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
