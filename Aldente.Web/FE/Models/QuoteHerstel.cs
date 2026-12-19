namespace Aldente.Web.Models;

/// Vult ontbrekende (null) velden van een ingelezen offerte aan met hun standaardwaarde. Een offerte uit de
/// opslag of uit een back-upbestand kan zo'n null bevatten (bv. "Groups": null, of een afmeting met maar 2
/// velden), wat verderop in de app (totalen, weergave, groepsdialoog) een crash zou geven - zie bevindingen H1
/// en M3 van de audit van 2026-12-19.
public static class QuoteHerstel
{
    public static Quote MaakVolledig(Quote quote)
    {
        quote.Number ??= "";
        quote.CustomerName ??= "";
        quote.Street ??= "";
        quote.PostalCode ??= "";
        quote.City ??= "";
        quote.Place ??= "";
        quote.Date ??= "";
        quote.Subject ??= "";
        quote.PaymentTerms ??= "";
        quote.Validity ??= "";
        quote.DeliveryTerm ??= "";
        quote.Services = (quote.Services ?? []).Where(s => s is not null).ToList();
        foreach (var service in quote.Services)
        {
            service.Description ??= "";
        }

        quote.ExtraLines = (quote.ExtraLines ?? []).Where(e => e is not null).ToList();
        foreach (var extra in quote.ExtraLines)
        {
            extra.Label ??= "";
        }

        quote.Groups = (quote.Groups ?? []).Where(g => g is not null).ToList();
        foreach (var group in quote.Groups)
        {
            group.Name ??= "";
            group.Lines = (group.Lines ?? []).Where(l => l is not null).ToList();
            foreach (var line in group.Lines)
            {
                line.Description ??= "";
                line.Dim = VolledigeAfmeting(line.Dim);
            }
        }

        return quote;
    }

    /// Altijd precies 3 afmetingsvelden (breedte/diepte/hoogte), zoals de groepsdialoog verwacht.
    public static decimal?[] VolledigeAfmeting(decimal?[]? dim)
    {
        var result = new decimal?[3];
        if (dim is not null)
        {
            for (var i = 0; i < Math.Min(3, dim.Length); i++)
            {
                result[i] = dim[i];
            }
        }

        return result;
    }
}
