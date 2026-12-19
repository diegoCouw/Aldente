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
                    await VernieuwMerkenAsync();
                    await PersistBrandsAsync();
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

    /// Leest de opslag opnieuw in (bv. vóór een back-up).
    public async Task HerlaadAsync()
    {
        if (await LeesGroepenAsync(voorSchrijven: false) is { } groepen)
        {
            GroupCatalog = groepen;
        }

        if (await LeesMerkenAsync(voorSchrijven: false) is { } merken)
        {
            BrandCatalog = merken.Catalogus;
        }
    }

    // ---- groepen ----
    // Elke wijziging leest eerst de actuele opslag in (VernieuwGroepenAsync) en past daar haar wijziging op
    // toe: wat een ander venster/tabblad ondertussen bewaarde (toevoeging, verwijdering, ...) blijft zo altijd
    // staan - bevinding H2 van de audit van 2026-12-19 (voorheen enkel een samenvoeging van toevoegingen).
    // De toevoeg-/bijwerkmethodes geven een Nederlandstalige reden terug als iets niet kan (lege naam, bestaat al,
    // ...), anders null. Voorheen faalden ze stil, waardoor de schermen de ingetypte gegevens toch wegveegden
    // (bevinding M6 van de audit van 2026-12-19).
    public async Task<string?> AddGroupAsync(string name)
    {
        await VernieuwGroepenAsync();
        var trimmed = name.Trim();
        if (trimmed.Length == 0)
        {
            return "Vul een groepsnaam in.";
        }

        if (GroupCatalog.FirstOrDefault(g => g.Equals(trimmed, StringComparison.OrdinalIgnoreCase)) is { } bestaand)
        {
            return $"De groep \"{bestaand}\" staat al in de lijst.";
        }

        GroupCatalog.Add(trimmed);
        await PersistGroupsAsync();
        return null;
    }

    public async Task RemoveGroupAsync(string name)
    {
        await VernieuwGroepenAsync();
        GroupCatalog.RemoveAll(g => g.Equals(name, StringComparison.OrdinalIgnoreCase));
        await PersistGroupsAsync();
    }

    public async Task ResetGroupCatalogAsync()
    {
        GroupCatalog = [.. QuoteFactory.DefaultGroupCatalog];
        await PersistGroupsAsync();
    }

    // ---- merken en meubels (stockdatabank) ----
    // Zelfde werkwijze als bij de groepen hierboven: eerst de actuele opslag (VernieuwMerkenAsync), dan pas de
    // wijziging - ook een hernoeming of verwijdering in een ander venster blijft zo staan.
    public async Task<string?> AddBrandAsync(string name)
    {
        await VernieuwMerkenAsync();
        var trimmed = name.Trim();
        if (trimmed.Length == 0)
        {
            return "Vul een merknaam in.";
        }

        if (FindBrandKey(trimmed) is { } bestaand)
        {
            return $"Het merk \"{bestaand}\" bestaat al.";
        }

        BrandCatalog[trimmed] = [];
        await PersistBrandsAsync();
        return null;
    }

    /// Weigert stil als het om <see cref="BrandlessBrand"/> ("Merkloos") gaat: dat merk blijft altijd bestaan
    /// (het scherm biedt die knop daar ook niet aan).
    public async Task RemoveBrandAsync(string brand)
    {
        if (brand.Trim().Equals(BrandlessBrand, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        await VernieuwMerkenAsync();
        if (FindBrandKey(brand) is string key)
        {
            BrandCatalog.Remove(key);
        }

        await PersistBrandsAsync();
    }

    /// Hernoemt een merk. Weigert (met reden) als het nieuwe merk al bestaat - dan zou je twee merken moeten
    /// samenvoegen, wat hier bewust niet automatisch gebeurt - of als het om <see cref="BrandlessBrand"/>
    /// ("Merkloos") gaat: dat merk blijft altijd onder die naam bestaan.
    public async Task<string?> RenameBrandAsync(string oldName, string newName)
    {
        await VernieuwMerkenAsync();
        var key = FindBrandKey(oldName);
        var trimmed = newName.Trim();
        if (key is null)
        {
            return "Dit merk bestaat niet meer (misschien verwijderd in een ander venster).";
        }

        if (key.Equals(BrandlessBrand, StringComparison.OrdinalIgnoreCase))
        {
            return $"\"{BrandlessBrand}\" kan niet hernoemd worden.";
        }

        if (trimmed.Length == 0)
        {
            return "Vul een merknaam in.";
        }

        var isSameBrand = key.Equals(trimmed, StringComparison.OrdinalIgnoreCase);
        if (!isSameBrand && FindBrandKey(trimmed) is { } ander)
        {
            return $"Het merk \"{ander}\" bestaat al.";
        }

        var items = BrandCatalog[key];
        BrandCatalog.Remove(key);
        BrandCatalog[trimmed] = items;
        await PersistBrandsAsync();
        return null;
    }

    public Task<string?> AddBrandItemAsync(string brand, string item) => AddBrandItemAsync(brand, new CatalogItem { Name = item });

    /// Voegt een meubel in één keer toe, met al zijn gegevens (voorheen eerst de naam en daarna in een tweede
    /// bewaaractie de rest - mislukte die tweede, dan bleef een meubel zonder aankoopprijs achter).
    public async Task<string?> AddBrandItemAsync(string brand, CatalogItem item)
    {
        await VernieuwMerkenAsync();
        var key = FindBrandKey(brand);
        var trimmed = item.Name.Trim();
        if (key is null)
        {
            return "Dit merk bestaat niet meer (misschien verwijderd in een ander venster).";
        }

        if (trimmed.Length == 0)
        {
            return "Vul een naam in voor het meubel.";
        }

        if (FindItem(key, trimmed) is { } bestaand)
        {
            return $"\"{bestaand.Name}\" bestaat al bij dit merk. Gebruik \"Opslaan\" bij dat bestaande meubel om het te wijzigen, of kies een andere naam.";
        }

        BrandCatalog[key].Add(new CatalogItem
        {
            Name = trimmed,
            Price = item.Price,
            Margin = item.Margin,
            MarginKind = item.MarginKind,
            Dim = QuoteHerstel.VolledigeAfmeting(item.Dim),
            DimUnit = item.DimUnit,
        });
        await PersistBrandsAsync();
        return null;
    }

    public async Task RemoveBrandItemAsync(string brand, string item)
    {
        await VernieuwMerkenAsync();
        var key = FindBrandKey(brand);
        if (key is not null)
        {
            BrandCatalog[key].RemoveAll(i => i.Name.Equals(item, StringComparison.OrdinalIgnoreCase));
        }

        await PersistBrandsAsync();
    }

    /// Werkt een bestaand meubel bij (naam, marge, afmetingen); weigert (met reden) als de nieuwe naam al bij een
    /// ander meubel van hetzelfde merk in gebruik is. De aankoopprijs wordt enkel overgenomen zolang die nog niet
    /// ingevuld was (zie <see cref="CatalogItem.Price"/>) - eens gezet, blijft ze ongewijzigd staan.
    public async Task<string?> UpdateBrandItemAsync(string brand, string oldName, CatalogItem updated)
    {
        await VernieuwMerkenAsync();
        var key = FindBrandKey(brand);
        var item = key is null ? null : FindItem(key, oldName);
        var trimmedName = updated.Name.Trim();
        if (key is null || item is null)
        {
            return "Dit meubel bestaat niet meer (misschien verwijderd in een ander venster).";
        }

        if (trimmedName.Length == 0)
        {
            return "Vul een naam in voor het meubel.";
        }

        var isSameItem = trimmedName.Equals(oldName, StringComparison.OrdinalIgnoreCase);
        if (!isSameItem && FindItem(key, trimmedName) is { } ander)
        {
            return $"Er bestaat al een meubel \"{ander.Name}\" bij dit merk.";
        }

        item.Name = trimmedName;
        if (item.Price is null)
        {
            item.Price = updated.Price;
        }

        item.Margin = updated.Margin;
        item.MarginKind = updated.MarginKind;
        item.Dim = QuoteHerstel.VolledigeAfmeting(updated.Dim);
        item.DimUnit = updated.DimUnit;

        await PersistBrandsAsync();
        return null;
    }

    /// Meubels die al eens voor dit merk gebruikt zijn (suggesties/stockdatabank bij "Meubel"); onbekend merk = leeg.
    public IReadOnlyList<CatalogItem> ItemsFor(string? brand)
    {
        var key = FindBrandKey(brand ?? "");
        return key is null ? [] : BrandCatalog[key];
    }

    /// Voegt groepen uit een back-upbestand samen met de bestaande lijst (zie "Mijn offertes" - back-up inlezen).
    public async Task MergeGroupCatalogAsync(IEnumerable<string> other)
    {
        await VernieuwGroepenAsync();
        var known = new HashSet<string>(GroupCatalog.Select(g => g.ToLowerInvariant()));
        foreach (var name in other)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                continue;
            }

            var trimmed = name.Trim();
            if (known.Add(trimmed.ToLowerInvariant()))
            {
                GroupCatalog.Add(trimmed);
            }
        }

        await PersistGroupsAsync();
    }

    /// Voegt merken/meubels uit een back-upbestand samen met de bestaande lijst (zie "Mijn offertes" - back-up
    /// inlezen). Een meubel dat al bestaat (zelfde naam, zelfde merk) wordt niet overschreven.
    public async Task MergeBrandsAsync(Dictionary<string, List<CatalogItem>> other)
    {
        await VernieuwMerkenAsync();
        foreach (var (brand, items) in other)
        {
            if (string.IsNullOrWhiteSpace(brand))
            {
                continue;
            }

            var key = FindBrandKey(brand) ?? brand.Trim();
            if (!BrandCatalog.ContainsKey(key))
            {
                BrandCatalog[key] = [];
            }

            foreach (var item in items ?? [])
            {
                if (item is null || string.IsNullOrWhiteSpace(item.Name))
                {
                    continue;
                }

                if (FindItem(key, item.Name) is null)
                {
                    item.Dim = QuoteHerstel.VolledigeAfmeting(item.Dim);
                    BrandCatalog[key].Add(item);
                }
            }
        }

        await PersistBrandsAsync();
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

    /// Neemt de actuele groepenlijst uit de opslag over (zoals een ander venster/tabblad ze misschien
    /// ondertussen bewaarde), vóór een wijziging erop toegepast wordt. Niets bewaard = de lijst in het geheugen
    /// blijft.
    private async Task VernieuwGroepenAsync()
    {
        var opgeslagen = await LeesGroepenAsync(voorSchrijven: true);
        if (opgeslagen is not null)
        {
            GroupCatalog = opgeslagen;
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

    /// Zelfde als <see cref="VernieuwGroepenAsync"/>, voor de stockdatabank. "Merkloos" blijft altijd aanwezig.
    private async Task VernieuwMerkenAsync()
    {
        var opgeslagen = await LeesMerkenAsync(voorSchrijven: true);
        if (opgeslagen is not null)
        {
            BrandCatalog = opgeslagen.Value.Catalogus;
        }

        if (FindBrandKey(BrandlessBrand) is null)
        {
            BrandCatalog[BrandlessBrand] = [];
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
                "De stockdatabank kon niet bewaard worden: de opslag van de browser is niet beschikbaar of vol.");
        }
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
