// Downloadt tekst (de back-up van "Mijn offertes") als bestand, via een tijdelijke onzichtbare <a>-link.
window.libraryInterop = {
    downloadJson: function (filename, json) {
        const blob = new Blob([json], { type: 'application/json' });
        const url = URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = url;
        a.download = filename;
        document.body.appendChild(a);
        a.click();
        a.remove();
        setTimeout(() => URL.revokeObjectURL(url), 10000);
    }
};
