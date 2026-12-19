using System.Text.RegularExpressions;

namespace Aldente.Web.Tests;

/// Bevinding N1 van de audit van 2026-12-19: een CSS-commentaar in QuotePreview.razor.css bevatte de tekst
/// "(--front-" + "*/--back-" + "*)". Die "*/" sloot de commentaar te vroeg af, waardoor de browser de eerstvolgende
/// regel (".preview", lettergrootte 9pt) stil weggooide - zonder build- of testfout. Vangnet: in geen enkel
/// CSS-bestand mag "*/" direct gevolgd worden door iets anders dan witruimte (zo eindigt een echte commentaar).
public class CssCommentaarTests
{
    private static string FeMap()
    {
        var map = new DirectoryInfo(AppContext.BaseDirectory);
        while (map is not null && !Directory.Exists(Path.Combine(map.FullName, "FE", "wwwroot")))
        {
            map = map.Parent;
        }

        return map is null
            ? throw new DirectoryNotFoundException("De map FE (Blazor-project) werd niet gevonden vanuit de testmap.")
            : Path.Combine(map.FullName, "FE");
    }

    [Fact]
    public void Geen_enkele_CSS_commentaar_sluit_te_vroeg_af()
    {
        var fe = FeMap();
        var bestanden = Directory.EnumerateFiles(fe, "*.css", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                     && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .ToList();
        Assert.NotEmpty(bestanden);

        var fouten = new List<string>();
        foreach (var bestand in bestanden)
        {
            var regels = File.ReadAllLines(bestand);
            for (var i = 0; i < regels.Length; i++)
            {
                if (Regex.IsMatch(regels[i], @"\*/(?!\s|$)"))
                {
                    fouten.Add($"{Path.GetRelativePath(fe, bestand)}:{i + 1}: {regels[i].Trim()}");
                }
            }
        }

        Assert.True(fouten.Count == 0, "Commentaar sluit te vroeg af:\n" + string.Join("\n", fouten));
    }
}
