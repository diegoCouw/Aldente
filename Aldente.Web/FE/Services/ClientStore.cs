using System.Text.Json;
using Aldente.Web.Models;
using Microsoft.JSInterop;

namespace Aldente.Web.Services;

/// Bewaart het klantenbestand (roadmap-stap 15) in de browseropslag - zelfde opzet als CatalogStore/
/// PrintSettingsStore: enkel lokaal per toestel, tot de gedeelde opslag (roadmap-stap 17) er is.
public sealed class ClientStore
{
    private const string Key = "aldente.clients";
    private readonly IJSRuntime _js;
    private bool _loaded;

    public ClientStore(IJSRuntime js)
    {
        _js = js;
    }

    public List<Client> Clients { get; private set; } = [];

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
                Clients = opgeslagen;
            }
        }
        catch (JSDisconnectedException)
        {
            // Opslag niet beschikbaar: bij een lege lijst blijven.
        }
    }

    /// Leest het klantenbestand in, klant per klant: een onleesbare klant wordt eerst apart bewaard (zie
    /// Veiligheidskopie) i.p.v. bij de volgende bewaaractie stil overschreven te worden (bevinding H1 van de
    /// audit van 2026-12-19). null = er is nog nooit iets bewaard.
    private async Task<List<Client>?> LeesOpslagAsync(bool voorSchrijven)
    {
        var json = await Veiligheidskopie.LeesRuwAsync(_js, Key);
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        var gelezen = Veiligheidskopie.LeesLijst<Client>(json, c => !string.IsNullOrWhiteSpace(c.Id) && c.Name is not null);
        List<string> onleesbaar = gelezen is null ? [json] : gelezen.Value.Onleesbaar;
        LaadProbleem = await Veiligheidskopie.BewaarAllesAsync(_js, Key, onleesbaar, voorSchrijven) ?? LaadProbleem;

        var lijst = gelezen?.Leesbaar ?? [];
        foreach (var c in lijst)
        {
            c.Street ??= "";
            c.PostalCode ??= "";
            c.City ??= "";
        }

        return lijst;
    }

    /// Bewaart de klantgegevens van de offerte als klant: bestaat er al een klant met dezelfde naam
    /// (hoofdletterongevoelig), dan wordt die bijgewerkt i.p.v. verdubbeld.
    public Task<Client> SaveFromQuoteAsync(Quote quote) =>
        SaveFieldsAsync(quote.CustomerName, quote.Street, quote.PostalCode, quote.City, quote.Phone, quote.Email);

    /// Zelfde als <see cref="SaveFromQuoteAsync"/>, maar vanuit losse velden (bv. vanuit CustomerEditDialog,
    /// die met een eigen kopie werkt in plaats van rechtstreeks met de offerte).
    public async Task<Client> SaveFieldsAsync(string name, string street, string postalCode, string city, string? phone, string? email)
    {
        var existing = FindByName(name);
        var client = existing ?? new Client { Id = Guid.NewGuid().ToString("N") };
        client.Name = name.Trim();
        client.Street = street;
        client.PostalCode = postalCode;
        client.City = city;
        client.Phone = phone;
        client.Email = email;

        if (existing is null)
        {
            Clients.Add(client);
        }

        // Bewust een echte "await" i.p.v. ".ContinueWith(_ => client)": dat liet een fout uit SaveAsync (bv.
        // een volle opslag) stilletjes verdwijnen zonder de aanroeper te bereiken (bevinding 7 van de audit
        // van 2026-12-18) - met een await propageert zo'n fout gewoon normaal naar de aanroeper.
        await SaveAsync();
        return client;
    }

    public async Task RemoveAsync(string id)
    {
        // Eerst samenvoegen met de opslag, dan pas verwijderen - anders zou de samenvoeging in SaveAsync de
        // net verwijderde klant alsnog terugzetten (die staat op dat moment nog in de opslag van een eventueel
        // ander venster/tabblad, zie bevinding 6 van de audit van 2026-12-18).
        await MergeFromStorageAsync();
        Clients.RemoveAll(c => c.Id == id);
        await PersistAsync();
    }

    /// Nieuwe klant rechtstreeks aanmaken (vanuit het klantenscherm, los van een offerte). Faalt stil bij een
    /// lege naam of een naam die al bestaat (hoofdletterongevoelig) - net als de andere lijsten (CatalogStore).
    public Task AddClientAsync(string name, string street, string postalCode, string city, string? phone, string? email)
    {
        var trimmed = name.Trim();
        if (trimmed.Length == 0 || FindByName(trimmed) is not null)
        {
            return Task.CompletedTask;
        }

        Clients.Add(new Client
        {
            Id = Guid.NewGuid().ToString("N"),
            Name = trimmed,
            Street = street,
            PostalCode = postalCode,
            City = city,
            Phone = phone,
            Email = email,
        });
        return SaveAsync();
    }

    /// Bestaande klant bijwerken op basis van zijn Id (ook een naamswijziging/hernoemen), i.p.v. zoeken op naam
    /// zoals <see cref="SaveFieldsAsync"/> - anders zou een hernoeming een nieuwe klant aanmaken i.p.v. de
    /// bestaande bij te werken.
    public Task UpdateClientAsync(string id, string name, string street, string postalCode, string city, string? phone, string? email)
    {
        var client = Clients.FirstOrDefault(c => c.Id == id);
        var trimmed = name.Trim();
        if (client is null || trimmed.Length == 0)
        {
            return Task.CompletedTask;
        }

        client.Name = trimmed;
        client.Street = street;
        client.PostalCode = postalCode;
        client.City = city;
        client.Phone = phone;
        client.Email = email;
        return SaveAsync();
    }

    /// Vult de klantgegevens van de offerte met die van de gekozen klant (kopie, geen verwijzing).
    public static void ApplyToQuote(Client client, Quote quote)
    {
        quote.CustomerName = client.Name;
        quote.Street = client.Street;
        quote.PostalCode = client.PostalCode;
        quote.City = client.City;
        quote.Phone = client.Phone;
        quote.Email = client.Email;
    }

    /// Voegt klanten uit een back-upbestand samen met het bestaande klantenbestand (zie "Mijn offertes" -
    /// back-up inlezen). Een klant die al bestaat (zelfde Id, of zelfde naam hoofdletterongevoelig) wordt niet
    /// overschreven - net als MergeGroupCatalogAsync/MergeBrandsAsync in CatalogStore.
    public async Task<int> MergeAsync(IEnumerable<Client> other)
    {
        var knownIds = new HashSet<string>(Clients.Select(c => c.Id));
        var added = 0;
        foreach (var client in other)
        {
            if (knownIds.Contains(client.Id) || FindByName(client.Name) is not null)
            {
                continue;
            }

            Clients.Add(client);
            knownIds.Add(client.Id);
            added++;
        }

        if (added > 0)
        {
            await SaveAsync();
        }

        return added;
    }

    private Client? FindByName(string name)
    {
        var trimmed = name.Trim();
        if (trimmed.Length == 0)
        {
            return null;
        }

        return Clients.FirstOrDefault(c => c.Name.Equals(trimmed, StringComparison.OrdinalIgnoreCase));
    }

    /// Leest de opslag opnieuw in en voegt elke klant die enkel daar staat (door een ander venster/tabblad
    /// toegevoegd, nog niet in dit venster z'n geheugen) toe - anders overschrijft dit venster die klant
    /// stilletjes bij de volgende keer bewaren (bevinding 6 van de audit van 2026-12-18).
    private async Task MergeFromStorageAsync()
    {
        List<Client>? opgeslagen;
        try
        {
            opgeslagen = await LeesOpslagAsync(voorSchrijven: true);
        }
        catch (JSDisconnectedException)
        {
            return;
        }

        if (opgeslagen is not null)
        {
            var bekendeIds = new HashSet<string>(Clients.Select(c => c.Id));
            foreach (var client in opgeslagen)
            {
                if (!bekendeIds.Contains(client.Id))
                {
                    Clients.Add(client);
                }
            }
        }
    }

    private async Task PersistAsync()
    {
        try
        {
            var json = JsonSerializer.Serialize(Clients);
            await _js.InvokeVoidAsync("localStorage.setItem", Key, json);
        }
        catch (JSDisconnectedException)
        {
            // Pagina is ondertussen weg: niets meer te bewaren.
        }
        catch (JSException)
        {
            // Zelfde nette melding als QuoteRepository - voorheen liet dit (via SaveAsync().ContinueWith, zie
            // SaveFieldsAsync) een fout stilletjes verdwijnen, zonder dat de klant echt bewaard werd en zonder
            // enige melding (bevinding 7 van de audit van 2026-12-18).
            throw new InvalidOperationException(
                "De klant kon niet bewaard worden: de opslag van de browser is niet beschikbaar of vol.");
        }
    }

    private async Task SaveAsync()
    {
        await MergeFromStorageAsync();
        await PersistAsync();
    }
}
