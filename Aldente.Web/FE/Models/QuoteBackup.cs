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
}
