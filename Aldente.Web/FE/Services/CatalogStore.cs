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
            var groepen = await LeesGroepenAsync(voorSchrijven: false);
            if (groepen is not null)
            {
                GroupCatalog = groepen;
            }

            var merken = await LeesMerkenAsync(voorSchrijven: false);
            if (merken is not null)
            {
                BrandCatalog = merken.Value.Catalogus;
            }

            var moetBewaren = merken?.Verouderd == true;
            if (FindBrandKey(BrandlessBrand) is null)
            {
                // Veiligheidsnet voor opslag van vóór dit vaste merk bestond.
                BrandCatalog[BrandlessBrand] = [];
                moetBewaren = true;
            }

            if (moetBewaren)
            {
                // Meteen in het huidige formaat terugschrijven - maar een mislukking hier (bv. een veiligheidskopie
                // die niet lukte) mag het opstarten niet laten crashen: dan gewoon met de ingelezen lijst verder.
                try
                {
                    await SaveBrandsAsync();
                }
                catch (InvalidOperationException ex)
                {
                    LaadProbleem = ex.Message;
                }
            }
        }
        catch (JSDisconnectedException)
        {
            // Opslag niet beschikbaar: bij de standaardlijsten blijven.
        }
    }

    /// Leest de groepsnamen in, naam per naam; onleesbare stukken worden eerst apart bewaard (zie
    /// Veiligheidskopie, bevinding H1 van de audit van 2026-12-19). null = nog nooit iets bewaard.
    private async Task<List<string>?> LeesGroepenAsync(bool voorSchrijven)
    {
        var json = await Veiligheidskopie.LeesRuwAsync(_js, GroupsKey);
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        var gelezen = Veiligheidskopie.LeesLijst<string>(json, s => !string.IsNullOrWhiteSpace(s));
        List<string> onleesbaar = gelezen is null ? [json] : gelezen.Value.Onleesbaar;
        LaadProbleem = await Veiligheidskopie.BewaarAllesAsync(_js, GroupsKey, onleesbaar, voorSchrijven) ?? LaadProbleem;

        // Helemaal onleesbaar (en apart bewaard): terugvallen op wat er al in het geheugen staat.
        return gelezen?.Leesbaar ?? (gelezen is null ? [.. GroupCatalog] : []);
    }

    /// Leest de stockdatabank in (zie <see cref="LeesMerken"/>); onleesbare stukken worden eerst apart bewaard.
    /// null = nog nooit iets bewaard.
    private async Task<(Dictionary<string, List<CatalogItem>> Catalogus, bool Verouderd)?> LeesMerkenAsync(bool voorSchrijven)
    {
        var json = await Veiligheidskopie.LeesRuwAsync(_js, BrandsKey);
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        var gelezen = LeesMerken(json);
        List<string> onleesbaar = gelezen.Catalogus is null ? [json] : gelezen.Onleesbaar;
        LaadProbleem = await Veiligheidskopie.BewaarAllesAsync(_js, BrandsKey, onleesbaar, voorSchrijven) ?? LaadProbleem;

        // Helemaal onleesbaar (en apart bewaard): terugvallen op wat er al in het geheugen staat.
        return (gelezen.Catalogus ?? BrandCatalog.ToDictionary(kv => kv.Key, kv => kv.Value.ToList()), gelezen.Verouderd);
    }

    /// Leest de stockdatabank uit `json`, meubel per meubel, in elk van de drie formaten die ooit bewaard zijn:
    /// het huidige (<c>{"Brands": {merk: [meubel]}}</c>, eventueel met een oudere "Categories"-sleutel ernaast
    /// die genegeerd wordt), de kale dictionary (<c>{merk: [meubel]}</c>), en het formaat van vóór de
    /// stockdatabank-uitbreiding (<c>{merk: ["naam"]}</c>). Een onleesbaar meubel of merk maakt de rest niet
    /// meer onbruikbaar (zoals voorheen, toen één fout de hele stock door de standaardlijst liet vervangen -
    /// bevinding H1 van de audit van 2026-12-19): het komt in Onleesbaar (met zijn merk erbij), de rest wordt
    /// gewoon ingelezen. Catalogus is null als de tekst helemaal geen leesbaar JSON-object is. Verouderd = in
    /// een ouder formaat, moet in het huidige teruggeschreven worden.
    public static (Dictionary<string, List<CatalogItem>>? Catalogus, List<string> Onleesbaar, bool Verouderd) LeesMerken(string json)
    {
        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(json);
        }
        catch (JsonException)
        {
            return (null, [], false);
        }

        using (doc)
        {
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                return (null, [], false);
            }

            var verouderd = true;
            var merkenElement = doc.RootElement;
            if (doc.RootElement.TryGetProperty("Brands", out var brands) && brands.ValueKind == JsonValueKind.Object)
            {
                merkenElement = brands;
                verouderd = false;
            }

            var catalogus = new Dictionary<string, List<CatalogItem>>();
            var onleesbaar = new List<string>();
            foreach (var merk in merkenElement.EnumerateObject())
            {
                if (merk.Value.ValueKind != JsonValueKind.Array || string.IsNullOrWhiteSpace(merk.Name))
                {
                    onleesbaar.Add(MetMerk(merk.Name, merk.Value.GetRawText()));
                    continue;
                }

                var items = new List<CatalogItem>();
                foreach (var element in merk.Value.EnumerateArray())
                {
                    var item = LeesMeubel(element);
                    if (item is null)
                    {
                        onleesbaar.Add(MetMerk(merk.Name, element.GetRawText()));
                    }
                    else if (!items.Any(i => i.Name.Equals(item.Name, StringComparison.OrdinalIgnoreCase)))
                    {
                        items.Add(item);
                    }
                }

                catalogus[merk.Name] = items;
            }

            return (catalogus, onleesbaar, verouderd);
        }
    }

    private static CatalogItem? LeesMeubel(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.String)
        {
            var naam = element.GetString();
            return string.IsNullOrWhiteSpace(naam) ? null : new CatalogItem { Name = naam };
        }

        if (element.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        try
        {
            var item = element.Deserialize<CatalogItem>();
            if (item is null || string.IsNullOrWhiteSpace(item.Name))
            {
                return null;
            }

            item.Dim = QuoteHerstel.VolledigeAfmeting(item.Dim);
            return item;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string MetMerk(string merk, string ruweTekst) =>
        $"{{\"merk\":{JsonSerializer.Serialize(merk)},\"inhoud\":{ruweTekst}}}";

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
        List<string>? opgeslagen;
        try
        {
            opgeslagen = await LeesGroepenAsync(voorSchrijven: true);
        }
        catch (JSDisconnectedException)
        {
            return;
        }

        foreach (var naam in opgeslagen ?? [])
        {
            if (!GroupCatalog.Any(g => g.Equals(naam, StringComparison.OrdinalIgnoreCase)))
            {
                GroupCatalog.Add(naam);
            }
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
        (Dictionary<string, List<CatalogItem>> Catalogus, bool Verouderd)? opgeslagen;
        try
        {
            opgeslagen = await LeesMerkenAsync(voorSchrijven: true);
        }
        catch (JSDisconnectedException)
        {
            return;
        }

        if (opgeslagen is null)
        {
            return;
        }

        foreach (var (merk, items) in opgeslagen.Value.Catalogus)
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
