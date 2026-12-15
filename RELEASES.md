# Releases

Versienummer: `0.<jaar>.<maand>.<dag>` van de releasedatum, jaar als 2 cijfers, zonder voorloopnullen bij maand en dag (18 november 2026 = `0.26.11.18`, 7 maart 2027 = `0.27.3.7`).
De hoofdversie blijft `0` tot `1.0`. Een release hoort bij een afgeronde feature, niet bij elke commit.
Twee releases op één dag: `0.26.11.18-2`. Nieuwste bovenaan. Deze lijst is de bron van waarheid; `App/package.json` blijft `0.0.0`.

## Huidige versie: 0.26.12.15-2

| Versie | Datum | Wijzigingen |
|---|---|---|
| 0.26.12.15-2 | 2026-12-15 | Stockdatabank (Aldente.Web): eigen scherm (`/stockdatabank`) voor merken en hun meubels, elk met optionele categorie, standaardprijs en -afmetingen, met hernoemen/aanpassen/verwijderen; terugwaarts compatibel met oude opslag/back-ups. Kies je zo'n meubel op een offerteregel, dan vult de prijs/afmeting automatisch in. Verder: het kortingsbedrag staat nu ook zichtbaar op de offerte, en de prijsberekening staat in de dialoog stap voor stap uitgeschreven; de "Variant"-knop is duidelijker gemaakt; nieuwe offertes starten voortaan op voorgedrukt papier zonder achterzijde, bewaard als voorkeur. Zie [Aldente.Web/README.md](Aldente.Web/README.md) §4 (31-33). |
| 0.26.12.15 | 2026-12-15 | Blazor-herschrijving (Aldente.Web): stappen 1-8 klaar. Formulier met live A4-voorbeeld en automatische paginering, concept-opslag, afdrukken (blanco/voorgedrukt, achterzijde, afdrukinstellingen + kalibratie-testpagina), PDF-export (selecteerbare tekst, geen aparte PDF-library nodig), controle vóór afdrukken/PDF, lijstbeheer (groepen/merken/meubels, zelf aan te vullen), Mijn offertes (opslaan/zoeken/dupliceren/verwijderen/back-up). Mailen is op vraag geschrapt (de klant mailt zelf na het downloaden/afdrukken). De Angular-versie (`App/`) blijft ongewijzigd als legacy-referentie tot de Blazor-versie dezelfde functionaliteit heeft. Zie [Aldente.Web/README.md](Aldente.Web/README.md) §4 en §6. |
| 0 | 2026-11-18 | Basisversie. Offerte-app (Angular 22): formulier + live A4-voorbeeld, pagineren, afdrukken (blanco/voorgedrukt), PDF, mailen, controle vóór verzenden, Mijn offertes met back-up, lijstbeheer. Claude-context (CLAUDE.md, README) in de repo opgenomen. Zie [App/README.md](App/README.md) §4. |
