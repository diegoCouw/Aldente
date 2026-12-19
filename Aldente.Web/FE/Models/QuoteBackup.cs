namespace Aldente.Web.Models;

/// Eén back-upbestand met alle opgeslagen offertes en lijsten, om van het ene toestel naar het andere te
/// brengen (zie "Mijn offertes").
public sealed class QuoteBackup
{
    public const string AppId = "aldente-offertes";

    public string App { get; set; } = AppId;
    public int Version { get; set; } = 1;

    /// ISO-tijdstip (UTC) waarop de back-up gemaakt is.
    public string ExportedAt { get; set; } = "";

    public List<SavedQuote> Quotes { get; set; } = new();
    public List<string> GroupCatalog { get; set; } = new();
    public Dictionary<string, List<CatalogItem>> BrandCatalog { get; set; } = new();

    /// Het klantenbestand (roadmap-stap 15). Null/leeg bij een ouder back-upbestand van vóór dit punt.
    public List<Client> Clients { get; set; } = new();

    /// De afdrukinstellingen (marges + kalibratie) van het toestel waarop de back-up gemaakt is. Bewust toch
    /// meegenomen ondanks dat deze normaal per toestel blijven (niet gesynct): bij het overzetten naar een
    /// nieuw toestel (of heropbouwen na een probleem) is een al afgestelde kalibratie net nuttig om te
    /// behouden. Null bij een ouder back-upbestand van vóór dit punt - dan blijven de instellingen van het
    /// toestel waar de back-up ingelezen wordt, ongemoeid.
    public PrintSettingsData? PrintSettings { get; set; }

    /// Opgeslagen gegevens die op dit toestel niet gelezen konden worden en daarom apart bewaard zijn (zie
    /// Services.Veiligheidskopie) - gaan bewust mee in de back-up, zodat ze nog te herstellen zijn.
    public List<OnleesbaarStuk> Onleesbaar { get; set; } = new();
}
