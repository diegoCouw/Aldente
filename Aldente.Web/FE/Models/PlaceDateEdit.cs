namespace Aldente.Web.Models;

/// Plaats en datum zoals bewerkt in PlaceDateEditDialog: bewust een apart scherm van CustomerEditDialog,
/// Diego gaf expliciet aan dat het klant-scherm en het plaats/datum-scherm niet hetzelfde mogen zijn.
public record PlaceDateEdit(string Place, string Date);
