# Aldente

Webapplicatie waarmee Aldente Interieur (meubelwinkel in Dilbeek) offertes invult, bekijkt, afdrukt en als PDF opslaat (mailen gebeurt buiten de app).

**Huidige versie:** 0.26.12.19-3 (zie [RELEASES.md](RELEASES.md))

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
Beschrijft de Blazor-versie ([Aldente.Web/](Aldente.Web/)); de Angular-legacy staat beschreven in [App/README.md](App/README.md).
- Je vult de offerte rechtstreeks op het A4-voorbeeld in (klant, betreft, diensten, groepen met regels, extra regels, voorwaarden): klik op een onderdeel om het te bewerken. Het voorbeeld wordt automatisch over bladen verdeeld, zoals het afgedrukt wordt.
- Offertenummer wordt automatisch `yyyymmdd_NaamInCamelCase`. Prijzen staan excl. btw, of incl. btw met de schakelaar "Incl. btw" in de werkbalk. Merken/meubels uit de stockdatabank vullen prijs, marge en afmetingen automatisch in.
- Vóór het afdrukken controleert de app of alles ingevuld is; ontbreekt er iets, dan wordt er niet afgedrukt.
- **Afdrukken** op blanco papier (met logo, voettekst en algemene voorwaarden) of op voorgedrukt papier (enkel de tekst). Een PDF maak je via "Afdrukken" → "Opslaan als PDF". Mailen gebeurt buiten de app.
- Alles (offertes, klanten, stockdatabank, afdrukinstellingen, het concept) staat lokaal in de browser (localStorage). Via "Mijn offertes" kan je zoeken, dupliceren en een **back-up** maken/inlezen. Wat ooit niet gelezen kon worden, wordt niet overschreven maar apart bewaard (en zit mee in de back-up). Een gedeelde opslag via een .NET API staat gepland.

## Starten
```bash
cd Aldente.Web/FE
dotnet run                       # Blazor-versie (actief)
cd ../Aldente.Web.Tests
dotnet test                      # unit tests
```
De Angular-legacy (enkel nog als referentie): `cd App`, `npm install`, `npx ng serve`.

## Verder werken op een andere pc
- **Code, documentatie en Claude-context** komen mee via git (`git clone`).
- **Offertes, klanten, stockdatabank en afdrukinstellingen** staan in de localStorage van de browser en niet in git: maak in "Mijn offertes" een back-up en lees die op de andere pc in.
- **Het niet-opgeslagen concept** zit niet in die back-up: klik eerst op "Opslaan".
- **Claude-chatgeschiedenis en lokale Claude-instellingen** zitten niet in git. Start Claude Code vanuit de root en zeg "ga verder waar we gebleven zijn".
- Alle details: [Aldente.Web/README.md](Aldente.Web/README.md) (en [App/README.md](App/README.md) §8 voor de legacy).

## Meer info
- Volledige techniek, afspraken en open punten: [Aldente.Web/README.md](Aldente.Web/README.md) (Blazor, actief) en [App/README.md](App/README.md) (legacy)
- Versiegeschiedenis: [RELEASES.md](RELEASES.md)
- Context voor Claude Code: [CLAUDE.md](CLAUDE.md)
