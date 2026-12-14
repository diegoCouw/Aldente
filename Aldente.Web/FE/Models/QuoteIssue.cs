namespace Aldente.Web.Models;

/// Eén ontbrekend punt uit de controle vóór afdrukken/PDF.
public sealed record QuoteIssue(string Where, string Message);
