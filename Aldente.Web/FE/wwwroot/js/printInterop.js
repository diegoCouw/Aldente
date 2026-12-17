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
    }
};
