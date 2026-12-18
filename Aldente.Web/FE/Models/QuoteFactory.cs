namespace Aldente.Web.Models;

/// Nieuwe/lege offertes en regels, de voorbeeldofferte en de standaardlijsten (groepen, merken/meubels).
public static class QuoteFactory
{
    public static QuoteLine NewLine() => new()
    {
        Qty = 1,
        Brand = "",
        Description = "",
        Dim = new decimal?[3],
        DimUnit = DimUnit.Cm,
        Finish = "",
        Details = "",
        UnitPrice = null,
        Discount = null,
        DiscountKind = PercentOrAmount.Percentage,
        VatPercent = null,
        Margin = null,
        MarginKind = PercentOrAmount.Percentage,
        IsVariant = false,
    };

    public static ServiceLine NewService() => new()
    {
        Description = "",
        PriceKind = ServicePriceKind.Flat,
        Price = null,
        Hours = null,
    };

    public static QuoteGroup NewGroup(string name) => new()
    {
        Name = name,
        Lines = [NewLine()],
    };

    public static Quote EmptyQuote() => new()
    {
        Number = "",
        CustomerName = "",
        Street = "",
        PostalCode = "",
        City = "",
        Phone = "",
        Email = "",
        Place = "Dilbeek",
        Date = DateTime.Today.ToString("yyyy-MM-dd"),
        Subject = "Voorstel, leveren en plaatsen van meubilair:",
        Services = [],
        Groups = [],
        ExtraLines = [new QuoteExtraLine { Label = "Opmeting, tekening, levering en plaatsing", Amount = 0 }],
        PaymentTerms = "voorschot 30%\nsaldo bij levering",
        Validity = "Deze offerte is 1 week geldig.",
        DeliveryTerm = "",
    };

    public static readonly string[] DefaultGroupCatalog =
    [
        "Tafel",
        "Ladeblok",
        "Bureaustoel",
        "Boekenplank",
        "Mobiele Leeslamp",
        "Kunstwerk",
    ];

    /// Merken met de meubels die er al voor gebruikt zijn (stockdatabank, zie <see cref="Services.CatalogStore"/>).
    /// "Merkloos" staat er altijd bij (zie <see cref="Services.CatalogStore.BrandlessBrand"/>): een vast merk,
    /// niet te verwijderen/hernoemen, voor meubels zonder specifieke fabrikant.
    public static readonly Dictionary<string, CatalogItem[]> DefaultBrandCatalog = new()
    {
        ["Zeus"] = [new() { Name = "Tavolo" }],
        ["Rimadesio"] = [new() { Name = "glass drawer unit" }],
        ["Arper"] = [new() { Name = "Catifa 46" }],
        ["B&B Italia"] = [new() { Name = "IU5" }],
        ["Flos"] = [new() { Name = "Kelvin EDGE base" }],
        ["Merkloos"] = [],
    };

    private static QuoteLine Line(Action<QuoteLine> configure)
    {
        var line = NewLine();
        configure(line);
        return line;
    }

    public static Quote SampleQuote()
    {
        var number = QuoteCalculations.BuildQuoteNumber("2024-07-29", "Kim & Danny De vogel");
        return new Quote
        {
            Number = number,
            CustomerName = "Kim & Danny De vogel",
            Street = "Eeckelstraat .",
            PostalCode = "1755",
            City = "Gooik",
            Phone = "04 87/87 87 27",
            Place = "Dilbeek",
            Date = "2024-07-29",
            Subject = "Voorstel, leveren en plaatsen van meubilair bureau:",
            Groups =
            [
                new QuoteGroup
                {
                    Name = "Tafel",
                    Lines =
                    [
                        Line(l => { l.Qty = 1; l.Brand = "Zeus"; l.Description = "Tavolo"; l.Dim = [295, 60, 74]; l.Finish = "wit gelakt staal"; l.UnitPrice = 3669; }),
                        Line(l => { l.Qty = 2; l.Description = "snoerdoorlaat"; l.UnitPrice = 168; }),
                        Line(l => { l.Qty = 1; l.Description = "kabelgoot"; l.UnitPrice = null; l.PriceNote = "in afwachting"; }),
                    ],
                },
                new QuoteGroup
                {
                    Name = "Ladeblok",
                    Lines =
                    [
                        Line(l => { l.Qty = 1; l.Brand = "Rimadesio"; l.Description = "glass drawer unit"; l.Finish = "Neve Opaco"; l.Details = "rolbaar - 3 schuifladen met slot"; l.UnitPrice = 1781; }),
                    ],
                },
                new QuoteGroup
                {
                    Name = "Bureaustoel",
                    Lines =
                    [
                        Line(l => { l.Qty = 2; l.Brand = "Arper"; l.Description = "Catifa 46"; l.Finish = "zitting leder - structuur chrome"; l.Details = "verstelbaar in hoogte - draaibaar - rolbaar - met armleuning"; l.UnitPrice = 1470; }),
                    ],
                },
                new QuoteGroup
                {
                    Name = "Boekenplank",
                    Lines =
                    [
                        Line(l => { l.Qty = 5; l.Brand = "Rimadesio"; l.Dim = [174, 28.5m, null]; l.Finish = "structuur: Bianco Latte - insert: Litech Piedra"; l.UnitPrice = 735; }),
                    ],
                },
                new QuoteGroup
                {
                    Name = "Mobiele Leeslamp",
                    Lines =
                    [
                        Line(l => { l.Qty = 1; l.Brand = "Flos"; l.Description = "Kelvin EDGE base"; l.Finish = "wit poederlak"; l.Details = "dimbaar - 2700/3200K verstelbaar"; l.UnitPrice = 355; }),
                    ],
                },
                new QuoteGroup
                {
                    Name = "Kunstwerk: Rayes Vardy",
                    Lines =
                    [
                        Line(l => { l.Qty = 1; l.Description = "Partitura VII"; l.Dim = [127, 127, null]; l.Details = "mixed technique on canvas - met houten frame\nbuitenmaat"; l.UnitPrice = 1868; }),
                    ],
                },
            ],
            ExtraLines =
            [
                new QuoteExtraLine { Label = "Opmeting, tekening, levering en plaatsing", Amount = 0 },
                new QuoteExtraLine { Label = "Korting kunstwerk", Amount = -1868 },
            ],
            PaymentTerms = "voorschot 30%\nsaldo bij levering",
            Validity = "Deze offerte is 1 week geldig.",
            DeliveryTerm = "12 werkweken",
        };
    }
}
