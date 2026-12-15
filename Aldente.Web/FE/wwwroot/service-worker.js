// In ontwikkeling (dotnet run) altijd rechtstreeks van het netwerk laden, geen offline-ondersteuning:
// caching zou het ontwikkelen bemoeilijken (wijzigingen zouden niet meteen zichtbaar zijn na een herlading).
// Bij het publiceren (dotnet publish) vervangt de SDK dit bestand automatisch door service-worker.published.js.
self.addEventListener('fetch', () => { });
