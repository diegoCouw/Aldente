namespace Aldente.Web.Models;

/// Controleert of de offerte volledig genoeg is om af te drukken of als PDF op te slaan (overgezet uit
/// App/src/app/services/quote-validation.ts). "Mailen" bestaat niet meer in deze versie, dus geen e-mailcontrole.
public static class QuoteValidation
{
    /// <param name="groupCatalog">
    /// De lijst met toegelaten groepsnamen (roadmap-stap 8, lijstbeheer). Zolang die lijst nog niet bestaat,
    /// geef je hier null/leeg mee: dan wordt enkel gecontroleerd dat een groep een naam heeft, niet dat ze in
    /// een lijst voorkomt.
    /// </param>
    /// <param name="requireVat">
    /// Zodra de incl./excl. btw-checkbox aanstaat (roadmap-stap 18): de offerte toont dan de prijs incl. btw per
    /// regel (zie QuoteCalculations.PriceInclVat), dus moet <see cref="QuoteLine.VatPercent"/> ingevuld zijn
    /// voor elke regel met een prijs.
    /// </param>
    public static List<QuoteIssue> Validate(Quote quote, IReadOnlyCollection<string>? groupCatalog = null, bool requireVat = false)
    {
        var issues = new List<QuoteIssue>();
        void Add(string where, string message) => issues.Add(new QuoteIssue(where, message));
        bool Blank(string? s) => string.IsNullOrWhiteSpace(s);

        // ---- klant ----
        if (Blank(quote.CustomerName)) Add("Klant", "naam ontbreekt");
        if (Blank(quote.Street)) Add("Klant", "straat en nummer ontbreken");
        if (Blank(quote.PostalCode)) Add("Klant", "postcode ontbreekt");
        if (Blank(quote.City)) Add("Klant", "gemeente ontbreekt");
        if (Blank(quote.Phone)) Add("Klant", "telefoonnummer ontbreekt");
        if (Blank(quote.Place)) Add("Offerte", "plaats ontbreekt");
        if (Blank(quote.Date)) Add("Offerte", "datum ontbreekt");
        if (Blank(quote.Subject)) Add("Offerte", "het onderwerp (Betreft) ontbreekt");

        // ---- groepen en regels ----
        if (quote.Groups.Count == 0)
        {
            Add("Groepen", "er is nog geen groep toegevoegd");
        }

        HashSet<string>? known = groupCatalog is { Count: > 0 }
            ? groupCatalog.Select(g => g.Trim().ToLowerInvariant()).ToHashSet()
            : null;

        for (var gi = 0; gi < quote.Groups.Count; gi++)
        {
            var group = quote.Groups[gi];
            var trimmedName = group.Name.Trim();
            var label = $"Groep {gi + 1}{(trimmedName.Length > 0 ? $" ({trimmedName})" : "")}";

            if (Blank(group.Name))
            {
                Add(label, "de groepsnaam ontbreekt");
            }
            else if (known is not null)
            {
                // "Kunstwerk: Rayes Vardy" mag: het deel vóór de dubbele punt moet in de lijst staan.
                var baseName = group.Name.Split(':')[0].Trim().ToLowerInvariant();
                if (!known.Contains(baseName))
                {
                    Add(label, $"\"{trimmedName}\" staat niet in de lijst met groepen");
                }
            }

            if (group.Lines.Count == 0)
            {
                Add(label, "de groep heeft geen regels");
            }

            for (var li = 0; li < group.Lines.Count; li++)
            {
                var line = group.Lines[li];
                var where = $"{label}, regel {li + 1}";
                if (line.Qty <= 0) Add(where, "aantal ontbreekt");
                if (!line.IsBrandless && Blank(line.Brand)) Add(where, "merk ontbreekt");
                if (Blank(line.Description)) Add(where, "omschrijving (meubel/model) ontbreekt");
                if (!line.IsPricePending && line.UnitPrice is null) Add(where, "prijs ontbreekt");
                if (requireVat && !line.IsPricePending && line.UnitPrice is not null && line.VatPercent is null)
                {
                    Add(where, "btw ontbreekt (nodig zolang \"Incl. btw\" aanstaat)");
                }

                // Bedragen die op de offerte niet kunnen kloppen (beslist met Diego, 2026-12-19): een negatieve
                // kostprijs, een negatieve korting, of een korting die de prijs volledig wegneemt (€ 0,00).
                if (QuoteCalculations.HasPrice(line))
                {
                    if (line.UnitPrice < 0) Add(where, "de kostprijs is negatief");
                    if (line.Discount < 0) Add(where, "de korting is negatief");
                    else if (QuoteCalculations.HasDiscount(line) && QuoteCalculations.DiscountedUnitPrice(line) <= 0)
                    {
                        Add(where, "de korting is even groot als of groter dan de prijs");
                    }
                }
            }
        }

        // ---- diensten ---- (beslist met Diego, 2026-12-19: zonder omschrijving, of een uurtarief zonder aantal
        // uur - dat stond voorheen als "€ 0,00" op de offerte - mag niet afgedrukt worden)
        for (var si = 0; si < quote.Services.Count; si++)
        {
            var service = quote.Services[si];
            var where = $"Dienst {si + 1}{(Blank(service.Description) ? "" : $" ({service.Description.Trim()})")}";
            if (Blank(service.Description)) Add(where, "omschrijving ontbreekt");
            if (service.PriceKind == ServicePriceKind.Hourly && service.Price is not null && (service.Hours ?? 0) <= 0)
            {
                Add(where, "aantal uur ontbreekt");
            }

            // Btw per dienst, zelf te bepalen (bevinding L9 van de audit van 2026-12-19): nodig zodra de offerte
            // incl. btw getoond wordt en de dienst een bedrag heeft.
            if (requireVat && service.Price is not null && service.VatPercent is null)
            {
                Add(where, "btw ontbreekt (nodig zolang \"Incl. btw\" aanstaat)");
            }
        }

        // ---- extra regels ----
        for (var ei = 0; ei < quote.ExtraLines.Count; ei++)
        {
            var extra = quote.ExtraLines[ei];
            if (requireVat && extra.Amount != 0 && extra.VatPercent is null)
            {
                var where = $"Extra regel {ei + 1}{(Blank(extra.Label) ? "" : $" ({extra.Label.Trim()})")}";
                Add(where, "btw ontbreekt (nodig zolang \"Incl. btw\" aanstaat)");
            }
        }

        // ---- voorwaarden ----
        if (Blank(quote.PaymentTerms)) Add("Voorwaarden", "betalingsvoorwaarden ontbreken");
        if (Blank(quote.Validity)) Add("Voorwaarden", "geldigheid ontbreekt");
        if (Blank(quote.DeliveryTerm)) Add("Voorwaarden", "leveringstermijn ontbreekt");

        return issues;
    }
}
