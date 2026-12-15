using System.Text.Json;
using Aldente.Web.Models;
using Microsoft.JSInterop;

namespace Aldente.Web.Services;

/// Bewaart de zelf-beheerde lijsten (groepsnamen, merken/meubels/stockdatabank) in de browseropslag, onder
/// dezelfde sleutels als de Angular-legacy. Enkel lokaal per toestel, zoals het concept en de afdrukinstellingen.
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

    /// Merk -> meubels (met categorie/prijs/afmetingen) die er al voor gebruikt zijn (stockdatabank).
    public Dictionary<string, List<CatalogItem>> BrandCatalog { get; private set; } = CloneDefaultBrandCatalog();

    /// Merk -> zelf aangemaakte categorieën (stockdatabank, drill-down merk -> categorie -> meubel): een
    /// categorie bestaat hier ook zonder dat er al een meubel in zit, in tegenstelling tot CatalogItem.Category
    /// dat enkel het label op één meubel is.
    public Dictionary<string, List<string>> CategoriesByBrand { get; private set; } = DeriveCategoriesFromItems(CloneDefaultBrandCatalog());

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
                await LoadBrandsAsync(json);
            }
        }
        catch (JSDisconnectedException)
        {
            // Opslag niet beschikbaar: bij de standaardlijst blijven.
        }
    }

    /// Leest de stockdatabank uit `json`, met drie oplopend oudere formaten die elk geprobeerd worden tot er
    /// één lukt: het huidige (merken+meubels én de zelf aangemaakte categorieën samen), het formaat van vóór
    /// de categorieën-uitbreiding (enkel merken+meubels, categorieën worden dan afgeleid uit de meubels zelf),
    /// en het formaat van vóór de stockdatabank-uitbreiding (enkel merk -> lijst van meubelnamen). Lukt geen
    /// enkel formaat (echt corrupte data), dan blijft de standaardlijst gewoon staan.
    private async Task LoadBrandsAsync(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("Brands", out _))
            {
                var data = JsonSerializer.Deserialize<StoredCatalogData>(json);
                if (data is not null)
                {
                    BrandCatalog = data.Brands;
                    CategoriesByBrand = data.Categories;
                }

                return;
            }
        }
        catch (JsonException)
        {
            // Totaal onleesbare JSON: hieronder nog de oudere formaten proberen (zelfde als bij corrupte data).
        }

        try
        {
            var data = JsonSerializer.Deserialize<Dictionary<string, List<CatalogItem>>>(json);
            if (data is not null)
            {
                BrandCatalog = data;
                CategoriesByBrand = DeriveCategoriesFromItems(data);
                await SaveBrandsAsync();
            }

            return;
        }
        catch (JsonException)
        {
            // Formaat van vóór de stockdatabank-uitbreiding (enkel merk -> lijst van meubelnamen): hieronder proberen.
        }

        try
        {
            var legacy = JsonSerializer.Deserialize<Dictionary<string, List<string>>>(json);
            if (legacy is not null)
            {
                BrandCatalog = ConvertLegacyBrandCatalog(legacy);
                CategoriesByBrand = new();
                await SaveBrandsAsync();
            }
        }
        catch (JsonException)
        {
            // Verouderde/corrupte data: bij de standaardlijst blijven.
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

    // ---- merken en meubels (stockdatabank) ----
    public Task AddBrandAsync(string name)
    {
        var trimmed = name.Trim();
        if (trimmed.Length == 0 || FindBrandKey(trimmed) is not null)
        {
            return Task.CompletedTask;
        }

        BrandCatalog[trimmed] = [];
        CategoriesByBrand[trimmed] = [];
        return SaveBrandsAsync();
    }

    public Task RemoveBrandAsync(string brand)
    {
        BrandCatalog.Remove(brand);
        CategoriesByBrand.Remove(brand);
        return SaveBrandsAsync();
    }

    /// Hernoemt een merk; mislukt stil als het nieuwe merk al bestaat (dan zou je twee merken moeten samenvoegen,
    /// wat hier bewust niet automatisch gebeurt).
    public Task RenameBrandAsync(string oldName, string newName)
    {
        var key = FindBrandKey(oldName);
        var trimmed = newName.Trim();
        if (key is null || trimmed.Length == 0)
        {
            return Task.CompletedTask;
        }

        var isSameBrand = key.Equals(trimmed, StringComparison.OrdinalIgnoreCase);
        if (!isSameBrand && FindBrandKey(trimmed) is not null)
        {
            return Task.CompletedTask;
        }

        var items = BrandCatalog[key];
        BrandCatalog.Remove(key);
        BrandCatalog[trimmed] = items;
        if (CategoriesByBrand.Remove(key, out var categories))
        {
            CategoriesByBrand[trimmed] = categories;
        }

        return SaveBrandsAsync();
    }

    /// Categorieën die zelf voor dit merk aangemaakt zijn (stockdatabank-drilldown): een categorie staat hier
    /// ook zonder dat er al een meubel in zit. Onbekend merk = leeg.
    public IReadOnlyList<string> CategoriesFor(string? brand)
    {
        var key = FindBrandKey(brand ?? "");
        return key is null ? [] : (CategoriesByBrand.TryGetValue(key, out var categories) ? categories : []);
    }

    public Task AddCategoryAsync(string brand, string category)
    {
        var key = FindBrandKey(brand);
        var trimmed = category.Trim();
        if (key is null || trimmed.Length == 0)
        {
            return Task.CompletedTask;
        }

        if (!CategoriesByBrand.TryGetValue(key, out var list))
        {
            list = [];
            CategoriesByBrand[key] = list;
        }

        if (list.Any(c => c.Equals(trimmed, StringComparison.OrdinalIgnoreCase)))
        {
            return Task.CompletedTask;
        }

        list.Add(trimmed);
        return SaveBrandsAsync();
    }

    /// Verwijdert enkel de categorie uit de lijst; een meubel dat er nog aan toegekend is, behoudt zijn
    /// `Category`-veld gewoon (komt dan terug tussen "Geen categorie" te staan, net als een nooit toegekend meubel).
    public Task RemoveCategoryAsync(string brand, string category)
    {
        var key = FindBrandKey(brand);
        if (key is not null && CategoriesByBrand.TryGetValue(key, out var list))
        {
            list.RemoveAll(c => c.Equals(category, StringComparison.OrdinalIgnoreCase));
        }

        return SaveBrandsAsync();
    }

    /// Hernoemt een categorie; mislukt stil als de nieuwe naam al een andere categorie van hetzelfde merk is.
    /// Meubels die de oude naam droegen, krijgen automatisch de nieuwe naam mee.
    public Task RenameCategoryAsync(string brand, string oldName, string newName)
    {
        var key = FindBrandKey(brand);
        var trimmed = newName.Trim();
        if (key is null || trimmed.Length == 0 || !CategoriesByBrand.TryGetValue(key, out var list))
        {
            return Task.CompletedTask;
        }

        var isSameCategory = oldName.Equals(trimmed, StringComparison.OrdinalIgnoreCase);
        if (!isSameCategory && list.Any(c => c.Equals(trimmed, StringComparison.OrdinalIgnoreCase)))
        {
            return Task.CompletedTask;
        }

        var index = list.FindIndex(c => c.Equals(oldName, StringComparison.OrdinalIgnoreCase));
        if (index < 0)
        {
            return Task.CompletedTask;
        }

        list[index] = trimmed;
        foreach (var item in BrandCatalog[key].Where(i => i.Category?.Equals(oldName, StringComparison.OrdinalIgnoreCase) == true))
        {
            item.Category = trimmed;
        }

        return SaveBrandsAsync();
    }

    public Task AddBrandItemAsync(string brand, string item)
    {
        var key = FindBrandKey(brand);
        var trimmed = item.Trim();
        if (key is null || trimmed.Length == 0 || FindItem(key, trimmed) is not null)
        {
            return Task.CompletedTask;
        }

        BrandCatalog[key].Add(new CatalogItem { Name = trimmed });
        return SaveBrandsAsync();
    }

    public Task RemoveBrandItemAsync(string brand, string item)
    {
        var key = FindBrandKey(brand);
        if (key is not null)
        {
            BrandCatalog[key].RemoveAll(i => i.Name.Equals(item, StringComparison.OrdinalIgnoreCase));
        }

        return SaveBrandsAsync();
    }

    /// Werkt een bestaand meubel volledig bij (naam, categorie, prijs, afmetingen); mislukt stil als de nieuwe
    /// naam al bij een ander meubel van hetzelfde merk in gebruik is.
    public Task UpdateBrandItemAsync(string brand, string oldName, CatalogItem updated)
    {
        var key = FindBrandKey(brand);
        var item = key is null ? null : FindItem(key, oldName);
        var trimmedName = updated.Name.Trim();
        if (key is null || item is null || trimmedName.Length == 0)
        {
            return Task.CompletedTask;
        }

        var isSameItem = trimmedName.Equals(oldName, StringComparison.OrdinalIgnoreCase);
        if (!isSameItem && FindItem(key, trimmedName) is not null)
        {
            return Task.CompletedTask;
        }

        item.Name = trimmedName;
        item.Category = string.IsNullOrWhiteSpace(updated.Category) ? null : updated.Category.Trim();
        item.Price = updated.Price;
        item.Dim = updated.Dim;
        item.DimUnit = updated.DimUnit;

        // Veiligheidsnet: een categorie die hier (bv. via een back-up) ineens op een meubel verschijnt, komt ook
        // meteen in de zelf beheerde categorielijst van het merk te staan, zodat ze bij het drillen zichtbaar is.
        if (item.Category is not null)
        {
            if (!CategoriesByBrand.TryGetValue(key, out var categories))
            {
                categories = [];
                CategoriesByBrand[key] = categories;
            }

            if (!categories.Any(c => c.Equals(item.Category, StringComparison.OrdinalIgnoreCase)))
            {
                categories.Add(item.Category);
            }
        }

        return SaveBrandsAsync();
    }

    public Task ResetBrandCatalogAsync()
    {
        BrandCatalog = CloneDefaultBrandCatalog();
        CategoriesByBrand = DeriveCategoriesFromItems(BrandCatalog);
        return SaveBrandsAsync();
    }

    /// Meubels die al eens voor dit merk gebruikt zijn (suggesties/stockdatabank bij "Meubel"); onbekend merk = leeg.
    public IReadOnlyList<CatalogItem> ItemsFor(string? brand)
    {
        var key = FindBrandKey(brand ?? "");
        return key is null ? [] : BrandCatalog[key];
    }

    /// Onthoudt de merken en meubels die al op de offerte ingevuld staan (aanroepen na elke wijziging aan
    /// het formulier, net als in de Angular-legacy): zo moet je een merk niet apart "toevoegen" om het later
    /// als suggestie terug te zien. Enkel de naam wordt bijgeleerd, zonder categorie/prijs/afmetingen: die vul
    /// je zelf aan in de stockdatabank als je dat meubel voortaan met standaardwaarden wilt kunnen kiezen.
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
            if (!string.IsNullOrEmpty(item) && FindItem(key, item) is null)
            {
                BrandCatalog[key].Add(new CatalogItem { Name = item });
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

    /// Voegt merken/meubels uit een back-upbestand samen met de bestaande lijst (zie "Mijn offertes" - back-up
    /// inlezen). Een meubel dat al bestaat (zelfde naam, zelfde merk) wordt niet overschreven.
    public Task MergeBrandsAsync(Dictionary<string, List<CatalogItem>> other)
    {
        foreach (var (brand, items) in other)
        {
            var key = FindBrandKey(brand) ?? brand;
            if (!BrandCatalog.ContainsKey(key))
            {
                BrandCatalog[key] = [];
            }

            if (!CategoriesByBrand.ContainsKey(key))
            {
                CategoriesByBrand[key] = [];
            }

            foreach (var item in items)
            {
                if (FindItem(key, item.Name) is null)
                {
                    BrandCatalog[key].Add(item);
                    if (item.Category is not null && !CategoriesByBrand[key].Any(c => c.Equals(item.Category, StringComparison.OrdinalIgnoreCase)))
                    {
                        CategoriesByBrand[key].Add(item.Category);
                    }
                }
            }
        }

        return SaveBrandsAsync();
    }

    /// Zet het back-upformaat van vóór de stockdatabank-uitbreiding (enkel merk -> lijst van meubelnamen) om
    /// naar het huidige formaat, voor het inlezen van een oude back-up.
    public static Dictionary<string, List<CatalogItem>> ConvertLegacyBrandCatalog(Dictionary<string, List<string>> legacy) =>
        legacy.ToDictionary(kv => kv.Key, kv => kv.Value.Select(n => new CatalogItem { Name = n }).ToList());

    /// Bouwt een startlijst categorieën per merk op uit wat de meubels zelf al als `Category` droegen (migratie
    /// vanaf het formaat van vóór de categorieën-uitbreiding, zodat die niet verloren gaan/opnieuw ingetypt
    /// moeten worden).
    private static Dictionary<string, List<string>> DeriveCategoriesFromItems(Dictionary<string, List<CatalogItem>> brands) =>
        brands.ToDictionary(
            kv => kv.Key,
            kv => kv.Value
                .Select(i => i.Category)
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Select(c => c!)
                .ToList());

    /// Opslagvorm van de stockdatabank sinds de categorieën-uitbreiding: merken+meubels én de zelf aangemaakte
    /// categorieën samen, zodat ze als één geheel bewaard/ingeladen worden. De naam "Brands" (i.p.v. gewoon de
    /// kale dictionary) maakt dit formaat herkenbaar t.o.v. het oudere formaat bij het inladen (zie LoadBrandsAsync).
    private sealed class StoredCatalogData
    {
        public Dictionary<string, List<CatalogItem>> Brands { get; set; } = new();
        public Dictionary<string, List<string>> Categories { get; set; } = new();
    }

    private CatalogItem? FindItem(string brandKey, string itemName) =>
        BrandCatalog[brandKey].FirstOrDefault(i => i.Name.Equals(itemName, StringComparison.OrdinalIgnoreCase));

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
            var data = new StoredCatalogData { Brands = BrandCatalog, Categories = CategoriesByBrand };
            var json = JsonSerializer.Serialize(data);
            await _js.InvokeVoidAsync("localStorage.setItem", BrandsKey, json);
        }
        catch (JSDisconnectedException)
        {
            // Pagina is ondertussen weg: niets meer te bewaren.
        }
    }

    private static Dictionary<string, List<CatalogItem>> CloneDefaultBrandCatalog() =>
        QuoteFactory.DefaultBrandCatalog.ToDictionary(
            kv => kv.Key,
            kv => kv.Value.Select(i => new CatalogItem
            {
                Name = i.Name,
                Category = i.Category,
                Price = i.Price,
                Dim = [.. i.Dim],
                DimUnit = i.DimUnit,
            }).ToList());
}
