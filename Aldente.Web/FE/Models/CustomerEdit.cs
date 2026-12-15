namespace Aldente.Web.Models;

/// De klantvelden zoals bewerkt in CustomerEditDialog (roadmap-stap 16): een eigen kopie, enkel toegepast op
/// de offerte als er effectief op "Opslaan" geklikt wordt.
public record CustomerEdit(string Name, string Street, string PostalCode, string City, string? Phone, string? Email, string Place, string Date);
