// Drukt af met de offertenummer als tijdelijke documenttitel, zodat "Opslaan als PDF" in het afdrukvenster
// een bruikbare bestandsnaam voorstelt. Nadien (na het afdrukvenster) komt de oorspronkelijke titel terug.
window.printInterop = {
    printWithTitle: function (title) {
        const previous = document.title;
        document.title = title || 'Offerte';
        const restore = () => {
            document.title = previous;
            window.removeEventListener('afterprint', restore);
        };
        window.addEventListener('afterprint', restore);
        window.print();
    },

    // PDF-export: drukt enkel de verborgen "export-stage" af (altijd blanco papier + achterzijde, via een
    // klasse op <body> die de globale afdrukregels in wwwroot/css/app.css gebruiken), ongeacht de gekozen
    // afdrukmodus/achterzijde-optie in de werkbalk. De gebruiker kiest zelf "Opslaan als PDF" in het afdrukvenster.
    printExport: function (title) {
        const previous = document.title;
        document.title = title || 'Offerte';
        document.body.classList.add('exporting-pdf');
        const restore = () => {
            document.title = previous;
            document.body.classList.remove('exporting-pdf');
            window.removeEventListener('afterprint', restore);
        };
        window.addEventListener('afterprint', restore);
        window.print();
    }
};
