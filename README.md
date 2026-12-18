# Aldente

Webapplicatie waarmee Aldente Interieur (meubelwinkel in Dilbeek) offertes invult, bekijkt, afdrukt, als PDF opslaat en mailt.

**Huidige versie:** 0.26.12.18-5 (zie [RELEASES.md](RELEASES.md))

**Herschrijving in uitvoering:** de app wordt stap voor stap herbouwd in **Blazor WebAssembly (.NET/C#)** in [Aldente.Web/](Aldente.Web/),
zodat ze in de taal van de ontwikkelaar (.NET) verder gezet wordt en later makkelijker gedeeld/gehost kan worden (eigen pc, en later eventueel Azure).
Stappen 1-9 (formulier, afdrukken, PDF, controle vóór afdrukken/PDF, lijstbeheer, Mijn offertes, PWA) zijn klaar; de kalibratie is
bevestigd op een echte printer. **Nieuw: de app is installeerbaar en op afstand bij te werken** via
[GitHub Pages](https://diegocouw.github.io/Aldente/) (installeren via "App installeren" in Edge/Chrome; een nieuwe release wordt
automatisch gepubliceerd en de geïnstalleerde app meldt dat zelf, zie Aldente.Web/README.md §4 punt 52-54). **Huidig doel: de app
releasen voor dagelijks gebruik op één pc** — de gedeelde opslag (losse .NET API-backend) is daarvoor niet dringend en komt pas
daarna aan bod. De werkende Angular-versie in [App/](App/) blijft intussen bestaan als **legacy**, ongewijzigd, tot de nieuwe versie
dezelfde functionaliteit heeft. Details en voortgang: [Aldente.Web/README.md](Aldente.Web/README.md).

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

## Verder werken op een andere pc
- **Code, documentatie en Claude-context** komen mee via git (`git clone`, daarna `npm install` in `App/`).
- **Offertes en lijsten** staan in de localStorage van de browser en niet in git: maak in "Mijn offertes" een back-up en lees die op de andere pc in.
- **Afdrukinstellingen en het niet-opgeslagen concept** zitten niet in die back-up: noteer ze of stel ze opnieuw in.
- **Claude-chatgeschiedenis en lokale Claude-instellingen** zitten niet in git. Start Claude Code vanuit de root en zeg "ga verder waar we gebleven zijn".
- Alle details: [App/README.md](App/README.md) §8.

## Meer info
- Volledige techniek, afspraken en open punten: [App/README.md](App/README.md)
- Versiegeschiedenis: [RELEASES.md](RELEASES.md)
- Context voor Claude Code: [CLAUDE.md](CLAUDE.md)
