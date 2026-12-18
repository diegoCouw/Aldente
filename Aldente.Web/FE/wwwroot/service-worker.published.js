// Bewaart alle statische bestanden in de cache, plus index.html als offline-terugval. Voor al de rest
// (bv. een eventuele toekomstige .NET API, roadmap-stap 19) valt dit terug op het netwerk.
// Standaard Blazor WebAssembly-sjabloon voor een installeerbare PWA; service-worker-assets.js wordt
// door de SDK automatisch aangemaakt bij dotnet publish (zie de ServiceWorker-regel in Aldente.Web.csproj).

self.importScripts('./service-worker-assets.js');
self.addEventListener('install', event => event.waitUntil(onInstall(event)));
self.addEventListener('activate', event => event.waitUntil(onActivate(event)));
self.addEventListener('fetch', event => event.respondWith(onFetch(event)));
// Voor "Controleer op updates" (zie updateInterop.js/applyUpdate): laat een klaarstaande nieuwe service worker
// meteen overnemen in plaats van te wachten tot alle tabbladen met de oude versie gesloten zijn.
self.addEventListener('message', event => {
    if (event.data?.type === 'SKIP_WAITING') {
        self.skipWaiting();
    }
});

const cacheNamePrefix = 'aldente-offertes-cache-';
const cacheName = `${cacheNamePrefix}${self.assetsManifest.version}`;
const offlineAssetsInclude = [
    /\.dll$/, /\.pdb$/, /\.wasm/, /\.html/, /\.js$/, /\.json$/, /\.css$/,
    /\.woff$/, /\.woff2$/, /\.ttf$/, /\.png$/, /\.jpe?g$/, /\.gif$/, /\.ico$/,
    /\.blat$/, /\.dat$/, /\.webmanifest$/, /\.svg$/,
];
const offlineAssetsExclude = [/^service-worker\.js$/];

// Het basispad (bv. "/Aldente/" op GitHub Pages) wordt hier afgeleid van de eigen URL van dit script - dat
// werkt vanzelf voor elke submap, zonder dat dit bestand ooit nog aangepast moet worden bij het publiceren.
// Voorheen stond hier een hardgecodeerd "/", dat de CI-pipeline via een sed-commando moest patchen voor
// GitHub Pages; faalde die patch stil (bv. omdat deze regel ooit verandert), dan installeerde de service
// worker nooit meer correct - zie RELEASES.md 0.26.12.18-7 en bevinding 17 van de audit van 2026-12-18.
const baseUrl = new URL('./', self.location);
const manifestUrlList = self.assetsManifest.assets
    .filter(asset => offlineAssetsInclude.some(pattern => pattern.test(asset.url)))
    .filter(asset => !offlineAssetsExclude.some(pattern => pattern.test(asset.url)))
    .map(asset => new URL(asset.url, baseUrl).href);

async function onInstall() {
    console.info('Service worker: installeren');

    // Alle passende bestanden uit het assets-manifest ophalen en in de cache bewaren.
    const assetsRequests = manifestUrlList.map(asset => new Request(asset, { cache: 'no-cache' }));
    await caches.open(cacheName).then(cache => cache.addAll(assetsRequests));
}

async function onActivate() {
    console.info('Service worker: activeren');

    // Oude, niet meer gebruikte caches opruimen.
    const cacheKeys = await caches.keys();
    await Promise.all(cacheKeys
        .filter(key => key.startsWith(cacheNamePrefix) && key !== cacheName)
        .map(key => caches.delete(key)));

    // Meteen de regie overnemen (i.p.v. te wachten op de volgende navigatie), zodat de 'controllerchange' in
    // updateInterop.js meteen afgaat en de pagina effectief herlaadt na "Vernieuwen".
    await self.clients.claim();
}

async function onFetch(event) {
    let cachedResponse = null;
    if (event.request.method === 'GET') {
        // Voor elke navigatie-aanvraag index.html uit de cache proberen te tonen.
        const shouldServeIndexHtml = event.request.mode === 'navigate';

        const request = shouldServeIndexHtml ? 'index.html' : event.request;
        const cache = await caches.open(cacheName);
        cachedResponse = await cache.match(request);
    }

    return cachedResponse || fetch(event.request);
}
