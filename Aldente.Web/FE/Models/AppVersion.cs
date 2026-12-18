namespace Aldente.Web.Models;

/// Het versienummer dat zichtbaar getoond wordt in de werkbalk (zie RELEASES.md) - enkel informatief, om
/// na een update meteen te kunnen zien of de nieuwste versie ook echt geladen is. Speelt zelf geen rol in de
/// update-detectie (die gebeurt via de service worker, zie UpdateCheckService).
public static class AppVersion
{
    public const string Current = "0.26.12.18-8";
}
