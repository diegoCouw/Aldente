// Generieke helpers voor een natieve <dialog> (showModal/close), en voor het afdrukken van de
// kalibratie-testpagina (afdrukinstellingen): toont tijdelijk enkel de testpagina via een klasse op <body>,
// zodat de globale afdrukregels (wwwroot/css/app.css) de rest van de pagina verbergen.
//
// showModal() maakt de achterliggende pagina wel "inert" (geen klikken/focus), maar blokkeert op zich geen
// muiswiel-scroll erop: zonder dit zou scrollen in een lange lijst binnen de dialoog, eenmaal het einde ervan
// bereikt is, "doorketsen" naar de offerte erachter. Luistert naar het natieve "close"-event (capture-fase,
// want dat event bubbelt zelf niet) zodat dit ook werkt bij sluiten via Escape, niet enkel via de eigen
// Close()-knop - en telt met document.querySelectorAll, zodat het ook klopt als er toevallig meerdere
// dialogen tegelijk open staan (bv. een bevestigingsvenster boven een andere dialoog).
document.addEventListener('close', function () {
    document.body.classList.toggle('modal-open', document.querySelectorAll('dialog[open]').length > 0);
}, true);

window.dialogInterop = {
    showModal: function (el) {
        // Bewerkdialogen (attribuut data-annuleer-vragen, zie AnnuleerBevestiging.cs): Escape mag niet meteen
        // sluiten - Blazor vraagt eerst bevestiging als er wijzigingen zijn (via @oncancel) en sluit pas daarna
        // zelf. Blazors eigen preventDefault hield de native afsluiting niet tegen (bevinding L10 van de audit van
        // 2026-12-19, gecontroleerd in Edge), vandaar deze luisteraar rechtstreeks op het element zelf.
        if (el && el.hasAttribute('data-annuleer-vragen') && !el.__annuleerLuisteraar) {
            el.addEventListener('cancel', (e) => e.preventDefault());
            el.__annuleerLuisteraar = true;
        }
        el?.showModal();
        document.body.classList.add('modal-open');
    },
    close: function (el) {
        el?.close();
    },
    printTestPage: function () {
        document.body.classList.add('printing-test');
        const done = () => {
            document.body.classList.remove('printing-test');
            window.removeEventListener('afterprint', done);
        };
        window.addEventListener('afterprint', done);
        window.print();
    }
};
