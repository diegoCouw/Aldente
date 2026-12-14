// Generieke helpers voor een natieve <dialog> (showModal/close), en voor het afdrukken van de
// kalibratie-testpagina (afdrukinstellingen): toont tijdelijk enkel de testpagina via een klasse op <body>,
// zodat de globale afdrukregels (wwwroot/css/app.css) de rest van de pagina verbergen.
window.dialogInterop = {
    showModal: function (el) {
        el?.showModal();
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
