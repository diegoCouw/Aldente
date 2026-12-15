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
    public Task<Client> SaveFromQuoteAsync(Quote quote)
    {
        var existing = FindByName(quote.CustomerName);
        var client = existing ?? new Client { Id = Guid.NewGuid().ToString("N") };
        client.Name = quote.CustomerName.Trim();
        client.Street = quote.Street;
        client.PostalCode = quote.PostalCode;
        client.City = quote.City;
        client.Phone = quote.Phone;
        client.Email = quote.Email;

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
