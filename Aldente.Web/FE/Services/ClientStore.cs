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

    /// Leest de opslag opnieuw in (bv. vóór een back-up).
    public async Task HerlaadAsync()
    {
        var opgeslagen = await LeesOpslagAsync(voorSchrijven: false);
        if (opgeslagen is not null)
        {
            Clients = opgeslagen;
        }
    }

    /// De bestaande klant met dezelfde naam (hoofdletterongevoelig), maar met andere gegevens (adres, telefoon of
    /// e-mail) dan hier opgegeven - null als er geen is of als alles al overeenkomt. Bevinding M12 van de audit
    /// van 2026-12-19 (beslist met Diego): bewaren onder een bestaande naam overschreef voorheen stil de gegevens
    /// van die klant (bv. twee verschillende "Jan Peeters"); de app vraagt nu eerst of dat de bedoeling is.
    /// Leest eerst de actuele opslag in.
    public async Task<Client?> ZoekMetAndereGegevensAsync(string name, string street, string postalCode, string city, string? phone, string? email)
    {
        await HerlaadAsync();
        var bestaand = FindByName(name);
        return bestaand is not null && VerschiltVan(bestaand, street, postalCode, city, phone, email) ? bestaand : null;
    }

    /// Of de opgegeven gegevens afwijken van die van de klant: hoofdletters, witruimte en de opmaak van het
    /// telefoonnummer tellen niet mee, een leeg veld is gelijk aan een ontbrekend.
    public static bool VerschiltVan(Client client, string street, string postalCode, string city, string? phone, string? email)
    {
        static string Tekst(string? s) => (s ?? "").Trim().ToLowerInvariant();
        static string Cijfers(string? s) => new((s ?? "").Where(char.IsDigit).ToArray());

        return Tekst(client.Street) != Tekst(street)
            || Tekst(client.PostalCode) != Tekst(postalCode)
            || Tekst(client.City) != Tekst(city)
            || Cijfers(client.Phone) != Cijfers(phone)
            || Tekst(client.Email) != Tekst(email);
    }

    /// Bewaart de klantgegevens van de offerte als klant: bestaat er al een klant met dezelfde naam
    /// (hoofdletterongevoelig), dan wordt die bijgewerkt i.p.v. verdubbeld (de aanroeper vraagt eerst
    /// bevestiging als de gegevens verschillen, zie <see cref="ZoekMetAndereGegevensAsync"/>).
    public Task<Client> SaveFromQuoteAsync(Quote quote) =>
        SaveFieldsAsync(quote.CustomerName, quote.Street, quote.PostalCode, quote.City, quote.Phone, quote.Email);

    /// Zelfde als <see cref="SaveFromQuoteAsync"/>, maar vanuit losse velden (bv. vanuit CustomerEditDialog,
    /// die met een eigen kopie werkt in plaats van rechtstreeks met de offerte).
    public async Task<Client> SaveFieldsAsync(string name, string street, string postalCode, string city, string? phone, string? email)
    {
        await VernieuwAsync();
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

        await PersistAsync();
        return client;
    }

    public async Task RemoveAsync(string id)
    {
        await VernieuwAsync();
        Clients.RemoveAll(c => c.Id == id);
        await PersistAsync();
    }

    /// Nieuwe klant rechtstreeks aanmaken (vanuit het klantenscherm, los van een offerte). Geeft een
    /// Nederlandstalige reden terug als het niet kan (lege naam, naam bestaat al), anders null - voorheen faalde
    /// dit stil en maakte het klantenscherm het formulier toch leeg (bevinding M6 van de audit van 2026-12-19).
    public async Task<string?> AddClientAsync(string name, string street, string postalCode, string city, string? phone, string? email)
    {
        await VernieuwAsync();
        var trimmed = name.Trim();
        if (trimmed.Length == 0)
        {
            return "Vul een naam in.";
        }

        if (FindByName(trimmed) is { } bestaand)
        {
            return $"Er bestaat al een klant met de naam \"{bestaand.Name}\". Pas die klant aan in de lijst hieronder, of kies een andere naam.";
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
        await PersistAsync();
        return null;
    }

    /// Bestaande klant bijwerken op basis van zijn Id (ook een naamswijziging/hernoemen), i.p.v. zoeken op naam
    /// zoals <see cref="SaveFieldsAsync"/> - anders zou een hernoeming een nieuwe klant aanmaken i.p.v. de
    /// bestaande bij te werken. Geeft een Nederlandstalige reden terug als het niet kan, anders null.
    public async Task<string?> UpdateClientAsync(string id, string name, string street, string postalCode, string city, string? phone, string? email)
    {
        await VernieuwAsync();
        var client = Clients.FirstOrDefault(c => c.Id == id);
        var trimmed = name.Trim();
        if (client is null)
        {
            return "Deze klant bestaat niet meer (misschien verwijderd in een ander venster).";
        }

        if (trimmed.Length == 0)
        {
            return "Vul een naam in.";
        }

        if (FindByName(trimmed) is { } ander && ander.Id != id)
        {
            return $"Er bestaat al een andere klant met de naam \"{ander.Name}\".";
        }

        client.Name = trimmed;
        client.Street = street;
        client.PostalCode = postalCode;
        client.City = city;
        client.Phone = phone;
        client.Email = email;
        await PersistAsync();
        return null;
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
        await VernieuwAsync();
        var knownIds = new HashSet<string>(Clients.Select(c => c.Id));
        var added = 0;
        foreach (var client in other)
        {
            if (client is null || string.IsNullOrWhiteSpace(client.Id) || string.IsNullOrWhiteSpace(client.Name)
                || knownIds.Contains(client.Id) || FindByName(client.Name) is not null)
            {
                continue;
            }

            client.Street ??= "";
            client.PostalCode ??= "";
            client.City ??= "";
            Clients.Add(client);
            knownIds.Add(client.Id);
            added++;
        }

        if (added > 0)
        {
            await PersistAsync();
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

    /// Neemt het actuele klantenbestand uit de opslag over vóór een wijziging erop toegepast wordt: wat een
    /// ander venster/tabblad ondertussen bewaarde (nieuwe klant, bewerking, verwijdering) blijft zo staan.
    /// Voorheen werden enkel klanten met een onbekend Id toegevoegd, waardoor een bewerking in een ander venster
    /// hier stil overschreven werd - bevinding H2 van de audit van 2026-12-19. Niets bewaard = de lijst in het
    /// geheugen blijft.
    private async Task VernieuwAsync()
    {
        var opgeslagen = await LeesOpslagAsync(voorSchrijven: true);
        if (opgeslagen is not null)
        {
            Clients = opgeslagen;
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
            // Zelfde nette melding als QuoteRepository - voorheen liet dit (via .ContinueWith, zie
            // SaveFieldsAsync) een fout stilletjes verdwijnen, zonder dat de klant echt bewaard werd en zonder
            // enige melding (bevinding 7 van de audit van 2026-12-18).
            throw new InvalidOperationException(
                "De klant kon niet bewaard worden: de opslag van de browser is niet beschikbaar of vol.");
        }
    }
}
