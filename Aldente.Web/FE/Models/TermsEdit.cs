namespace Aldente.Web.Models;

/// De voorwaarden zoals bewerkt in TermsEditDialog (roadmap-stap 16): een eigen kopie, enkel toegepast op
/// de offerte als er effectief op "Opslaan" geklikt wordt.
public record TermsEdit(string PaymentTerms, string Validity, string DeliveryTerm);
