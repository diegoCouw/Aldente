// Vangt onverwachte fouten op, ook buiten Blazor om of wanneer de hele app crasht (dan is er geen .NET meer
// om iets te loggen), en bewaart ze rechtstreeks in localStorage - zelfde sleutel/structuur als AppLogService.cs,
// zodat ze na een herlading alsnog te raadplegen zijn via "Logboek" onder Meer opties. Laadt bewust vroeg
// (vóór Blazor zelf), zodat ook een fout tijdens het opstarten zelf nog opgevangen wordt.
(function () {
    const KEY = 'aldente.log';
    const MAX = 200;

    // Zelfde tijdstempel als AppLogService.cs ("2026-12-19 14:05:09"), zodat de regels van JS en .NET in het
    // Logboek op dezelfde manier staan en chronologisch te lezen zijn (bevinding L11 van de audit van 2026-12-19).
    function tijdstempel() {
        const d = new Date();
        const p = (n) => String(n).padStart(2, "0");
        return `${d.getFullYear()}-${p(d.getMonth() + 1)}-${p(d.getDate())} ${p(d.getHours())}:${p(d.getMinutes())}:${p(d.getSeconds())}`;
    }

    function append(message) {
        try {
            const raw = localStorage.getItem(KEY);
            const entries = raw ? JSON.parse(raw) : [];
            entries.push(`${tijdstempel()} - ${message}`);
            while (entries.length > MAX) {
                entries.shift();
            }
            localStorage.setItem(KEY, JSON.stringify(entries));
        } catch (e) {
            // Niets aan te doen als zelfs dit faalt.
        }
    }

    window.addEventListener('error', (e) => {
        append(`Onverwachte fout: ${e.message || e.error}`);
    });
    window.addEventListener('unhandledrejection', (e) => {
        const reason = e.reason && e.reason.message ? e.reason.message : e.reason;
        append(`Onverwachte fout (promise): ${reason}`);
    });
})();
