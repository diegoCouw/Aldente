namespace Aldente.Web.Models;

/// Eén opgeslagen offerte in "Mijn offertes".
public sealed class SavedQuote
{
    public string Id { get; set; } = "";

    /// ISO-tijdstip (UTC) van de laatste keer opslaan.
    public string SavedAt { get; set; } = "";

    public Quote Quote { get; set; } = new();
}
