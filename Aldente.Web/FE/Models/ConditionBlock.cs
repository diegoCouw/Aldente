namespace Aldente.Web.Models;

public enum ConditionBlockKind
{
    Title,
    Article,
    P,
}

/// Algemene voorwaarden, overgetypt van het voorgedrukte sjabloon (App/info/Aldente_achterkant_voorwaarde.jpeg).
public class ConditionBlock
{
    public ConditionBlockKind Kind { get; init; }

    /// Optioneel genummerd begin van een alinea, bv. "2.1." (cursief vet).
    public string? Num { get; init; }

    public required string Text { get; init; }
}
