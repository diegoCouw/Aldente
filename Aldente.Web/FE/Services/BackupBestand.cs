using System.Text.Json;
using Aldente.Web.Models;

namespace Aldente.Web.Services;

/// <summary>
/// Het back-upbestand van "Mijn offertes" maken en inlezen, los van de dialoog zodat het zonder browser te
/// testen is. Bevinding M3 van de audit van 2026-12-19: de controle "is dit wel een Aldente-back-up?" werkte niet
/// (elk JSON-object slaagde, want <see cref="QuoteBackup.App"/> heeft die waarde al als standaard), een back-up
/// van de oude Angular-app werd stil als "0 offertes" ingelezen, en een bestand met null-waarden of een
/// onleesbare offerte liet de app crashen of toonde een Engelstalige technische melding.
/// </summary>
public static class BackupBestand
{
    private static readonly JsonSerializerOptions Ingesprongen = new() { WriteIndented = true };

    public static string Maak(QuoteBackup backup) => JsonSerializer.Serialize(backup, Ingesprongen);

    /// Resultaat van het inlezen: de back-up (null bij een fout), een Nederlandstalige foutmelding (null als het
    /// gelukt is), en de onderdelen die niet gelezen konden worden (ruwe tekst - die worden niet weggegooid maar
    /// apart bewaard, zie Veiligheidskopie).
    public sealed record Resultaat(QuoteBackup? Backup, string? Fout, List<string> Onleesbaar);

    public static Resultaat Lees(string tekst)
    {
        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(tekst);
        }
        catch (JsonException)
        {
            return Fout("Dit bestand kan niet ingelezen worden: het is geen geldig back-upbestand van Aldente Offertes.");
        }

        using (doc)
        {
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return Fout("Dit bestand kan niet ingelezen worden: het is geen geldig back-upbestand van Aldente Offertes.");
            }

            if (!(root.TryGetProperty("App", out var app) && app.ValueKind == JsonValueKind.String && app.GetString() == QuoteBackup.AppId))
            {
                // De oude Angular-app schreef dezelfde app-naam, maar met kleine letters ("app", "quotes", ...) en
                // een ander offerteformaat. Beslist met Diego (2026-12-19): duidelijk weigeren i.p.v. omzetten.
                return root.TryGetProperty("app", out var oud) && oud.ValueKind == JsonValueKind.String && oud.GetString() == QuoteBackup.AppId
                    ? Fout("Dit is een back-up van de oude versie van de app. Die kan in deze versie niet ingelezen worden.")
                    : Fout("Dit is geen back-upbestand van Aldente Offertes.");
            }

            var onleesbaar = new List<string>();
            var backup = new QuoteBackup
            {
                ExportedAt = root.TryGetProperty("ExportedAt", out var e) && e.ValueKind == JsonValueKind.String ? e.GetString() ?? "" : "",
                Quotes = LeesLijst<SavedQuote>(root, "Quotes", r => !string.IsNullOrWhiteSpace(r.Id) && r.Quote is not null, onleesbaar),
                GroupCatalog = LeesLijst<string>(root, "GroupCatalog", s => !string.IsNullOrWhiteSpace(s), onleesbaar),
                Clients = LeesLijst<Client>(root, "Clients", c => !string.IsNullOrWhiteSpace(c.Id) && !string.IsNullOrWhiteSpace(c.Name), onleesbaar),
                Onleesbaar = LeesLijst<OnleesbaarStuk>(root, "Onleesbaar", s => s.Inhoud is not null, onleesbaar),
            };

            foreach (var r in backup.Quotes)
            {
                r.SavedAt ??= "";
                QuoteHerstel.MaakVolledig(r.Quote);
            }

            if (root.TryGetProperty("BrandCatalog", out var merken) && merken.ValueKind != JsonValueKind.Null)
            {
                var gelezen = CatalogStore.LeesMerken(merken.GetRawText());
                if (gelezen.Catalogus is null)
                {
                    onleesbaar.Add(Onderdeel("BrandCatalog", merken.GetRawText()));
                }
                else
                {
                    backup.BrandCatalog = gelezen.Catalogus;
                    onleesbaar.AddRange(gelezen.Onleesbaar.Select(s => Onderdeel("BrandCatalog", s)));
                }
            }

            if (root.TryGetProperty("PrintSettings", out var afdruk) && afdruk.ValueKind == JsonValueKind.Object)
            {
                try
                {
                    backup.PrintSettings = afdruk.Deserialize<PrintSettingsData>();
                }
                catch (JsonException)
                {
                    onleesbaar.Add(Onderdeel("PrintSettings", afdruk.GetRawText()));
                }
            }

            return new Resultaat(backup, null, onleesbaar);
        }
    }

    private static Resultaat Fout(string melding) => new(null, melding, []);

    /// Leest één lijst uit de back-up, element per element (zie Veiligheidskopie.LeesLijst); ontbreekt ze of is
    /// ze null, dan een lege lijst (ouder back-upbestand).
    private static List<T> LeesLijst<T>(JsonElement root, string naam, Func<T, bool> isGeldig, List<string> onleesbaar)
    {
        if (!root.TryGetProperty(naam, out var element) || element.ValueKind == JsonValueKind.Null)
        {
            return [];
        }

        var gelezen = Veiligheidskopie.LeesLijst(element.GetRawText(), isGeldig);
        if (gelezen is null)
        {
            onleesbaar.Add(Onderdeel(naam, element.GetRawText()));
            return [];
        }

        onleesbaar.AddRange(gelezen.Value.Onleesbaar.Select(s => Onderdeel(naam, s)));
        return gelezen.Value.Leesbaar;
    }

    private static string Onderdeel(string naam, string ruweTekst) =>
        $"{{\"onderdeel\":{JsonSerializer.Serialize(naam)},\"inhoud\":{ruweTekst}}}";
}
