using Microsoft.JSInterop;

namespace Aldente.Web.Components;

/// Annuleren van een bewerkdialoog (knop "Annuleren", het kruisje of Escape) gooit de wijzigingen in die dialoog
/// weg. Voorheen gebeurde dat zonder te vragen; op vraag van Diego (bevinding L10 van de audit van 2026-12-19)
/// vraagt de dialoog nu eerst bevestiging - maar enkel als er echt iets gewijzigd is sinds het openen.
public static class AnnuleerBevestiging
{
    public const string Vraag = "Je wijzigingen in dit venster zijn nog niet opgeslagen. Wil je annuleren zonder op te slaan?";

    /// Of de dialoog mag sluiten: meteen ja als <paramref name="huidig"/> gelijk is aan de momentopname bij het
    /// openen (<paramref name="origineel"/>), anders na bevestiging door de gebruiker.
    public static async Task<bool> MagSluitenAsync(IJSRuntime js, string origineel, string huidig)
    {
        if (origineel == huidig)
        {
            return true;
        }

        try
        {
            return await js.InvokeAsync<bool>("confirm", Vraag);
        }
        catch (JSDisconnectedException)
        {
            return true;
        }
    }
}
