// Meet de beschikbare hoogte van het tekstvlak en de hoogte van elk blok erin,
// zodat Blazor (QuotePreview.razor) kan bepalen hoe de blokken over de bladen verdeeld worden.
window.quotePreviewInterop = {
    measure: function (container) {
        if (!container) {
            return { available: 0, heights: [] };
        }
        return {
            available: container.clientHeight,
            heights: Array.from(container.children).map((c) => c.getBoundingClientRect().height || 0)
        };
    }
};
