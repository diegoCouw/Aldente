// Beheert de service worker-registratie en het controleren op/toepassen van updates ("Controleer op updates",
// plus automatisch bij elke opstart - zie UpdateCheckService.cs). Registreert de service worker hier zelf
// (i.p.v. de vroegere inline registratie in index.html), zodat we ook de updatefound/installed-cyclus kunnen
// volgen en netjes kunnen doorgeven aan Blazor. Nooit automatisch herladen zodra een nieuwe versie klaarstaat:
// dat zou onopgeslagen werk in de offerte kunnen wegsturen - de gebruiker klikt zelf op "Vernieuwen" in de
// banner (zie applyUpdate hieronder).
let registration = null;
let dotNetRef = null;

window.updateInterop = {
    register: async function (dotNetHelper) {
        if (!('serviceWorker' in navigator)) {
            return;
        }

        dotNetRef = dotNetHelper;
        // updateViaCache: 'none' is nodig omdat service-worker.js zelf nooit van inhoud verandert (de
        // versie zit enkel in het geïmporteerde service-worker-assets.js via self.assetsManifest.version) -
        // zonder deze optie haalt de browser dat bestand standaard via de gewone HTTP-cache op, en kan een
        // echte nieuwe release zo onopgemerkt blijven.
        registration = await navigator.serviceWorker.register('service-worker.js', { updateViaCache: 'none' });

        registration.addEventListener('updatefound', () => {
            const installing = registration.installing;
            if (!installing) {
                return;
            }

            installing.addEventListener('statechange', () => {
                if (installing.state === 'installed' && navigator.serviceWorker.controller) {
                    // Er was al een actieve service worker: dit is een echte update, niet de allereerste install.
                    dotNetRef?.invokeMethodAsync('OnUpdateAvailable');
                }
            });
        });

        // Zodra de nieuwe service worker het overneemt (na skipWaiting via applyUpdate hieronder): herladen.
        // De vlag laat na herladen weten dat dit een update was, zodat we dan alsnog een bevestiging kunnen
        // tonen ("Bijgewerkt naar de nieuwste versie") i.p.v. stilzwijgend te verversen.
        navigator.serviceWorker.addEventListener('controllerchange', () => {
            sessionStorage.setItem('aldente.justUpdated', '1');
            window.location.reload();
        });

        // Meteen bij elke opstart ook expliciet checken, i.p.v. enkel op de browser's eigen interval/heuristiek
        // te vertrouwen - zo zijn gebruikers ten alle tijden up-to-date.
        registration.update().catch(() => { });
    },

    // Voor de "Controleer op updates"-knop: vraagt de browser service-worker.js opnieuw op te halen (altijd
    // over het netwerk, nooit uit de HTTP-cache) en te vergelijken met wat al geregistreerd staat. Geeft
    // 'gevonden' terug als dat een nieuwe installatie in gang zet (zie updatefound hierboven, dat dan ook de
    // banner toont), 'actueel' als er niets nieuws is, of 'niet-beschikbaar' zonder service worker-ondersteuning.
    checkNow: async function () {
        if (!('serviceWorker' in navigator)) {
            return 'niet-beschikbaar';
        }

        if (!registration) {
            registration = await navigator.serviceWorker.register('service-worker.js', { updateViaCache: 'none' });
        }

        try {
            await registration.update();
        } catch (e) {
            // Bv. InvalidStateError ("The object is in an invalid state") als er al een installatie bezig
            // is - bv. de automatische controle bij opstart (zie register() hierboven) die nog loopt. Geen
            // echte fout: gewoon even wachten en het resultaat van die lopende installatie aflezen hieronder.
        }

        await new Promise(r => setTimeout(r, 1000));
        return registration.waiting ? 'gevonden' : 'actueel';
    },

    applyUpdate: function () {
        registration?.waiting?.postMessage({ type: 'SKIP_WAITING' });
    },

    // Voor de bevestiging na een herlading door applyUpdate hierboven (zie register()).
    consumeJustUpdated: function () {
        const wasUpdated = sessionStorage.getItem('aldente.justUpdated') === '1';
        sessionStorage.removeItem('aldente.justUpdated');
        return wasUpdated;
    },
};
