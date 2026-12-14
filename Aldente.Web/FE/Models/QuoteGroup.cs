namespace Aldente.Web.Models;

/// Een groep (bv. "Tafel", "Ladeblok: Kunstwerk") met zijn regels.
public class QuoteGroup
{
    /// Groepsnaam; mag een toevoeging hebben na een dubbele punt (bv. "Kunstwerk: Rayes Vardy").
    public string Name { get; set; } = "";

    public List<QuoteLine> Lines { get; set; } = new();
}
