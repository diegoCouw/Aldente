// Beheert de service worker-registratie en het controleren op/toepassen van updates ("Controleer op updates",
// plus automatisch bij elke opstart - zie UpdateCheckService.cs). Registreert de service worker hier zelf
// (i.p.v. de vroegere inline registratie in index.html), zodat we ook de updatefound/installed-cyclus kunnen
// volgen en netjes kunnen doorgeven aan Blazor. Nooit automatisch herladen zodra een nieuwe versie klaarstaat:
// dat zou onopgeslagen werk in de offerte kunnen wegsturen - de gebruiker klikt zelf op "Vernieuwen" in de
// banner (zie applyUpdate hieronder).
let registration = null;
let dotNetRef = null;
// Wordt enkel "true" gezet door applyUpdate hieronder (expliciete klik op "Vernieuwen" in dit tabblad). De
// "controllerchange"-listener herlaadt hierdoor nooit meer vanzelf bij de allereerste installatie (ook niet
// vlak na "site-gegevens wissen") of omdat een ANDER tabblad op "Vernieuwen" klikte - zie bevinding 3 van de
// audit van 2026-12-18: onopgeslagen werk (bv. een open groepsdialoog) overleefde zo'n onverwachte herlading niet.
let applyUpdateClicked = false;

function attachInstallingListener(installing) {
    installing.addEventListener('statechange', () => {
        if (installing.state === 'installed' && navigator.serviceWorker.controller) {
            // Er was al een actieve service worker: dit is een echte update, niet de allereerste install.
            dotNetRef?.invokeMethodAsync('OnUpdateAvailable');
        }
    });
}

window.updateInterop = {
    register: async function (dotNetHelper) {
        if (!('serviceWorker' in navigator)) {
            return;
        }

        dotNetRef = dotNetHelper;

        // Best-effort: vraagt de browser om deze opslag niet automatisch op te ruimen bij schijfgebrek ("best
        // effort" storage is de standaard). Faalt dit (bv. geen toestemming, of niet ondersteund), dan gaat de
        // app gewoon verder zoals voorheen - puur een extra beveiliging tegen dataverlies.
        try {
            await navigator.storage?.persist?.();
        } catch { }

        // updateViaCache: 'none' is nodig omdat service-worker.js zelf nooit van inhoud verandert (de
        // versie zit enkel in het geïmporteerde service-worker-assets.js via self.assetsManifest.version) -
        // zonder deze optie haalt de browser dat bestand standaard via de gewone HTTP-cache op, en kan een
        // echte nieuwe release zo onopgemerkt blijven.
        registration = await navigator.serviceWorker.register('service-worker.js', { updateViaCache: 'none' });

        // De browser kan al vóór Blazor opstartte zelf een update gevonden/geïnstalleerd hebben (bv. via haar
        // eigen achtergrondcontrole) - zonder deze meteen-bij-registratie-check zou zo'n update, als ze al
        // klaarstaat (".waiting") of nog bezig is (".installing"), hier onopgemerkt blijven (zie bevinding 2).
        if (registration.waiting && navigator.serviceWorker.controller) {
            dotNetRef?.invokeMethodAsync('OnUpdateAvailable');
        } else if (registration.installing) {
            attachInstallingListener(registration.installing);
        }

        registration.addEventListener('updatefound', () => {
            if (registration.installing) {
                attachInstallingListener(registration.installing);
            }
        });

        // Zodra de nieuwe service worker het overneemt (na skipWaiting via applyUpdate hieronder): herladen -
        // maar enkel als dit tabblad zelf op "Vernieuwen" klikte (zie applyUpdateClicked hierboven). De vlag
        // laat na herladen weten dat dit een update was, zodat we dan alsnog een bevestiging kunnen tonen
        // ("Bijgewerkt naar de nieuwste versie") i.p.v. stilzwijgend te verversen.
        navigator.serviceWorker.addEventListener('controllerchange', () => {
            if (!applyUpdateClicked) {
                return;
            }
            sessionStorage.setItem('aldente.justUpdated', '1');
            window.location.reload();
        });

        // Meteen bij elke opstart ook expliciet checken, i.p.v. enkel op de browser's eigen interval/heuristiek
        // te vertrouwen - zo zijn gebruikers ten alle tijden up-to-date.
        registration.update().catch(() => { });
    },

    // Voor de "Controleer op updates"-knop: vraagt de browser service-worker.js opnieuw op te halen (altijd
    // over het netwerk, nooit uit de HTTP-cache) en te vergelijken met wat al geregistreerd staat. Geeft
    // 'gevonden' terug als er al een nieuwe versie klaarstaat, 'bezig' als er net een installatie gestart is
    // (die loopt op de achtergrond verder - de updatefound/statechange-listener hierboven toont vanzelf de
    // "Vernieuwen"-balk zodra ze klaar is, hoelang dat ook duurt), 'actueel' als er niets nieuws is, of
    // 'niet-beschikbaar' zonder service worker-ondersteuning.
    //
    // Bewust NIET op de volledige installatie wachten (eerdere versie deed dat, met een wachtlus tot
    // "installed"): registration.update() is zelf al de volledige "ophalen + vergelijken"-stap - of er een
    // nieuwe versie is, is daarmee meteen geweten. Het installeren (alle bestanden ophalen/cachen) is een
    // apart, soms traag proces dat toch al via de bestaande updatefound-listener wordt afgehandeld; dat hier
    // nogmaals afwachten maakte deze knop onnodig traag zonder iets extra's te weten te komen.
    checkNow: async function () {
        if (!('serviceWorker' in navigator)) {
            return 'niet-beschikbaar';
        }

        if (!registration) {
            registration = await navigator.serviceWorker.register('service-worker.js', { updateViaCache: 'none' });
        }

        if (registration.waiting) {
            // Een vorige controle (bv. automatisch bij opstart) vond al een update en die staat al klaar.
            return 'gevonden';
        }

        try {
            await registration.update();
        } catch (e) {
            // Bv. InvalidStateError ("The object is in an invalid state") als er al een installatie bezig
            // is - bv. de automatische controle bij opstart (zie register() hierboven) die nog loopt. Geen
            // echte fout: gewoon verdergaan en het resultaat hieronder aflezen.
        }

        if (registration.waiting) {
            return 'gevonden';
        }

        // registration.installing staat niet noodzakelijk meteen na await registration.update() (de browser
        // heeft daar zelf nog een ogenblik voor nodig) - daarom heel even (niet de hele installatie!) wachten
        // tot dat zichtbaar wordt.
        if (!registration.installing) {
            await new Promise(r => setTimeout(r, 300));
        }

        if (registration.waiting) {
            return 'gevonden';
        }
        if (registration.installing) {
            return 'bezig';
        }
        return 'actueel';
    },

    applyUpdate: function () {
        applyUpdateClicked = true;
        registration?.waiting?.postMessage({ type: 'SKIP_WAITING' });
    },

    // Voor de bevestiging na een herlading door applyUpdate hierboven (zie register()).
    consumeJustUpdated: function () {
        const wasUpdated = sessionStorage.getItem('aldente.justUpdated') === '1';
        sessionStorage.removeItem('aldente.justUpdated');
        return wasUpdated;
    },

    // Vervangt de vroegere Help-tip "wis de site-gegevens" (die ook alle offertes/klanten/stock wist, zie
    // bevinding 1 van de audit van 2026-12-18): schrijft enkel de service worker-registratie uit en herlaadt,
    // zonder de opgeslagen data aan te raken.
    unregisterAndReload: async function () {
        if ('serviceWorker' in navigator) {
            const existing = await navigator.serviceWorker.getRegistration();
            await existing?.unregister();
        }
        window.location.reload();
    },
};
