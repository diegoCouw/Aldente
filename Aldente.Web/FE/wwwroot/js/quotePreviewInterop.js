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

        // De hoogte van een blok = de afstand van de bovenrand van zijn marge tot die van het volgende blok (het
        // laatste: tot de onderrand van zijn marge). Voorheen enkel getBoundingClientRect().height, zonder de
        // marges tussen de blokken: op het scherm (omkaderde vakken met marges) liep een blad daardoor ±70px
        // verder door dan gemeten - het totalenblok schoof over de voettekst, die dan de klik op de margeknop
        // opving (gemeld door Diego, 2026-12-19).
        // Een verborgen blok (display: none, bv. "+ Groep toevoegen" in de afdrukmeting) neemt geen plaats in:
        // hoogte 0, en het telt niet mee als "volgend blok" (zijn positie is dan betekenisloos).
        const kinderen = Array.from(container.children);
        const zichtbaar = kinderen.map((c) => getComputedStyle(c).display !== 'none');
        const margeTop = kinderen.map((c) => c.getBoundingClientRect().top - (parseFloat(getComputedStyle(c).marginTop) || 0));
        const heights = kinderen.map((c, i) => {
            if (!zichtbaar[i]) {
                return 0;
            }
            let volgende = i + 1;
            while (volgende < kinderen.length && !zichtbaar[volgende]) {
                volgende++;
            }
            if (volgende < kinderen.length) {
                return Math.max(0, margeTop[volgende] - margeTop[i]);
            }
            const r = c.getBoundingClientRect();
            return Math.max(0, r.bottom + (parseFloat(getComputedStyle(c).marginBottom) || 0) - margeTop[i]);
        });
        return {
            available: container.clientHeight,
            heights: heights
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
