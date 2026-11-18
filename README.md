# Aldente

Webapplicatie waarmee Aldente Interieur (meubelwinkel in Dilbeek) offertes invult, bekijkt, afdrukt, als PDF opslaat en mailt.

**Huidige versie:** 0 (zie [RELEASES.md](RELEASES.md))

## Hoe werkt de software
- Je vult een offerte in (klant, groepen met regels, extra regels, voorwaarden). Rechts zie je live het A4-voorbeeld, automatisch gepagineerd.
- Offertenummer wordt automatisch `yyyymmdd_NaamInCamelCase`. Alle prijzen zijn excl. btw.
- Vóór afdrukken, PDF of mailen controleert de app of alles ingevuld is.
- **Afdrukken** op blanco papier (met logo, voettekst en voorwaarden) of op voorgedrukt papier (enkel de tekst). **PDF** en **Mailen** zijn altijd volledig.
- Offertes worden lokaal in de browser bewaard (localStorage) en kunnen via "Mijn offertes" worden gezocht, gedupliceerd en als back-up weggeschreven/ingelezen. Een gedeelde opslag via een .NET API staat gepland.

## Starten
```bash
cd App
npm install
npx ng serve      # http://localhost:4200
npx ng build      # productie-build naar App/dist/offerte-app/browser
```

## Meer info
- Volledige techniek, afspraken en open punten: [App/README.md](App/README.md)
- Versiegeschiedenis: [RELEASES.md](RELEASES.md)
- Context voor Claude Code: [CLAUDE.md](CLAUDE.md)
