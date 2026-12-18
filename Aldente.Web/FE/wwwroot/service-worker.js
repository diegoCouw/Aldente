// In ontwikkeling (dotnet run) altijd rechtstreeks van het netwerk laden, geen offline-ondersteuning:
// caching zou het ontwikkelen bemoeilijken (wijzigingen zouden niet meteen zichtbaar zijn na een herlading).
// Bij het publiceren (dotnet publish) vervangt de SDK dit bestand automatisch door service-worker.published.js.
self.addEventListener('fetch', () => { });

// Ook hier (net als in service-worker.published.js) reageren op "Vernieuwen" (zie updateInterop.js), anders
// blijft de updatebanner na een klik gewoon staan omdat er dan niets gebeurt: geen skipWaiting, geen
// controllerchange, dus geen herlading.
self.addEventListener('message', event => {
    if (event.data?.type === 'SKIP_WAITING') {
        self.skipWaiting();
    }
});
self.addEventListener('activate', event => event.waitUntil(self.clients.claim()));
