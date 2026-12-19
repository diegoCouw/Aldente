using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Aldente.Web.Models;

/// Berekeningen en formattering op een offerte (overgezet uit de Angular-versie, zie App/src/app/models/quote.ts).
public static class QuoteCalculations
{
    /// Vast btw-percentage, enkel als terugvalwaarde voor diensten en extra regels (die geen eigen
    /// <see cref="QuoteLine.VatPercent"/> hebben): voor offerteregels zelf wordt voortaan het btw-percentage
    /// per regel gebruikt (zie <see cref="PriceInclVat"/>), verplicht ingevuld zodra de incl./excl.
    /// btw-checkbox aanstaat (zie QuoteValidation.Validate, requireVat).
    public const decimal VatRate = 21m;

    /// De kostprijs waarmee gerekend wordt: null zolang de regel "in afwachting" staat, ook als er al een prijs
    /// ingevuld was. Voorheen bleef zo'n oude prijs gewoon op de offerte staan én meetellen in het totaal, terwijl
    /// het prijsveld grijs/onaanpasbaar was en de tooltip "in afwachting i.p.v. een prijs" beloofde (bevinding M8
    /// van de audit van 2026-12-19). De ingevulde prijs zelf blijft wel bewaard, voor als het vinkje weer uitgaat.
    public static decimal? EffectivePrice(QuoteLine line) => line.IsPricePending ? null : line.UnitPrice;

    /// Of deze regel een prijs heeft die op de offerte komt en meetelt (zie <see cref="EffectivePrice"/>).
    public static bool HasPrice(QuoteLine line) => EffectivePrice(line) is not null;

    /// Margebedrag per stuk, bovenop de kostprijs (een opslag, niet een aftrek). Nul zonder kostprijs of marge.
    public static decimal MarginAmount(QuoteLine line)
    {
        if (EffectivePrice(line) is not decimal cost) return 0;
        return line.MarginKind == PercentOrAmount.Percentage
            ? cost * (line.Margin ?? 0) / 100m
            : (line.Margin ?? 0);
    }

    /// Verkoopprijs excl. btw per stuk, vóór korting: kostprijs (<see cref="QuoteLine.UnitPrice"/>) + marge
    /// (<see cref="MarginAmount"/>). Dit is de prijs die (na korting) op de offerte komt.
    public static decimal? SalePriceExclVat(QuoteLine line)
    {
        if (EffectivePrice(line) is not decimal cost) return null;
        return cost + MarginAmount(line);
    }

    /// Of er een korting op deze regel staat (dus of de offerte de doorgestreepte oude prijs moet tonen).
    public static bool HasDiscount(QuoteLine line) => HasPrice(line) && line.Discount is decimal d && d != 0;

    /// Eenheidsprijs na korting per stuk (percentage of vast bedrag, zie <see cref="QuoteLine.DiscountKind"/>),
    /// toegepast op <see cref="SalePriceExclVat"/>. Dit is de echte, afgedrukte prijs excl. btw. Nooit negatief.
    /// Afgerond op centen (zie bevinding 10 van de audit van 2026-12-18): zonder dit rekenden de totalen verder
    /// met de volle, onafgeronde prijs (bv. kostprijs €99,99 + marge 33% = €132,9867) terwijl de offerte zelf
    /// de afgeronde eenheidsprijs toonde (€132,99) - "eenheidsprijs × aantal" klopte dan niet met het getoonde
    /// lijntotaal. Alle andere bedragen (LineTotal, PriceInclVat, ...) vertrekken hieruit, en zijn dus nu
    /// automatisch mee consistent.
    public static decimal DiscountedUnitPrice(QuoteLine line)
    {
        var price = SalePriceExclVat(line) ?? 0;
        var reduced = line.Discount is not decimal discount || discount == 0
            ? price
            : line.DiscountKind == PercentOrAmount.Percentage
                ? price * (1 - discount / 100m)
                : price - discount;
        return Math.Round(Math.Max(0, reduced), 2, MidpointRounding.AwayFromZero);
    }

    /// Kortingsbedrag per stuk: het verschil tussen <see cref="SalePriceExclVat"/> en <see cref="DiscountedUnitPrice"/>
    /// (dus ook correct als de korting door de ondergrens van nul werd afgetopt). Nul zonder korting.
    public static decimal DiscountAmount(QuoteLine line) => (SalePriceExclVat(line) ?? 0) - DiscountedUnitPrice(line);

    /// Korting als leesbare tekst voor op de offerte/in de dialoog, bv. "-10%" of "-€ 15" (null zonder korting).
    /// Een percentage blijft gelijk per stuk of in totaal; <paramref name="total"/> telt een vast kortingsbedrag
    /// × het aantal stuks op, voor gebruik in een totaal-kolom i.p.v. een eenheidsprijs-kolom.
    /// Met <paramref name="inclVat"/> is een vast kortingsbedrag het verschil tussen de (afgeronde) oude en nieuwe
    /// prijs incl. btw, zodat "oude prijs - korting = nieuwe prijs" ook op de offerte incl. btw tot op de cent klopt.
    public static string? DiscountLabel(QuoteLine line, Func<decimal, string> formatMoney, bool total = false, bool inclVat = false)
    {
        if (!HasDiscount(line)) return null;
        if (line.DiscountKind == PercentOrAmount.Percentage)
        {
            return $"-{line.Discount!.Value.ToString("0.##", CultureInfo.GetCultureInfo("nl-BE"))}%";
        }
        var perStuk = inclVat ? (SalePriceInclVat(line) ?? 0) - (PriceInclVat(line) ?? 0) : DiscountAmount(line);
        return $"-{formatMoney(perStuk * (total ? line.Qty : 1))}";
    }

    /// Marge als leesbare tekst, bv. "25%" of "€ 40" (null zonder kostprijs of zonder marge).
    public static string? MarginLabel(QuoteLine line, Func<decimal, string> formatMoney)
    {
        if (!HasPrice(line) || line.Margin is not decimal m || m == 0) return null;
        return line.MarginKind == PercentOrAmount.Percentage
            ? $"{m.ToString("0.##", CultureInfo.GetCultureInfo("nl-BE"))}%"
            : formatMoney(m);
    }

    public static decimal LineTotal(QuoteLine line) => DiscountedUnitPrice(line) * line.Qty;

    /// Verkoopprijs incl. btw per stuk, vóór korting (het incl.-btw-equivalent van <see cref="SalePriceExclVat"/>,
    /// voor de doorgestreepte oude prijs als de incl./excl. btw-checkbox aanstaat).
    public static decimal? SalePriceInclVat(QuoteLine line) =>
        SalePriceExclVat(line) is decimal price ? Cent(price * (1 + (line.VatPercent ?? 0) / 100m)) : null;

    /// Afronden op centen (zoals een bedrag op de offerte getoond wordt). Elk bedrag incl. btw wordt per stuk/per
    /// regel afgerond vóór er verder mee gerekend wordt - net als de eenheidsprijs excl. btw (zie
    /// <see cref="DiscountedUnitPrice"/>): zonder dit gaf bv. € 160,92 × 3 een getoond lijntotaal van € 482,75
    /// i.p.v. € 482,76 (bevinding M1 van de audit van 2026-12-19).
    public static decimal Cent(decimal bedrag) => Math.Round(bedrag, 2, MidpointRounding.AwayFromZero);

    /// Totaal incl. btw voor het volledige aantal stuks van deze regel (het incl.-btw-equivalent van
    /// <see cref="LineTotal"/>).
    public static decimal LineTotalInclVat(QuoteLine line) => (PriceInclVat(line) ?? 0) * line.Qty;

    /// Werkelijke marge op deze regel, per stuk: verkoopprijs na korting min kostprijs. Dit is wat er écht op
    /// deze regel verdiend wordt (zie de margeknop bij het totaal) - in tegenstelling tot
    /// <see cref="MarginAmount"/>, die de opslag zelf is, los van een eventuele korting erna. Nul zonder
    /// kostprijs.
    public static decimal RealizedMarginPerUnit(QuoteLine line) =>
        EffectivePrice(line) is decimal cost ? DiscountedUnitPrice(line) - cost : 0;

    /// Werkelijke marge op deze regel, voor het volledige aantal stuks.
    public static decimal RealizedMarginTotal(QuoteLine line) => RealizedMarginPerUnit(line) * line.Qty;

    /// Verkoopprijs incl. btw per stuk, na korting: zowel voor de interne weergave bij het bewerken van de groep,
    /// als voor de offerte zelf zodra de incl./excl. btw-checkbox aanstaat (roadmap-stap 18) - vereist dan wel
    /// een ingevuld <see cref="QuoteLine.VatPercent"/> (zie QuoteValidation.Validate, requireVat).
    public static decimal? PriceInclVat(QuoteLine line)
    {
        if (!HasPrice(line)) return null;
        return Cent(DiscountedUnitPrice(line) * (1 + (line.VatPercent ?? 0) / 100m));
    }

    /// Btw-bedrag per stuk, bovenop de prijs na korting (zie <see cref="PriceInclVat"/>). Nul zonder kostprijs.
    public static decimal VatAmount(QuoteLine line) => (PriceInclVat(line) ?? 0) - DiscountedUnitPrice(line);

    /// Prijs van een dienst: het vaste bedrag, of het uurtarief x aantal uur.
    public static decimal ServiceLineTotal(ServiceLine service) =>
        service.PriceKind == ServicePriceKind.Hourly
            ? Cent((service.Price ?? 0) * (service.Hours ?? 0))
            : service.Price ?? 0;

    /// Prijs van een dienst incl. btw (vast percentage <see cref="VatRate"/>), afgerond op centen - zo staat ze
    /// op de offerte zodra "Incl. btw" aanstaat (voorheen bleef de dienst daar excl. btw staan terwijl het totaal
    /// ze wel incl. btw meetelde - bevinding H3 van de audit van 2026-12-19).
    public static decimal ServiceLineTotalInclVat(ServiceLine service) => Cent(ServiceLineTotal(service) * (1 + VatRate / 100m));

    /// Bedrag van een extra regel incl. btw (vast percentage <see cref="VatRate"/>), afgerond op centen.
    public static decimal ExtraLineInclVat(QuoteExtraLine extra) => Cent(extra.Amount * (1 + VatRate / 100m));

    /// Alle totalen zijn exact de som van de bedragen zoals ze (afgerond) op de offerte staan.
    public static QuoteTotals ComputeTotals(Quote quote)
    {
        var lines = quote.Groups.SelectMany(g => g.Lines).Where(l => !l.IsVariant).ToList();
        var totalExclVat = lines.Sum(LineTotal) + quote.Services.Sum(ServiceLineTotal);
        var netExclVat = totalExclVat + quote.ExtraLines.Sum(e => e.Amount);

        // Incl. btw: per offerteregel haar eigen percentage (VatPercent); diensten en extra regels hebben geen
        // eigen percentage, dus die vallen terug op VatRate (zie het commentaar daarbij).
        var totalInclVat = lines.Sum(LineTotalInclVat) + quote.Services.Sum(ServiceLineTotalInclVat);
        var netInclVat = totalInclVat + quote.ExtraLines.Sum(ExtraLineInclVat);

        return new QuoteTotals(totalExclVat, netExclVat, totalInclVat, netInclVat);
    }

    /// Offertenummer: yyyyMMdd_&lt;NaamInCamelCase&gt;, bv. 20240729_KimDannyDeVogel.
    public static string BuildQuoteNumber(string isoDate, string customerName)
    {
        var withoutDiacritics = RemoveDiacritics(customerName);
        var words = Regex.Split(withoutDiacritics, "[^A-Za-z0-9]+").Where(w => w.Length > 0);
        var name = string.Concat(words.Select(w => char.ToUpperInvariant(w[0]) + w[1..]));
        var datePart = isoDate.Replace("-", "");
        return $"{datePart}_{name}";
    }

    /// Uniek offertenummer: <see cref="BuildQuoteNumber"/>, met "_2", "_3", ... erachter als dat nummer al bij een
    /// andere opgeslagen offerte hoort (<paramref name="bezet"/>) - bv. na "Dupliceren" op dezelfde dag voor
    /// dezelfde klant (bevinding L8 van de audit van 2026-12-19; voorheen kregen beide offertes hetzelfde nummer).
    /// Stabiel: zolang datum en klantnaam niet veranderen, blijft <paramref name="huidig"/> behouden (ook als het
    /// een volgnummer heeft), zodat een eenmaal verstuurde offerte niet achteraf van nummer verandert.
    public static string UniekOffertenummer(string? huidig, string isoDate, string customerName, IEnumerable<string> bezet)
    {
        var basis = BuildQuoteNumber(isoDate, customerName);
        if (!string.IsNullOrEmpty(huidig) && HoortBijBasis(huidig, basis))
        {
            return huidig;
        }

        var bezetteNummers = new HashSet<string>(bezet.Where(n => !string.IsNullOrEmpty(n)), StringComparer.OrdinalIgnoreCase);
        if (!bezetteNummers.Contains(basis))
        {
            return basis;
        }

        for (var volgnummer = 2; ; volgnummer++)
        {
            var kandidaat = $"{basis}_{volgnummer}";
            if (!bezetteNummers.Contains(kandidaat))
            {
                return kandidaat;
            }
        }
    }

    private static bool HoortBijBasis(string nummer, string basis) =>
        nummer == basis
        || (nummer.StartsWith(basis + "_", StringComparison.Ordinal)
            && int.TryParse(nummer.AsSpan(basis.Length + 1), NumberStyles.None, CultureInfo.InvariantCulture, out var volgnummer)
            && volgnummer >= 2);

    private static string RemoveDiacritics(string text)
    {
        var normalized = text.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var c in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                sb.Append(c);
        }
        return sb.ToString();
    }

    /// De titel van een regel zoals op de offerte: "Merk - Model". Een merkloze regel toont enkel de
    /// omschrijving - sinds de koppeling aan het vaste stock-merk (bevinding 12 van de audit van 2026-12-18)
    /// stond er anders "Merkloos - Tafelblad" op de offerte (bevinding M2 van de audit van 2026-12-19; beslist
    /// met Diego: "Merkloos" komt nooit op de offerte).
    public static string LineTitle(QuoteLine line) =>
        string.Join(" - ", new[] { line.IsBrandless ? null : line.Brand, line.Description }
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s!.Trim()));

    private static readonly CultureInfo DimCulture = CultureInfo.GetCultureInfo("nl-BE");

    /// "12 cm x 7 cm x 8 cm": enkel de ingevulde velden, met een x ertussen.
    public static string FormatDimensions(QuoteLine line)
    {
        var unit = line.DimUnit.ToDisplay();
        var parts = line.Dim
            .Where(v => v.HasValue)
            .Select(v => $"{v!.Value.ToString("0.##", DimCulture)} {unit}");
        return string.Join(" x ", parts);
    }

    /// Telefoonnummer opmaken (tijdens het typen: telkens het deel dat er al is), verschillend voor een
    /// gsm-nummer (10 cijfers, bv. "04 87/87 87 27") en een vast nummer (9 cijfers, bv. "02/123.45.67" of
    /// "016/12.34.56") - zie <see cref="BepaalOpmaak"/> voor hoe dat onderscheid gemaakt wordt.
    public static string FormatPhone(string? raw)
    {
        raw ??= "";
        var hasPlus = raw.Contains('+');
        var digits = new string(raw.Where(char.IsDigit).ToArray());

        // Tijdens het typen van een internationaal nummer: "+" en de eerste twee cijfers van de landcode gewoon
        // laten staan. Voorheen gaf "+" alleen een lege tekst terug, en het veld wordt bij elke toetsaanslag
        // opgemaakt - een "+" typen werd zo meteen weer gewist (bevinding M9 van de audit van 2026-12-19).
        if (hasPlus && digits.Length <= 2)
        {
            return "+" + digits;
        }

        // Internationaal Belgisch formaat ("+32..." of "0032..."): omzetten naar het nationale formaat
        // (leidende "0" i.p.v. landcode "32"), zodat het hieronder gewoon als Belgisch nummer verwerkt wordt.
        // Zonder dit gooide de code hieronder de "+" gewoon weg en kapte af op 10 cijfers, wat het nummer
        // verminkte (bv. "+32 487 87 87 27" werd "32/487.878.72") - zie bevinding 4 van de audit van 2026-12-18.
        if (hasPlus && digits.StartsWith("32"))
        {
            digits = "0" + digits[2..];
        }
        else if (digits.StartsWith("0032"))
        {
            digits = "0" + digits[4..];
        }
        else if (hasPlus || (digits.StartsWith("00") && digits.Length > 2))
        {
            // Een ander land dan België: niet naar het Belgische patroon herschikken (dat zou het nummer
            // alsnog verminken) - enkel opschonen tot "+<landcode><rest>".
            if (digits.Length == 0) return "";
            var zonderInternationaalPrefix = digits.StartsWith("00") ? digits[2..] : digits;
            return "+" + zonderInternationaalPrefix;
        }

        if (digits.Length > 10) digits = digits[..10];
        if (digits.Length == 0) return "";

        var (groepen, scheidingstekens) = BepaalOpmaak(digits);

        var sb = new StringBuilder();
        var index = 0;
        for (var g = 0; g < groepen.Length && index < digits.Length; g++)
        {
            var lengte = Math.Min(groepen[g], digits.Length - index);
            if (g > 0) sb.Append(scheidingstekens[g - 1]);
            sb.Append(digits.AsSpan(index, lengte));
            index += lengte;
            if (lengte < groepen[g]) break;
        }
        return sb.ToString();
    }

    /// Bepaalt in welke groepjes (en met welke scheidingstekens ertussen) een telefoonnummer getoond wordt,
    /// op basis van het Belgische nummerplan:
    /// - Gsm: altijd zone "04" gevolgd door een cijfer 5-9 (045-049), 10 cijfers in totaal, groepjes van 2
    ///   (bv. "04 87/87 87 27").
    /// - Vast nummer, zone "04" (Luik): "04" gevolgd door een cijfer 0-4, 9 cijfers in totaal.
    /// - Vast nummer, andere 2-cijferige zone (02 Brussel, 03 Antwerpen, 09 Gent): 9 cijfers in totaal.
    /// - Vast nummer, overige (3-cijferige) zones (bv. 016 Leuven, 011, 050, ...): 9 cijfers in totaal.
    /// Een vast nummer heeft dus altijd een zonenummer (2 of 3 cijfers) gevolgd door de rest in groepjes van 2.
    private static (int[] Groepen, string[] Scheidingstekens) BepaalOpmaak(string digits)
    {
        bool isGsm;
        if (digits.Length < 2)
        {
            isGsm = true; // nog te weinig cijfers om iets te onderscheiden; maakt nog niets uit voor de weergave
        }
        else if (digits[1] != '4')
        {
            isGsm = false; // elke andere zone dan "04" is altijd een vast nummer
        }
        else if (digits.Length < 3)
        {
            isGsm = true; // "04..." nog niet verder te onderscheiden tussen Luik (vast) en gsm
        }
        else
        {
            isGsm = digits[2] >= '5';
        }

        if (isGsm)
        {
            return (new[] { 2, 2, 2, 2, 2 }, new[] { " ", "/", " ", " " });
        }

        var tweeCijferigeZone = digits.Length < 2 || digits[1] is '2' or '3' or '4' or '9';
        return tweeCijferigeZone
            ? (new[] { 2, 3, 2, 2 }, new[] { "/", ".", "." })
            : (new[] { 3, 2, 2, 2 }, new[] { "/", ".", "." });
    }

    /// Eén gedeelde geldformattering voor de hele app (voorheen 5 eigen kopieën, in 2 verschillende formaten -
    /// zie bevinding 10 van de audit van 2026-12-18): altijd exact 2 decimalen (dus "€ 112,50", nooit het
    /// afgekapte "€ 112,5"), en nooit afgerond op een heel getal (dat verborg centen-verschillen, bv. "€ 133"
    /// i.p.v. de werkelijke "€ 132,99").
    public static string FormatMoney(decimal n)
    {
        var neg = n < 0;
        var s = Math.Abs(n).ToString("#,0.00", CultureInfo.GetCultureInfo("nl-BE"));
        return $"{(neg ? "- " : "")}€ {s}";
    }
}
