# Aldente Offertes

Webapplicatie waarmee Aldente Interieur (meubelwinkel in Dilbeek) offertes invult, bekijkt, afdrukt, als PDF opslaat en mailt.
Dit bestand bevat alles wat nodig is om op een later tijdstip verder te werken: de achtergrond, de gemaakte afspraken,
hoe de app in elkaar zit, wat er al klaar is en wat er nog moet gebeuren.

- **Eigenaar/ontwikkelaar:** Diego (.NET-ontwikkelaar, kent Angular). Werkwijze: samen, stap voor stap, met vragen vooraf.
- **Taal van de app en de code-opmerkingen:** Nederlands (Vlaams).
- **Randvoorwaarde:** geen betaalde packages. Alles is gratis/open source.

---

## 0. Instructies voor Claude: "ga verder waar we gebleven zijn"

Als de gebruiker in een nieuwe chat vraagt om verder te gaan (bv. "ga verder waar we gebleven zijn"), doe dan dit, in deze volgorde:

1. **Lees dit hele bestand** (README.md), vooral §3 (afspraken), §4 (wat klaar is), §5 (techniek) en §6 (open punten). Ga er niet van uit dat je iets nog weet uit een eerdere chat; de README is de enige bron.
2. **Controleer de toestand van de code** voor je iets aanpast: `npx ng build` moet slagen en de bestanden uit §5 moeten bestaan. Is de README ouder dan de code, vertrouw dan de code en meld het verschil.
3. **Vat in 5 à 8 regels samen** wat klaar is en wat de open punten zijn (§6), en **stel voor wat de logische volgende stap is** (standaard: de open punten van §6 in de volgorde waarin ze staan, tenzij de gebruiker iets anders vraagt). Wacht op een keuze als er meerdere logische richtingen zijn.
4. **Werk zoals eerder afgesproken:** stap voor stap, in het Nederlands, vragen stellen als iets onduidelijk is, geen betaalde packages, en elke wijziging testen (build + een controle in de browser) voor je zegt dat ze klaar is.
5. **Respecteer de afspraken uit §3**, bv. elke verwijderactie vraagt een bevestiging, het terugzetten van lijsten vraagt `HERSTEL`, PDF/Mailen zijn altijd volledig terwijl Afdrukken de gekozen opties volgt, en de controle vóór afdrukken/PDF/mail blijft bestaan.
6. **Werk de README bij** aan het einde van elke sessie: wat er klaar is (§4), nieuwe afspraken (§3) en de open punten (§6). Zo kan de volgende chat weer verder.

---

## 1. Achtergrond

De winkel maakt offertes op **voorgedrukt A4-papier**: op de voorkant staan het logo (bovenaan) en de voettekst
(adres, btw, rekeningnummer); op de achterkant staan de algemene voorwaarden. Tot nu toe zetten ze de tekst met de hand in Word
op de juiste plaats. De app vervangt dat.

Bronmateriaal staat in [info/](info/):

| Bestand | Inhoud |
|---|---|
| `Aldente_voorkant_voorwaarde.jpeg` | Foto van het voorgedrukte blad (voorkant: logo + voettekst). Scheef genomen, enkel ter referentie. |
| `Aldente_achterkant_voorwaarde.jpeg` | Foto van de achterkant met de algemene voorwaarden (tekst is overgetypt in de app). |
| `Offerte kim  Bureau kopie voor de klant kopie.doc` | Voorbeeldofferte in Word (marges 2 cm). De app-voorbeelddata is hiervan afgeleid. |

Het logo komt uit de SVG van https://aldenteinterieur.be (in [public/logo.svg](public/logo.svg), met vaste breedte/hoogte omdat
html2canvas anders geen logo tekent). Lettertype op de site: Unna; op het sjabloon lijkt het Spectral. De app gebruikt **Spectral**
(`@fontsource/spectral`, lokaal, werkt offline). Dit is een gok die bevestigd kan worden.

## 2. Gebruikers en toestellen

2 personen, 2 pc's, 2 gsm's. Afgesproken: **eerst alles lokaal in de browser** (optie a), later een gedeelde opslag via een **.NET API**.
Daarom zit de opslag achter een aparte service (zie §6). Tot dan kunnen offertes met een back-upbestand van het ene naar het andere toestel.

## 3. Afspraken en beslissingen

**Offerte**
- Het is een **offerte** (geen factuur). Alle prijzen zijn **excl. btw**; btw wordt nooit berekend. Bedragen in euro.
- **Offertenummer** wordt automatisch: `yyyymmdd_NaamInCamelCase`, bv. `20240729_KimDannyDeVogel` (klantnaam: leestekens weg, woorden met hoofdletter).
- Telefoonnummer-opmaak: `04 87/87 87 27` (10 cijfers; wordt tijdens het typen opgemaakt).
- Offerte = groepen (Tafel, Ladeblok, …) met regels. Een groepsnaam mag een toevoeging hebben na een dubbele punt (`Kunstwerk: Rayes Vardy`).
- Een regel: **aantal, merk, meubel/omschrijving, afmeting (optioneel), afwerking (optioneel), details/opmerkingen (optioneel), prijs per stuk, tekst onder de prijs (optioneel, bv. "in afwachting")**.
  - Het **merk staat op de regel, niet op de groep** (in de voorbeeldofferte staan in één groep twee verschillende merken). Dit was een aanname die nog bevestigd kan worden.
  - **Afmeting** = tot 3 getallen + eenheid (mm/cm/m, standaard cm). Enkel ingevulde velden komen op de offerte met een `x` ertussen (`12 cm x 7 cm x 8 cm`).
  - **Afwerking** is een standaardveld ("afwerking: …"), **details** blijft apart voor opmerkingen.
  - De **tekst bij de prijs** vervangt de prijs niet: hij komt eronder.
  - De "variant"-functie (alternatief dat niet meetelt) is op vraag **verwijderd**.
- Onderaan: totaal zonder btw, extra regels (levering, korting als negatief bedrag), totaal netto excl. btw.
- **Slotpagina** (apart, laatste): betalingsvoorwaarden, geldigheid, leveringstermijn en de handtekeningvakken (verkoper/koper).
- Elke pagina heeft logo en voettekst, geen paginanummer. **Elke offertepagina heeft de algemene voorwaarden op de achterkant.**

**Afdrukken**
- Twee modi: **blanco papier** (logo, voettekst en voorwaarden worden mee afgedrukt) en **voorgedrukt papier** (enkel de offertetekst).
- Checkbox in de hoofding om de **achterzijde (voorwaarden) te verbergen**. Dan verdwijnen de achterzijden uit het voorbeeld én de afdruk (let op bij dubbelzijdig afdrukken: de volgorde klopt dan niet).
- **Afdrukken volgt de gekozen opties** (modus + achterzijde). **PDF en Mailen zijn altijd volledig**: mét sjabloon (logo, voettekst) én achterzijde, ongeacht de opties.
- Voorbeeld op scherm: voor- en achterzijde **per twee naast elkaar** als het scherm breed genoeg is (voorbeeldvak ≥ 1200 px), anders onder elkaar.
  Zonder achterzijden staan de voorpagina's per twee naast elkaar.

**Pagineren**
- Een **groep wordt nooit gesplitst** als ze op een volgende pagina past: past ze niet meer op de huidige pagina, dan begint ze bovenaan de volgende.
- Is een groep zelf langer dan één pagina, dan begint ze bovenaan een nieuwe pagina en loopt daarna gewoon door.

**Controle vóór Afdrukken / PDF / Mailen** (zie [quote-validation.ts](src/app/services/quote-validation.ts)) — blokkeert en toont wat ontbreekt:
- Klant: naam, straat en nummer, postcode, gemeente, telefoon. **E-mail enkel bij Mailen** (en dan ook geldig formaat).
- Offerte: plaats, datum, onderwerp (Betreft).
- Groepen: minstens één groep; elke groep een naam die **in de lijst met groepen staat** (deel voor de `:`), minstens één regel; elke regel **aantal, merk en prijs**.
- Voorwaarden: betalingsvoorwaarden, geldigheid en leveringstermijn.
- "Voorbeeld laden" voldoet daar bewust niet aan (ontbrekende merken/prijs/e-mail): handig om de controle te zien.

**Lijsten (groepen, merken, meubels)**
- Groepen kies je in een dropdown; de lijst is zelf te beheren (toevoegen/verwijderen).
- Merken en meubels: zelf toevoegen (merk, en meubel per merk) of verwijderen; wat je op een offerte invult wordt ook onthouden. Bij een regel zijn merk en meubel dropdowns waarin je ook vrij kunt typen.
- **Veiligheid:** alles verwijderen vraagt een bevestiging. Het **terugzetten naar de standaardlijst** van groepen en van merken/meubels zit in een uitklapblok "Geavanceerd" en vraagt een bevestiging **plus het intikken van het woord `HERSTEL`**.
  De afdrukinstellingen hebben een "Standaard"-knop per onderdeel en "Alles terug naar standaard", telkens met bevestiging.
- Typen in het lijstbeheer telt niet als wijziging aan de offerte.

**Overig**
- Elke verwijderactie (groep, regel, extra regel, lijstitem, offerte) vraagt "Ben je zeker…?".
- Groepen kunnen in het formulier **in- en uitgeklapt** worden (met samenvatting "3 regels · € 4005"); "Alles in-/uitklappen". Enkel schermzaak.
- **Ctrl+S** bewaart de offerte. Status naast de knoppen: "● Niet opgeslagen" / "✓ Opgeslagen" / "Opgeslagen om hh:mm".

## 4. Wat er klaar is (volgens de stappen)

1. **A4-weergave** van sjabloon + offerte + voorwaarden (logo, voettekst, twee kolommen).
2. **Formulier + live voorbeeld**, groepen via dropdown, regels, automatisch pagineren, concept bewaard in de browser.
3. **Afdrukken afwerken**: afdrukinstellingen (tekstvlak + verschuiving per voor-/achterzijde), testpagina, PDF-export, mailen.
4. Aanpassingen: adresvelden, merk/meubel, afmeting, afwerking, telefoonformaat, inklappen, controle, resets, bevestigingen.
5. **Opslaan, terugvinden, dupliceren** (Mijn offertes), back-up maken/inlezen.

## 5. Techniek

- **Angular 22**, standalone componenten, signals, zoneless, `ng build` (esbuild). SCSS. Geen UI-library; alles is eigen CSS.
- Dependencies: `@fontsource/spectral`, `jspdf`, `html2canvas` (PDF; worden pas bij het maken van een PDF geladen).
- Opslag: **localStorage** (zie sleutels hieronder). Geen backend.
- Het project is gegenereerd met `--skip-tests` (er zijn dus nog geen unit tests).

```bash
npm install
npx ng serve          # ontwikkelen, http://localhost:4200
npx ng build          # productie-build naar dist/offerte-app/browser
```

### Mappen en bestanden (src/app)

| Pad | Rol |
|---|---|
| `app.ts/html/scss` | Schil: hoofding (modus, achterzijde-checkbox, zoom, afdrukinstellingen, PDF, Mailen, Afdrukken), twee panelen (formulier / voorbeeld), tabs op smal scherm, verborgen export-preview, controle-dialoog, Ctrl+S. |
| `models/quote.ts` | Datamodel (`Quote`, `QuoteGroup`, `QuoteLine`), totaalberekening, offertenummer, `formatPhone`, `formatDimensions`, voorbeeldofferte, standaardlijsten, `migrateQuote` (oudere concepten omzetten). |
| `models/conditions.ts` | De algemene voorwaarden als gestructureerde tekst (nagelezen en goedgekeurd door Diego). |
| `quote-form/` | Het invulformulier: klant, groepen/regels, groep toevoegen, lijstbeheer, extra regels, voorwaarden, acties (opslaan, Mijn offertes, nieuw, voorbeeld). |
| `quote-preview/` | De A4-bladen. Meet de blokken in een onzichtbare container en verdeelt ze over pagina's (zie "Pagineren"). Host-klassen `preprinted` en `no-back`. |
| `quote-library/` | Dialoog "Mijn offertes": zoeken, openen, dupliceren, verwijderen, back-up maken/inlezen. |
| `print-settings/` | Dialoog afdrukinstellingen + de afdrukbare testpagina (raster 10 mm, kruisen, tekstvlak). |
| `services/quote-store.ts` | Toestand van de huidige offerte (muteerbaar object + `rev`-teller), concept-opslag, dirty-detectie, opslaan/openen/dupliceren, lijsten van groepen en merken. |
| `services/quote-repository.ts` | Opgeslagen offertes (nu localStorage; methodes zijn async zodat een API er later achter kan). |
| `services/print-settings.ts` | Marges en verschuiving (mm), bewaard in localStorage. |
| `services/pdf-export.ts` | Bladen → PDF (html2canvas + jsPDF), download-helper. |
| `services/quote-validation.ts` | De controle vóór afdrukken/PDF/mail. |

`public/logo.svg` is het logo. Productie-output (`dist/`) en `node_modules/` staan niet in de broncode.

### localStorage-sleutels

| Sleutel | Inhoud |
|---|---|
| `aldente.draft` | De offerte die nu bewerkt wordt (concept). |
| `aldente.quotes` | Opgeslagen offertes: `[{ id, savedAt, quote }]`. |
| `aldente.groups` | Lijst met groepsnamen. |
| `aldente.brands` | `{ merk: [meubels] }`. |
| `aldente.print` | Afdrukinstellingen (mm). |

### Hoe de belangrijkste dingen werken

- **Muteerbaar model:** het formulier bindt rechtstreeks (`ngModel`) aan het offerte-object. Elke wijziging bubbelt naar `<form (input)/(change)>` →
  `store.touch()`: nummer herberekenen, concept bewaren, `rev` ophogen. De preview leest `rev` om opnieuw te pagineren.
- **Pagineren:** `QuotePreview` rendert alle blokken (kop, elke regel, totalen) in een verborgen container met dezelfde breedte/hoogte als het tekstvlak,
  meet hun hoogte (`getComputedStyle(...).height`, fractioneel) en verdeelt ze over pagina's, met groepen als eenheid. Zie `paginate()`.
  Tekstvlak = `--body-top/bottom/side` (CSS-variabelen uit de afdrukinstellingen); wijzigen herpagineert.
- **Afdrukken:** `@page { size: A4; margin: 0 }`, elk blad is 210×297 mm. Modus `preprinted` maakt logo/voettekst/voorwaarden onzichtbaar bij het afdrukken
  (op het scherm vaag zichtbaar). De **kalibratie** (translate in mm) geldt **enkel bij het afdrukken**, niet op scherm of in de PDF.
  `document.title` wordt tijdelijk het offertenummer zodat "Opslaan als PDF" een goede bestandsnaam geeft.
- **PDF:** een verborgen tweede `QuotePreview` (altijd `blank` + achterzijde, zonder zoom) wordt per blad met **html2canvas** (2×) naar JPEG gerenderd
  en met jsPDF samengevoegd. html2canvas is gekozen boven html-to-image omdat die de regelafbreking anders berekende (witruimte in de voorwaarden).
  De PDF bestaat dus uit afbeeldingen: tekst is niet selecteerbaar (≈ 1 MB voor 4 pagina's).
- **Mailen:** `navigator.share({ files })` als het toestel dat ondersteunt (gsm, ook Edge/Windows); anders PDF downloaden en een `mailto:` openen met onderwerp en tekst
  (bijlage zelf toevoegen). Zonder server is automatisch versturen niet mogelijk.
- **Dirty-detectie:** vergelijkt `JSON.stringify(offerte)` met de laatst opgeslagen/geopende toestand.

## 6. Open punten en voorstellen voor een volgende sessie

**Nog te doen / te bevestigen**
1. **Kalibratie op echt papier.** Tekstvlak is geschat (55 mm boven, 25 mm onder, 20 mm zijkant) uit een scheve foto. Nodig: een afdruk van de **testpagina** op het voorgedrukte papier
   (of de afstanden in mm van logo en voettekst) en proefafdrukken (enkelzijdig én dubbelzijdig). De afwijking van de printer apart voor voor-/achterzijde instellen.
2. **Echte test op printer en gsm.** Alles is getest in Microsoft Edge (headless); mobiele layout, delen via het deelmenu en de PWA-installatie zijn niet op een echt toestel gecontroleerd.
3. **Gedeelde opslag via een .NET API** zodat de 2 pc's en 2 gsm's dezelfde offertes zien (nu per toestel/browser; tijdelijk back-up-bestand). `QuoteRepository` is daarvoor het enige vervangpunt
   (idem lijsten van groepen/merken en afdrukinstellingen, die nu rechtstreeks in `QuoteStore`/`PrintSettings` in localStorage staan). Denk aan aanmelden, conflictbeheer (nu: recentste `savedAt` wint) en back-ups.
4. **PWA** (stap 6 in het oorspronkelijke plan): manifest, service worker, installeerbaar, offline, mobiele bediening verfijnen.
5. **Stockdatabank:** merken met meubels (en categorieën per merk) beheren en rechtstreeks in de offerte kiezen. De huidige merken/meubels-lijst (`brandCatalog`) is een eerste stap.
6. **Bevestigen:** merk per **regel** (i.p.v. per groep); lettertype Spectral; telefoonformaat voor vaste nummers (9 cijfers volgen nu hetzelfde patroon en zien er vreemd uit); of de achterzijde uitvinken ook echt de achterzijden moet weglaten bij afdrukken.

**Mogelijke verbeteringen**
- Op een vervolgpagina de **groepstitel herhalen** ("(vervolg)") als een lange groep doorloopt.
- Laatste groep en totalen **samen houden** op één blad (nu kunnen de totalen alleen op een nieuw blad komen).
- **PDF met selecteerbare tekst** (nu afbeeldingen): bv. vector-PDF via een ander pad of server-side (.NET) renderen.
- Lijsten van groepen/merken meenemen in de gedeelde opslag; merken per gebruiker vs. gedeeld.
- **Afdrukinstellingen (`aldente.print`) meenemen in de back-up.** Nu zitten alleen offertes, groepenlijst en merkenlijst erin (zie §8). Het concept (`aldente.draft`) hoeft bewust niet mee.
- Unit tests voor `validateQuote`, `formatPhone`, `formatDimensions`, `computeTotals` en `paginate`-logica (nu geen tests).
- Bij dezelfde klant op dezelfde dag is het offertenummer gelijk (`id` is wel uniek); eventueel een volgnummer toevoegen.

## 7. Tips voor het werken in deze omgeving

- Windows 11, PowerShell/Git Bash. Node 24.
- Bij het schrijven van scripts via de shell: **backslashes in heredocs worden soms opgegeten** (`\n` wordt een echte regeleinde). Gebruik voor bestandswijzigingen liever de editor-tools i.p.v. `node -e`/heredoc met `\n`.
- Handmatig testen kan met headless Edge en het DevTools-protocol (Node `WebSocket` + `--remote-debugging-port`): pagina laden, `localStorage` vullen met een testofferte,
  knoppen aanklikken en screenshots maken (`Page.captureScreenshot`, `Emulation.setEmulatedMedia: 'print'` voor de afdrukweergave). `window.confirm`/`prompt`/`print` overschrijven om dialogen te omzeilen.
- Eenvoudige statische server voor de build: `npx http-server dist/offerte-app/browser -p 4300`.

## 8. Verder werken op een andere pc

Wat in git staat: alle broncode, de documentatie en de Claude-context (`CLAUDE.md`, deze README). Wat **niet** in git staat, moet je apart meenemen of opnieuw instellen.

**Je offertes en instellingen (localStorage, per browser en per pc)**
- De app bewaart alles in de localStorage van de browser (zie "localStorage-sleutels" in §5). Die data staat dus alleen op het toestel waar je ze invulde en komt nooit in git (bevat klantgegevens).
- Meenemen: open **Mijn offertes -> Back-up maken**. Dat geeft `aldente-offertes-<datum>.json` met **alle offertes, de groepenlijst en de merken/meubels-lijst**. Zet het bestand op een USB-stick of in je cloud en lees het op de andere pc in via **Back-up inlezen** (samenvoegen; bij dezelfde offerte wint de recentste).
- **Zit NIET in de back-up:** de afdrukinstellingen (`aldente.print`: marges en verschuiving per voor-/achterzijde) en het niet-opgeslagen concept (`aldente.draft`). Bewaar het concept eerst als offerte (Ctrl+S) en noteer de afdrukinstellingen of stel ze opnieuw in (testpagina afdrukken en kalibreren). Verbetering staat bij §6.

**Claude-context**
- De oude chatgeschiedenis staat lokaal in `~/.claude/projects/...` en zit niet in git. De bruikbare context zit in deze README en in `CLAUDE.md`. Start Claude Code vanuit de **root-map** van de repo en zeg: "ga verder waar we gebleven zijn" (zie §0).
- Lokale Claude-instellingen (`.claude/settings.local.json`, permissies) staan bewust in `.gitignore`. Stel ze op de nieuwe pc opnieuw in.

**Installeren en starten op de nieuwe pc**
- Nodig: Git (met login bij GitHub, de repo is privé), Node 24, Claude Code, een browser (Edge).
```bash
git clone https://github.com/diegoCouw/Aldente.git
cd Aldente/App
npm install        # node_modules staat niet in git
npx ng serve       # http://localhost:4200
```
