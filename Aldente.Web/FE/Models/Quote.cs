namespace Aldente.Web.Models;

/// Een offerte (geen factuur). Alle prijzen excl. btw.
public class Quote
{
    /// Technische sleutel van een opgeslagen offerte (wordt bij het eerste opslaan toegekend).
    public string? Id { get; set; }

    public string Number { get; set; } = "";
    public string CustomerName { get; set; } = "";
    public string Street { get; set; } = "";
    public string PostalCode { get; set; } = "";
    public string City { get; set; } = "";
    public string? Phone { get; set; }

    /// Optioneel contactgegeven van de klant; komt mee op de offerte (zie QuotePreview).
    public string? Email { get; set; }

    public string Place { get; set; } = "";

    /// ISO yyyy-MM-dd.
    public string Date { get; set; } = "";

    public string Subject { get; set; } = "";

    /// Diensten (los van de meubel-groepen, bv. "opmeting"), komen vóór de groepen op de offerte.
    public List<ServiceLine> Services { get; set; } = new();

    public List<QuoteGroup> Groups { get; set; } = new();
    public List<QuoteExtraLine> ExtraLines { get; set; } = new();

    /// Meerregelig, één voorwaarde per regel.
    public string PaymentTerms { get; set; } = "";

    public string Validity { get; set; } = "";
    public string DeliveryTerm { get; set; } = "";
}
