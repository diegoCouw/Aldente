namespace Aldente.Web.Models;

/// Een klant uit het klantenbestand (roadmap-stap 15): bewaarde klantgegevens om een nieuwe offerte sneller
/// te starten. Losstaand van Quote - een offerte bewaart een kopie van deze velden, geen verwijzing.
public class Client
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Street { get; set; } = "";
    public string PostalCode { get; set; } = "";
    public string City { get; set; } = "";
    public string? Phone { get; set; }
    public string? Email { get; set; }
}
