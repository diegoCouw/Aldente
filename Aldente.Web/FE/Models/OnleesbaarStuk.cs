namespace Aldente.Web.Models;

/// Een stuk opgeslagen gegevens dat niet (meer) gelezen kon worden (bv. één beschadigde offerte, of een hele
/// lijst in een onbekend formaat). Wordt apart bewaard i.p.v. overschreven, zie
/// <see cref="Services.Veiligheidskopie"/>, en gaat mee in de back-up zodat het nog te herstellen valt.
public sealed class OnleesbaarStuk
{
    /// De opslagsleutel waar dit stuk vandaan kwam, bv. "aldente.quotes".
    public string Bron { get; set; } = "";

    /// ISO-tijdstip (UTC) waarop het stuk apart gezet werd.
    public string Tijdstip { get; set; } = "";

    /// De ruwe, onleesbare tekst zelf - ongewijzigd, zodat er niets van verloren gaat.
    public string Inhoud { get; set; } = "";
}
