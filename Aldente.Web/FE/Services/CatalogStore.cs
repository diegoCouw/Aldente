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

    /// Vast merk voor meubels zonder specifieke fabrikant: altijd aanwezig, niet te verwijderen of te
    /// hernoemen (zie RemoveBrandAsync/RenameBrandAsync).
    public const string BrandlessBrand = "Merkloos";

    public CatalogStore(IJSRuntime js)
    {
        _js = js;
    }

    public List<string> GroupCatalog { get; private set; } = [.. QuoteFactory.DefaultGroupCatalog];

    /// Merk -> meubels (met prijs/marge/afmetingen) die er al voor gebruikt zijn (stockdatabank).
    public Dictionary<string, List<CatalogItem>> BrandCatalog { get; private set; } = CloneDefaultBrandCatalog();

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

        if (FindBrandKey(BrandlessBrand) is null)
        {
            // Veiligheidsnet voor opslag van vóór dit vaste merk bestond.
            BrandCatalog[BrandlessBrand] = [];
            await SaveBrandsAsync();
        }
    }

    /// Leest de stockdatabank uit `json`, met twee oplopend oudere formaten die elk geprobeerd worden tot er
    /// één lukt: het huidige (merken+meubels, eventueel met een oudere "Categories"-sleutel ernaast die dan
    /// genegeerd wordt), en het formaat van vóór de stockdatabank-uitbreiding (enkel merk -> lijst van
    /// meubelnamen). Lukt geen enkel formaat (echt corrupte data), dan blijft de standaardlijst gewoon staan.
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

    public async Task RemoveGroupAsync(string name)
    {
        // Eerst samenvoegen, dan pas verwijderen (zie MergeGroupsFromStorageAsync hierboven) - anders zou de
        // samenvoeging deze naam terugzetten vanuit een opslag die de verwijdering nog niet kent.
        await MergeGroupsFromStorageAsync();
        GroupCatalog.Remove(name);
        await PersistGroupsAsync();
    }

    public async Task ResetGroupCatalogAsync()
    {
        GroupCatalog = [.. QuoteFactory.DefaultGroupCatalog];
        await PersistGroupsAsync();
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
        return SaveBrandsAsync();
    }

    /// Weigert stil als het om <see cref="BrandlessBrand"/> ("Merkloos") gaat: dat merk blijft altijd bestaan.
    public async Task RemoveBrandAsync(string brand)
    {
        if (brand.Trim().Equals(BrandlessBrand, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        // Eerst samenvoegen, dan pas verwijderen - zie RemoveGroupAsync hierboven voor de reden.
        await MergeBrandsFromStorageAsync();
        BrandCatalog.Remove(brand);
        await PersistBrandsAsync();
    }

    /// Hernoemt een merk; mislukt stil als het nieuwe merk al bestaat (dan zou je twee merken moeten samenvoegen,
    /// wat hier bewust niet automatisch gebeurt), of als het om <see cref="BrandlessBrand"/> ("Merkloos") gaat:
    /// dat merk blijft altijd onder die naam bestaan.
    public async Task RenameBrandAsync(string oldName, string newName)
    {
        var key = FindBrandKey(oldName);
        var trimmed = newName.Trim();
        if (key is null || trimmed.Length == 0 || key.Equals(BrandlessBrand, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var isSameBrand = key.Equals(trimmed, StringComparison.OrdinalIgnoreCase);
        if (!isSameBrand && FindBrandKey(trimmed) is not null)
        {
            return;
        }

        // Eerst samenvoegen, dan pas de oude merknaam verwijderen - anders zou de samenvoeging de oude naam
        // terugzetten vanuit een opslag die de hernoeming nog niet kent (zie RemoveGroupAsync hierboven).
        await MergeBrandsFromStorageAsync();
        var items = BrandCatalog[key];
        BrandCatalog.Remove(key);
        BrandCatalog[trimmed] = items;
        await PersistBrandsAsync();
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

    public async Task RemoveBrandItemAsync(string brand, string item)
    {
        // Eerst samenvoegen, dan pas verwijderen - zie RemoveGroupAsync hierboven voor de reden.
        await MergeBrandsFromStorageAsync();
        var key = FindBrandKey(brand);
        if (key is not null)
        {
            BrandCatalog[key].RemoveAll(i => i.Name.Equals(item, StringComparison.OrdinalIgnoreCase));
        }

        await PersistBrandsAsync();
    }

    /// Werkt een bestaand meubel bij (naam, marge, afmetingen); mislukt stil als de nieuwe naam al bij een ander
    /// meubel van hetzelfde merk in gebruik is. De aankoopprijs wordt enkel overgenomen zolang die nog niet
    /// ingevuld was (zie <see cref="CatalogItem.Price"/>) - eens gezet, blijft ze ongewijzigd staan.
    public async Task UpdateBrandItemAsync(string brand, string oldName, CatalogItem updated)
    {
        var key = FindBrandKey(brand);
        var item = key is null ? null : FindItem(key, oldName);
        var trimmedName = updated.Name.Trim();
        if (key is null || item is null || trimmedName.Length == 0)
        {
            return;
        }

        var isSameItem = trimmedName.Equals(oldName, StringComparison.OrdinalIgnoreCase);
        if (!isSameItem && FindItem(key, trimmedName) is not null)
        {
            return;
        }

        // Eerst samenvoegen, dan pas de naam wijzigen - bij een hernoeming zou de samenvoeging anders de oude
        // naam ernaast terugzetten vanuit een opslag die de hernoeming nog niet kent (zie RemoveGroupAsync
        // hierboven). "item" blijft geldig: de samenvoeging voegt enkel ONTBREKENDE meubels toe, nooit bestaande.
        await MergeBrandsFromStorageAsync();

        item.Name = trimmedName;
        if (item.Price is null)
        {
            item.Price = updated.Price;
        }

        item.Margin = updated.Margin;
        item.MarginKind = updated.MarginKind;
        item.Dim = updated.Dim;
        item.DimUnit = updated.DimUnit;

        await PersistBrandsAsync();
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

            foreach (var item in items)
            {
                if (FindItem(key, item.Name) is null)
                {
                    BrandCatalog[key].Add(item);
                }
            }
        }

        return SaveBrandsAsync();
    }

    /// Zet het back-upformaat van vóór de stockdatabank-uitbreiding (enkel merk -> lijst van meubelnamen) om
    /// naar het huidige formaat, voor het inlezen van een oude back-up.
    public static Dictionary<string, List<CatalogItem>> ConvertLegacyBrandCatalog(Dictionary<string, List<string>> legacy) =>
        legacy.ToDictionary(kv => kv.Key, kv => kv.Value.Select(n => new CatalogItem { Name = n }).ToList());

    /// Opslagvorm van de stockdatabank: de naam "Brands" (i.p.v. gewoon de kale dictionary) maakt dit formaat
    /// herkenbaar t.o.v. het oudere formaat bij het inladen (zie LoadBrandsAsync). Een oudere back-up met een
    /// "Categories"-sleutel ernaast wordt gewoon genegeerd: System.Text.Json slaat onbekende velden over.
    private sealed class StoredCatalogData
    {
        public Dictionary<string, List<CatalogItem>> Brands { get; set; } = new();
    }

    private CatalogItem? FindItem(string brandKey, string itemName) =>
        BrandCatalog[brandKey].FirstOrDefault(i => i.Name.Equals(itemName, StringComparison.OrdinalIgnoreCase));

    private string? FindBrandKey(string brand)
    {
        var trimmed = brand.Trim();
        return BrandCatalog.Keys.FirstOrDefault(b => b.Equals(trimmed, StringComparison.OrdinalIgnoreCase));
    }

    /// Leest de opslag opnieuw in en voegt elke groepsnaam die enkel daar staat (door een ander venster/tabblad
    /// toegevoegd) toe aan <see cref="GroupCatalog"/> - zonder dit overschrijft dit venster zo'n naam stilletjes
    /// bij de volgende keer bewaren (bevinding 6 van de audit van 2026-12-18). Bewust aanroepen VOOR een
    /// verwijdering/reset, nooit erna: anders haalt de samenvoeging de net verwijderde naam terug op uit een
    /// opslag die deze sessie nog niet heeft bijgewerkt.
    private async Task MergeGroupsFromStorageAsync()
    {
        try
        {
            var bestaand = await _js.InvokeAsync<string?>("localStorage.getItem", GroupsKey);
            if (!string.IsNullOrWhiteSpace(bestaand))
            {
                var opgeslagen = JsonSerializer.Deserialize<List<string>>(bestaand);
                if (opgeslagen is not null)
                {
                    foreach (var naam in opgeslagen)
                    {
                        if (!GroupCatalog.Any(g => g.Equals(naam, StringComparison.OrdinalIgnoreCase)))
                        {
                            GroupCatalog.Add(naam);
                        }
                    }
                }
            }
        }
        catch (Exception ex) when (ex is JSDisconnectedException or JsonException)
        {
        }
    }

    private async Task PersistGroupsAsync()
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
        catch (JSException)
        {
            // Zelfde nette melding als QuoteRepository i.p.v. deze rauw te laten doorgaan (met een Engelstalig
            // crashscherm tot gevolg) - bevinding 7 van de audit van 2026-12-18.
            throw new InvalidOperationException(
                "De groepsnaam kon niet bewaard worden: de opslag van de browser is niet beschikbaar of vol.");
        }
    }

    /// Voor toevoegingen: eerst samenvoegen met wat ondertussen al in de opslag staat, dan pas bewaren - hier is
    /// de volgorde niet kritiek (een toevoeging kan niets "terughalen" dat hoort te blijven verdwenen).
    private async Task SaveGroupsAsync()
    {
        await MergeGroupsFromStorageAsync();
        await PersistGroupsAsync();
    }

    /// Leest de opslag opnieuw in en voegt elk merk/meubel dat enkel daar staat (door een ander venster
    /// toegevoegd) toe aan <see cref="BrandCatalog"/> - zelfde reden en volgorde-aandachtspunt als
    /// <see cref="MergeGroupsFromStorageAsync"/> hierboven.
    private async Task MergeBrandsFromStorageAsync()
    {
        try
        {
            var bestaand = await _js.InvokeAsync<string?>("localStorage.getItem", BrandsKey);
            if (!string.IsNullOrWhiteSpace(bestaand))
            {
                var data = JsonSerializer.Deserialize<StoredCatalogData>(bestaand);
                if (data is not null)
                {
                    foreach (var (merk, items) in data.Brands)
                    {
                        if (!BrandCatalog.TryGetValue(merk, out var lokaleItems))
                        {
                            BrandCatalog[merk] = items;
                            continue;
                        }

                        foreach (var item in items)
                        {
                            if (!lokaleItems.Any(i => i.Name.Equals(item.Name, StringComparison.OrdinalIgnoreCase)))
                            {
                                lokaleItems.Add(item);
                            }
                        }
                    }
                }
            }
        }
        catch (Exception ex) when (ex is JSDisconnectedException or JsonException)
        {
        }
    }

    private async Task PersistBrandsAsync()
    {
        try
        {
            var data = new StoredCatalogData { Brands = BrandCatalog };
            var json = JsonSerializer.Serialize(data);
            await _js.InvokeVoidAsync("localStorage.setItem", BrandsKey, json);
        }
        catch (JSDisconnectedException)
        {
            // Pagina is ondertussen weg: niets meer te bewaren.
        }
        catch (JSException)
        {
            // Zelfde nette melding als QuoteRepository i.p.v. deze rauw te laten doorgaan (met een Engelstalig
            // crashscherm tot gevolg) - bevinding 7 van de audit van 2026-12-18.
            throw new InvalidOperationException(
                "Het meubel kon niet bewaard worden: de opslag van de browser is niet beschikbaar of vol.");
        }
    }

    private async Task SaveBrandsAsync()
    {
        await MergeBrandsFromStorageAsync();
        await PersistBrandsAsync();
    }

    private static Dictionary<string, List<CatalogItem>> CloneDefaultBrandCatalog() =>
        QuoteFactory.DefaultBrandCatalog.ToDictionary(
            kv => kv.Key,
            kv => kv.Value.Select(i => new CatalogItem
            {
                Name = i.Name,
                Price = i.Price,
                Margin = i.Margin,
                MarginKind = i.MarginKind,
                Dim = [.. i.Dim],
                DimUnit = i.DimUnit,
            }).ToList());
}
