using Aldente.Web.Models;
using Aldente.Web.Services;

namespace Aldente.Web.Tests;

/// Bevinding M3 van de audit van 2026-12-19: back-up inlezen moet een vreemd of oud bestand duidelijk weigeren,
/// en een onleesbaar onderdeel mag de rest niet tegenhouden of de app laten crashen.
public class BackupBestandTests
{
    [Fact]
    public void Een_gemaakte_back_up_leest_zichzelf_volledig_terug()
    {
        var origineel = new QuoteBackup
        {
            ExportedAt = "2026-12-19T10:00:00Z",
            Quotes = [new SavedQuote { Id = "1", SavedAt = "2026", Quote = new Quote { CustomerName = "Jan", Groups = [QuoteFactory.NewGroup("Tafel")] } }],
            GroupCatalog = ["Tafel", "Zetel"],
            BrandCatalog = new() { ["Durlet"] = [new CatalogItem { Name = "Como", Price = 1200 }] },
            Clients = [new Client { Id = "k1", Name = "Jan" }],
            PrintSettings = new PrintSettingsData { Top = 60 },
            Onleesbaar = [new OnleesbaarStuk { Bron = "aldente.quotes", Inhoud = "{kapot" }],
        };

        var gelezen = BackupBestand.Lees(BackupBestand.Maak(origineel));

        Assert.Null(gelezen.Fout);
        Assert.Empty(gelezen.Onleesbaar);
        var b = gelezen.Backup!;
        Assert.Equal("Jan", b.Quotes.Single().Quote.CustomerName);
        Assert.Equal(["Tafel", "Zetel"], b.GroupCatalog);
        Assert.Equal(1200m, b.BrandCatalog["Durlet"].Single().Price);
        Assert.Equal("Jan", b.Clients.Single().Name);
        Assert.Equal(60, b.PrintSettings!.Top);
        Assert.Equal("{kapot", b.Onleesbaar.Single().Inhoud);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"App":"iets anders","Quotes":[]}""")]
    [InlineData("[1,2,3]")]
    public void Een_bestand_dat_geen_Aldente_back_up_is_wordt_geweigerd(string tekst)
    {
        var gelezen = BackupBestand.Lees(tekst);

        Assert.Null(gelezen.Backup);
        Assert.Contains("back-upbestand van Aldente Offertes", gelezen.Fout);
    }

    [Fact]
    public void Ongeldige_JSON_geeft_een_Nederlandstalige_melding_i_p_v_een_technische()
    {
        var gelezen = BackupBestand.Lees("dit is geen json");

        Assert.Null(gelezen.Backup);
        Assert.Contains("geen geldig back-upbestand van Aldente Offertes", gelezen.Fout);
    }

    [Fact]
    public void Een_back_up_van_de_oude_Angular_app_wordt_duidelijk_geweigerd()
    {
        var gelezen = BackupBestand.Lees("""{"app":"aldente-offertes","version":1,"quotes":[{"id":"1","quote":{}}]}""");

        Assert.Null(gelezen.Backup);
        Assert.Contains("oude versie van de app", gelezen.Fout);
    }

    [Fact]
    public void Null_waarden_en_onleesbare_onderdelen_laten_de_rest_gewoon_inlezen()
    {
        var gelezen = BackupBestand.Lees("""
            {
              "App": "aldente-offertes",
              "Quotes": [
                {"Id":"goed","SavedAt":"2026","Quote":{"CustomerName":"Goed","Groups":null}},
                {"Id":"kapot","SavedAt":"2026","Quote":{"Groups":[{"Lines":[{"Qty":"twee"}]}]}},
                {"Id":null,"Quote":{}}
              ],
              "GroupCatalog": null,
              "Clients": null,
              "BrandCatalog": {"Durlet":[{"Name":"Como"},{"Name":null}]},
              "PrintSettings": null
            }
            """);

        Assert.Null(gelezen.Fout);
        var b = gelezen.Backup!;
        Assert.Equal("goed", b.Quotes.Single().Id);
        Assert.NotNull(b.Quotes.Single().Quote.Groups);
        Assert.Empty(b.GroupCatalog);
        Assert.Empty(b.Clients);
        Assert.Null(b.PrintSettings);
        Assert.Equal("Como", b.BrandCatalog["Durlet"].Single().Name);
        Assert.Equal(3, gelezen.Onleesbaar.Count); // 2 offertes + 1 meubel
        Assert.All(gelezen.Onleesbaar, s => Assert.Contains("onderdeel", s));
    }

    [Fact]
    public void Een_oude_back_up_met_enkel_meubelnamen_wordt_nog_gelezen()
    {
        var gelezen = BackupBestand.Lees("""{"App":"aldente-offertes","BrandCatalog":{"Vitra":["Eames chair"]}}""");

        Assert.Equal("Eames chair", gelezen.Backup!.BrandCatalog["Vitra"].Single().Name);
    }

    [Fact]
    public async Task Klanten_uit_een_back_up_zonder_naam_of_id_worden_overgeslagen()
    {
        var store = new ClientStore(new FakeLocalStorageJsRuntime());
        await store.EnsureLoadedAsync();

        var toegevoegd = await store.MergeAsync([
            new Client { Id = "1", Name = "Jan" },
            new Client { Id = "2", Name = null! },
            new Client { Id = null!, Name = "Zonder id" },
            new Client { Id = "3", Name = "jan" }, // zelfde naam als Jan
        ]);

        Assert.Equal(1, toegevoegd);
        Assert.Equal(["Jan"], store.Clients.Select(c => c.Name));
    }

    [Fact]
    public async Task Een_back_up_met_dubbele_ids_laat_het_samenvoegen_niet_crashen()
    {
        var repo = new QuoteRepository(new FakeLocalStorageJsRuntime());
        await repo.EnsureLoadedAsync();

        var (added, _) = await repo.MergeAsync([
            new SavedQuote { Id = "x", SavedAt = "2026-01-01", Quote = new Quote { Subject = "oud" } },
            new SavedQuote { Id = "x", SavedAt = "2026-02-01", Quote = new Quote { Subject = "nieuw" } },
        ]);

        Assert.Equal(1, added);
        Assert.Equal("nieuw", repo.Items.Single().Quote.Subject);
    }
}
