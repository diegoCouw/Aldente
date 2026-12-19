using Microsoft.JSInterop;

namespace Aldente.Web.Tests;

/// Gedeelde neppe IJSRuntime voor alle tests (voorheen vijf identieke kopieën, één per testbestand): ondersteunt
/// de twee localStorage-aanroepen, met een woordenboek i.p.v. een echte browser-opslag. Twee stores op dezelfde
/// instantie gedragen zich als twee vensters/tabbladen op dezelfde browseropslag.
internal sealed class FakeLocalStorageJsRuntime : IJSRuntime
{
    public Dictionary<string, string> Storage { get; } = new();

    /// Doet alsof de opslag vol is: elke setItem faalt.
    public bool ThrowOnSetItem;

    /// Doet alsof de opslag vol is, maar enkel voor deze ene sleutel.
    public string? ThrowOnSetItemKey;

    /// Overschrijft het resultaat van elke getItem (voor tests met corrupte/ontbrekende data).
    public string? NextGetItemResult;

#pragma warning disable BL0016 // dit is de neppe implementatie zelf, geen aanroep die beveiligd moet worden
    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
        InvokeAsync<TValue>(identifier, CancellationToken.None, args);
#pragma warning restore BL0016

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
        switch (identifier)
        {
            case "localStorage.getItem":
                var key = (string)args![0]!;
                var value = NextGetItemResult ?? (Storage.TryGetValue(key, out var v) ? v : null);
                return ValueTask.FromResult((TValue)(object?)value!);
            case "localStorage.setItem":
                var setKey = (string)args![0]!;
                if (ThrowOnSetItem || setKey == ThrowOnSetItemKey)
                {
                    throw new JSException("QuotaExceededError");
                }

                Storage[setKey] = (string)args[1]!;
                return ValueTask.FromResult(default(TValue)!);
            default:
                throw new NotSupportedException($"Onverwachte JS-aanroep in test: {identifier}");
        }
    }
}
