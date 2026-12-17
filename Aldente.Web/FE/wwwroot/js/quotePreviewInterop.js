// Meet de beschikbare hoogte van het tekstvlak en de hoogte van elk blok erin,
// zodat Blazor (QuotePreview.razor) kan bepalen hoe de blokken over de bladen verdeeld worden.
window.quotePreviewInterop = {
    // "await document.fonts.ready" vóór het meten: het eigen lettertype (Jost, @font-face met
    // "font-display: swap" in app.css) laadt asynchroon, en tot het klaar is toont de browser tijdelijk een
    // ietwat kleiner vervanglettertype. Zonder deze wachttijd mat de allereerste paginering (vlak na het
    // openen van een offerte) soms met dat vervanglettertype - te weinig hoogte per blok - waardoor er een
    // blok te veel op het eerste blad terechtkwam. Op het scherm viel dat niet op (".sheet" heeft
    // "overflow: hidden", dus het laatste stukje werd gewoon onzichtbaar afgesneden), maar bij het
    // afdrukken/als PDF bewaren knipt Chromium niet af: het zet dat laatste stukje gewoon op een extra
    // pagina - vandaar dat de laatste regels op de afdruk op een volgende pagina belandden, terwijl alles op
    // het scherm netjes op één blad leek te passen.
    measure: async function (container) {
        if (document.fonts && document.fonts.ready) {
            try {
                await document.fonts.ready;
            } catch {
                // Kan niet wachten (zeldzame browser-eigenaardigheid): gewoon meteen meten, beter dan vastlopen.
            }
        }

        if (!container) {
            return { available: 0, heights: [] };
        }
        return {
            available: container.clientHeight,
            heights: Array.from(container.children).map((c) => c.getBoundingClientRect().height || 0)
        };
    },

    // Op welke groep het gegeven schermpunt het dichtst staat, voor het slepen van groepen (roadmap-stap 16):
    // -1 als er geen enkele groep is. Zoekt de dichtstbijzijnde groep (op verticale afstand tot het midden van
    // een regel-blokje met "data-group-index"), niet een exacte treffer - zo blijft het slepen werken ook als
    // losgelaten wordt in een kiertje tussen twee groepen, of voorbij de laatste groep (dan wint gewoon de
    // laatste). Een exacte elementFromPoint-treffer bleek in de praktijk te gevoelig voor de kleine marges
    // tussen de regel-blokjes.
    groupIndexAt: function (x, y) {
        var candidates = document.querySelectorAll('.preview .sheet [data-group-index]');
        var best = -1;
        var bestDist = Infinity;
        for (var i = 0; i < candidates.length; i++) {
            var rect = candidates[i].getBoundingClientRect();
            if (rect.width === 0 && rect.height === 0) continue;
            if (x < rect.left - 40 || x > rect.right + 40) continue;
            var cy = rect.top + rect.height / 2;
            var dist = Math.abs(cy - y);
            if (dist < bestDist) {
                bestDist = dist;
                best = parseInt(candidates[i].getAttribute('data-group-index'), 10);
            }
        }
        return best;
    }
};
