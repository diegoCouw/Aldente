using System.Text.Json;
using Aldente.Web.Models;
using Microsoft.JSInterop;

namespace Aldente.Web.Services;

/// Bewaart de zelf-beheerde lijsten (groepsnamen, merken/meubels) in de browseropslag, onder dezelfde
/// sleutels als de Angular-legacy. Enkel lokaal per toestel, zoals het concept en de afdrukinstellingen.
public sealed class CatalogStore
{
    private const string GroupsKey = "aldente.groups";
    private const string BrandsKey = "aldente.brands";
    private readonly IJSRuntime _js;
    private bool _loaded;

    public CatalogStore(IJSRuntime js)
    {
        _js = js;
    }

    public List<string> GroupCatalog { get; private set; } = [.. QuoteFactory.DefaultGroupCatalog];

    /// Merk -> meubels die er al voor gebruikt zijn (voor de meubel-suggesties bij een regel).
    public Dictionary<string, List<string>> BrandCatalog { get; private set; } = CloneDefaultBrandCatalog();

    public async Task EnsureLoadedAsync()
    {
        if (_loaded)
        {
            return;
        }

        _loaded = true;

        try
        {
            var json = await _js.InvokeAsync<string?>("localStorage.getItem", GroupsKey);
            if (!string.IsNullOrWhiteSpace(json))
            {
                var data = JsonSerializer.Deserialize<List<string>>(json);
                if (data is not null)
                {
                    GroupCatalog = data;
                }
            }
        }
        catch (Exception ex) when (ex is JSDisconnectedException or JsonException)
        {
            // Opslag niet beschikbaar, of verouderde/corrupte data erin: bij de standaardlijst blijven.
        }

        try
        {
            var json = await _js.InvokeAsync<string?>("localStorage.getItem", BrandsKey);
            if (!string.IsNullOrWhiteSpace(json))
            {
                var data = JsonSerializer.Deserialize<Dictionary<string, List<string>>>(json);
                if (data is not null)
                {
                    BrandCatalog = data;
                }
            }
        }
        catch (Exception ex) when (ex is JSDisconnectedException or JsonException)
        {
            // Opslag niet beschikbaar, of verouderde/corrupte data erin: bij de standaardlijst blijven.
        }
    }

    // ---- groepen ----
    public Task AddGroupAsync(string name)
    {
        var trimmed = name.Trim();
        if (trimmed.Length == 0 || GroupCatalog.Any(g => g.Equals(trimmed, StringComparison.OrdinalIgnoreCase)))
        {
            return Task.CompletedTask;
        }

        GroupCatalog.Add(trimmed);
        return SaveGroupsAsync();
    }

    public Task RemoveGroupAsync(string name)
    {
        GroupCatalog.Remove(name);
        return SaveGroupsAsync();
    }

    public Task ResetGroupCatalogAsync()
    {
        GroupCatalog = [.. QuoteFactory.DefaultGroupCatalog];
        return SaveGroupsAsync();
    }

    // ---- merken en meubels ----
    public Task AddBrandAsync(string name)
    {
        var trimmed = name.Trim();
        if (trimmed.Length == 0 || FindBrandKey(trimmed) is not null)
        {
            return Task.CompletedTask;
        }

        BrandCatalog[trimmed] = [];
        return SaveBrandsAsync();
    }

    public Task RemoveBrandAsync(string brand)
    {
        BrandCatalog.Remove(brand);
        return SaveBrandsAsync();
    }

    public Task AddBrandItemAsync(string brand, string item)
    {
        var key = FindBrandKey(brand);
        var trimmed = item.Trim();
        if (key is null || trimmed.Length == 0 || BrandCatalog[key].Any(i => i.Equals(trimmed, StringComparison.OrdinalIgnoreCase)))
        {
            return Task.CompletedTask;
        }

        BrandCatalog[key].Add(trimmed);
        return SaveBrandsAsync();
    }

    public Task RemoveBrandItemAsync(string brand, string item)
    {
        var key = FindBrandKey(brand);
        if (key is not null)
        {
            BrandCatalog[key].Remove(item);
        }

        return SaveBrandsAsync();
    }

    public Task ResetBrandCatalogAsync()
    {
        BrandCatalog = CloneDefaultBrandCatalog();
        return SaveBrandsAsync();
    }

    /// Meubels die al eens voor dit merk gebruikt zijn (suggesties bij "Meubel"); onbekend merk = leeg.
    public IReadOnlyList<string> ItemsFor(string? brand)
    {
        var key = FindBrandKey(brand ?? "");
        return key is null ? [] : BrandCatalog[key];
    }

    /// Onthoudt de merken en meubels die al op de offerte ingevuld staan (aanroepen na elke wijziging aan
    /// het formulier, net als in de Angular-legacy): zo moet je een merk niet apart "toevoegen" om het later
    /// als suggestie terug te zien.
    public Task LearnFromQuoteAsync(Quote quote)
    {
        var changed = false;
        foreach (var line in quote.Groups.SelectMany(g => g.Lines))
        {
            var brand = line.Brand?.Trim();
            if (string.IsNullOrEmpty(brand))
            {
                continue;
            }

            var key = FindBrandKey(brand);
            if (key is null)
            {
                key = brand;
                BrandCatalog[key] = [];
                changed = true;
            }

            var item = line.Description?.Trim();
            if (!string.IsNullOrEmpty(item) && !BrandCatalog[key].Any(i => i.Equals(item, StringComparison.OrdinalIgnoreCase)))
            {
                BrandCatalog[key].Add(item);
                changed = true;
            }
        }

        return changed ? SaveBrandsAsync() : Task.CompletedTask;
    }

    /// Voegt groepen uit een back-upbestand samen met de bestaande lijst (zie "Mijn offertes" - back-up inlezen).
    public Task MergeGroupCatalogAsync(IEnumerable<string> other)
    {
        var known = new HashSet<string>(GroupCatalog.Select(g => g.ToLowerInvariant()));
        foreach (var name in other)
        {
            if (known.Add(name.ToLowerInvariant()))
            {
                GroupCatalog.Add(name);
            }
        }

        return SaveGroupsAsync();
    }

    /// Voegt merken/meubels uit een back-upbestand samen met de bestaande lijst (zie "Mijn offertes" - back-up inlezen).
    public Task MergeBrandsAsync(Dictionary<string, List<string>> other)
    {
        foreach (var (brand, items) in other)
        {
            var key = FindBrandKey(brand) ?? brand;
            if (!BrandCatalog.ContainsKey(key))
            {
                BrandCatalog[key] = [];
            }

            var known = new HashSet<string>(BrandCatalog[key].Select(i => i.ToLowerInvariant()));
            foreach (var item in items)
            {
                if (known.Add(item.ToLowerInvariant()))
                {
                    BrandCatalog[key].Add(item);
                }
            }
        }

        return SaveBrandsAsync();
    }

    private string? FindBrandKey(string brand)
    {
        var trimmed = brand.Trim();
        return BrandCatalog.Keys.FirstOrDefault(b => b.Equals(trimmed, StringComparison.OrdinalIgnoreCase));
    }

    private async Task SaveGroupsAsync()
    {
        try
        {
            var json = JsonSerializer.Serialize(GroupCatalog);
            await _js.InvokeVoidAsync("localStorage.setItem", GroupsKey, json);
        }
        catch (JSDisconnectedException)
        {
            // Pagina is ondertussen weg: niets meer te bewaren.
        }
    }

    private async Task SaveBrandsAsync()
    {
        try
        {
            var json = JsonSerializer.Serialize(BrandCatalog);
            await _js.InvokeVoidAsync("localStorage.setItem", BrandsKey, json);
        }
        catch (JSDisconnectedException)
        {
            // Pagina is ondertussen weg: niets meer te bewaren.
        }
    }

    private static Dictionary<string, List<string>> CloneDefaultBrandCatalog() =>
        QuoteFactory.DefaultBrandCatalog.ToDictionary(kv => kv.Key, kv => kv.Value.ToList());
}
