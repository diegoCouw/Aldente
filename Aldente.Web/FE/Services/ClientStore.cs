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
                var data = JsonSerializer.Deserialize<List<Client>>(json);
                if (data is not null)
                {
                    Clients = data;
                }
            }
        }
        catch (Exception ex) when (ex is JSDisconnectedException or JsonException)
        {
            // Opslag niet beschikbaar, of verouderde/corrupte data erin: bij een lege lijst blijven.
        }
    }

    /// Bewaart de klantgegevens van de offerte als klant: bestaat er al een klant met dezelfde naam
    /// (hoofdletterongevoelig), dan wordt die bijgewerkt i.p.v. verdubbeld.
    public Task<Client> SaveFromQuoteAsync(Quote quote) =>
        SaveFieldsAsync(quote.CustomerName, quote.Street, quote.PostalCode, quote.City, quote.Phone, quote.Email);

    /// Zelfde als <see cref="SaveFromQuoteAsync"/>, maar vanuit losse velden (bv. vanuit CustomerEditDialog,
    /// die met een eigen kopie werkt in plaats van rechtstreeks met de offerte).
    public Task<Client> SaveFieldsAsync(string name, string street, string postalCode, string city, string? phone, string? email)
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

        return SaveAsync().ContinueWith(_ => client);
    }

    public Task RemoveAsync(string id)
    {
        Clients.RemoveAll(c => c.Id == id);
        return SaveAsync();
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
    public Task<int> MergeAsync(IEnumerable<Client> other)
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

        return added > 0 ? SaveAsync().ContinueWith(_ => added) : Task.FromResult(0);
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

    private async Task SaveAsync()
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
    }
}
