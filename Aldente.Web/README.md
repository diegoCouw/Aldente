# Aldente.Web (Blazor-herschrijving)

Dit is de **actieve herschrijving** van de offerte-app in **Blazor WebAssembly (.NET/C#)**, in de plaats van de Angular-versie in
[../App/](../App/). Reden: de ontwikkelaar (Diego) is .NET-ontwikkelaar en wil verder in een taal waar hij comfortabel in is.
De Angular-versie blijft ongewijzigd staan als **legacy/referentie** (werkende functionaliteit, zie [App/README.md](../App/README.md))
tot deze versie dezelfde functies heeft.

## 0. Instructies voor Claude: "ga verder waar we gebleven zijn"

1. **Lees dit hele bestand**, vooral §3 (afspraken), §4 (wat klaar is, incl. de techniek per onderdeel), §6 (roadmap) en §7 (open
   punten, incl. de resultaten van de externe audits).
2. Voor **domeinkennis die hier nog niet staat** (afspraken over het offertemodel, afdrukken, controle, lijstbeheer, …): zie
   [App/README.md](../App/README.md) §1-§3 — die blijven gelden tenzij hier expliciet anders beslist is.
3. **Controleer de toestand van de code**: `dotnet build` in `FE/` moet slagen, en `dotnet test` in `Aldente.Web.Tests/`.
4. **Vat samen** wat klaar is en stel de volgende stap uit §6 voor (in volgorde, tenzij de gebruiker iets anders vraagt). Wacht op bevestiging.
5. **Werkwijze: commit per commit, feature per feature.** Elke stap is klein genoeg om na te lezen, bouwt (`dotnet build`), en wordt
   gecontroleerd in de browser vóór de volgende stap begint. Geen grote dumps van meerdere features in één keer.
6. **Werk dit bestand bij** aan het einde van elke sessie (wat klaar is, nieuwe afspraken, §6).

## 1. Waarom deze herschrijving

- De oorspronkelijke app (Angular/TypeScript/PWA) werkt, maar de ontwikkelaar is .NET-ontwikkelaar en voelt zich daar comfortabeler in.
- Gewenst: een webapp die **lokaal op een pc gehost** kan worden, en later zonder herschrijf naar **Azure** (of een andere host) kan
  verhuizen. Dat past van nature bij ASP.NET Core/Blazor.
- De 2 gebruikers gebruiken **iPhones** → een volledig native app (.NET MAUI) zou een (betalend) Apple-ontwikkelaarsaccount vereisen
  om te installeren buiten de App Store. Dat botst met de afspraak "geen betaalde packages/diensten". Daarom **geen native app**.
- De app moet **lokaal blijven werken** als de pc/server met de gedeelde opslag niet bereikbaar is → **Blazor WebAssembly**
  (draait volledig client-side in de browser, zoals de huidige localStorage-aanpak), **niet Blazor Server** (die vereist een
  voortdurende verbinding met de server).
- Later komt daar een lichte **.NET API-backend** bij voor gedeelde opslag tussen de 2 pc's/gsm's (zie App/README.md §6.3) — die
  backend is onafhankelijk herbruikbaar voor eender welke host (eigen pc, Azure, …).

## 2. Beslissingen

- **Framework:** Blazor WebAssembly Standalone App (`dotnet new blazorwasm`), .NET 11, C#.
- **Mapstructuur:** nieuw, volledig geïsoleerd project in `Aldente.Web/` naast het legacy `App/`. Geen gedeelde code tussen beide.
  Binnenin een expliciete **BE/FE-scheiding** (op vraag van Diego, vertrouwd uit andere .NET/Angular-projecten):
  - `FE/` — de Blazor WebAssembly-client (alles wat er nu is).
  - `BE/` — gereserveerd voor de .NET API-backend van roadmap-stap 17 (nu enkel een plaatshoudende README).
  - `Aldente.Web.Tests/` — unit tests (xUnit), met een projectverwijzing naar `FE/`.
- **PWA:** nog niet ingeschakeld bij het scaffolden (bewust, om de eerste commit minimaal te houden); dit wordt een latere, eigen stap
  (mirror van App/README.md §6.4) via de `--pwa`-optie van de Blazor-template.
- **PDF-generatie:** **geen aparte PDF-library** (zie §4 punt 10) — de browser's eigen "Opslaan als PDF" (`window.print()`)
  wordt hergebruikt op een verborgen, altijd-volledige weergave. Geeft een PDF met selecteerbare tekst (beter dan de
  huidige Angular-aanpak met html2canvas, een bestaand open punt uit App/README.md §6) zonder enige licentie-afweging.
- **Packages:** enkel gratis/open source, zoals in de Angular-app. Bij .NET-libraries met een omzetdrempel (zoals QuestPDF) dit
  vooraf expliciet melden en laten bevestigen.
- Nog **geen release** (RELEASES.md) voor deze herschrijving: dat komt pas wanneer de Blazor-app functioneel gelijk is aan (of de
  vervanger wordt van) de Angular-app en effectief in gebruik genomen wordt.

## 3. Afspraken (overgenomen, blijven gelden)

Alle afspraken uit [App/README.md](../App/README.md) §3 (offerte-model, afdrukken, pagineren, controle vóór verzenden,
lijstbeheer, bevestigingen, …) blijven **inhoudelijk** gelden voor deze herschrijving, tenzij hieronder expliciet anders vermeld.
Taal: Nederlands (Vlaams), ook in code en UI. Geen betaalde packages.

## 4. Wat er klaar is

1. Project-skelet: lege, bouwbare Blazor WebAssembly-app (`dotnet new blazorwasm`), geverifieerd met `dotnet build` en
   `dotnet run` (homepage antwoordt 200 op `http://localhost:5280`). Nog geen eigen functionaliteit.
2. **Opgeruimd naar een clean basis:** de template-demo's (Counter, Weather + voorbeelddata) en de zijbalk-navigatie
   (`NavMenu`) zijn verwijderd; de layout toont enkel nog `@Body`. **Bootstrap** is volledig weggehaald (CSS/JS-bestanden en de
   `<link>` in `index.html`) — net als de Angular-app werkt dit project met **eigen CSS**, geen UI-library. De standaard
   .NET/Blazor-logo's (`favicon.png`, `icon-192.png`) en alle kleur-/lettertype-/validatie-opmaak van de template zijn weg;
   `app.css` bevat nu enkel nog wat Blazor zelf nodig heeft om te functioneren (laadindicator, foutscherm). Eigen branding
   (logo, kleuren, lettertype — zie App/README.md §1 voor het logo/font van Aldente) en formuliervalidatie-opmaak komen terug
   wanneer we die onderdelen effectief bouwen. De Home-pagina is een kale placeholder ("Aldente - Offertes" / "In opbouw").
   Build en `dotnet run` opnieuw geverifieerd na de opkuis.
3. **Datamodel** overgezet naar C# in `FE/Models/`: `Quote`, `QuoteGroup`, `QuoteLine`, `QuoteExtraLine`, `QuoteTotals`, `DimUnit`;
   berekeningen in `QuoteCalculations` (`ComputeTotals`, `LineTotal`, `BuildQuoteNumber`, `FormatDimensions`, `FormatPhone`) en
   nieuwe/lege/voorbeeld-offertes + standaardlijsten in `QuoteFactory`. Nieuw t.o.v. de Angular-versie: **unit tests**
   (`Aldente.Web.Tests/`, xUnit) voor al deze berekeningen — 16 tests, `dotnet test` is groen.
4. **BE/FE-mapstructuur** ingevoerd binnen `Aldente.Web/` (zie §2) — de Blazor-client verhuisd naar `FE/`, `BE/` gereserveerd
   voor later, tests mee verhuisd. Build en tests opnieuw geverifieerd na de verhuizing.
5. **A4-weergave** (`FE/Components/QuotePreview.razor`): sjabloon (logo, voettekst) + offertetekst (klant/datum/nummer,
   groepen met regels, totalen) + slotpagina (betalingsvoorwaarden, handtekeningen) + achterzijde met de algemene
   voorwaarden (`FE/Models/Conditions.cs`, overgezet uit `App/src/app/models/conditions.ts`) in twee kolommen. Toont nu de
   **voorbeeldofferte** op de Home-pagina. **Nog geen paginering** (komt met het formulier, stap 4): alles staat op één blad
   en wordt afgekapt als het niet past — bewust, als zichtbaar signaal.
   Visueel gecontroleerd via een screenshot (headless Edge); daarbij twee echte bugs gevonden en opgelost:
   - Razor-componenten die hun markup via `RenderTreeBuilder`-code opbouwen (i.p.v. gewone `.razor`-markup) krijgen **geen**
     CSS-scope-attribuut, waardoor de scoped CSS (`QuotePreview.razor.css`) ze niet raakte (kop/voettekst/achterzijde stonden
     zonder opmaak in de leesvolgorde). Opgelost door overal gewone Razor-markup te gebruiken (header/footer/achterzijde
     2x uitgeschreven i.p.v. via een C#-hulpmethode).
   - Blazor WebAssembly laadt **standaard een beperkte ICU-dataset** (geen correcte `nl-BE`-datumnotatie: "29 July 2024"
     i.p.v. "29 juli 2024"). Opgelost met `<BlazorWebAssemblyLoadAllGlobalizationData>true</BlazorWebAssemblyLoadAllGlobalizationData>`
     in `Aldente.Web.csproj`.
   - Het lettertype **Spectral** is nog niet gebundeld (geen lokale font-bestanden toegevoegd); valt terug op Georgia/serif.
     Wordt meegenomen zodra we de opmaak écht verfijnen.
6. **Formulier + live voorbeeld** (`FE/Pages/QuoteEditor.razor`, vervangt `Home.razor` op route `/`): twee kolommen,
   links het formulier (scrollbaar), rechts de A4-weergave die **live** meeverandert. Klant/offerte-gegevens, groepen
   (inklap/uitklap, verplaatsen, verwijderen met bevestiging), regels per groep (aantal/merk/omschrijving/afmetingen+eenheid/
   afwerking/prijs+opmerking/details, verplaatsen/verwijderen met bevestiging — **nog geen** keuzelijsten/catalogus, dat komt
   met stap 8 "lijstbeheer"), extra regels (kortingen/toeslagen), voorwaarden (betaling/geldigheid/leveringstermijn), en
   "Nieuwe offerte"/"Voorbeeld laden" (met bevestiging, zoals de Angular-app). Het offertenummer herberekent automatisch
   bij elke wijziging (naam/datum). Telefoonnummer formatteert live tijdens het typen.
   Visueel en interactief gecontroleerd (headless Edge, getypt/geklikt via CDP): lege offerte, naam intypen (live update
   formulier + voorbeeld + offertenummer), groep+regel toevoegen (live totaal), "Voorbeeld laden" (volledige voorbeeldofferte
   komt overeen met de A4-weergave), telefoonnummer live formatteren, regel verwijderen (bevestiging + telling klopt).
   **Nog niet in deze stap:** automatische paginering (A4-weergave toont alles nog op één blad) en concept-opslag
   (browser-opslag) — die volgen nog binnen stap 4 van de roadmap.
8. **Concept-opslag** (`FE/Pages/QuoteEditor.razor`): de offerte waar nu aan gewerkt wordt, staat na elke wijziging
   (via `Touch()`, aangeroepen vanuit elke mutatie: tekstvelden, groep/regel toevoegen-verwijderen-verplaatsen, extra
   regels, "Nieuwe offerte"/"Voorbeeld laden") als JSON in `localStorage` (sleutel `aldente.draft`, via JS-interop
   met `localStorage.setItem`/`getItem` - geen apart JS-bestand nodig, `IJSRuntime` kan rechtstreeks naar ingebouwde
   browser-functies verwijzen). Bij het starten van de pagina wordt dat concept teruggeladen i.p.v. altijd met een
   lege offerte te beginnen; is er niets opgeslagen (of is de data corrupt/verouderd), dan start de lege offerte.
   **Dit is bewust enkel lokaal per toestel/browser** (geen sync tussen de 2 pc's/gsm's) — dat komt pas met de
   gedeelde opslag via een eigen .NET API (roadmap-stap 17, zie §1).
   Getest via headless Edge: offerte intypen → localStorage bevat de JSON → pagina herladen (simuleert sluiten/
   heropenen) → naam, offertenummer, groepen/regels/afmetingen/eenheden en totalen komen correct terug; "Nieuwe
   offerte" overschrijft het concept ook echt (na herladen blijft de offerte leeg, komt niet terug als de oude).
7. **Automatische paginering** (`FE/Components/QuotePreview.razor`): de offertetekst wordt in "blokken" opgedeeld (kop,
   per regel, totalen) en over zo veel offertebladen verdeeld als nodig, net als de Angular-versie — een groep (al zijn
   regels samen) blijft bij elkaar op één blad tenzij ze zelf langer is dan een volledig blad, dan begint ze bovenaan
   een nieuw blad. Een onzichtbare meetcontainer (`wwwroot/js/quotePreviewInterop.js`, via JS-interop) meet de echte
   hoogte van elk blok in de browser; op basis daarvan berekent `QuotePreview` de bladverdeling. Elke wijziging aan de
   offerte herberekent de paginering automatisch (na elke Blazor-render); een "generatie"-teller gooit een verouderd
   meetresultaat weg als er ondertussen al een nieuwere paginering gestart is (anders zou snel na elkaar wijzigen een
   oude meting over een nieuwere kunnen schrijven).
   Visueel gecontroleerd (headless Edge): een lange offerte (veel groepen/regels) verdeelt zich correct over meerdere
   bladen, met de totalen op een eigen blad als ze niet meer passen. Daarbij een echte bug gevonden en opgelost:
   - `.sheet` (het A4-blad) had geen `flex-shrink: 0`, waardoor het blad **visueel kon krimpen** als de live-voorbeeldkolom
     smaller is dan een volledig A4-blad (210mm ≈ 793px) — de onzichtbare meetcontainer (niet onderhevig aan flex, want
     `position: absolute`) bleef wel op volle breedte, met een pagineringsfout tot gevolg (tekst paste niet meer waar de
     berekening dacht dat ze zou passen). Opgelost met `flex-shrink: 0`: het blad behoudt nu altijd zijn echte grootte;
     past het niet in de kolom, dan scrollt die horizontaal in plaats van het blad te laten krimpen.
   De zuivere verdeel-logica (blokken bouwen + over bladen verdelen, los van de JS-meting) staat in
   `FE/Models/QuotePreviewPagination.cs` zodat ze met unit tests te controleren is (7 nieuwe tests in
   `QuotePreviewPaginationTests.cs`: kop/regels/totalen-volgorde, alles op één blad, groep die in zijn geheel
   verhuist, groep die zelf langer is dan een blad, totalen op een eigen blad, aparte groepen blijven aparte
   eenheden) — in totaal 23 tests, `dotnet test` is groen.
9. **Afdrukken** (`FE/Pages/QuoteEditor.razor`, `FE/Components/PrintSettingsDialog.razor`): een vaste werkbalk
   bovenaan met de afdrukmodus (blanco papier / voorgedrukt papier — stuurt de `preprinted`-klasse op de
   A4-weergave, zoals voorheen), een achterzijde-checkbox (toont/verbergt de voorwaarden, ook bij het afdrukken),
   een knop "Afdrukinstellingen" en de afdrukknop zelf (`wwwroot/js/printInterop.js`: zet tijdelijk de
   documenttitel op het offertenummer vóór `window.print()`, zodat "Opslaan als PDF" een bruikbare bestandsnaam
   voorstelt; zet de titel nadien terug via het `afterprint`-event).
   **Afdrukinstellingen** (overgezet uit `App/src/app/services/print-settings.ts` en `App/src/app/print-settings/*`):
   een dialoog (`<dialog>` via JS-interop `showModal()`/`close()`, `wwwroot/js/dialogInterop.js`) met de marges van
   het tekstvlak (boven/onder/zijkanten) en de kalibratie bij het afdrukken (verschuiving X/Y, apart voor voor- en
   achterzijde, want de printer wijkt bij dubbelzijdig afdrukken vaak anders af), elk met een eigen "Standaard"-
   reset (bevestiging via `confirm()`), plus een afdrukbare **testpagina** (raster van 10 mm, kruisen op 10 mm van
   elke rand, een stippellijn-kader dat het tekstvlak + de verschuiving toont) om de instellingen op te meten tegen
   een echt afgedrukt voorgedrukt blad. De instellingen zelf staan in `FE/Models/PrintSettingsData.cs` en worden
   bewaard in `localStorage` (sleutel `aldente.print`) via `FE/Services/PrintSettingsStore.cs` — zelfde
   lokaal-per-toestel-opzet als de concept-opslag (punt 8), met een `Changed`-event zodat de A4-weergave
   (`QuotePreview`) automatisch herpagineert als de marges wijzigen (het beschikbare tekstvlak verandert mee).
   De CSS-variabelen (`--body-top/bottom/side`, `--front-x/y`, `--back-x/y`) die het tekstvlak en de
   afdrukverschuiving sturen, komen nu dus écht uit deze instellingen (als inline `style` op `.preview`) in plaats
   van de vaste fallbackwaarden in `QuotePreview.razor.css`.
   Getest via headless Edge (CDP): modus-wissel en achterzijde-checkbox passen de A4-weergave meteen aan, de
   afdrukknop roept `printInterop.printWithTitle` zonder fouten aan, de testpagina toont het juiste raster/kruisen/
   labels en sluit eerst de dialoog voor ze afdrukt. Daarbij een echte bug gevonden en opgelost:
   - `PrintSettingsDialog` krijgt **geen parameters** van `QuoteEditor` (`<PrintSettingsDialog @ref="..." />`), dus
     herrendert Blazor die component **niet automatisch** wanneer de instellingen pas na haar eerste render
     asynchroon ingeladen zijn (bv. bij het heropenen van de pagina met al bewaarde, niet-standaard instellingen):
     de dialoog bleef dan de standaardwaarden tonen, ook al klopten de werkelijk gebruikte waarden (in de
     A4-weergave) wel. Opgelost door in `OpenAsync()` expliciet `StateHasChanged()` aan te roepen na het laden,
     zodat de dialoog bij elke keer openen gegarandeerd de actuele, bewaarde instellingen toont.
   `PrintSettingsStore` heeft 8 nieuwe unit tests (`PrintSettingsStoreTests.cs`, met een neppe `IJSRuntime` i.p.v.
   een echte browser-opslag): laden zonder opgeslagen data, bewaren + laden in een nieuwe store-instantie (simuleert
   een paginaherlading), corrupte data valt terug op de standaardwaarden, laadt maar één keer, de drie reset-
   varianten raken enkel hun eigen velden, en `Changed` wordt effectief opgeroepen na het bewaren — in totaal
   **31 tests**, `dotnet test` is groen.
10. **PDF-export** (`FE/Pages/QuoteEditor.razor`): **geen aparte PDF-library** gekozen (zie de afweging in §2) —
    in plaats daarvan hergebruikt de "PDF"-knop de browser's eigen "Opslaan als PDF" (`window.print()`, via
    `printInterop.printExport` in `wwwroot/js/printInterop.js`), wat een PDF met **selecteerbare tekst** geeft
    zonder enige licentie-afweging. De PDF is altijd **volledig** (blanco papier + achterzijde), ongeacht de
    gekozen afdrukmodus/achterzijde-optie in de werkbalk: daarvoor staat een verborgen, altijd-op-die-manier-
    gerenderde tweede `<QuotePreview Mode="PrintMode.Blank" ShowBack="true" />` ("export-stage", buiten beeld
    via CSS i.p.v. `display:none`, want ze moet net als de echte weergave kunnen pagineren) permanent naast de
    zichtbare weergave. Bij het klikken op "PDF" zet een klasse op `<body>` (`exporting-pdf`) via de globale
    afdrukregels (`wwwroot/css/app.css`) enkel die verborgen weergave zichtbaar tijdens het afdrukken (werkbalk,
    formulier en de normale voorbeeldweergave worden dan verborgen) — hetzelfde patroon als de kalibratie-
    testpagina (`printing-test`) en het gewoon afdrukken (zonder klasse: enkel de zichtbare voorbeeldweergave).
    Getest via headless Edge: met de werkbalk op "voorgedrukt papier" + achterzijde uit toont de zichtbare
    weergave dat correct, terwijl de verborgen export-stage altijd blanco + achterzijde blijft tonen; de drie
    afdrukscenario's (gewoon afdrukken, testpagina, PDF-export) tonen elk exact het juiste onderdeel en niets
    anders (gecontroleerd met `@media print` geëmuleerd en de effectieve weergave, niet enkel de CSS-waarde
    `display`, want een niet-weergegeven ouder (`.layout { display: none }`) maakt een kind ook onzichtbaar
    ondanks een eigen `display: block` op dat kind).
11. **Controle vóór afdrukken/PDF** (eerste deel van roadmap-stap 8, overgezet uit
    `App/src/app/services/quote-validation.ts`): `FE/Models/QuoteValidation.cs` (pure, geen JS-interop) controleert
    of de offerte volledig genoeg is — klant (naam/straat/postcode/gemeente/telefoon), offerte (plaats/datum/
    betreft), groepen (minstens één, elke groep een naam en minstens één regel, elke regel aantal/merk/prijs) en
    voorwaarden (betaling/geldigheid/leveringstermijn). **Mailen bestaat niet meer**, dus geen e-mailcontrole
    (dat had de legacy-versie wel). Bij problemen opent `FE/Components/QuoteCheckDialog.razor` (overgezet uit de
    `.check`-dialoog in `App/src/app/app.html`) met per punt waar het fout zit (bv. "Groep 1 (Tafel), regel 2:
    merk ontbreekt") en blokkeert zowel "Afdrukken" als "PDF" (niet het gewoon bekijken/bewerken van de offerte).
    De **groepencatalogus-check** ("staat niet in de lijst met groepen") bestond al in `QuoteValidation.Validate`
    en wordt sinds het lijstbeheer (§4 punt 12) ook effectief aangeroepen, met `CatalogStore.GroupCatalog` als
    catalogus.
    9 nieuwe unit tests (`QuoteValidationTests.cs`): een lege offerte en de voorbeeldofferte geven precies de
    verwachte (en voor de voorbeeldofferte bewust aanwezige) problemen, een volledig ingevulde offerte geeft er
    geen, een groep zonder naam slaat de catalogus-check over, met/zonder catalogus gedraagt zich zoals hierboven
    beschreven, een groepsnaam met een toevoeging na de dubbele punt (`Kunstwerk: Rayes Vardy`) wordt aanvaard,
    een groep zonder regels en een regel zonder aantal/merk/prijs worden elk afzonderlijk gemeld — in totaal
    **40 tests**, `dotnet test` is groen.
    Getest via headless Edge: een lege offerte blokkeert "Afdrukken" met exact de 7 verwachte punten, de
    voorbeeldofferte blokkeert "PDF" met exact de 4 bewust ontbrekende punten (de tekst "... voor je afdrukt:"
    resp. "... voor je een PDF maakt:" wisselt correct mee), en een volledig ingevulde offerte (klant, één groep
    met merk+prijs, leveringstermijn) drukt/exporteert gewoon door zonder dat de dialoog verschijnt.
12. **Lijstbeheer** (tweede deel van roadmap-stap 8, overgezet uit `App/src/app/quote-form/quote-form.ts`/`.html`
    en `App/src/app/services/quote-store.ts`): zelf-beheerde lijsten met groepsnamen en merken/meubels, bewaard
    in `FE/Services/CatalogStore.cs` onder dezelfde localStorage-sleutels als de Angular-legacy (`aldente.groups`,
    `aldente.brands`), zelfde patroon als `PrintSettingsStore` (laden/bewaren/terugvallen op de standaardlijst
    bij ontbrekende of corrupte data).
    - De groepsnaam-invoer (bij elke groep) en de merk-invoer (bij elke regel) zijn vrij te typen met suggesties
      via een `<datalist>` (`groepen-catalogus` / `merken-catalogus`), geen keuzelijst die je vastzet; een
      ★-knop naast de groepsnaam bewaart de ingetypte naam expliciet in de catalogus. De meubel-invoer krijgt
      per regel een eigen `<datalist>`, gefilterd op het merk dat op die regel ingetypt staat
      (`CatalogStore.ItemsFor(brand)`, hoofdletterongevoelig).
    - ~~**Automatisch onthouden**: elk merk/meubel dat je rechtstreeks op een offerteregel intypt, wordt ook in de
      catalogus opgenomen (`CatalogStore.LearnFromQuoteAsync`), ook zonder de lijstbeheer-UI te gebruiken.~~ —
      **verwijderd** (bevinding 14(b) van de audit van 2026-12-18, zie §7): dit botste met punt 50 hieronder
      ("nieuwe stock enkel via het stockscherm zelf"). Nieuwe merken/meubels moeten nu altijd bewust via het
      lijstbeheer of de stockdatabank toegevoegd worden.
    - De "Groep toevoegen"-fieldset heeft een keuzelijst om snel een groep uit de catalogus toe te voegen (dit
      mutateert de offerte en roept dus wel `Touch()` aan), plus twee inklapbare `<details>`-blokken ("Lijst met
      groepen beheren", "Merken en meubels beheren") met per item een ✕ om te verwijderen (met bevestiging), een
      veld om een nieuwe naam toe te voegen, en een geneste "Geavanceerd" met **"Standaardlijst herstellen…"**:
      een **dubbele bevestiging** (eerst een gewone `confirm()` met wat er verloren gaat, dan moet je het woord
      **HERSTEL** intypen in een `prompt()`) — strenger dan de andere resets in de app (bv. afdrukinstellingen),
      bewust zo overgenomen uit de legacy-afspraken omdat dit onomkeerbaar is.
    - **Typen in het lijstbeheer telt niet als wijziging aan de offerte** (zelfde afspraak als de legacy-versie):
      i.p.v. de Angular-aanpak (een `data-catalog`-attribuut + `event.target.closest()` controleren in de
      formulier-brede `input`/`change`-handler, wat in Blazor niet rechtstreeks kan omdat `ChangeEventArgs` geen
      DOM-element teruggeeft) gebruikt de hele `<fieldset class="add-group" data-catalog>` hier Blazor's
      `@oninput:stopPropagation="true"` / `@onchange:stopPropagation="true"`, zodat die gebeurtenissen het
      `@oninput`/`@onchange` van het formulier (en dus `Touch()`) nooit bereiken; concrete mutaties (groep toevoegen
      via de keuzelijst) roepen `Touch()` zelf rechtstreeks aan, net als overal elders in `QuoteEditor`.
    23 nieuwe unit tests (`CatalogStoreTests.cs`, zelfde neppe-`IJSRuntime`-patroon als `PrintSettingsStoreTests`):
    laden zonder opgeslagen data houdt de standaardlijsten, toevoegen/verwijderen/herladen in een nieuwe
    store-instantie rondt correct af, een naam/merk/meubel die al bestaat (ongeacht hoofdletters) of leeg is
    wordt genegeerd, een onbekend merk wordt genegeerd bij het toevoegen van een meubel, terugzetten naar
    standaard werkt voor beide lijsten, `ItemsFor` is hoofdletterongevoelig en geeft een lege lijst voor een
    onbekend/leeg merk, en de twee merge-methodes (voor het inlezen van een back-up, zie §4 punt 13) voegen enkel
    de nog onbekende namen toe zonder dubbels. (De 4 tests voor `LearnFromQuoteAsync` zijn verwijderd samen met
    die methode, zie hierboven en §7.)
    Getest via headless Edge (met een spion op `localStorage.setItem('aldente.draft', …)` om te tellen hóe vaak
    het concept bewaard wordt, want de inhoud zelf verandert toevallig niet bij een naam-loze `Touch()`): een
    groep/merk toevoegen of een meubel verwijderen via het lijstbeheer bewaart het concept **nul keer** (de
    stopPropagation werkt dus), terwijl een echte klantnaam-wijziging en een groep toevoegen via de keuzelijst
    het concept elk **wél** één keer bewaren; de meubel-suggesties bij een regel wisselen correct mee met het
    ingetypte merk; de HERSTEL-reset verwijdert het net toegevoegde merk weer.
13. **Mijn offertes** (derde en laatste deel van roadmap-stap 8, overgezet uit `App/src/app/quote-library/*` en
    `App/src/app/services/quote-repository.ts`): offertes opslaan, terugvinden, dupliceren en een back-up
    maken/inlezen.
    - `FE/Services/QuoteRepository.cs`: bewaart `SavedQuote` records (`Id`, `SavedAt`, `Quote`) onder
      localStorage-sleutel `aldente.quotes`, laatst-opgeslagen eerst. `SaveAsync` kent een `Id` toe als de
      offerte er nog geen heeft en bewaart een **kopie** (latere wijzigingen aan de offerte op het scherm
      raken de opgeslagen versie niet), `RemoveAsync`, en `MergeAsync` voor het inlezen van een back-up
      (bij dezelfde id wint de recentste `SavedAt`). Bewust asynchroon, zodat hier later een .NET API
      (gedeeld tussen pc's en gsm's, roadmap-stap 17) achter kan. Een volle/niet-beschikbare opslag geeft een
      duidelijke `InvalidOperationException` i.p.v. stil te falen (enige afwijking van het stille-fallback-
      patroon van `PrintSettingsStore`/`CatalogStore`, omdat "Mijn offertes" met veel/grote offertes de
      opslaglimiet realistisch kan raken).
    - `FE/Components/QuoteLibraryDialog.razor`: dialoog met zoekveld (klant/nummer/gemeente/onderwerp/straat/
      postcode/telefoon/e-mail), per offerte Openen/Dupliceren/✕, en Back-up maken/inlezen. "Openen" en
      "Dupliceren" vragen eerst bevestiging als de offerte op het scherm niet-opgeslagen wijzigingen heeft
      (`QuoteIsDirty`-parameter); de dialoog zelf mutateert de offerte op het scherm niet, maar meldt het via
      `EventCallback`-parameters (`OnOpenQuote`/`OnDuplicateQuote`/`OnQuoteDeleted`) aan `QuoteEditor`, dat als
      enige `_quote` bezit (zelfde scheiding als `QuoteCheckDialog`). Back-up inlezen gebruikt Blazor's
      ingebouwde `<InputFile>` (geen JS-interop nodig om het bestand te lezen); back-up maken downloadt via
      `wwwroot/js/libraryInterop.js` (een tijdelijke onzichtbare `<a download>`, zelfde aanpak als de
      legacy `downloadBlob`-helper). Het back-upbestand (`FE/Models/QuoteBackup.cs`) gebruikt dit project zijn
      eigen JSON-vorm (PascalCase, zoals de rest van de Blazor-opslag) i.p.v. de camelCase-vorm van de
      Angular-legacy: enkel bedoeld om offertes tussen toestellen met **deze** (nieuwe) app te verplaatsen,
      niet voor uitwisseling met de oude Angular-versie.
    - **Niet-opgeslagen wijzigingen herkennen** (`IsDirty` in `QuoteEditor`): een `_baseline` (JSON van de
      offerte zoals ze laatst geopend/opgeslagen is) wordt vergeleken met de huidige offerte, net als de
      Angular-legacy zijn `dirty`-computed. Bij een nieuwe offerte of het openen van een opgeslagen offerte
      wordt de baseline gelijk aan de nieuwe toestand gezet (dus niet dirty); bij "Voorbeeld laden" wordt de
      baseline bewust op een **lege** offerte gezet (dus wel dirty, want de voorbeeldofferte is proefdata die
      niet per ongeluk als "opgeslagen" moet aanvoelen) — zelfde onderscheid als de legacy `newQuote()` versus
      `loadSample()`. "Nieuwe offerte"/"Voorbeeld laden" vragen nu enkel nog bevestiging als er écht
      niet-opgeslagen wijzigingen zijn (voordien altijd, bij gebrek aan een dirty-toestand).
    - De actierij toont "Opslaan", "Mijn offertes (N)" en een statusveld ("● Niet opgeslagen" / "✓ Opgeslagen" /
      "Opgeslagen om HH:mm" na het klikken op "Opslaan", verdwijnt na 6 seconden vanzelf — zelfde gedrag als de
      legacy `notice`).
    - **Cross-component verversing**: het inlezen van een back-up wijzigt de groepen-/merkencatalogus
      vanuit de dialoog, maar `QuoteEditor`s eigen datalists verversen daar niet automatisch door (Blazor
      rendert een component niet opnieuw omdat een *andere* component een gedeelde service muteert) — opgelost
      met een `OnCatalogChanged`-`EventCallback` die `QuoteEditor.StateHasChanged()` rechtstreeks aanroept.
      Eerst **gevonden als echte bug** via headless Edge (de geïmporteerde groep stond niet in de datalist
      ondanks dat de catalogus zelf wel degelijk was bijgewerkt) en nadien bevestigd opgelost.
    10 nieuwe unit tests (`QuoteRepositoryTests.cs`, zelfde neppe-`IJSRuntime`-patroon): laden zonder data,
    opslaan kent een id toe, opslaan met een bestaand id overschrijft i.p.v. te verdubbelen, opslaan bewaart
    een kopie (latere wijzigingen aan de offerte raken de opgeslagen versie niet), opslaan + herladen in een
    nieuwe instantie geeft de bewaarde offerte terug, de lijst staat laatst-opgeslagen eerst, verwijderen,
    samenvoegen voegt een nieuwe offerte toe, samenvoegen laat bij dezelfde id de recentste winnen, en een
    volle opslag geeft de verwachte foutmelding zonder de lijst te wijzigen — in totaal **73 tests**,
    `dotnet test` is groen.
    Getest via headless Edge: klantnaam invullen + opslaan toont "Opgeslagen om HH:mm" en "Mijn offertes (1)";
    de dialoog toont de juiste naam/aantal en de zoekfilter werkt; dupliceren maakt een extra record; "✕"
    verwijdert een record; "Back-up maken" levert de juiste JSON-vorm (app/aantal offertes/catalogi
    onderschept i.p.v. echt gedownload); "Back-up inlezen" (een `File`/`DataTransfer`-object gesimuleerd,
    geen bestand op disk nodig) voegt een nieuwe offerte toe en de geïmporteerde groep verschijnt na de
    `OnCatalogChanged`-fix meteen in de datalist van het formulier.

14. **PWA** (roadmap-stap 9): de app is installeerbaar als Progressive Web App, met offline-werking na een eerste
    bezoek.
    - `FE/wwwroot/manifest.webmanifest`: naam, beschrijving, kleuren, iconen.
    - `FE/wwwroot/service-worker.js`: tijdens `dotnet run` (ontwikkeling) een **no-op** (doet niets), zodat
      wijzigingen meteen zichtbaar blijven zonder cache in de weg. `FE/wwwroot/service-worker.published.js`
      bevat de echte caching-logica (standaard Microsoft-sjabloon: bij installeren alle bestanden uit de
      gegenereerde assets-lijst cachen, bij activeren oude caches opruimen, bij elk verzoek eerst de cache
      proberen en anders het netwerk). Bij `dotnet publish` vervangt de SDK `service-worker.js` automatisch door
      de inhoud van `service-worker.published.js`.
    - `Aldente.Web.csproj`: naast de `<ServiceWorker>`-koppeling tussen beide bestanden is een
      `<ServiceWorkerAssetsManifest>service-worker-assets.js</ServiceWorkerAssetsManifest>`-property **vereist**
      (zonder die property genereert de SDK bij publish geen `service-worker-assets.js` en gebeurt de vervanging
      hierboven niet — uitgezocht door de `.targets`-bestanden van de geïnstalleerde SDK zelf na te lezen).
    - `index.html`: manifest-link, `theme-color`, `apple-touch-icon`, en een (met een `if`-controle beveiligde)
      registratie van de service worker.
    - **Iconen** (`FE/wwwroot/icons/icon-192.png`, `icon-512.png`): het merkteken bovenaan `FE/wwwroot/logo.svg`
      (los van de "aldente"-tekst eronder), donker (`#1a1a1a`) op een lichte achtergrond (`#f5f3ef`, zelfde
      kleuren als het origineel logo), gecentreerd met 20% marge (Android's maskable-veilige zone). Er was geen
      SVG-naar-PNG-rasterisatietool
      beschikbaar op deze pc; opgelost door het pad rechtstreeks in te laden in een `<canvas>` (`Path2D` +
      `getBBox()` voor het centreren/schalen) via headless Edge en als PNG te exporteren
      (`scratchpad/extract-icon.mjs`, niet in de repo).
    Getest: `dotnet build` + `dotnet test` (73 tests, groen) na de wijziging, en een volledige `dotnet publish`
    gevolgd door controle via headless Edge (CDP) op een lokale server (nodig, want service workers vereisen een
    secure context — `localhost` telt daarvoor): de manifest-link en -inhoud zijn geldig, de service worker
    bereikt de staat "activated", de Cache Storage API bevat effectief de gecachte bestanden (63 stuks) na een
    eerste bezoek, de app zelf blijft normaal werken vanaf de gepubliceerde build, en beide iconen zijn
    bereikbaar met een niet-leeg bestand.
15. **Lettertype** (roadmap-stap 10): Century Gothic zelf is gelicentieerd (Monotype/URW) en dus niet vrij mee
    te leveren. Gekozen: **Jost** (SIL Open Font License — vrij te gebruiken en te herverdelen), het dichtste
    gratis alternatief qua vormgeving (geometrisch, enkelvoudige "a"/"g"). Toegepast op **alle tekst** van de
    app, niet enkel de A4-weergave (die eerder nog `Spectral`/`Georgia` als fallback had — vervangen door
    Jost/Century Gothic/sans-serif).
    - `FE/wwwroot/fonts/`: één variabel lettertype-bestand per stijl (`jost-variable-latin.woff2` voor
      normaal, `jost-variable-latin-italic.woff2` voor cursief — beide dekken het volledige gewicht-bereik
      100-900, dus ook de bestaande `font-weight: 600`), plus `OFL.txt` (de licentie). Enkel de "latin"-subset
      nodig: die dekt al alle Nederlandse diakritische tekens (é, ë, ï, ö, …).
    - `FE/wwwroot/css/app.css`: `@font-face`-declaraties + `font-family: 'Jost', 'Century Gothic', sans-serif`
      op `html, body` (de `'Century Gothic'`-naam blijft als fallback staan voor het zeldzame geval dat iemand
      het zelf al geïnstalleerd heeft).
    - Componenten die zelf al een eigen `font-family` zetten (en dus niet overerven van `html`/`body`) zijn
      stuk voor stuk aangepast: `QuotePreview.razor.css` (de A4-weergave) en de `font-family: system-ui, ...`
      in `PrintSettingsDialog.razor.css`, `QuoteCheckDialog.razor.css`, `QuoteLibraryDialog.razor.css` en
      `QuoteEditor.razor.css` (werkbalk + formulier).
    Getest: `dotnet build` + `dotnet test` (73 tests, groen); visueel via headless Edge (CDP) — `document.fonts`
    bevestigt dat Jost effectief geladen is (niet enkel aangevraagd), `getComputedStyle` op zowel `<body>` als
    `.preview` toont de juiste `font-family`, en een ingezoomde screenshot van de A4-weergave toont duidelijk
    het geometrische, schreefloze lettertype (geen fallback naar een systeemlettertype). Daarbij een echte fout
    gevonden en opgelost: het eerste pad naar de lettertype-bestanden (`url('fonts/...')` in `app.css`) was
    relatief t.o.v. `wwwroot/css/` (waar `app.css` zelf staat), niet t.o.v. `wwwroot/` — moest `url('../fonts/...')`
    zijn.
16. **Financiële velden per regel + korting per stuk** (roadmap-stappen 11 en 12): `FE/Models/QuoteLine.cs`
    kreeg vijf nieuwe velden, allemaal optioneel (`null` = nog niet ingevuld):
    - `Discount` + `DiscountKind` (`PercentOrAmount`, nieuw gedeeld enum in `FE/Models/PercentOrAmount.cs`,
      ook gebruikt voor `Margin`/`MarginKind`): **korting per stuk**, telt wel degelijk mee in de echte
      prijs — `QuoteCalculations.DiscountedUnitPrice` past de korting toe (percentage of vast bedrag, nooit
      onder nul), en `LineTotal` gebruikt die waarde i.p.v. de ruwe `UnitPrice`. De A4-weergave
      (`QuotePreview.razor`) toont dus al de **korting-prijs** als eenheidsprijs, zodat eenheidsprijs × aantal
      nog steeds klopt met het getoonde totaal. Geen apart "korting"-label op de offerte zelf — de regel toont
      gewoon de uiteindelijke prijs, net als de rest van de app.
    - `VatPercent`, `Margin`, `MarginKind`: **enkel voor intern gebruik, nooit afgedrukt** — verkoopprijs excl.
      btw bestond al (`UnitPrice`); btw% en marge (percentage of vast bedrag) komen er ongewijzigd bij.
      `QuoteCalculations.PriceInclVat` (verkoopprijs + btw%, enkel ter referentie) en
      `QuoteCalculations.CostPrice` (verkoopprijs incl. btw + marge, als **opslag bovenop**, niet als aftrek —
      bv. verkoopprijs € 100, btw 10%, marge 25% → € 100 + € 10 + € 25 = € 135, bevestigd door Diego) berekenen
      dit on-the-fly, niets wordt apart opgeslagen.
    - `FE/Pages/QuoteEditor.razor`: korting-per-stuk staat net onder de prijs/tekst-onder-de-prijs-rij (meest
      voor de hand liggende plek, naast de prijs zelf). Btw/marge/kostprijs zitten in een ingeklapt
      `<details class="internal">`-blok per regel ("Intern: kostprijs & marge (niet op de offerte)", in een
      oranje tint zoals de "niet-opgeslagen"-status, om duidelijk te maken dat dit nooit mee afgedrukt wordt),
      met de berekende incl.-btw-prijs en kostprijs live getoond naast de invoervelden.
    12 nieuwe unit tests (`QuoteCalculationsTests.cs`): `DiscountedUnitPrice` zonder korting/met percentage/met
    vast bedrag/nooit onder nul, `LineTotal` met korting, `CostPrice` zonder verkoopprijs/zonder marge/met
    percentage/met vast bedrag, `PriceInclVat` zonder verkoopprijs/zonder btw%/met btw% — in totaal **85 tests**,
    `dotnet test` is groen.
    Getest via headless Edge (CDP, op de voorbeeldofferte): korting 10% op de Zeus Tavolo-regel (€ 3.669) geeft
    € 3.302,1 in zowel het formulier als de A4-weergave; btw 21% en marge 25% in het interne blok tonen
    € 4.439,49 (incl. btw) en € 2.751,75 (kostprijs) — en deze interne waarden staan nergens in de
    A4-weergave/PDF, enkel in het zijformulier.
17. **Variant-checkbox per regel + dienstenregels** (roadmap-stappen 13 en 14):
    - **Variant** (`QuoteLine.IsVariant`, bool): een checkbox naast het aantal op elke regel
      ("Variant: telt niet mee in het totaal, komt wel duidelijk gemarkeerd op de offerte te staan").
      `QuoteCalculations.ComputeTotals` telt variant-regels niet mee in het totaal (`.Where(l => !l.IsVariant)`
      vóór de som), maar de regel zelf blijft gewoon zichtbaar met zijn eigen prijs. Op de A4-weergave
      (`QuotePreview.razor`) krijgt zo'n regel een `VARIANT`-badge naast de titel (`.variant-tag`, amber) en
      een lichte achtergrondtint in het formulier (`.line.variant`).
    - **Diensten** (nieuw `FE/Models/ServiceLine.cs` + `ServicePriceKind.cs`): een losse lijst
      `Quote.Services`, elk met een omschrijving en ofwel een **vast bedrag** ofwel een **uurtarief × aantal
      uur** (`QuoteCalculations.ServiceLineTotal`). Eigen `<fieldset>` in `QuoteEditor.razor`, tussen "Klant"
      en de meubel-groepen, los van de groepen-logica. Telt wél mee in het totaal
      (`ComputeTotals` telt `Services.Sum(ServiceLineTotal)` samen op met de niet-variant-regels, vóór
      `ExtraLines`). Op de A4-weergave verschijnt de dienstenlijst bovenaan, vóór de meubel-groepen (in het
      bestaande "kop"-blok van `QuotePreviewPagination`, geen aparte paginerings-eenheid nodig).
    5 nieuwe unit tests (`QuoteCalculationsTests.cs`): `ComputeTotals` telt variant-regels niet mee, telt
    diensten wel mee, `ServiceLineTotal` voor een vast bedrag/een uurtarief/zonder prijs of uren — in totaal
    **90 tests**, `dotnet test` is groen.
    Getest via headless Edge (CDP, op de voorbeeldofferte): een dienst "Opmeting ter plaatse" (uurtarief € 40
    × 3 u = € 120) toegevoegd + de Zeus Tavolo-regel als variant aangevinkt → de A4-weergave toont de dienst
    bovenaan ("Opmeting ter plaatse (3 u) € 120"), de Zeus Tavolo-regel krijgt de `VARIANT`-badge en telt niet
    meer mee (totaal excl. btw daalt van € 12.756 naar € 9.207 netto, zoals verwacht: € 3.669 Zeus Tavolo
    eraf + € 120 dienst erbij).
18. **Klantenbestand** (roadmap-stap 15): klanten bewaren om een nieuwe offerte sneller te starten met
    bestaande klantgegevens, zelfde opzet (localStorage, sleutel `aldente.clients`) als `CatalogStore`/
    `PrintSettingsStore`.
    - `FE/Models/Client.cs` (naam, straat, postcode, gemeente, telefoon, e-mail — dezelfde velden als de
      klantgegevens van `Quote`, los van `Place` dat de eigen vestigingsplaats van Aldente is, niet die van
      de klant) en `FE/Services/ClientStore.cs`.
    - In de "Klant"-fieldset (`QuoteEditor.razor`): een ★-knop naast "Naam" bewaart/werkt de huidige
      klantgegevens bij in het klantenbestand (bestaat er al een klant met dezelfde naam, hoofdletter-
      ongevoelig, dan wordt die bijgewerkt i.p.v. verdubbeld — zelfde patroon als de groepen-/merken-
      catalogus). Zodra er minstens één klant bewaard is, verschijnt een "Bestaande klant"-keuzelijst
      bovenaan de fieldset die bij het kiezen alle klantvelden van de offerte invult (`ClientStore.ApplyToQuote`,
      een zuivere kopie, geen verwijzing) en een inklapbaar "Klantenbestand beheren"-blok met per klant een
      ✕ om te verwijderen.
    7 nieuwe unit tests (`ClientStoreTests.cs`, zelfde neppe-`IJSRuntime`-patroon): laden zonder data geeft
    een lege lijst, bewaren voegt een nieuwe klant toe, bewaren met een bestaande naam werkt bij i.p.v. te
    verdubbelen (ook hoofdletterongevoelig), bewaren + herladen in een nieuwe store-instantie geeft de klant
    terug, verwijderen, en `ApplyToQuote` vult alle klantvelden — in totaal **97 tests**, `dotnet test` is
    groen.
    Getest via headless Edge (CDP): klantgegevens invullen + op ★ klikken, "Nieuwe offerte" (leeg formulier),
    de klant verschijnt in de "Bestaande klant"-keuzelijst, kiezen vult naam/straat/postcode/gemeente terug in
    zowel het formulier als de A4-weergave, en verwijderen uit het klantenbestand laat de keuzelijst weer
    verdwijnen (geen klanten meer over).
19. **Interactieve invoer op de A4-weergave zelf, eerste onderdeel: het klant/adresblok** (roadmap-stap 16,
    bewust **stap voor stap per sectie** uitgewerkt — zie §6: het zijformulier blijft voorlopig gewoon
    bestaan naast deze nieuwe manier, tot alle secties gedekt zijn).
    - Het klant/adresblok op de A4-weergave (`QuotePreview.razor`, in het "kop"-blok) is nu zelf klikbaar
      (`role="button"`, ook met het toetsenbord via Enter/spatie, plus een `title`-tooltip) en is **altijd**
      (niet enkel bij hover) duidelijk herkenbaar als een invulbaar vak: een stippellijn-kader met een lichte
      achtergrondtint, donkerder bij hover. Drie toestanden: **leeg** (niets ingevuld) toont een duidelijke
      "+ Klant toevoegen"-placeholder; **onvolledig** (iets ingevuld, maar niet alle verplichte velden —
      dezelfde vijf als `QuoteValidation`: naam/straat/postcode/gemeente/telefoon) toont wat al ingevuld is,
      plus een amber waarschuwing "⚠ nog in te vullen: ..." met de ontbrekende velden; **compleet** toont het
      blok gewoon. Bij onvolledig én compleet staat er, altijd zichtbaar (niet pas bij hover, dat bleek niet
      duidelijk genoeg), een "✎ bewerken"-label onderaan het vak. Het kader/de achtergrond/het label/de
      waarschuwing/placeholder zijn enkel een scherm-affordance en verschijnen nooit mee op de afdruk/PDF
      (`@media print`).
    - Klikken (in elke toestand) opent `FE/Components/CustomerEditDialog.razor`: een nieuwe, kleine dialoog
      (zelfde `<dialog>`/`dialogInterop`-patroon als de andere dialogen) met naam/straat/postcode/gemeente/
      telefoon/e-mail. De dialoog bewerkt een eigen kopie van de velden (`FE/Models/CustomerEdit.cs`, een
      `record`) en past pas iets toe op de offerte via een `EventCallback<CustomerEdit>` naar `QuoteEditor`
      (dat als enige `_quote` bezit, zelfde scheiding als `QuoteLibraryDialog`/`QuoteCheckDialog`) - dus geen
      rechtstreekse mutatie vanuit de dialoog zelf.
    - `QuotePreview` kreeg een nieuwe `OnEditCustomer`-parameter (`EventCallback`) die `QuoteEditor` koppelt
      aan `_customerDialog.OpenAsync(_quote)`; de normale zijformulier-velden voor klant blijven gewoon
      bestaan en wijzigen mee (beide kanten tonen/bewerken dezelfde `_quote`).
    Geen nieuwe unit tests (zuiver UI-laag, geen nieuwe berekeningen) - **97 tests**, `dotnet test` blijft groen.
    Getest via headless Edge (CDP): een lege offerte toont de "+"-placeholder; klikken opent de dialoog;
    naam/straat/postcode/gemeente invullen zonder telefoon en opslaan toont de "onvolledig"-waarschuwing met
    exact "telefoonnummer" als ontbrekend veld (zowel in de A4-weergave als het zijformulier, dat gewoon mee
    bijwerkt); telefoon aanvullen en opnieuw opslaan toont de volledige, "complete" toestand met het
    "✎ bewerken"-label. Screenshots (ook ingezoomd, om de kader/achtergrond/label-affordance zelf te
    controleren) van alle drie de toestanden genomen ter controle.
20. **Interactieve invoer, tweede onderdeel: "Betreft"** (roadmap-stap 16, zelfde stap-voor-stap-aanpak als
    punt 19 hierboven). Eén enkel verplicht tekstveld (`Quote.Subject`), dus geen "onvolledig"-tussentoestand
    nodig: enkel **leeg** ("+ Betreft toevoegen") en **ingevuld** (tekst + "✎ bewerken"-label), zelfde
    klikbare-vak-stijl (`.subject`, hergebruikt dezelfde CSS-aanpak als `.customer`) als het klant/adresblok.
    - Nieuwe, kleine dialoog `FE/Components/SubjectEditDialog.razor` (zelfde `<dialog>`/`EventCallback<string>`-
      patroon als `CustomerEditDialog`, maar met één enkel tekstveld + Enter-toets om meteen op te slaan).
      `QuotePreview` kreeg een `OnEditSubject`-parameter, gekoppeld aan `_subjectDialog.OpenAsync(_quote)` in
      `QuoteEditor`.
    - Nieuwe offertes starten met een vooraf ingevulde standaardtekst (`QuoteFactory.EmptyQuote`/`SampleQuote`),
      dus de "leeg"-toestand komt in de praktijk pas voor als iemand het veld zelf leegmaakt - getest door het
      expliciet leeg op te slaan via de dialoog.
    Geen nieuwe unit tests (zuiver UI-laag) - **97 tests**, `dotnet test` blijft groen.
    Getest via headless Edge (CDP): een nieuwe offerte (vooringevuld) toont de normale tekst + "✎ bewerken";
    leegmaken via de dialoog en opslaan toont de "+ Betreft toevoegen"-placeholder; opnieuw invullen toont de
    nieuwe tekst, in zowel de A4-weergave als het zijformulier. Screenshots van de lege en ingevulde toestand
    genomen ter controle.
21. **Bug opgelost: "Voorbeeld laden" gevolgd door "Nieuwe offerte" gaf een onherstelbare crash**
    ("An unhandled error has occurred") — door Diego gevonden tijdens het testen van stap 16 hierboven.
    Oorzaak: `QuotePreview` hield twee aparte stukken toestand bij die naar elkaar verwijzen: `_blocks` (de
    inhoud van de offerte, in stukken geknipt) en `_pages` (groepjes *indices* in `_blocks`, verdeeld over
    bladen door een **asynchrone** meting in de browser, zie §4 punt 7). Bij het wisselen naar een andere
    offerte met minder inhoud (zoals de leeg offerte na de uitgebreide voorbeeldofferte) werd `_blocks`
    synchroon meteen vervangen, maar `_pages` pas later (na de asynchrone meting) - waardoor Blazor er
    tussenin één keer op probeerde te renderen met een `_pages` die naar een niet meer bestaande index in de
    nieuwe, kortere `_blocks`-lijst verwees (`ArgumentOutOfRangeException`, onherstelbaar voor Blazor
    WebAssembly). **Opgelost** door `_pages` meteen synchroon te resetten (alles voorlopig op één blad) zodra
    `_blocks` verandert, zodat er nooit een ongeldige index kan voorkomen, tot de echte paginering er
    (asynchroon) overheen komt.
    Getest via headless Edge: "Voorbeeld laden" → "Nieuwe offerte" (en diverse andere snelle combinaties na
    elkaar) geven geen fout meer, en de nieuwe offerte toont effectief lege velden (geen restjes van de
    voorbeeldofferte).
22. **Interactieve invoer, derde onderdeel: Diensten** (roadmap-stap 16, zelfde stap-voor-stap-aanpak). Hier
    (in tegenstelling tot Klant/Betreft, telkens één vak) koos Diego voor **één lijst-dialoog voor de hele
    sectie** in plaats van per losse dienst-regel, net als straks bij de meubel-groepen.
    - Nieuwe dialoog `FE/Components/ServicesEditDialog.razor`: dezelfde invoer (omschrijving, vast bedrag/
      uurtarief, prijs, uren, toevoegen/verwijderen) als de bestaande "Diensten"-sectie in het zijformulier,
      maar nu in een dialoog die een **kopie** van de dienstenlijst bewerkt (`ServiceLine` is een class, dus
      elk item expliciet gekloond bij het openen) en pas bij "Opslaan" de hele lijst via
      `EventCallback<List<ServiceLine>>` naar `QuoteEditor` stuurt, die `_quote.Services` vervangt.
    - De dienstenlijst op de A4-weergave (`.services`-blok) is nu zelf klikbaar, zelfde stijl/toestanden als
      Klant/Betreft: **leeg** (nog geen diensten) toont "+ Diensten toevoegen"; **ingevuld** toont de diensten
      zoals voorheen, met een "✎ bewerken"-label.
    Geen nieuwe unit tests (zuiver UI-laag) - **97 tests**, `dotnet test` blijft groen.
    Getest via headless Edge (CDP): een lege offerte toont de "+"-placeholder; klikken opent de dialoog; twee
    diensten toevoegen (Opmeting € 75, Plaatsing € 150) en opslaan toont beide in de A4-weergave mét
    "✎ bewerken", in het zijformulier, én het totaal klopt (€ 225). Screenshot ter controle genomen.
23. **Interactieve invoer, laatste onderdelen: Groepen/regels, Extra regels, Voorwaarden — en het zijformulier
    is nu volledig verdwenen** (roadmap-stap 16 helemaal afgerond, in één keer op Diego's vraag). Alle
    offertevelden staan nu rechtstreeks op de A4-weergave; het zijformulier (`<div class="layout">`/
    `.form-pane`) bestaat niet meer.
    - **Groepen/regels**: zoals Diego eerder koos ("per groep, met een lijst-achtige dialoog"), is elke regel
      van een groep op de A4-weergave klikbaar (dashed vak, "✎ bewerken" op de laatste regel) en opent dat de
      **hele groep** (naam + alle regels samen) in de nieuwe `FE/Components/GroupEditDialog.razor` - exact
      dezelfde velden per regel als voorheen in het zijformulier (aantal, variant, merk/meubel + suggesties,
      afmeting+eenheid, afwerking, prijs+opmerking, korting, details, en het interne kostprijs/marge-blok),
      plus verplaatsen (↑/↓) en verwijderen van een regel, en onderaan "Groep verwijderen" (enkel bij een
      bestaande groep, met bevestiging). Een nieuwe groep begin je met **"+ Groep toevoegen"** (enkel op het
      scherm, nooit afgedrukt, net onder de laatste pagina): dat opent dezelfde dialoog voor een lege, nog niet
      aan de offerte toegevoegde groep; bij "Opslaan" wordt ze toegevoegd (bij een bestaande groep vervangen,
      op basis van een referentie-vergelijking die `QuoteEditor` bijhoudt zolang de dialoog open staat).
    - **Extra regels**: het hele totalenblok (`.totals`) op de A4-weergave is klikbaar en opent
      `FE/Components/ExtraLinesEditDialog.razor` (omschrijving + bedrag, toevoegen/verwijderen) - zelfde
      opzet als Diensten: één lijst-dialoog, een kopie van `Quote.ExtraLines` die pas bij "Opslaan" de hele
      lijst vervangt.
    - **Voorwaarden**: het voorwaarden-blok op de slotpagina is klikbaar en opent
      `FE/Components/TermsEditDialog.razor` (betalingsvoorwaarden, geldigheid, leveringstermijn - een nieuw
      `FE/Models/TermsEdit.cs`-record, zelfde `EventCallback<T>`-patroon als de andere velden).
    - **Plaats en datum** (stonden tot nu toe nergens als los "Interactieve invoer"-onderdeel genoemd, maar
      hoorden bij geen enkele van de bovenstaande dialogen) zijn toegevoegd aan `CustomerEditDialog` (met
      "Klant", in dezelfde dialoog, want het zijn allebei velden rond het adresblok): het `.meta`-blokje
      (plaats/datum/offertenummer, rechts naast het adresblok) is nu ook klikbaar en opent dezelfde
      klantdialoog. `CustomerEdit` kreeg er `Place`/`Date` bij.
    - **"Bestaande klant"-dropdown en "★ bewaar als klant"** (roadmap-stap 15) zijn mee verhuisd naar
      `CustomerEditDialog` (ze horen inhoudelijk bij het klantgegevens-invullen); `ClientStore` kreeg een
      `SaveFieldsAsync(...)`-methode (dezelfde logica als `SaveFromQuoteAsync`, maar op losse velden i.p.v.
      rechtstreeks op `Quote`, want de dialoog werkt met een eigen kopie, niet met `_quote`).
    - **Lijstbeheer verhuisd naar een eigen dialoog**: groepen-/merken-/meubelslijst en het klantenbestand
      (verwijderen) horen niet bij één offerte, dus verhuisden ze naar een nieuwe
      `FE/Components/CatalogManagementDialog.razor`, opgeroepen via een nieuwe werkbalkknop **"Lijsten
      beheren"**. Zelfde functionaliteit als voorheen (toevoegen/verwijderen/standaardlijst herstellen met
      dubbele HERSTEL-bevestiging), enkel verplaatst.
    - **Werkbalk uitgebreid**: "Opslaan", "Mijn offertes (n)", "Nieuwe offerte", "Voorbeeld laden" en de
      status-melding stonden voorheen boven het zijformulier, en staan nu in de werkbalk bovenaan (naast
      Afdrukinstellingen/Lijsten beheren/PDF/Afdrukken), want er is geen zijformulier meer om ze boven te
      zetten.
    - `QuoteEditor.razor`/`.razor.css` zijn hierdoor fors ingekort: alle sidebar-specifieke velden/methoden
      (collapse/toggle, move/remove regel of groep via het formulier, lijstbeheer-methoden, enz.) zijn weg;
      wat overblijft is de werkbalk, de dialogen en de ene, nu volledig brede `<QuotePreview>`.
    Geen nieuwe unit tests (zuiver UI-laag, geen nieuwe berekeningen) - **97 tests**, `dotnet test` blijft
    groen. Getest via headless Edge (CDP): een bestaande groep bewerken (naam wijzigen) toont de wijziging
    meteen op de A4-weergave; "+ Groep toevoegen" opent een lege dialoog zonder "Groep verwijderen"-knop;
    een extra regel toevoegen via het totalenblok toont ze meteen in de totalen (en het nieuwe totaal klopt);
    de voorwaarden-dialoog toont de bestaande tekst; het `.meta`-blok opent de klantdialoog met plaats/datum
    erbij; "Lijsten beheren" toont de groepen-/merken-lijsten. Nergens een onverwerkte fout
    (`blazor-error-ui` bleef verborgen). Screenshots genomen van de werkbalk, de groepen/totalen op het
    scherm, én met `Emulation.setEmulatedMedia('print')` ter controle dat alle stippellijn-kaders/
    "✎ bewerken"-labels bij het afdrukken onzichtbaar blijven (enkel de gewone offertetekst, zoals voorheen).
24. **Visuele opfrisbeurt van de werkbalk en kleur/interactie door de hele app** (op vraag van Diego: de
    werkbalk oogde rommelig en het geheel te saai/grijs; geïnspireerd op algemene dashboard-ontwerptips
    over groepering, hiërarchie en doelgericht kleurgebruik).
    - **Eén accentkleur** (warme terracotta, `--accent`/`--accent-dark`/`--accent-light` in `wwwroot/css/
      app.css`, dus overal beschikbaar) in plaats van overal zwart/grijs: de primaire knop in elke dialoog
      (`button.primary`, 10 dialogen), "Opslaan" en "Afdrukken" in de werkbalk, de "✎ bewerken"-labels en de
      hover-kleur van alle klikbare vakken op de A4-weergave (klant, betreft, diensten, groepen, extra
      regels, voorwaarden), en een nieuwe, overal zichtbare kleurrijke focusring (`:focus-visible`) voor
      toetsenbordgebruik.
    - **Werkbalk netjes gegroepeerd**: i.p.v. één lange rij knoppen nu vier duidelijke clusters, geknipt door
      dunne scheidingslijntjes: offerte-acties (Opslaan/Mijn offertes/Nieuwe offerte/Voorbeeld laden + status
      als gekleurde pil - oranje "niet opgeslagen", groen "opgeslagen"), weergave-opties (papiersoort/
      achterzijde), hulpmiddelen (Afdrukinstellingen/Lijsten beheren) en export (PDF/Afdrukken, uiterst
      rechts). "Opslaan" is nu duidelijk de primaire actie (terracotta kader), "Afdrukken" de sterkste
      call-to-action (volle terracotta).
    - **Meer interactie/feedback**: vloeiende overgangen (`transition`) op hover/focus voor werkbalkknoppen
      (lichte lift bij klikken) en op alle klikbare vakken op de A4-weergave (kleurovergang + subtiele
      schaduw bij hover, niet enkel een kleurflip); `title`-tooltips toegevoegd aan werkbalkknoppen die er nog
      geen hadden (Mijn offertes, Nieuwe offerte, Voorbeeld laden).
    Zuiver CSS/opmaak, geen gedragswijziging - **97 tests**, `dotnet test` blijft groen, `dotnet build` 0/0.
    Getest via headless Edge (CDP + screenshots): werkbalk in lege en geladen toestand, en de A4-weergave met
    de nieuwe kleur op de "✎ bewerken"-labels en dashed-kaders; print-emulatie nogmaals gecontroleerd (de
    kleur/schaduw-opmaak is beeldschermstijl, blijft volledig weg bij het afdrukken, zoals voorheen).

25. **Grondigere werkbalk-herbouw op een concreet referentiebeeld, en het klant-scherm en plaats/datum-scherm
    losgekoppeld** (op vraag van Diego: de opfrisbeurt uit punt 24 volstond niet; hij gaf een schermafbeelding
    van "Aldente Office" als concreet voorbeeld mee, met een expliciete UX-richting, en merkte op dat het
    plaats/datum-scherm niet hetzelfde scherm mag zijn als het klant-scherm).
    - **Werkbalk in twee rijen**, donkere antraciet achtergrond (`#202124`/`#2b2c30`), zoals in het
      referentiebeeld: een hoofdrij met ronde ("pill") knoppen mét icoon (Opslaan, Openen▾, Afdrukken als
      sterkste call-to-action in de accentkleur, PDF, Meer opties▾) en de opslaan-status uiterst rechts; een
      lichtere secundaire rij met de papiersoort en de achterzijde-schakelaar.
    - **"Openen" en "Meer opties" als uitklapmenu's** (`<details class="dd">`, geen JavaScript nodig, werkt ook
      op een gsm): "Openen" bundelt Mijn offertes/Nieuwe offerte/Voorbeeld laden, "Meer opties" bundelt
      Afdrukinstellingen/Lijsten beheren — minder gebruikte functies uit het zicht, zoals gevraagd.
    - **Eigen iconenset** (`Components/Icon.razor`): kleine, zelf getekende lijn-iconen (save/folder/printer/
      PDF/instellingen/chevron) als generieke geometrische vormen, bewust niet overgenomen uit een
      (mogelijk betalende) icon-library.
    - **"Achterzijde (voorwaarden)" is nu een echte schakelaar** (CSS-only toggle/pill met duim i.p.v. de
      kleine checkbox), duidelijk zichtbaar aan/uit in de accentkleur.
    - **Plaats/datum losgekoppeld van het klantscherm**: een nieuwe, eigen `PlaceDateEditDialog` (met enkel
      Datum en Plaats) vervangt de velden die voorheen in `CustomerEditDialog` zaten; het plaatsje/datumblokje
      op de A4-weergave heeft nu een eigen `OnEditPlaceDate`-callback, los van `OnEditCustomer`. `CustomerEdit`
      en `PlaceDateEdit` zijn aparte records.
    Zuiver UI/opmaak + één scherm gesplitst in twee, geen wijziging aan het offertemodel zelf - **97 tests**,
    `dotnet build` 0/0. Getest via headless Edge (CDP + screenshots): werkbalk in lege toestand, het
    "Openen"-uitklapmenu, de achterzijde-schakelaar (aan/uit), en bevestigd dat een klik op het plaatsje/datum
    de nieuwe "Plaats en datum"-dialoog opent terwijl een klik op het klantblok nog steeds de aparte
    "Klant"-dialoog opent; print-emulatie opnieuw gecontroleerd (blijft volledig beeldschermstijl, net als
    voorheen).

26. **Leesbaarheid van de bewerk-dialogen, bredere Diensten/Extra regels, groepen herschikbaar** (op vraag van
    Diego: ingevulde tekst in de dialogen oogde grijs/dof, de Diensten- en Extra-regels-dialoog waren te smal
    om de inhoud goed te lezen, en groepen moeten van volgorde kunnen wisselen).
    - **Ingevulde tekst niet langer grijs**: in `CustomerEditDialog`, `PlaceDateEditDialog`, `SubjectEditDialog`,
      `TermsEditDialog`, `PrintSettingsDialog` en `GroupEditDialog` erfde een `<input>`/`<textarea>` tot nu toe
      de gedempte kleur (`#555`) van het `<label>` eromheen; die velden krijgen nu expliciet gewone, goed
      leesbare tekstkleur (`#1a1a1a`), los van het (bewust nog gedempte) label-onderschrift zelf.
    - **Diensten- en Extra-regels-dialoog breder** (resp. 480→640px en 420→560px), en in Diensten het
      prijssoort-keuzeveld ("Vast bedrag"/"Per uur") breder (96→140px) zodat de tekst er niet meer afgekapt in staat.
    - **"+ Groep toevoegen" verplaatst**: stond tot nu helemaal onderaan de hele offerte (na de voorwaarden op de
      achterkant); staat nu net onder de laatste groep en boven de totalen/extra regels, zoals het er als knop
      ook uitziet. Technisch: een nieuw `PreviewBlockKind.AddGroup`-blok in `QuotePreviewPagination`, vlak vóór
      het `Totals`-blok, zodat het mee gepagineerd wordt (nog steeds nooit afgedrukt, `@media print` verbergt
      het zoals voorheen).
    - **Groepen herschikbaar via een sleepgreep** (⠿, links van elke groepsnaam, enkel op het scherm): met de
      vinger/muis ingehouden-en-verslepen naar een andere groep wisselt de volgorde. Gebouwd met Pointer Events
      (niet de HTML5 drag-and-drop API) omdat dat ook op een gsm/tablet werkt (de 2 gebruikers gebruiken
      iPhones); een volschermse, onzichtbare overlay (`.drag-overlay`) houdt de sleepactie vast zodra de
      aanwijzer buiten de groep zelf komt, en een nieuwe JS-hulpfunctie (`quotePreviewInterop.groupIndexAt`)
      bepaalt bij welke groep losgelaten wordt op basis van de dichtstbijzijnde verticale afstand (niet een
      exacte `elementFromPoint`-treffer, die in de praktijk te gevoelig bleek voor de kleine marges tussen
      regel-blokjes). `QuotePreview` herschikt `Quote.Groups` rechtstreeks (geen kopie) en
      meldt dit via een nieuwe `OnGroupsReordered`-callback aan `QuoteEditor`, die enkel `Touch()` aanroept.
    Eén bestaande paginering-test aangepast aan het nieuwe `AddGroup`-blok - **97 tests**, `dotnet build` 0/0.
    Getest via headless Edge (CDP): tekstkleur in Klant/Diensten/Extra regels bevestigd (`rgb(26, 26, 26)`),
    bredere Diensten-dialoog met leesbaar "Vast bedrag"-veld, "+ Groep toevoegen" net vóór het totalen-blok, en
    een volledige sleep (pointerdown op de greep → pointermove → pointerup op een andere groep) die de twee
    groepen effectief van plaats laat wisselen; print-emulatie opnieuw gecontroleerd (geen sleepgreep, geen
    "+ Groep toevoegen"-knop zichtbaar bij het afdrukken).
    - **Bekende valkuil (dev-server):** na veel herhaalde `dotnet build`/herstarts tijdens het testen kan de
      ingebouwde Blazor dev-server (`dotnet run`) in een slechte staat raken en voor élk verzoek met
      `Accept-Encoding: gzip` (dat stuurt elke echte browser) een lege reactie teruggeven
      (`Content-Length: 0`), terwijl een kale `curl` zonder die header wél de volledige pagina krijgt. Dit
      voelt aan als "de app laadt niet/doet niets" maar is geen code-bug: een volledige herstart van
      `dotnet run` (poort eerst vrijmaken, niet enkel herbouwen) lost het op.

27. **Dropdowns sluiten bij klik ernaast** (op vraag van Diego: "Openen"/"Meer opties" bleven openstaan tot je
    er nogmaals op klikte). `wwwroot/js/toolbarInterop.js` (nieuw) luistert globaal naar kliks op `document` en
    sluit elke openstaande `<details class="dd">` waarvan het klikdoel niet binnen die dropdown valt - puur JS,
    geen Blazor-rondreis nodig. Getest via headless Edge met echte muisklikken: dropdown open bij klik op de
    knop, sluit bij klik ernaast, blijft daarna gewoon normaal werken - **97 tests**, `dotnet build` 0/0.

28. **Eén herbruikbaar dialog-designsysteem, eerst toegepast op "Groep bewerken"** (op vraag van Diego, met een
    concrete HTML-mockup als voorbeeld: witte dialogen, antracietkleurige tekst, warme oranje accentkleur,
    afgeronde hoeken, gegroepeerde secties met icoon). Nieuwe, gedeelde CSS-klassen in `wwwroot/css/app.css`
    (prefix `d-`, zodat ze niet botsen met bestaande per-dialoog klassen): `.d-dialog` (het paneel zelf),
    `.d-head`/`.d-mark`/`.d-sub`/`.d-close` (header met icoon, titel, ondertitel, sluitknop), `.d-section`/
    `.d-stitle`/`.d-ico`/`.d-content` (een sectie met icoon-badge), `.d-grid`/`.d-field` (12-koloms grid, met
    span-klassen `s2`/`s3`/`s4`/`s6`), `.d-unit` (invoerveld + eenheid-select naast elkaar), `.d-footer`/
    `.d-danger-action`/`.d-footer-actions`/`.d-btn` (voettekst met verwijderen linksonder, annuleren/opslaan
    rechtsonder). Omdat Blazor's CSS-isolatie stijlen niet deelt tussen componenten, staat dit systeem bewust in
    de globale `app.css` (net als de bestaande `--accent`-kleuren), niet in een `.razor.css` per dialoog.
    `GroupEditDialog` is volledig herbouwd op dit systeem: per regel een reeks secties (Product, Afmetingen,
    Materiaal en afwerking, Prijs en korting, Opmerkingen, en een inklapbare "Interne gegevens" met btw/marge),
    met de bestaande regel-acties (omhoog/omlaag/verwijderen/variant-vinkje) nu als kleine icoonknoppen in de
    sectiekop. Alle bestaande functionaliteit, databindingen en berekeningen zijn ongewijzigd gebleven - enkel
    de opmaak is herzien. `Icon.razor` kreeg er enkele nieuwe lijn-iconen bij (`group`, `box`, `ruler`, `layers`,
    `tag`, `note`, `info`, `trash`, `x`). Getest via headless Edge: alle secties aanwezig en correct genest,
    "Interne gegevens" blijft standaard ingeklapt, de X-sluitknop sluit de dialoog - **97 tests**,
    `dotnet build` 0/0. **Nog te doen:** dezelfde stijl toepassen op de overige dialogen (Klant, Plaats/Datum,
    Betreft, Diensten, Extra regels, Voorwaarden, Afdrukinstellingen, Lijsten beheren, Mijn offertes), op vraag
    van Diego in een volgende stap.
    - **Correctie: de dialoog moest scrollbaar zijn.** `.d-dialog` stond aanvankelijk niet als flex-kolom, dus
      als een groep te groot werd om in de beschikbare hoogte te passen, werd de voettekst (Annuleren/Opslaan)
      gewoon buiten beeld geknipt (`overflow: hidden` op het hele paneel) in plaats van dat er gescrold kon
      worden. Opgelost door `.d-dialog` een vaste flex-kolom te maken (`display: flex; flex-direction: column`)
      met `.d-head` en `.d-footer` op `flex: none` (altijd zichtbaar, vaste hoogte) en enkel `.d-body` op
      `flex: 1 1 auto; min-height: 0; overflow-y: auto` (het scrollbare gedeelte ertussen). Getest via headless
      Edge met een geforceerd kleine dialooghoogte: het lichaam scrolt nu zelf, header en voettekst blijven altijd
      in beeld.
    - **Correctie: scrollen in de dialoog "ketste door" naar de offerte erachter.** Een natieve `<dialog>` met
      `showModal()` maakt de achterliggende pagina wel onklikbaar, maar blokkeert op zich geen muiswiel-scroll
      erop: eenmaal het einde van een lange lijst regels binnen de dialoog bereikt was, scrolde verder scrollen
      gewoon de offerte erachter mee ("scroll chaining") - dus een groep met veel regels was in de praktijk
      onbruikbaar. Opgelost met twee lagen: `overscroll-behavior: contain` op `.d-body` (stopt het doorketsen
      zelf), en `dialogInterop.js` zet nu een `modal-open`-klasse op `<body>` (`overflow: hidden`) zolang er een
      dialoog open staat - ook correct opgeruimd bij sluiten via Escape, via een luisteraar op het natieve
      `close`-event. Getest via headless Edge: 40 muiswiel-stappen ver voorbij het einde van een lijst lieten de
      paginascroll ongewijzigd, terwijl de lijst zelf wel tot haar eigen einde scrolde.
    - **Correctie: de vorige twee "oplossingen" verborgen de échte fout.** Met écht veel regels (via herhaald
      "+ Regel toevoegen") bleek elke sectie plat samengeknepen te worden tot enkel haar titelbalk zichtbaar
      bleef - de velden erin waren er wel, maar onzichtbaar dichtgeperst. Oorzaak: `.d-body`'s kinderen
      (elke regel-`.d-section`) zijn standaard krimpbare flex-items (`flex-shrink: 1`); zodra alle regels samen
      niet meer pasten, kromp flexbox ze gewoon allemaal samen i.p.v. de lijst te laten scrollen - mijn eerdere
      tests met slechts enkele regels merkten dit niet op omdat die toevallig nog pasten. Opgelost met
      `.d-body > * { flex: none; }`: elke sectie behoudt nu altijd haar volle, natuurlijke hoogte, en `.d-body`
      zelf (met `overflow-y: auto`) vangt het teveel op. Grondig getest via headless Edge met een nieuwe groep
      en 13 regels (werkelijke inhoud, geen kunstmatig verkleinde vensters): alle velden in elke sectie
      volledig zichtbaar en invulbaar, scrollen naar onder toont de laatste regel en de voettekst correct, en
      150 muiswiel-stappen ver voorbij het einde laten de achterliggende pagina nog steeds ongemoeid.

29. **Dialog-designsysteem toegepast op alle overige dialogen** (vervolg op stap 28: "Groep bewerken" was de
    eerste, hier volgen de rest). `CustomerEditDialog`, `PlaceDateEditDialog`, `SubjectEditDialog`,
    `ServicesEditDialog`, `ExtraLinesEditDialog`, `TermsEditDialog`, `PrintSettingsDialog`,
    `CatalogManagementDialog`, `QuoteLibraryDialog` en `QuoteCheckDialog` gebruiken nu allemaal dezelfde
    `.d-*`-klassen uit `wwwroot/css/app.css`: header met icoon/titel/ondertitel/sluitknop, secties met
    icoon-badge, een 12-koloms grid voor velden (nieuwe span-klassen `s8`/`s9` toegevoegd naast de bestaande),
    en een vaste voettekst. Per dialoog, wat eigen bleef aan het onderwerp zelf (niet aan de opmaak):
    - `ServicesEditDialog`/`ExtraLinesEditDialog`: elke dienst/extra regel is nu een eigen sectie met
      regelnummer en een verwijder-icoonknop in de kop, in plaats van een compacte rij.
    - `CatalogManagementDialog`: de bestaande geneste `<details>` (Groepen/Merken en meubels/Klantenbestand,
      en daarbinnen "Geavanceerd") hergebruiken gewoon de generieke `.d-dialog details`-stijl.
    - `QuoteLibraryDialog`: de offertelijst zelf (zoekveld, rijen, back-up-knoppen) bleef inhoudelijk
      ongewijzigd, enkel in de nieuwe schaal; **bijkomende correctie hierbij gevonden**: de "Back-up
      inlezen"-knop toonde de natieve bestandskiezer gewoon zichtbaar naast de eigen knoptekst, in plaats
      van volledig verborgen. Oorzaak: `<InputFile>` is een Blazor-frameworkcomponent, geen platte HTML in
      dit bestand zelf, dus CSS-isolatie bereikt zijn `<input type="file">` niet zonder `::deep`. Opgelost
      met `.file-button ::deep input[type="file"]`.
    - `PrintSettingsDialog`: de sectie-eigen "Standaard"-herstelknoppen (Tekstvlak/Verschuiving) staan nu
      rechts in de sectiekop; "Alles terug naar standaard" staat linksonder in de voettekst, als
      `d-danger-action` (rood), naast Sluiten rechts.
    Geen enkele bestaande functionaliteit, databinding, validatie of berekening is gewijzigd - enkel de opmaak.
    Getest via headless Edge: alle acht overige dialogen geopend en gecontroleerd (titel, `.d-dialog`-klasse,
    voettekst, sluitknop aanwezig, geen console-fouten), schermafbeeldingen van elk nagekeken, en de
    scroll-fix (stap 28) herbevestigd op de Diensten-dialoog met 10 toegevoegde regels (voettekst blijft
    zichtbaar, lijst scrolt volledig) - **97 tests**, `dotnet build` 0/0.
    - **Correctie: een gesloten dialoog bleef zichtbaar staan** (op vraag van Diego, met screenshot: na
      Annuleren bleef tekst van de dialoog nog zichtbaar achter de offerte). Oorzaak: `.d-dialog { display:
      flex; ... }` (stap 28) stond onvoorwaardelijk op de klasse, en auteur-CSS wint altijd van de
      ingebouwde browserstijl die een niet-open `<dialog>` verbergt (`dialog:not([open]) { display: none }`)
      - ongeacht specificiteit, want de bron (auteur vs. user-agent) weegt in de CSS-cascade zwaarder door dan
      specificiteit. Opgelost door de `display: flex`-regel enkel nog te laten gelden op `.d-dialog[open]`.
      Getest via headless Edge: een echte klik (niet via JS) op "Annuleren" laat geen enkele `<dialog>` meer
      zichtbaar of met hoogte > 0 achter.
30. **Prijsberekening per regel omgedraaid: kostprijs + marge → verkoopprijs, korting zichtbaar op de offerte**
    (op vraag van Diego). Vroeger typte je rechtstreeks de verkoopprijs in, en btw/marge waren louter
    informatieve getallen die er *achteraf* uit berekend werden (nooit zichtbaar op de offerte, ook niet
    verwerkt in het totaal). Dat is nu omgekeerd:
    - Het veld `UnitPrice` (zelfde naam gebleven, voor compatibiliteit met al opgeslagen offertes) betekent nu
      **kostprijs per stuk**, in de dialoog hernoemd naar "Kostprijs per stuk (€)".
    - **Marge** (ongewijzigd invoerveld, in "Interne gegevens") telt nu mee op bij de kostprijs tot de
      **verkoopprijs excl. btw** (`QuoteCalculations.SalePriceExclVat`) - dit ís de prijs die (na korting) op
      de offerte/pdf komt.
    - **Korting** wordt toegepast op die verkoopprijs (niet meer rechtstreeks op de kostprijs) en is nu **zichtbaar
      op de offerte zelf**: de oorspronkelijke prijs doorgestreept, met de nieuwe (kortings)prijs ernaast -
      zowel op scherm als in de afdruk/pdf (geen `@media print`-uitzondering nodig, want dit hoort net wél
      zichtbaar te zijn voor de klant).
    - **Btw** (ongewijzigd invoerveld) wordt nu berekend over de prijs **na** korting, tot een **verkoopprijs
      incl. btw** (`QuoteCalculations.PriceInclVat`) - deze blijft, net als het btw-percentage/de marge zelf,
      **enkel zichtbaar voor de gebruiker** in de dialoog ("Interne gegevens"), nooit op de offerte of in de pdf.
    - De oude `QuoteCalculations.CostPrice` (die de kostprijs *achteraf* uit de verkoopprijs berekende) is
      vervangen door `SalePriceExclVat` (de omgekeerde richting) en een nieuwe `HasDiscount`-helper.
    - `ComputeTotals`/`LineTotal` blijven ongewijzigd van buitenaf (ze gebruiken nog steeds
      `DiscountedUnitPrice`), maar die rekent nu met de nieuwe keten (kostprijs → marge → korting) in plaats
      van rechtstreeks met `UnitPrice`; zonder marge ingevuld (het gebruikelijke geval tot nu toe) verandert er
      voor bestaande offertes niets aan het totaal.
    Getest: unit tests in `QuoteCalculationsTests.cs` herschreven/uitgebreid voor de nieuwe keten (99 tests,
    was 97) en via headless Edge: een regel met kostprijs € 100, marge 25% (→ € 125), korting 10% (→ € 112,5)
    en btw 21% ingevuld - de dialoog toont correct "Verkoopprijs excl. btw: € 125 → € 113", "→ incl. btw:
    € 136" en "→ verkoopprijs excl. btw: € 125"; de offerte zelf toont enkel "€ 125" doorgestreept naast
    "€ 112,5", zonder enig spoor van btw/marge. `dotnet build` 0/0.
    - **Aanvulling (op vraag van Diego): het kortingsbedrag zelf ook tonen, en de berekening in de dialoog
      stap voor stap leesbaar maken.** Op de offerte stond enkel de doorgestreepte oude prijs naast de nieuwe
      prijs, zonder te tonen hóeveel korting dat was; in de dialoog stonden enkel losse pijl-hints ("→ incl.
      btw: ..."), niet de volledige keten. Opgelost:
      - Nieuwe `QuoteCalculations`-helpers: `MarginAmount`, `DiscountAmount`, `VatAmount` (de bedragen achter
        elke stap, puur rekenkundig), en `DiscountLabel`/`MarginLabel` (leesbare tekst zoals "-10%" of
        "€ 15", via een meegegeven `formatMoney`-functie zodat de valutanotatie bij elk onderdeel blijft).
      - **Offerte**: naast de doorgestreepte oude prijs staat nu ook de korting zelf (bv. "-10%" of "-€ 15",
        in de accentkleur), zowel in de eenheids- als de totaal-kolom (bij een vast kortingsbedrag toont de
        totaal-kolom het bedrag × aantal, een percentage blijft gelijk).
      - **Dialoog**: de twee losse hints in "Prijs en korting" zijn vervangen door een volledig uitgeschreven
        berekenblok (nieuwe gedeelde `.d-calc`/`.d-calc-row`-klassen in `app.css`): Kostprijs per stuk →
        + Marge (%) → Verkoopprijs excl. btw → - Korting (%) → **Prijs per stuk (na korting)**, en bij
        aantal > 1 ook **Totaal voor deze regel (× n)**. "Interne gegevens" kreeg een gelijkaardig blokje:
        Prijs excl. btw (na korting) → + Btw (%) → **Incl. btw**.
      Getest: nieuwe unit tests voor `DiscountAmount`/`VatAmount`/`DiscountLabel`/`MarginLabel` (108 tests,
      was 99) en via headless Edge met 3 stuks, kostprijs € 100, marge 25%, korting 10%, btw 21%: de dialoog
      toont de volledige keten (€ 100 → + € 25 → € 125 → - € 13 → € 113 → totaal € 338 → + btw € 24 → € 136
      incl. btw), en de offerte toont zowel bij de eenheidsprijs als het totaal "€ 125"/"€ 375" doorgestreept,
      "-10%" ernaast, en de nieuwe prijs. `dotnet build` 0/0.

31. **Stockdatabank: eigen scherm voor merken/meubels, met categorie/standaardprijs/-afmetingen, automatisch
    ingevuld bij het kiezen van een meubel op een offerte** (op vraag van Diego). De bestaande "merken en
    meubels"-lijst (enkel namen, als suggestie bij "Meubel") is uitgebreid tot een echte stockdatabank:
    - **Model**: nieuwe `Models/CatalogItem.cs` (`Name`, optionele `Category`, `Price`, `Dim[3]`/`DimUnit`,
      hergebruik van de bestaande `DimUnit`-enum). `CatalogStore.BrandCatalog` is omgezet van
      `Dictionary<string, List<string>>` naar `Dictionary<string, List<CatalogItem>>`.
    - **`CatalogStore`**: nieuwe `RenameBrandAsync` (merk hernoemen, met behoud van zijn meubels) en
      `UpdateBrandItemAsync` (naam/categorie/prijs/afmetingen van een meubel in één keer bijwerken); beide
      falen stil bij een naam die al bestaat (net als de bestaande add-methodes). `ItemsFor` geeft nu
      `CatalogItem`s terug i.p.v. losse namen. ~~`LearnFromQuoteAsync` (bijleren vanaf de offerte)~~ — **verwijderd**,
      zie §4 (hogerop) en §7: botste met het volgende punt.
    - **Terugwaartse compatibiliteit**: zowel de browseropslag (`localStorage`) als een oude back-up (.json)
      kunnen nog in het vroegere formaat (enkel namen) staan. Nieuwe `CatalogStore.ConvertLegacyBrandCatalog`
      zet dat om; `EnsureLoadedAsync` en `QuoteLibraryDialog`'s back-up-inlezen proberen eerst het nieuwe
      formaat en vallen bij een `JsonException` terug op het oude, zodat niets verloren gaat.
    - **Eigen volledig scherm** (`Pages/StockDatabasePage.razor`, route `/stockdatabank`) in plaats van een
      uitbreiding van de bestaande "Lijsten beheren"-dialoog (te krap voor deze hoeveelheid velden): lijst van
      merken (elk uitklapbaar), per merk een tabel van zijn meubels (naam/categorie/prijs/afmetingen) met
      bewerken/verwijderen, een rij om een nieuw meubel toe te voegen, een merk hernoemen/verwijderen, een
      nieuw merk toevoegen, en de bestaande "Standaardlijst herstellen…"-knop (dubbele bevestiging, HERSTEL
      typen). Gebruikt dezelfde kleuren/vormtaal als het `.d-*`-ontwerpsysteem (app.css), maar als eigen
      scherm, niet als `<dialog>` — basisopmaak voor invoervelden/`<details>` is daarom in een eigen
      `StockDatabasePage.razor.css` herhaald (app.css beperkt die bewust tot `.d-dialog ...`). De oude
      "Merken en meubels"-sectie in `CatalogManagementDialog` is vervangen door een korte samenvatting
      (aantal merken/meubels) met een knop naar dit nieuwe scherm.
    - **Automatisch invullen op de offerte**: in `GroupEditDialog`'s "Meubel / omschrijving"-veld wordt bij
      elke wijziging gezocht naar een meubel van dat merk met exact die naam in de stockdatabank; vindt hij
      er een met een prijs of afmeting ingevuld, dan overschrijft dat meteen `UnitPrice`/`Dim`/`DimUnit` van
      de regel (blijft daarna gewoon verder aanpasbaar), met een hint eronder ("Prijs/afmetingen uit de
      stockdatabank overgenomen - blijft hieronder aanpasbaar.").
    Getest: `CatalogStoreTests.cs` volledig herschreven/uitgebreid voor het nieuwe model (rename/update/
    migratie van oud formaat) — **115 tests**, was 108. Via headless Edge: een meubel met prijs/afmetingen
    toegevoegd op `/stockdatabank`, en nadien op een offerteregel het merk/meubel gekozen — `UnitPrice` en
    de drie afmetingen vulden automatisch in. `dotnet build` 0/0.
    - **Correctie: het scherm was niet vindbaar** (op vraag van Diego: enkel bereikbaar via werkbalk →
      "Meer opties" → "Lijsten beheren" → een korte samenvatting met knop, dus twee stappen diep). Eerst
      verplaatst naar een rechtstreekse "Stockdatabank"-knop in "Meer opties", naast "Lijsten beheren" — bleek
      op vraag van Diego nog steeds niet duidelijk genoeg (zat nog achter een dropdown). Uiteindelijk een
      eigen, altijd zichtbare knop geworden **rechtstreeks in de werkbalk** (naast "PDF", vóór "Meer opties"),
      zodat ze in één klik te bereiken is zonder enig menu te openen (`QuoteEditor.razor`).
      Getest via headless Edge: screenshot van de werkbalk toont de knop rechtstreeks naast Opslaan/Openen/
      Afdrukken/PDF, klik navigeert naar `/stockdatabank`. `dotnet build` 0/0, 115 tests ongewijzigd.

32. **"Variant"-knop in "Groep bewerken" duidelijker gemaakt** (op vraag van Diego). Het selectievakje om een
    regel als variant te markeren (telt niet mee in het totaal, komt wel gemarkeerd op de offerte) stond als
    een plain, klein vinkje+tekst tussen de icoonknoppen (↑/↓/verwijderen) en viel daar nauwelijks tussen op.
    `.variant-check` (`GroupEditDialog.razor.css`) is nu een echte knop (rand, achtergrond, hoogte gelijk aan
    de icoonknoppen ernaast) die duidelijk oplicht in de accentkleur zodra hij aangevinkt is
    (`.variant-check:has(input:checked)`). Enkel opmaak, geen gedrag gewijzigd. Getest via headless Edge
    (screenshot uit/aan-stand). `dotnet build` 0/0, 115 tests ongewijzigd.

33. **Standaardinstellingen bij een nieuwe offerte: voorgedrukt papier, achterzijde niet tonen - en nu
    écht bewaard als voorkeur, niet enkel als ingebakken standaardwaarde** (op vraag van Diego: stond
    default op blanco papier mét achterzijde/voorwaarden, moest omgekeerd; en moest niet bij elke herstart
    van de app terug aangepast moeten worden). Eerst enkel de ingebakken standaardwaarden in
    `QuoteEditor.razor` omgewisseld; op vraag van Diego verder afgewerkt zodat de **gekozen** afdrukmodus/
    achterzijde-stand ook echt bewaard blijft:
    - `PrintSettingsData` (al gebruikt voor marges/kalibratie, in `localStorage` onder `aldente.print`) kreeg
      twee nieuwe velden: `Mode` (default `Preprinted`) en `ShowBack` (default `false`).
    - `QuoteEditor.razor` leest deze nu in bij het opstarten (na `SettingsStore.EnsureLoadedAsync()`) i.p.v.
      vaste velddefaults te gebruiken, en bewaart elke wijziging via de bestaande toolbar-schakelaars meteen
      terug (`@bind:after="SaveModePreference"` / `SaveShowBackPreference`, die `SettingsStore.Current` bijwerken
      en opslaan) - dezelfde aanpak als de andere afdrukinstellingen, geen nieuwe opslagsleutel nodig.
    - Dit is **dezelfde `localStorage`** als al het andere dat lokaal per toestel bewaard wordt (concept,
      stockdatabank, klantenbestand, "Mijn offertes"): blijft dus ook los van `dotnet run`/een herstart van de
      dev-server bestaan (zolang je steeds dezelfde poort gebruikt - `localStorage` is gebonden aan de
      oorsprong `host:poort`; de launch-instellingen van dit project gebruiken altijd poort 5083, dus dat is
      in de praktijk geen probleem). In de uiteindelijke, gedownloade/geïnstalleerde app (vaste oorsprong,
      geen wisselende dev-poort) werkt dit net zo vanzelfsprekend door.
    Getest via headless Edge: standaardwaarden bij een lege `localStorage` geverifieerd (Preprinted/niet
    tonen), beide schakelaars omgezet, `aldente.print` nagekeken (`Mode:0` = Blank, `ShowBack:true` erin),
    pagina herladen - de omgezette keuze stond er na herladen nog steeds. `dotnet build` 0/0, 115 tests
    ongewijzigd.

34. ~~**Stockdatabank omgevormd tot een echte drill-down: merken → categorieën → meubels → eigenschappen**~~ —
    **vervallen sinds punt 50** (2026-12-18): de categorie-laag is er op vraag van Diego terug uit; de
    stockdatabank is weer plat merk → meubel. Oorspronkelijke beschrijving, voor de geschiedenis:
    (op vraag van Diego: "de db is een lijst van de merken alfabetisch - een merk aanklikken opent de
    categorieën die je zelf kan toevoegen - als je op een categorie drukt dan openen de opgeslagen items
    alfabetisch, erop klikken opent hun eigenschappen in een dropdown"). Categorieën waren voordien enkel een
    los tekstveld per meubel; nu een eigen, zelf beheerde lijst per merk:
    - **`CatalogStore`**: nieuw `CategoriesByBrand` (`Dictionary<string, List<string>>`, los van het bestaande
      vrije-tekst `CatalogItem.Category`-veld per meubel), met `CategoriesFor`/`AddCategoryAsync` (ontdubbelt
      zonder hoofdlettergevoeligheid)/`RemoveCategoryAsync` (verwijdert enkel uit de lijst, meubels met die
      categorie blijven bestaan en vallen terug in "Geen categorie")/`RenameCategoryAsync` (hernoemt ook het
      `Category`-veld van elk meubel dat erbij hoorde; faalt stil bij een naam die al bestaat).
      `RenameBrandAsync`/`RemoveBrandAsync`/`ResetBrandCatalogAsync`/`AddBrandAsync` werken de categorielijst
      van dat merk mee bij; `UpdateBrandItemAsync` registreert een nieuwe categorie automatisch als hij nog
      niet bestond (bv. bij het inlezen van een oude back-up).
    - **Opslag**: `localStorage`-sleutel `aldente.brands` bevat nu `{"Brands": {...}, "Categories": {...}}`
      i.p.v. enkel de merken-dictionary. `LoadBrandsAsync` herkent het nieuwe formaat aan de `"Brands"`-sleutel
      en valt anders terug op het vorige (enkel merken, categorieën per merk afgeleid uit de bestaande
      `Category`-velden) en daarna op het oudste, voor-stockdatabank-formaat (enkel namen) - dezelfde
      terugwaarts-compatibele opbouw als voorheen, nu drie niveaus diep.
    - **`Pages/StockDatabasePage.razor`**: volledig herschreven van een platte tabel naar geneste,
      standaard **toegeklapte** `<details>`: merken alfabetisch, uitklappen toont zijn categorieën
      (alfabetisch, plus een rij om er zelf een toe te voegen) en een vaste "Geen categorie"-sectie voor
      meubels zonder categorie; een categorie uitklappen toont zijn meubels (alfabetisch, plus een rij om
      een nieuw meubel toe te voegen - **zonder** categorieveld, want die is al duidelijk uit de context);
      een meubel uitklappen toont zijn eigenschappen (naam, categorie als keuzelijst, prijs, afmetingen,
      eenheid) rechtstreeks bewerkbaar met Opslaan/Verwijderen-knoppen. Merk en categorie zijn allebei
      hernoembaar/verwijderbaar via dezelfde iconen-rij (`.row-actions`, hergebruikt op beide niveaus).
      `StockDatabasePage.razor.css` volledig herzien voor de geneste structuur.
    Getest: 10 nieuwe tests in `CatalogStoreTests.cs` voor de categorie-CRUD en het nieuwe opslagformaat/
    migratiepad - **125 tests**, was 115. Via headless Edge op de echte drill-down: merken alfabetisch en
    toegeklapt; een merk uitklappen toont "Geen categorie" als enige sectie bij een merk zonder eigen
    categorieën; een categorie toevoegen ("Tafels") verschijnt alfabetisch vóór "Geen categorie"; die
    categorie uitklappen toont een toevoeg-rij zonder categorieveld; een meubel toevoegen verschijnt met
    prijs in zijn samenvatting; uitklappen toont alle velden bewerkbaar plus Opslaan/Verwijderen; categorie
    heeft werkende hernoem-/verwijderknoppen. `dotnet build` 0/0.

35. **Bij verwijderen altijd bevestiging vragen** (op vraag van Diego). Controle van alle verwijder-knoppen in
    de app wees uit dat enkel het verwijderen van een klant uit het klantenbestand geen bevestiging vroeg
    (overal elders - merk/categorie/meubel in de stockdatabank, groep met regels, groep uit de groepenlijst,
    opgeslagen offerte - gebeurde dat al). `RemoveClient` in zowel `CustomerEditDialog.razor` als
    `CatalogManagementDialog.razor` (het klantenbestand staat op beide plekken) vraagt nu eerst
    `Ben je zeker dat je "{naam}" uit het klantenbestand wilt verwijderen?` via dezelfde `Confirm`-aanpak
    (`JS.InvokeAsync<bool>("confirm", ...)`) als de andere verwijder-acties.
    **Bewuste afbakening** (op vraag van Diego, na een scope-vraag): dit geldt voor **definitieve** verwijdering
    uit een lijst/bestand, niet voor het weghalen van een losse regel binnen een dialoog vóór opslaan (bv. een
    regel in "Groep bewerken", een dienst, een extra regel) - daar kan je de dialoog nog sluiten zonder op te
    slaan, dus die blijven bewust zonder bevestiging.
    Getest via headless Edge: klant opgeslagen, verwijderknop geklikt → bevestigingsvenster met de juiste naam
    verschijnt; geannuleerd → klant blijft in de lijst; opnieuw verwijderd en bevestigd → klant verdwijnt.
    `dotnet build` 0/0, 125 tests ongewijzigd.

36. **Klantenbestand als eigen, volledig scherm** (op vraag van Diego: "kan je de klantenlijst ook doen zoals
    de stock db, een apart scherm met alle klanten alfabetisch en dan dropdown als je klikt met klant
    details"). Zelfde opzet als de stockdatabank, maar één niveau diep (geen categorieën nodig):
    - Nieuw `Pages/ClientsPage.razor` (route `/klanten`) + `ClientsPage.razor.css`: klanten alfabetisch, elk
      een `<details>` (toegeklapt, met de stad als voorvertoning in de samenvatting); aanklikken plooit de
      volledige gegevens open (naam/straat/postcode/stad/telefoon/e-mail), rechtstreeks bewerkbaar met
      Opslaan/Verwijderen (met bevestiging, zie punt 35), en een rij bovenaan om een nieuwe klant toe te
      voegen. CSS-isolatie is per component, dus de basisopmaak van `StockDatabasePage.razor.css` is hier
      herhaald (zelfde klassenamen `.stock-page`/`.stock-item`/...) i.p.v. overgeërfd.
    - **`ClientStore`**: nieuwe `AddClientAsync` (nieuwe klant, faalt stil bij lege naam of een naam die al
      bestaat - zelfde patroon als `CatalogStore.AddBrandItemAsync`) en `UpdateClientAsync` (zoekt op `Id`
      i.p.v. op naam zoals het bestaande `SaveFieldsAsync`, zodat een klant ook hernoemd kan worden zonder
      per ongeluk een tweede klant aan te maken).
    - **Opgeruimd**: de klantenbestand-sectie in `CatalogManagementDialog` ("Lijsten beheren") is, net als
      voorheen bij de stockdatabank, vervangen door een korte samenvatting met een knop naar dit nieuwe scherm.
      In `CustomerEditDialog` (de klantdialoog op de offerte zelf) blijft "Bestaande klant kiezen" en "Bewaar
      als klant" (★) ongewijzigd - dat is de eigenlijke *gebruik*-flow voor een offerte; enkel de aparte
      "Klantenbestand beheren"-lijst daaronder (die enkel kon verwijderen) is vervangen door dezelfde
      samenvatting+knop.
    - **Toolbar**: een rechtstreekse "Klanten"-knop naast "Stockdatabank" (zelfde discoverability-les als punt
      31: een belangrijk scherm hoort rechtstreeks in de werkbalk, niet achter een dropdown).
    Getest: 6 nieuwe tests in `ClientStoreTests.cs` voor `AddClientAsync`/`UpdateClientAsync` (toevoegen,
    lege/dubbele naam genegeerd, bijwerken, hernoemen zonder verdubbeling, onbestaand id genegeerd) -
    **131 tests**, was 125. Via headless Edge: twee klanten toegevoegd, alfabetisch gesorteerd; een klant
    uitgeklapt toont alle velden vooringevuld; stad aangepast en Opslaan bijgewerkt de samenvatting; Verwijderen
    vraagt bevestiging (geannuleerd → blijft, bevestigd → weg); "Klanten"-knop in de werkbalk navigeert naar
    `/klanten`. `dotnet build` 0/0.

37. **"Merkloos"-vinkje per regel** (op vraag van Diego: niet elk object heeft een merk, bv. zelf gemaakt/
    onbekend - het merk mag dan niet verplicht zijn bij de controle vóór afdrukken/PDF). `QuoteLine.IsBrandless`
    (nieuw veld): een checkbox naast het "Merk"-veld in `GroupEditDialog` ("Merkloos"), die dat veld voor die
    regel uitschakelt; `QuoteValidation.Validate` slaat de "merk ontbreekt"-melding over voor zo'n regel.
    1 nieuwe unit test (`Validate_merkloze_regel_meldt_geen_ontbrekend_merk`) - **132 tests**, was 131.
    `dotnet build` 0/0. Getest via headless Edge: vinkje aanvinken schakelt het Merk-veld meteen uit.

38. **PDF-knop weggehaald: enkel nog "Afdrukken"** (op vraag van Diego: Afdrukken en "als PDF opslaan" komen op
    hetzelfde neer, want de browser's eigen afdrukvenster laat je bij "Afdrukken" al kiezen tussen een echte
    printer en "Opslaan als PDF"). De aparte "PDF"-knop, `ExportPdf()`, de verborgen altijd-volledige
    "export-stage"-weergave (`<QuotePreview Mode="PrintMode.Blank" ShowBack="true" />`) en de bijhorende
    `printInterop.printExport`/`exporting-pdf`-CSS zijn verwijderd; "Afdrukken" drukt nu gewoon de zichtbare
    weergave af (met de huidige papiersoort/achterzijde-keuze), net als een gewone afdruk voorheen al deed.
    `dotnet build` 0/0, 132 tests ongewijzigd. Getest via headless Edge: werkbalk toont enkel nog "Afdrukken".

39. **Wat er afgedrukt wordt volgt nu de papiersoort, niet een eigen schakelaar - én geen blanco pagina's meer**
    (op vraag van Diego, na het testen van punt 38 hierboven: "als ik aanduid blanco papier dan moet het logo +
    voorwaarden altijd afgedrukt worden ongeacht de achterzijde-schakelaar; bij voorgedrukt papier wil ik enkel
    de offertetekst, zonder logo/voorwaarden/voettekst" - plus: "als ik druk op afdrukken dan staan er vaak
    blanco pagina's tussen, dit mag niet").
    - **Papiersoort bepaalt het afdrukken, niet een losse schakelaar**: `QuotePreview` kreeg een private,
      berekende `PrintsBack => Mode == PrintMode.Blank`: blanco papier drukt logo/voettekst/achterzijde nu altijd
      af (er staat nog niets voorgedrukt op dat papier), voorgedrukt papier drukt ze nooit af (dat staat al op
      het papier zelf) en genereert daardoor ook geen enkele achterzijde-pagina meer.
    - **De bestaande "Achterzijde"-schakelaar in de werkbalk blijft bestaan, maar is nu zuiver cosmetisch**
      (op vraag van Diego, die hem puur gebruikt om de achterzijde op het scherm te verbergen/tonen tijdens het
      bewerken, zonder dat het iets aan het afdrukken mag veranderen): `QuotePreview.ShowBackOnScreen` (nieuwe
      `[Parameter]`, default `true`) bepaalt enkel of de achterzijde **op het scherm** zichtbaar is, onafhankelijk
      van `PrintsBack`. Technisch: de achterzijde-`<section>` wordt nog steeds gewoon gerenderd zodra `PrintsBack`
      waar is, maar krijgt een CSS-klasse `screen-only-hidden` als `ShowBackOnScreen` uit staat; een nieuwe regel
      `@media screen { .sheet.backside.screen-only-hidden { display: none; } }` verbergt ze dan enkel op het
      scherm (nooit bij `@media print`). `QuoteEditor` noemt de schakelaar voortaan "Achterzijde tonen (scherm)",
      met een tooltip die expliciet zegt dat ze niets aan het afdrukken verandert; bewaard in `aldente.print` als
      `ShowBackOnScreen` (zelfde patroon als de papiersoort zelf).
    - **Twee onafhankelijke oorzaken van blanco pagina's gevonden en opgelost** (enkel zichtbaar via een écht
      gegenereerde PDF, niet via CSS-media-emulatie - zie `Aldente.Web/FE/wwwroot/js/printInterop.js` voor hoe er
      afgedrukt wordt):
      1. Elk blad (`.sheet`) kreeg `break-after: page;`, ook het allerlaatste blad van het hele document - een
         gekende eigenaardigheid van Chromium's afdruk-/PDF-motor is dat een geforceerde pagina-afbreking ná het
         allerlaatste element nog een extra, volledig lege pagina toevoegt. **Opgelost** door de strategie om te
         draaien: `break-before: page;` op elk blad, behalve het allereerste blad van het hele document (nieuwe
         `first-sheet`-klasse, toegekend via een `@for`-lus i.p.v. `@foreach` zodat de index gekend is) - zo
         bestaat er nooit een afbreking ná het laatste blad.
      2. De écht hardnekkige oorzaak: `.preview-pane` (de scrollbare omkadering rond de A4-weergave, in
         `QuoteEditor.razor.css`) heeft op het scherm `padding: 16px 0`; de afdruk-regel in `wwwroot/css/app.css`
         zette die terug naar `padding: 0`, maar zonder `!important` - en verloor zo de specificiteit-wedstrijd
         van Blazor's CSS-isolatie: die voegt aan élke regel in een `.razor.css`-bestand een scope-attribuut toe
         (bv. `.preview-pane[b-xxxxx]`), wat de selector specifieker maakt dan de gewone klasse-selector in
         `app.css`. Daardoor bleef er bij het afdrukken/als PDF bewaren altijd 16px (≈ 4,2mm) padding-boven en
         -onder over, waardoor de inhoud net genoeg verschoof om het eerste/laatste blad (exact 297mm,
         A4-hoogte) over de paginagrens te duwen - vandaar telkens een bijna lege vervolgpagina na het eerste
         blad, en nog een helemaal op het einde (bij **zowel** blanco als voorgedrukt papier, want dit raakt elk
         blad, niet enkel de achterzijde). **Opgelost** met `!important` op `padding`/`overflow` in die
         afdruk-regel (naast `display`, dat al `!important` had).
    - **Geverifieerd met een écht gegenereerde PDF** (headless Chrome via het Chrome DevTools Protocol,
      `Page.printToPDF` - headless Edge gaf hier "Printing is not available", vermoedelijk bedrijfsbeleid; enkel
      Chrome werkte): zowel blanco als voorgedrukt papier geven nu exact het juiste aantal pagina's (6 resp. 3)
      zonder enkele lege pagina - gecontroleerd via de werkelijke inhoudslengte van elke pagina in de PDF.
    `dotnet build` 0/0, 132 tests ongewijzigd (zuiver UI/opmaak/CSS, geen nieuwe berekeningen).

40. **"In afwachting"-vinkje per regel** (op vraag van Diego: de prijs is soms nog niet gekend, bv. nog op te
    vragen bij de leverancier - zoals eerder al bij "Merkloos" mag de prijs dan niet verplicht zijn). Zelfde
    patroon als `IsBrandless`: `QuoteLine.IsPricePending` (nieuw veld) schakelt het Kostprijs-veld in
    `GroupEditDialog` uit via een "In afwachting"-vinkje; `QuoteValidation.Validate` slaat de "prijs
    ontbreekt"-melding over voor zo'n regel. Extra: de offerte toont nu automatisch "in afwachting" onder de
    prijs voor zo'n regel (via een nieuwe `QuotePreview.PriceNoteText`-helper: toont de ingevulde "Tekst onder
    de prijs" als die er is, anders "in afwachting" als het vinkje aan staat, anders niets) - vroeger moest
    Diego die tekst zelf intypen in het vrije "Tekst onder de prijs"-veld.
    1 nieuwe unit test (`Validate_regel_met_prijs_in_afwachting_meldt_geen_ontbrekende_prijs`) - **133 tests**,
    was 132. `dotnet build` 0/0. Getest via headless Edge op de voorbeeldofferte: vinkje aanvinken schakelt het
    Kostprijs-veld uit, en na opslaan verschijnt "in afwachting" meteen op de A4-weergave.

41. **Laatste regels vielen soms op een volgende pagina bij het afdrukken, terwijl alles op het scherm netjes
    op één blad leek te passen** (gemeld door Diego met twee foto's: scherm toont alles op blad 1, de afdruk
    zet de laatste 2 items op blad 2). **Oorzaak**: het eigen lettertype Jost (`@font-face`, `font-display:
    swap` in `app.css`) laadt asynchroon; de allereerste paginering (`quotePreviewInterop.measure`, vlak na
    het openen van een offerte) mat soms vóór Jost klaar was, dus met het iets kleinere vervanglettertype - te
    weinig hoogte per blok, waardoor er een blok te veel op het eerste blad werd ingedeeld. Bevestigd via CDP
    (`document.fonts.status`): op het moment van de eerste paginering stond dat nog op `"loading"`. Eens
    ingedeeld wordt nooit automatisch herpagineerd (enkel een latere bewerking triggert dat), dus bleef de
    verkeerde indeling staan. Op het scherm viel dat niet op, want `.sheet` heeft `overflow: hidden`: het
    teveel werd gewoon onzichtbaar afgesneden - exact hetzelfde mechanisme als bij de blanco-pagina's uit punt
    39 hierboven (Chromium knipt bij het afdrukken niet af zoals het scherm, maar zet het teveel op een extra
    pagina). **Opgelost**: `quotePreviewInterop.measure` wacht nu eerst op `await document.fonts.ready` vóór
    het meten, zodat zelfs de allereerste paginering altijd met het echte lettertype gebeurt.
    Geen C#-wijzigingen, dus `dotnet build` 0/0, 133 tests ongewijzigd. Bevestigd via CDP: vóór de fix stond
    `document.fonts.status` nog op `"loading"` op het moment dat de eerste paginering al had plaatsgevonden; na
    de fix is dat altijd `"loaded"`.

42. **Merk-dropdown bij een offerteregel werkte niet** (gemeld door Diego: typen filterde niet op de reeds
    ingevoerde merken uit de stockdatabank). **Oorzaak**: het Merk-veld in `GroupEditDialog` verwees naar
    `list="merken-catalogus-dlg"`, maar die `<datalist>` bestond gewoon niet in de opmaak - een kopieerfout
    (enkel de groepsnaam had wel zijn datalist). **Opgelost**: de ontbrekende `<datalist id="merken-catalogus-
    dlg">` toegevoegd, gevuld met `Catalog.BrandCatalog.Keys` (dezelfde merken als de stockdatabank), eenmalig
    buiten de regel-lus (niet per regel, anders zouden er dubbele id's ontstaan bij meerdere regels).
    `dotnet build` 0/0, 133 tests ongewijzigd. Getest via headless Edge: de datalist bevat nu de 5 merken uit
    de voorbeeld-stockdatabank.

43. **E-mail nu ook zichtbaar op de offerte, onder het adres** (gevraagd door Diego). Het klantadresblok op de
    A4-weergave toonde naam/straat/postcode-gemeente/telefoon, maar nooit het e-mailadres (dat stond al wel in
    `Quote.Email` en in de klant-bewerkdialoog, enkel nooit afgedrukt). `QuotePreview` toont nu ook een regel
    met `Quote.Email` (als dat ingevuld is), net onder "Tel: ...". `dotnet build` 0/0, 133 tests ongewijzigd.
    Getest via headless Edge: e-mailadres ingevuld en bewaard, verschijnt meteen op de A4-weergave.

44. **Klant uit een opgeslagen offerte komt nu automatisch in het klantenbestand terecht** (gemeld door Diego:
    "offertes die opgeslagen zijn hun klanten moeten direct in het klantenbestand ook komen"). **Oorzaak**:
    `ClientStore.SaveFromQuoteAsync` bestond al (bewaart de klant van een offerte, of werkt een bestaande klant
    met dezelfde naam bij i.p.v. te verdubbelen), maar werd nergens aangeroepen - `QuoteEditor.SaveQuote()` sloeg
    enkel de offerte zelf op, niet de klant. **Opgelost**: `SaveQuote()` roept nu ook `Clients.SaveFromQuoteAsync
    (_quote)` aan. `dotnet build` 0/0, 133 tests ongewijzigd. Getest via headless Edge: `aldente.clients` in
    localStorage was leeg, na "Opslaan" stond de klant van de offerte er meteen in.

45. **Afdrukschaal bevestigd in orde** (op vraag van Diego, na eerdere twijfel of het afdrukken wel 1:1-schaal
    gebeurde): Diego bevestigt dat dit in orde is op een echte afdruk - geen actie nodig, open punt gesloten.

46. ~~**Categorie toevoegen vanuit een bestaand meubel zonder categorie**~~ — **vervallen**: zie punt 50
    hieronder (de hele categorie-laag is er intussen terug uit).

47. **Incl./excl. btw-checkbox naast "Afdrukken"** (§6-18, uitgewerkt op 2026-12-17): checkbox in de werkbalk die
    de hele offerte (scherm én afdruk/PDF) omschakelt tussen excl. en incl. btw. Voorkeur bewaard in
    `aldente.print`, net als de afdrukmodus. Rekent met het btw-percentage **per offerteregel** (het bestaande
    "Btw"-veld, tot dan enkel intern gebruikt) - diensten/extra regels hebben geen eigen percentage en vallen
    terug op een vast percentage van 21% (`QuoteCalculations.VatRate`). Op vraag van Diego (2026-12-17): zodra
    de checkbox aanstaat, blokkeert "Afdrukken" met de bekende "nog niet alles is ingevuld"-dialoog als een
    regel met een prijs geen btw-percentage heeft (`QuoteValidation.Validate`, `requireVat`), net als bij een
    ontbrekend merk of prijs. 10 tests. Getest via headless Edge: printen wordt correct geblokkeerd met "btw
    ontbreekt" per regel zonder percentage, en totalen/eenheidsprijzen/kortingen herberekenen correct per regel.

48. **Margeknop bij het totaal** (§6-17, uitgewerkt op 2026-12-17): knop "Marge" naast het totalenblok opent een
    popover met de werkelijke marge (verkoopprijs na korting min kostprijs) per meubel en op het totaal van het
    project, met een kolom excl. en incl. btw. Puur voor de gebruiker zelf, staat nooit op de offerte/afdruk.
    Nieuw: `QuoteCalculations.RealizedMarginPerUnit`/`-Total`. `dotnet build` 0/0, 133 -> 136 tests. Getest via
    headless Edge: juiste meubelnamen in de popover, paginacount (aantal bladen) blijft ongewijzigd bij
    openen/sluiten (de popover staat los van de document-flow, zodat de paginering er niet door verspringt).

49. ~~**Stockdatabank: hint bij de categorie-select als een merk nog geen categorie heeft**~~ — **vervallen**:
    de volledige categorie-laag is met punt 50 hieronder verwijderd, dus deze hint bestaat niet meer.

50. **Stockdatabank vereenvoudigd: categorieën weg, "Merkloos" een vast merk, aankoopprijs ligt vast, nieuwe
    stock enkel via dit scherm, + waarschuwing bij reeds gebruikte stock** (op vraag van Diego, 2026-12-18):
    grote herwerking in drie stappen, elke stap getest en samen gecommit.
    - **Stap 1 - categorieën weg, "Merkloos" een vast merk, aankoopprijs ligt vast**: de hele categorie-laag
      (merk → categorie → meubel) uit punten 34/46/49 is er terug uit: de stockdatabank is weer plat merk →
      meubel. `CatalogItem.Category` is weg, `CatalogStore.CategoriesByBrand`/`CategoriesFor`/`AddCategoryAsync`/
      `RemoveCategoryAsync`/`RenameCategoryAsync` zijn verwijderd. Nieuw: `CatalogStore.BrandlessBrand`
      (`"Merkloos"`) is een vast merk - altijd aanwezig (ook na het laden van een oude opslag van vóór dit
      bestond), `RemoveBrandAsync`/`RenameBrandAsync` weigeren het aan te raken. Nieuw op `CatalogItem`:
      `Margin`/`MarginKind` (zelfde `PercentOrAmount`-patroon als op een offerteregel) - een meubel kan nu een
      standaardmarge dragen die samen met de prijs wordt overgenomen op een offerte. Belangrijkste regel (expliciet
      gevraagd, "om ongelukken te vermijden"): **de aankoopprijs ligt vast eens ingevuld** - `UpdateBrandItemAsync`
      wijzigt `Price` enkel nog als die nog `null` was; voor een andere prijs moet het meubel verwijderd en
      helemaal opnieuw toegevoegd worden. In `StockDatabasePage` is het Prijsveld dan ook uitgeschakeld zodra een
      meubel al een prijs heeft (met een hover-uitleg), en zijn naam + aankoopprijs verplicht om een nieuw meubel
      toe te voegen (marge optioneel).
    - **Stap 2 - prijs/marge uit de stockdatabank overgenomen in de offerte**: in `GroupEditDialog` blijven Merk
      en Meubel/omschrijving vrije tekstvelden met autocomplete (`<datalist>`) uit de stockdatabank - zowel een
      bestaand merk/meubel kiezen als iets nieuws intypen kan dus allebei in hetzelfde veld, op uitdrukkelijke
      vraag van Diego (geen `<select>` geworden). Typ je exact een bestaand meubel van dat merk, dan worden
      voortaan **ook de marge/margesoort** overgenomen (voordien enkel prijs/afmetingen); zolang de omschrijving
      zo'n meubel blijft aanduiden, ligt de kostprijs per stuk vast (uitgeschakeld veld, net als in de
      stockdatabank zelf) - enkel de marge (bij "Interne gegevens") blijft dan nog aanpasbaar.
    - **Stap 3 - waarschuwing bij een stockitem dat al in een offerte zit**: nieuw `QuoteRepository.
      QuoteNumbersUsing(merk, meubel, excludeId)` zoekt de opgeslagen offertes die dit merk+meubel al gebruiken.
      In de **stockdatabank** krijgt zo'n meubel een waarschuwingsicoon (nieuw `alert-triangle`-icoon) plus tekst
      "Dit item wordt reeds gebruikt in offerte: `<nummer>`, moet dit niet uit de stock verwijderd worden?". In
      **`GroupEditDialog`** verschijnt dezelfde waarschuwing als je een merk+meubel kiest dat al in een *andere*
      offerte gebruikt wordt (de offerte die je op dat moment zelf bewerkt, telt niet mee).
    `dotnet build` 0/0, 136 -> 145 tests (categorie-tests vervangen door tests voor Merkloos-bescherming,
    prijs-onveranderlijkheid en `QuoteNumbersUsing`). Getest via CDP (headless Edge, poort 5099): "Merkloos"
    staat er altijd bij, een nieuw meubel toevoegen lukt, het prijsveld van een bestaand meubel staat uitgeschakeld,
    en de waarschuwing ("reeds gebruikt in offerte: 2026-999...") verschijnt zodra een meubel in een opgeslagen
    offerte voorkomt.

51. **Vervolg op punt 50: "Standaard herstellen" weg, opslaan geblokkeerd bij een reeds gebruikt item, merk-
    niveau waarschuwing** (op vraag van Diego, 2026-12-18):
    - **"Standaard stockdatabank herstellen" verwijderd**: die knop (en `CatalogStore.ResetBrandCatalogAsync`)
      kon de hele stockdatabank in één klik vervangen door de standaardlijst - te riskant, nu helemaal weg (de
      groepenlijst heeft een eigen, ongemoeide "Standaard herstellen" in "Lijsten beheren", dat bleef wel staan).
    - **Klant automatisch bijgewerkt in het klantenbestand bij het opslaan van een offerte**: gecontroleerd via
      CDP - dit werkte al sinds punt 44 (`ClientStore.SaveFromQuoteAsync` zoekt op naam en werkt alle velden
      bij i.p.v. te verdubbelen), dus hier was geen wijziging nodig.
    - **Opslaan van een groep geblokkeerd bij een item dat al in een andere offerte zit**: `GroupEditDialog.
      Save()` controleert nu eerst `UsedInOtherQuote` per regel. Is er een conflict, dan verschijnt een **eigen
      `<dialog>` bovenop** de groep-dialoog (gestapeld via `dialogInterop.showModal` - dat werkt met eender
      welke `<dialog>`, ook meerdere tegelijk) i.p.v. meteen op te slaan: "Haal item "`<meubel>`" uit groep voor
      opslaan, het wordt reeds gebruikt in offerte: `<nummer(s)>`." met drie knoppen - **Annuleren** (dialoog
      sluiten, niets gebeurt), **Item(s) uit groep verwijderen en opslaan** (haalt de conflicterende regel(s)
      uit de groep en slaat dan op), of **Toch opslaan** (vraagt eerst een expliciete "Ben je zeker?"-
      bevestiging, en slaat dan op met het item nog in de groep). Eerste versie toonde dit als een paneel
      binnenin dezelfde dialoog; op vraag van Diego omgezet naar een echte, gestapelde dialoog.
    - **Waarschuwing op merkniveau in de stockdatabank**: naast een merk waarvan minstens één meubel al in een
      offerte gebruikt wordt, verschijnt hetzelfde waarschuwingsicoon met uitleg "Er zitten items in dit merk
      die al in een offerte gebruikt worden en mogelijks uit de stock verwijderd moeten worden." (naast het
      bestaande icoon per meubel uit punt 50).
    `dotnet build` 0/0, 145 -> 144 tests (enkel de `ResetBrandCatalogAsync`-test verdween, geen nieuwe
    servicelaag-logica om apart te testen - de conflict-UI zit in `GroupEditDialog` zelf). Getest via CDP in de
    echte offerte-flow: de "Standaard herstellen"-knop is weg; een bestaande klant selecteren, een veld
    wijzigen en de offerte opslaan werkt de klant bij in `aldente.clients`; een groep met Zeus/Tavolo (al
    gebruikt in twee andere offertes) opslaan toont het conflict-paneel met beide offertenummers, "verwijderen
    en opslaan" sluit de groep zonder dat item, "Toch opslaan" (met bevestiging) slaat op mét het item; Zeus
    toont een waarschuwingsicoon naast zijn naam in de stockdatabank.

52. **Check for updates: automatisch bij opstart + eigen knop** (op vraag van Diego, 2026-12-18): de app
    registreert haar eigen service worker (verplaatst uit `index.html` naar `js/updateInterop.js`) en vraagt er
    bij elke opstart meteen een update van, zodat gebruikers altijd de laatste versie krijgen zonder dat ze zelf
    moeten verversen. Wordt een nieuwe versie gevonden, dan verschijnt een gele balk bovenaan **elke pagina**
    (`MainLayout.razor`, dus ook boven Stockdatabank/Klanten) met "Er is een nieuwe versie van de app
    beschikbaar." en een knop **Vernieuwen**. Er wordt **nooit automatisch herladen** zodra een update klaarstaat
    - dat zou onopgeslagen werk in de offerte kunnen wegsturen; de gebruiker beslist zelf via die knop. Daarnaast
    staat er in "Meer opties" een knop **Controleer op updates** die meteen een controle forceert en het
    resultaat toont in de statusbalk ("Je gebruikt de meest recente versie." / "Er is een nieuwe versie
    gevonden..." / "Kan niet controleren op updates...").
    - `js/updateInterop.js`: `register()` (registreert de service worker, luistert op `updatefound`/`statechange`
      en meldt een echte update - dus niet de allereerste install - terug aan Blazor via
      `invokeMethodAsync('OnUpdateAvailable')`; roept ook meteen `registration.update()` op i.p.v. te wachten op
      de browser's eigen interval/heuristiek), `checkNow()` (voor de knop: forceert een update-check en meldt
      'gevonden'/'actueel'/'niet-beschikbaar'), `applyUpdate()` (stuurt `SKIP_WAITING` naar de klaarstaande
      worker).
    - **Beide** service workers (`service-worker.js` voor `dotnet run`, en `service-worker.published.js` voor
      `dotnet publish`) luisteren nu op het `SKIP_WAITING`-bericht (-> `self.skipWaiting()`) en roepen
      `self.clients.claim()` op bij activeren, zodat de nieuwe worker meteen de regie overneemt i.p.v. te wachten
      tot alle tabbladen met de oude versie gesloten zijn (dat triggert op zijn beurt `controllerchange`, waarop
      de pagina automatisch herlaadt - enkel ná een bewuste klik op "Vernieuwen"). **Eerste versie miste dit nog
      in de dev-time `service-worker.js`**: Diego meldde dat "Vernieuwen" de balk gewoon liet staan zonder iets
      te doen - opgelost door ook daar dezelfde message-/activate-afhandeling toe te voegen, zodat de knop ook
      tijdens gewoon ontwikkelen (`dotnet run`) werkt.
    - Na de herlading toont de statusbalk nu ook expliciet "Bijgewerkt naar de nieuwste versie." (i.p.v.
      stilzwijgend te verversen): `updateInterop.js` zet vlak voor het herladen een `sessionStorage`-vlag,
      `UpdateCheckService.ConsumeJustUpdatedAsync()` leest en wist die bij de volgende opstart, en
      `QuoteEditor.OnInitializedAsync` toont de melding via de bestaande `Notify()`.
    - Nieuwe service `Services/UpdateCheckService.cs` (scoped, zoals de andere stores) rond deze JS-interop, met
      een `Changed`-event zodat `MainLayout` de balk kan tonen/verbergen.
    - Belangrijk om te weten bij testen: de **dev-time** `service-worker.js` doet geen caching (dat zou het
      ontwikkelen bemoeilijken), maar ondersteunt nu wel dezelfde update-detectie/-toepassing als de
      gepubliceerde versie. Getest via CDP, zowel op een echte `dotnet publish` (lokaal statisch geserveerd) als
      in gewone `dotnet run`-modus: in beide gevallen toont "Controleer op updates" na een gesimuleerde nieuwe
      versie (het service-worker-bestand op schijf gewijzigd + dev-server herstart, zodat de nieuwe inhoud ook
      echt bediend wordt) de balk, en "Vernieuwen" herlaadt de pagina, verbergt de balk en toont "Bijgewerkt naar
      de nieuwste versie." in de statusbalk. Zonder een echte nieuwe versie meldt de knop correct "Je gebruikt
      de meest recente versie."
    `dotnet build` 0/0, 144 tests ongewijzigd (geen dedicated unit-tests - pure JS-interop/UI, net als punt 51;
    CDP dient als verificatie).
    - **Vervolg-bugfix (2026-12-18, na echt gebruik op GitHub Pages)**: Diego meldde dat "Controleer op updates"
      wisselend "geen nieuwe versie" of wél een update toonde, ook wanneer er zeker een nieuwere versie online
      stond. Oorzaak: `service-worker.js` zelf verandert nooit van inhoud (de versie zit enkel in het
      geïmporteerde `service-worker-assets.js`, via `self.assetsManifest.version`) - zonder expliciete
      `updateViaCache: 'none'` bij het registreren haalt de browser dat geïmporteerde bestand standaard via de
      gewone HTTP-cache op (de `updateViaCache`-standaardwaarde is `'imports'`), waardoor een echte nieuwe
      release soms gemist werd, afhankelijk van hoe lang GitHub Pages' cache-headers die kopie nog geldig
      achtten. Opgelost door overal te registreren met `{ updateViaCache: 'none' }`
      (`js/updateInterop.js`), zodat bij elke update-check zowel het hoofdscript als het geïmporteerde
      assets-bestand altijd rechtstreeks van het netwerk komen. **Eenmalige stap voor een al geïnstalleerde app**:
      omdat de bestaande installatie nog met de oude (cache-gevoelige) instelling geregistreerd stond, moet die
      eerst éénmalig de sitegegevens laten wissen (Edge: rechtsklik op het slotje naast de adresbalk ->
      "Rechten voor deze website" -> "Gegevens wissen", of gewoon een tijdje wachten tot de HTTP-cache vanzelf
      verloopt) voor de nieuwe, betrouwbare instelling actief wordt - daarna werkt elke volgende "Controleer op
      updates" rechtstreeks over het netwerk.

53. **CI-pipeline + installeerbare app via GitHub Pages** (op vraag van Diego, 2026-12-18): de bedoeling is dat
    een gebruiker de app eenvoudig kan installeren (PWA, zie punt 9/52) én dat Diego op afstand updates kan
    uitrollen zonder fysiek bij de pc te moeten zijn - de update-check uit punt 52 doet daarna de rest.
    - **`.github/workflows/ci.yml`**: draait bij elke push/PR naar `main` - `dotnet build` + `dotnet test`, zodat
      een kapotte wijziging nooit onopgemerkt op `main` belandt.
    - **`.github/workflows/deploy-pages.yml`**: publiceert de app naar GitHub Pages
      (`https://diegocouw.github.io/Aldente/`). Draait **enkel** bij een wijziging aan `RELEASES.md` op `main`
      (= het moment van een echte release, zie §0 hierboven) of handmatig via "Run workflow" in de Actions-tab -
      bewust niet bij elke commit. Runt eerst de tests (faalt de publish als er iets stuk is), dan
      `dotnet publish`, past nadien de `<base href>` aan naar `/Aldente/` (enkel in de gepubliceerde output, niet
      in de broncode - lokaal `dotnet run`/`dotnet publish` blijft op `/` werken), voegt `.nojekyll` toe (anders
      negeert GitHub Pages de `_framework`-map) en kopieert `index.html` naar `404.html` (standaardtruc voor een
      SPA met meerdere routes op statische hosting: GitHub Pages toont die bij een rechtstreekse link naar bv.
      `/Aldente/klanten`, waarna de Blazor-router het pad client-side alsnog herkent).
    - **Repo zichtbaarheid**: `Aldente` stond privé, maar GitHub Pages werkt op het gratis plan enkel voor publieke
      repo's. Op vraag van Diego is de repo **publiek** gemaakt (broncode zichtbaar, geen klant-/offertegegevens -
      die staan uitsluitend lokaal in de browser van de gebruiker, nooit in de repo) i.p.v. te betalen voor
      GitHub Pro of een andere hostingdienst te gebruiken.
    - Getest: de publish/aanpas-stappen (`dotnet publish` + `base href`-vervanging + `.nojekyll` + `404.html`)
      lokaal nagebootst en via CDP bevestigd dat de app op het subpad `/Aldente/` volledig laadt, en dat een
      rechtstreekse link naar `/Aldente/klanten` via de `404.html`-terugval alsnog correct de Klanten-pagina
      toont. Nadien ook écht in GitHub Actions bevestigd: `ci.yml` liep groen op de push van deze punten, en
      `deploy-pages.yml` (handmatig gestart, nog vóór de eerste release) publiceerde de app succesvol naar
      `https://diegocouw.github.io/Aldente/` - daar geïnstalleerd en gebruikt als PWA.

54. **Welkomstscherm bij opstarten** (op vraag van Diego, 2026-12-18, vooral om de update-functie uit punt 52
    visueel te kunnen testen): nieuwe `Components/SplashScreen.razor`, getoond vanuit `MainLayout.razor` zodra de
    app opstart - het Aldente-logo (`logo.svg`, dezelfde als op de offerte zelf) op een scherm met de
    achtergrondkleur uit het PWA-manifest, blijft **~1,8s staan en vervaagt dan** (~0,5s) vanzelf, zonder dat de
    gebruiker iets moet aanklikken (op vraag van Diego iets langer dan de eerste versie, die ~0,9s stond).
    Verschijnt één keer per opstart van de app (niet bij elke interne navigatie tussen
    offerte/stockdatabank/klanten, want `MainLayout` - en dus deze component - blijft bestaan zolang de
    SPA-sessie loopt). Getest via CDP (dev-mode): het scherm verschijnt pas zodra Blazor WASM volledig
    geladen is (in `dotnet run` ca. 1-1,5s na navigeren), blijft dan zichtbaar, vervaagt en is nadien weg terwijl
    de rest van de app (werkbalk) al die tijd normaal bruikbaar blijft.
    `dotnet build` 0/0, 144 tests ongewijzigd (zuivere UI-component, geen nieuwe logica om te unit-testen).

55. **Help-knop (plaatshouder)** (op vraag van Diego, 2026-12-18): enkel een knop **Help** toegevoegd naast
    "Meer opties" in de werkbalk (`FE/Pages/QuoteEditor.razor`), nog **zonder gedrag/inhoud** - bewust zo
    gevraagd, puur om meteen een zichtbaar verschil te hebben om de update-functie uit punt 52 mee te testen
    (nieuwe release uitrollen en zien of een al geïnstalleerde app ze binnenkrijgt). De echte inhoud (uitleg over
    hoe de app werkt) volgt in een latere stap. `dotnet build` 0/0, 144 tests ongewijzigd.

56. **Kritieke bugfix: "Controleer op updates" liet de hele app crashen + nieuw Logboek** (gemeld door Diego na
    echt gebruik: "An unhandled error has occurred" bij het klikken op "Controleer op updates" op de
    geïnstalleerde app, en de Help-knop verscheen niet na een herlading):
    - **Oorzaak**: `UpdateCheckService` ving in elke JS-interop-aanroep enkel `JSDisconnectedException` op. Een
      echte JS-fout (bv. `registration.update()` die faalt) gooit een `JSException`, die dus niet opgevangen
      werd en als onverwachte fout de hele Blazor-app deed crashen (het "An unhandled error has occurred"-scherm
      van `index.html`) - voor een "best effort"-functie als updates checken hoort dat nooit te kunnen gebeuren.
      Opgelost: alle JS-interop-aanroepen in `UpdateCheckService` vangen nu breed `Exception` op i.p.v. enkel
      `JSDisconnectedException`.
    - **Nieuw: Logboek** (op vraag van Diego, om problemen zoals dit te kunnen raadplegen/doorsturen zonder de
      browserconsole te moeten openen): nieuwe `Services/AppLogService.cs` houdt een beperkt logboek
      (max. 200 regels) bij, bewaard in `localStorage` (niet enkel in het geheugen) zodat een regel ook na een
      crash/herlading nog te zien is. `wwwroot/js/logInterop.js` (laadt bewust vroeg, vóór Blazor) vangt ook
      onverwachte fouten buiten/vóór Blazor om op (`window.onerror`/`unhandledrejection`) en schrijft in
      dezelfde sleutel/structuur. `UpdateCheckService` logt voortaan elke registratie/check/fout. Nieuwe
      `Components/LogDialog.razor`, bereikbaar via **"Logboek"** onder "Meer opties" (er is geen apart
      "Instellingen"-scherm in deze app; dit is de dichtstbijzijnde plek) - toont de regels (nieuwste eerst), met
      "Wissen" en "Kopiëren" (naar klembord, om door te sturen).
    - **Opgelet bij het bouwen**: een eerste versie van `AppLogService.Log()` kon de net-geschreven regels van
      `logInterop.js` overschrijven als `Log()` aangeroepen werd vóór het Logboek-scherm ooit geopend was (dus
      vóór `EnsureLoadedAsync()` ooit liep) - elke `Log()`-aanroep laadt nu eerst de bestaande inhoud in
      (race-vrij via een gedeelde laad-`Task`, zodat twee gelijktijdige `Log()`-aanroepen bij opstart elkaar niet
      missen/overschrijven).
    - Getest via CDP (dev-mode): "Controleer op updates" crasht niet meer (`#blazor-error-ui` blijft verborgen)
      en logt correct; een gesimuleerde onverwachte fout (`window.onerror`) verschijnt na een herlading nog in
      het Logboek; "Wissen" leegt het logboek. `dotnet build` 0/0, 144 tests ongewijzigd (geen dedicated
      unit-tests - diagnostiek/UI, CDP dient als verificatie).

57. **Tweede, subtielere crash in "Controleer op updates" (race condition)** (gemeld door Diego met de echte
    foutmelding uit de geïnstalleerde app, kort na een echte release):
    - **Fout**: `Microsoft.JSInterop.JSException: Failed to update a ServiceWorker ... The object is in an
      invalid state.` De brede `catch (Exception ex)` uit punt 56 ving dit wel op (geen crash meer voor de
      gebruiker), maar de oorzaak zelf bleef bestaan.
    - **Oorzaak**: `registration.update()` gooit volgens de Service Worker-specificatie een `InvalidStateError`
      als er al een installatie bezig is (`registration.installing` niet leeg). Dat gebeurt wanneer de
      automatische controle bij opstart (`register()`, zie punt 52) een echte nieuwe versie vindt en begint te
      installeren, en de gebruiker vlak daarna zelf op "Controleer op updates" klikt (`checkNow()`) - die roept
      `registration.update()` dan een tweede keer aan terwijl de eerste installatie nog loopt.
    - **Oplossing**: `registration.update()` in `checkNow()` (`wwwroot/js/updateInterop.js`) staat nu in een
      eigen `try/catch` op JS-niveau (naast de bestaande C#-kant in punt 56): een dergelijke fout wordt gewoon
      genegeerd, waarna de functie - zoals voorheen - 1 seconde wacht en `registration.waiting` afleest om
      'gevonden' of 'actueel' terug te geven.
    - Getest via een echte `dotnet publish` + lokale static server + een aangepaste `service-worker.js` (om een
      "nieuwe versie" te simuleren) + CDP: de service worker wordt eerst volledig uitgeregistreerd, de pagina
      herladen (start de automatische update-controle) en meteen daarna `checkNow()` rechtstreeks aangeroepen om
      de race te forceren - over meerdere herhalingen bleef `#blazor-error-ui` steeds verborgen. `dotnet build`
      0/0, 144 tests ongewijzigd (JS-only wijziging).

58. **Help-knop: echte inhoud** (op vraag van Diego, tekst-only, volledige scope): nieuwe
    `Components/HelpDialog.razor`, bereikbaar via de Help-knop uit punt 55 (die had nog geen gedrag). Volgt
    hetzelfde `d-dialog`/`d-section`/`d-stitle`/`d-content`-patroon als de andere dialogen (zie bv.
    `GroupEditDialog.razor`), dus geen nieuwe CSS nodig. Zeven secties, elk met een korte, praktische uitleg in
    het Vlaams:
    - **Snelstart** - de volgorde om een offerte in te vullen, het automatisch bewaarde concept, excl./incl. btw.
    - **Afdrukken en PDF** - benadrukt dat er geen aparte PDF-knop is: "Afdrukken" + "Opslaan als PDF" in het
      afdrukvenster van de browser/computer is de manier. Papiersoort, achterzijde, kalibratie-testpagina.
    - **Stockdatabank** - merken/meubels, automatisch invullen van prijs/afmeting op een offerteregel.
    - **Klanten** - klantenbestand, automatisch invullen bij het kiezen van een klant.
    - **Mijn offertes** - zoeken/openen/dupliceren/verwijderen, back-up, nieuwe offerte/voorbeeld laden.
    - **App up-to-date houden** - de update-balk (nooit automatisch herladen), "Controleer op updates", en de
      eenmalige "site-gegevens wissen"-stap bij een al langer geleden geïnstalleerde app (zie punt 52/57).
    - **Als iets niet lukt** - eerst herladen, dan het Logboek raadplegen/kopiëren (punt 56), app-versie
      controleren, en wat te melden als iets toch niet lukt.
    - Geen screenshots (bewust, zie afspraak): enkel tekst, om snel te kunnen uitrollen en bij te werken; kan
      later nog aangevuld worden.
    - Getest via CDP (dev-mode): Help-knop opent de dialoog, alle 7 sectietitels aanwezig, "Sluiten" werkt, geen
      `#blazor-error-ui`. `dotnet build` 0/0, 144 tests ongewijzigd (nieuwe statische tekst-component, geen
      dedicated unit-tests).

59. **Bugfix: navigeren naar Stockdatabank/Klanten gaf een 404 op GitHub Pages** (gemeld door Diego: `GET
    https://diegocouw.github.io/stockdatabank 404` - merk op: zonder de `/Aldente/`-map):
    - **Oorzaak**: alle `NavigationManager.NavigateTo(...)`-aanroepen gebruikten een pad met een beginnende `/`
      (bv. `"/stockdatabank"`). Zo'n "absoluut pad" wordt bij het samenstellen van de volledige URL altijd
      opgelost tegenover de **site-root**, en negeert daarbij de `<base href="/Aldente/">` volledig (gewoon
      hoe URL's werken, zie RFC 3986) - lokaal (base = `/`) viel dit niet op, maar op GitHub Pages (base =
      `/Aldente/`) ontbrak die map dus in de URL. Trof: `OpenStockDatabase`/`OpenClients` in
      `QuoteEditor.razor`, dezelfde knoppen in `CatalogManagementDialog.razor`, "terug naar klanten" in
      `CustomerEditDialog.razor`, en "terug naar de offerte" in `ClientsPage.razor`/`StockDatabasePage.razor`.
    - **Opgelost**: overal het beginnende `/` weggelaten (bv. `"stockdatabank"` i.p.v. `"/stockdatabank"`,
      `""` i.p.v. `"/"` voor terug-naar-start) - zo'n relatief pad wordt wél tegenover de `<base href>`
      opgelost, zoals bedoeld.
    - **Nieuw: nette 404-pagina** (op vraag van Diego): `Pages/NotFound.razor` toont nu "Deze pagina kan niet
      worden gevonden (404)" met een knop terug naar de offerte, i.p.v. de standaard Engelse placeholdertekst.
      Dit is zowel de pagina die de Blazor-router zelf toont bij een onbekende route (zie `App.razor`,
      `NotFoundPage`) als wat een bezoeker op GitHub Pages ziet bij een onbestaand adres (via de
      `404.html`-terugval uit punt 53, die gewoon de app herlaadt, waarna de router hier terechtkomt).
    - Getest met een echte `dotnet publish` + een lokale server die de `/Aldente/`-submap van GitHub Pages
      nabootst + CDP: op "Stockdatabank"/"Klanten" klikken navigeert nu correct binnen `/Aldente/...`, "terug"
      gaat terug naar `/Aldente/`, en een onbestaand adres (`/Aldente/onbestaand`) toont de nieuwe 404-pagina -
      geen `#blazor-error-ui` meer. `dotnet build` 0/0, 144 tests ongewijzigd.

60. **"Controleer op updates" gaf soms ten onrechte "geen update" + duidelijkere melding** (gemeld door Diego:
    "app herstarten werkt wel, maar controleren op updates niet"):
    - **Oorzaak**: `checkNow()` (`updateInterop.js`) wachtte na `registration.update()` maar een vaste, korte
      tijd (1 seconde) voor het las of er een update al volledig **geïnstalleerd** was
      (`registration.waiting`). Het installeren van alle bestanden van deze app (vooral een
      niet-geoptimaliseerde publish, zoals lokaal zonder de `wasm-tools`-workload) kan merkbaar langer duren -
      de automatische controle bij opstart (punt 52) had dus wél de tijd om de update te vinden (en toonde
      daarna gewoon de "Vernieuwen"-balk), maar de knop zelf concludeerde voortijdig "actueel", wat verwarrend
      overkwam als "de knop werkt niet".
    - **Opgelost, eenvoudiger dan eerst gedacht**: `registration.update()` zelf is al de volledige "ophalen +
      vergelijken"-stap - of er een nieuwe versie bestaat, is daarmee meteen geweten, zonder op de (soms
      trage) installatie zelf te moeten wachten. Die installatie loopt gewoon verder op de achtergrond en
      wordt toch al afgehandeld door de bestaande `updatefound`/`statechange`-listener (die de
      "Vernieuwen"-balk toont zodra ze klaar is). `checkNow()` geeft nu drie mogelijke uitkomsten: **gevonden**
      (al volledig klaar), **bezig** (net een installatie gestart, loopt verder op de achtergrond) of
      **actueel** (geen verschil gevonden) - i.p.v. voordien enkel "gevonden"/"actueel" na een
      (soms te korte, soms nodeloos lange) wachttijd.
    - **Nieuw: duidelijke dialoog i.p.v. een kort tekstje** (op vraag van Diego, "een dialoog... duidelijker
      vertonen"): nieuwe `Components/UpdateCheckDialog.razor` toont kort "Bezig met controleren..." terwijl de
      controle loopt (dit duurt nu meestal maar een fractie van een seconde), en nadien duidelijk één van drie
      meldingen: een nieuwe versie is gevonden en klaar (met de actie: klik "Vernieuwen" of herstart de app
      manueel - geen automatische herlading), een nieuwe versie wordt nog op de achtergrond klaargezet (de
      balk verschijnt dan vanzelf zodra ze klaar is), of je gebruikt de meest recente versie. De knop
      "Controleer op updates" opent nu deze dialoog i.p.v. enkel het korte, vanzelf verdwijnende tekstje in de
      werkbalk (dat blijft wel bestaan voor andere meldingen, bv. "Opgeslagen om ...").
    - Getest met een echte `dotnet publish` + lokale server + een aangepaste `service-worker.js` (nieuwe
      "versie") + CDP, rechtstreeks via de knop: zonder wijziging toont de dialoog meteen "Je gebruikt de
      meest recente versie van de app."; met een echte nieuwe versie toont ze meteen (~0,7s) "... wordt op de
      achtergrond klaargezet", en een volgende controle (eenmaal de installatie op de achtergrond klaar is)
      toont correct "... gevonden en klaargezet". `dotnet build` 0/0, 144 tests ongewijzigd.

61. **Drie punten uit de Angular-legacy opgelost** (zie §7, op vraag van Diego):
    - **Telefoonformaat voor vaste nummers**: `QuoteCalculations.FormatPhone` onderscheidt nu een gsm-nummer (10
      cijfers, zone "04" gevolgd door een cijfer 5-9, bv. `04 99 99 99 99`) van een vast nummer (9 cijfers, zone
      van 2 cijfers voor Brussel/Antwerpen/Luik/Gent of 3 cijfers voor de rest, bv. `02/123.45.67` of
      `016/12.34.56`). Voorheen was deze functie wel geschreven en unit-getest, maar **nergens gekoppeld** aan
      het telefoonveld - `CustomerEditDialog.razor` gebruikte gewoon de ruwe, ongeformatteerde tekst. Nu
      toegepast via `@bind:after` (live tijdens typen) en ook bij het inladen van een bestaande offerte/klant.
      6 nieuwe unit tests voor vaste nummers.
    - **Groepstitel "(vervolg)" op een volgende pagina**: wanneer een groep over meerdere bladen loopt, toont de
      vervolgpagina nu bovenaan opnieuw de groepsnaam met een "(vervolg)"-label (`QuotePreview.razor`, enkel de
      echte afdruk-/voorbeeldlus, niet de onzichtbare meetlus - dit maakt de paginering een fractie onnauwkeuriger
      in het zeldzame geval dat die extra titelregel net de bladsprong beïnvloedt, verwaarloosbaar in de praktijk).
      Visueel bevestigd via een screenshot.
    - **Afdrukinstellingen + klantenbestand meenemen in de back-up**: `QuoteBackup` bevat nu ook `Clients` en
      `PrintSettings`. Bij het inlezen van een back-up worden klanten **additief samengevoegd** (zoals groepen/
      merken, `ClientStore.MergeAsync` - een klant met dezelfde naam/Id wordt niet overschreven), maar de
      afdrukinstellingen worden bewust **overschreven** (`PrintSettingsStore.ApplyAsync`) - net de bedoeling bij
      het overzetten van een al afgestelde kalibratie naar een nieuw toestel. Bij het nalezen bleek niet enkel de
      afdrukinstellingen te ontbreken (zoals gemeld), maar ook het **klantenbestand zelf** - dat is nu mee
      opgelost. De stockdatabank (`BrandCatalog`) zat al in de back-up.
    - Bewust **niet** aangepakt (op vraag van Diego): laatste groep + totalen samen op één blad houden - dit
      blijft een gekend, aanvaard verschil (totalen kunnen af en toe alleen op een nieuw blad terechtkomen).
    - `dotnet build` 0/0, 150 tests (6 nieuwe), getest in de browser via een echte back-up-export → wissen →
      inlezen-cyclus (klant en afdrukinstellingen correct hersteld).
    - **Nieuw: versienummer zichtbaar in de werkbalk** (op vraag van Diego, om na een update meteen te kunnen
      checken of ze ook echt geladen is): een badge naast "Aldente Offertes" toont nu `v@(AppVersion.Current)`
      (`Models/AppVersion.cs`, bij te werken per release). Louter informatief, speelt geen rol in de
      update-detectie zelf.
    - Daarbij een **echte Razor-bug** ontdekt en opgelost: `v@AppVersion.Current` (zonder spatie, een letter
      direct vóór de `@`) werd door Razor niet als C#-expressie herkend en verscheen letterlijk als tekst op
      het scherm - opgelost met de expliciete `@(...)`-syntax (`v@(AppVersion.Current)`), die wel altijd
      correct herkend wordt ongeacht wat ervoor staat.
    - **Kritieke bugfix: de service worker installeerde nooit correct op GitHub Pages** (gemeld door Diego: "de
      update werkt gewoon niet als je de app installeert hebt"). **Oorzaak**: `service-worker.published.js`
      heeft net als `index.html` een hardgecodeerd basis-pad (`const base = '/';`), gebruikt om de lijst met te
      cachen bestanden tijdens de install op te bouwen. De CI-publicatie patchte dit wél voor `index.html`
      (`<base href>`, zie punt 53) maar **vergat deze regel in de service worker zelf** - op het echte subpad
      `/Aldente/` probeerde de install daardoor bestanden op te halen bij het verkeerde adres (zonder
      `/Aldente/`), kreeg overal 404's, en de hele installatie faalde stilzwijgend. Resultaat: **sinds de app op
      GitHub Pages staat, is er nooit een nieuwe versie succesvol geïnstalleerd** - "Controleer op updates" zei
      terecht "actueel", want er was simpelweg nooit een geslaagde nieuwe installatie om te vinden, ongeacht
      hoeveel releases er gepubliceerd werden. Lokale tests eerder in dit project misten dit, omdat ze niet
      allemaal onder het `/Aldente/`-subpad draaiden.
    - **Opgelost**: `deploy-pages.yml` patcht nu ook `service-worker.js` (`sed` naar `const base = '/Aldente/';`,
      zelfde aanpak als bij `index.html`).
    - Bewezen met een reproductie naast de fix: een lokale server die de `/Aldente/`-hosting van GitHub Pages
      nabootst, met de **ongepatchte** service worker toont na een verse install `hasRegistration: false` en 0
      gecachete bestanden (de bug, bevestigd); met de **gepatchte** versie toont diezelfde test een actieve
      registratie met 68 gecachete bestanden (de fix, bevestigd).
    - Omdat de **nieuwe** service-worker.js (met deze fix erin) zelf correct installeert, hoort deze fix zich al
      bij de eerstvolgende "Controleer op updates" na het uitrollen normaal aan te kondigen - de browser haalt
      en vergelijkt altijd de inhoud van het nieuwe bestand, los van of de vorige versie goed installeerde.
    - **Bevestigd op het echte, al langer geïnstalleerde toestel van Diego**, maar pas na een eenmalige
      handeling: `updateViaCache: 'none'` (zie punt 60) wordt enkel toegepast bij de allereerste registratie
      van een scope - een toestel dat al vóór die fix geïnstalleerd was, blijft voor altijd de gewone
      HTTP-cache gebruiken voor `service-worker.js` zelf, ongeacht latere code-fixes. Oplossing: eenmalig de
      bestaande registratie wissen via `edge://serviceworker-internals/` (knop "Unregister") en de app
      opnieuw openen - daarna registreert ze zich opnieuw mét de juiste cache-instelling en werkt "Controleer
      op updates" voortaan normaal. Dit is nu ook opgenomen in de Help-tekst (punt 60 hierboven) als eerste
      stap bij een update die maar niet lijkt te komen.

62. **Help-inhoud per thema openklapbaar** (op vraag van Diego): elke sectie-titel in de Help-dialoog
    (`HelpDialog.razor`) is nu zelf het klikbare element - een `<details>`/`<summary>` i.p.v. een vaste
    `<section>`/`<div>`, met een chevron die meedraait bij open/dicht. "Snelstart" staat standaard open, de
    rest standaard dicht; elke sectie is onafhankelijk van de andere open/dicht te klikken. Uiterlijk
    (chevron, cursor, geen standaard driehoekje) zit in een nieuwe, op dit component geschaalde
    `HelpDialog.razor.css`, zodat de gedeelde `.d-section`/`.d-stitle`-klassen van andere dialogen (bv.
    "Groep bewerken") ongemoeid blijven. `dotnet build` 0/0, 150 tests ongewijzigd, visueel bevestigd via CDP
    (elke sectie onafhankelijk open/dicht te klikken, chevron draait correct mee).

63. **Afgedrukte offerte had veel meer witruimte onderaan dan het scherm liet vermoeden** (gemeld door Diego met
    screenshots): oorzaak was dat de paginering (`QuotePreviewPagination.Paginate`) blokhoogtes meet via een
    onzichtbare `.measure`-container (`QuotePreview.razor` + `quotePreviewInterop.js`), en die meting gebeurt
    altijd in schermcontext - de `@media print`-regels die schermeigen opmaak wegnemen (stippellijnen rond
    klant/onderwerp/diensten/regels/totalen, "bewerken"-labels, de "+ Groep toevoegen"-knop) worden dus
    **nooit** toegepast tijdens die meting, waardoor de paginering met te hoge (schermgrote) blokken rekende en
    te weinig op elk blad liet passen.
    - **Fix 1 (paginering correct)**: elke `@media print`-override in `QuotePreview.razor.css` heeft nu een
      ongeconditioneerde tegenhanger onder `.measure` (bv. `.measure .totals { border: 0; ...}` naast
      `@media print { .totals { border: 0; ...} }`), met exact dezelfde waarden. Zo meet `.measure` voortaan de
      echt-afgedrukte afmeting, zonder dat er iets aan de zichtbare scherm- of printopmaak zelf verandert - enkel
      waar de paginascheiding valt, verschuift. Bevestigd via CDP (print-emulatie): blad 1 van de
      voorbeeldofferte gebruikt nu 740/820px in plaats van losser/ruimer gepakt te zijn.
    - **Nieuw probleem ontdekt bij het testen van fix 1**: omdat de paginering nu op de kleinere afdrukmaten
      rekent, past er meer op elk blad - maar diezelfde blokken zijn op het scherm wel nog hoger (door de
      interactieve opmaak). Omdat `.sheet` `overflow: hidden` heeft, werd dat verschil **onzichtbaar afgesneden**
      op het scherm (bevestigd via CDP: 216px echte overflow op blad 1 van de voorbeeldofferte).
    - **Fix 2 (op vraag van Diego)**: een tweede onzichtbare meetcontainer (`.measure-screen`, zelfde blokken als
      `.measure` via een gedeelde `RenderFragment measureBlocks` in `QuotePreview.razor`, om de ~170 regels
      opmaak niet te moeten dupliceren) meet dezelfde blokken met schermeigen opmaak. Per blad wordt het verschil
      tussen die schermmeting en de afdrukmeting berekend (`_pageExtraPx`, in `Paginate()`) en als extra hoogte
      toegevoegd aan dat blad zijn `.sheet` (`style="height: calc(297mm + ...px);"`) - zo wordt het blad op het
      scherm precies zo veel hoger als nodig om niets af te snijden. Bij het afdrukken zelf wordt dit genegeerd:
      `@media print { .sheet { height: 297mm !important; } }` klemt elk blad terug op de echte A4-hoogte, dus het
      afgedrukte/PDF-resultaat verandert niet. `dotnet build` 0/0, 150 tests ongewijzigd. Bevestigd via CDP:
      scherm (geen print-emulatie) toont nu 0px overflow (voorheen 216px), print-emulatie toont nog steeds exact
      1123px (= 297mm) per blad met de content keurig erbinnen.

64. **UX-verfijning van de werkbalk ("Modern Professional", op vraag van Diego, 2026-12-19)**: zelfde kleuren en
    identiteit (donkere antraciet, oranje accent), geen nieuwe functies - enkel groepering, maten en gedrag op
    kleinere schermen (`QuoteEditor.razor` werkbalk-markup, `QuoteEditor.razor.css`). Vastgestelde problemen: alle
    acties even zware "pillen" zonder groepering, "Incl. btw" los tussen Afdrukken en Stockdatabank, te veel
    verticale ruimte (104 px desktop, 148 px op 900 px, 275 px op gsm), op gsm een keuzelijst buiten beeld, en
    wisselende afrondingen (pil / 6 px / 10 px). Nu:
    - **Rij 1**: merk + versie, de primaire acties als één groep (Opslaan omlijnd, Openen, Afdrukken in oranje),
      de opslagstatus er vlak naast (klein, "Niet opgeslagen" in de bestaande oranje statuskleur), en rechts de
      secundaire acties (Stockdatabank, Klanten, Help, Meer opties) als lichtere "ghost"-knoppen; "Meer opties"
      opent naar links zodat het menu nooit buiten beeld valt.
    - **Rij 2 "Afdrukinstellingen"**: papiersoort, **Incl. btw** (verhuisd uit rij 1 - zelfde element en binding)
      en Achterzijde tonen als één geheel, met een scheidingslijn; schakelaars iets moderner (zachte schaduw,
      hover, focusring).
    - **Overal dezelfde maten** via CSS-variabelen (`--tb-hoogte` 34 px, rij 2 30 px, `--tb-radius` 8 px,
      `--tb-gap`), één icoongrootte, subtiele hover-/active-/focus-states.
    - **Responsief**: onder 1180 px de secundaire knoppen enkel als icoon (naam in tooltip + `aria-label`), onder
      700 px merk + status op de eerste regel en de acties eronder, onder 480 px ook Opslaan/Openen als icoon
      (Afdrukken houdt zijn tekst). Nergens horizontale overloop.
    - Resultaat (headless Edge): werkbalk 91 px op desktop en 1100 px (één rij), 133 px op 900 px, 203 px op gsm;
      alle knoppen 34 px hoog. Geen enkele event handler, binding, opslag- of printlogica gewijzigd (de lijst
      handlers/bindingen is identiek vergeleken vóór/na); alle knoppen/menu's/schakelaars functioneel nagelopen.

65. **Margeknop bij het totaal werkte niet meer** (gemeld door Diego, na release 0.26.12.19-2): sinds de offerte in
    9pt staat (bevinding N1) komt het totalenblok vaak tot onderaan het blad, en daar lag het op het scherm over de
    onzichtbare voettekst van het briefpapier, die de klik op "Marge" (en op het totalenblok) opving. Drie oorzaken,
    drie fixes:
    - De meting (`quotePreviewInterop.measure`) telde enkel de hoogte van elk blok, niet de **marges ertussen** - op
      het scherm (omkaderde vakken met marges) liep een blad daardoor ±70px verder door dan gemeten en werd het
      blad dus te weinig verlengd. Nu: afstand tussen de bovenranden van de marges (verborgen blokken = 0).
    - Logo, voettekst en de voorwaarden-achterzijde (`.letterhead`, `.letterfoot`, `.backside .conditions`) vangen
      nooit meer een klik op (`pointer-events: none`) - ze zijn puur decoratief.
    - Het margepaneel opent **naar boven** (boven het totalenblok) i.p.v. naar beneden, waar `.sheet`
      (`overflow: hidden`) het afsneed; bij veel meubels scrollt het (max. 50 mm).
    Gecontroleerd in headless Edge: knop opent/sluit het paneel, paneel volledig binnen het blad, totalenblok niet
    meer over de voettekst; paginering ongewijzigd correct (30 varianten 0 overlopende bladen, bladen = PDF-pagina's).

- **.NET 11**, Blazor WebAssembly Standalone, C#. Geen UI-library gekozen; wordt later bepaald (eigen CSS, of een gratis
  component-set, af te wegen bij het bouwen van het formulier).
- Starten:
  ```bash
  cd Aldente.Web/FE
  dotnet run              # http://localhost:5280 (of de poort die dotnet toont)
  dotnet build             # bouwt naar bin/Debug/net11.0
  ```
- Tests:
  ```bash
  cd Aldente.Web/Aldente.Web.Tests
  dotnet test
  ```
- Coverage meten (coverlet, zit al in het testproject):
  ```bash
  cd Aldente.Web/Aldente.Web.Tests
  dotnet test --collect:"XPlat Code Coverage"   # schrijft TestResults/<id>/coverage.cobertura.xml
  ```
  Stand bij release 0.26.12.19-2 (273 tests): **37,9% van de regels in totaal** (52,6% van de takken) - Models 89%,
  Services 81%, Components 15%, Pages 18%. De rekenlogica (`QuoteCalculations`, `QuoteValidation`,
  `QuotePreviewPagination`, `StockKoppeling`) staat op 100%; het lage totaal komt vooral door `QuotePreview.razor`
  (1390 regels opmaak, 0%) en `StockDatabasePage.razor` (0%) - de A4-weergave meet in de browser en wordt daar
  gecontroleerd (headless Edge), niet in unit tests. Zonder `QuotePreview.razor`: 50%.
- Pipelines: `ci.yml` (elke push/PR op main) en `deploy-pages.yml` (enkel bij een gewijzigde RELEASES.md) draaien
  allebei eerst `dotnet test --configuration Release`; faalt er één test, dan wordt er niets gepubliceerd.
- `bin/` en `obj/` staan niet in git (zie root `.gitignore`).

## 6. Roadmap (volgende stappen, in volgorde)

Mirror van de stappen in App/README.md §4, opnieuw opgebouwd in Blazor, **commit per commit**:

1. ~~Project-skelet (leeg, bouwbaar) + opkuis naar een clean basis (geen Bootstrap, geen demo-pagina's/navmenu)~~ — klaar.
2. ~~**Datamodel** in C#: `Quote`, `QuoteGroup`, `QuoteLine`, totaalberekening, offertenummer-generatie, `FormatPhone`,
   `FormatDimensions`, met unit tests~~ — klaar. ~~BE/FE-mapstructuur~~ — klaar.
3. ~~**A4-weergave**: sjabloon + offerte + voorwaarden (logo, voettekst, twee kolommen) als Blazor-component~~ — klaar.
4. ~~**Formulier + live voorbeeld**: klant, groepen/regels via `@bind`~~ — klaar. ~~Automatisch pagineren~~ — klaar.
   ~~Concept bewaren (browser-opslag via JS-interop naar localStorage)~~ — klaar. Stap 4 is hiermee volledig afgerond.
5. ~~**Afdrukken**: afdrukmodi (blanco/voorgedrukt), achterzijde-checkbox, afdrukinstellingen + testpagina~~ — klaar.
6. ~~**PDF-export**: hergebruik van de browser's "Opslaan als PDF" op een verborgen, altijd-volledige weergave~~ — klaar.
7. ~~**Mailen**~~ — op vraag van Diego **geschrapt**: de app mailt niet meer vanuit zichzelf (de klant mailt de
   PDF/afdruk zelf na het downloaden/afdrukken, buiten de app om).
8. ~~**Controle vóór verzenden**~~ — klaar (zie §4 punt 11). ~~**Lijstbeheer**~~ (groepen/merken/meubels) — klaar
   (zie §4 punt 12). ~~**Mijn offertes**~~ (opslaan/terugvinden/dupliceren/back-up) — klaar (zie §4 punt 13).
   Stap 8 is hiermee volledig afgerond.
9. ~~**PWA**: manifest, service worker, installeerbaar~~ — klaar (zie §4 punt 14).

**Hieronder: uitgeklaarde `notas.txt`-ideeën van Diego, bewust vóór de gedeelde opslag/BE geplaatst** (zie §7
voor de volledige uitleg per punt; hier enkel de samenvatting, volgorde binnenin nog vrij te kiezen bij het
plannen):

10. ~~**Lettertype**: een gratis lettertype dat zoveel mogelijk op Century Gothic lijkt, voor alle tekst~~ —
    klaar, **Jost** gekozen (zie §4 punt 15).
11. ~~**Financiële velden per regel (enkel intern)**~~ — klaar, zie §4 punt 16.
12. ~~**Korting per regel/stuk**~~ — klaar, zie §4 punt 16.
13. ~~**Variant-checkbox per regel**: telt niet mee in het totaal/de prijslijst, en wordt op de offerte duidelijk
    gemarkeerd als variant~~ — klaar, zie §4 punt 17.
14. ~~**Dienstenregels boven de prijsberekening**: een eigen sectie (los van de meubel-groepen) voor
    diensten (omschrijving + eventueel prijs of prijs per uur), telt mee in het totaal~~ — klaar, zie §4 punt 17.
15. ~~**Klantenbestand**: tabel met klanten om een nieuwe offerte sneller te starten met bestaande
    klantgegevens~~ — klaar, zie §4 punt 18.
16. ~~**Interactieve invoer op het voorbeeld zelf**~~ — **volledig klaar**, zie §4 punten 19, 20, 21, 22, 23.
    Alle offertevelden staan nu rechtstreeks op de A4-weergave (klant/adresblok + plaats/datum, betreft,
    diensten, groepen/regels per groep in één dialoog, extra regels, voorwaarden); het zijformulier is
    verdwenen. Lijstbeheer (groepen/merken/meubels/klantenbestand) zit in een eigen dialoog ("Lijsten
    beheren" in de werkbalk), los van één specifieke offerte.
17. ~~**Margeknop bij het totaal**~~ — **klaar**, zie §4 punt 48. Popover bij het totalenblok, per meubel + op
    het totaal, met een kolom excl. en incl. btw; puur voor de gebruiker zelf, nooit afgedrukt.
18. ~~**Incl./excl. btw-checkbox naast de afdrukknop**~~ — **klaar**, zie §4 punt 47. Vast btw-percentage van
    21%, voorkeur bewaard per toestel (niet per offerte) in `aldente.print`, net als de afdrukmodus.
19. **Gedeelde opslag**: aparte .NET API-backend, lokaal te hosten, later evt. naar Azure. **Niet dringend** (op
    vraag van Diego, 2026-12-17): de app wordt eerst op **één pc** gereleaset/in gebruik genomen; dit punt komt
    pas daarna aan bod, zie §7 "Huidig doel: release op 1 pc".
20. **Magazijn/stockbeheer** (nieuwe, aparte feature, pas ná de gedeelde opslag): voorraad bijhouden en
    raadplegen vanuit de offerte, met de oorspronkelijke aankoopprijs en een `DateOnly`-veld ("in voorraad
    sinds") voor eventuele historiek. Bewust een **klein, apart onderdeel**, niet de hoofdfunctie van de app.

Elke stap: implementeren → `dotnet build` + controle in de browser → eigen commit → pas dan verder.

## 7. Open punten (naast de roadmap hierboven)

Verzameld uit [App/README.md](../App/README.md) §6 (nog niet overgenomen in Blazor) en `notas.txt` (Diego's ideeën/
wensen). De `notas.txt`-ideeën zijn ondertussen uitgeklaard en als concrete stappen in de roadmap (§6) geplaatst;
de rest hieronder nog te bespreken/prioriteren. Geen van deze is al begonnen.

**Vóór `1.0`** (zie ook de voorwaarden in de root `CLAUDE.md`)
1. ~~**Kalibratie op echt papier.**~~ — **klaar**: getest en bevestigd op het echte voorgedrukte papier via een
   echte printer; dit werkt.
2. ~~**Echte test op printer.**~~ — **klaar**, zie punt 1 hierboven. **Gsm nog niet getest**: mobiele layout en
   het echt afdrukken/PDF-maken op een telefoon zijn nog niet op een echt toestel geprobeerd.
3. **Gedeelde opslag werkt, of is bewust (nog) niet nodig** — zie roadmap-stap 19. **Bewust uitgesteld**: Diego
   wil de app eerst op **één pc** releasen/in gebruik nemen; de gedeelde opslag/BE is daarvoor niet dringend en
   komt pas later aan bod.
4. **Diego gebruikt de app dagelijks** voor echte offertes — nog bezig, zie hieronder het doel "release op 1 pc".

**Huidig doel: release op 1 pc** (op vraag van Diego, 2026-12-17) — de app eerst bruikbaar/stabiel krijgen voor
dagelijks gebruik op één pc, vóór de gedeelde opslag (roadmap-stap 19) en het magazijn/stockbeheer
(roadmap-stap 20) aan bod komen. Alle gerapporteerde problemen hierboven zijn ondertussen opgelost (§4 punten
42-49); enkel "gsm nog niet getest" (punt 2 hierboven) en "Diego gebruikt de app dagelijks" (punt 4) staan nog
open vóór de gedeelde opslag.

**Nog geen `1.0`** (besproken 2026-12-18, na release 0.26.12.18-9): de app werkt goed en de laatste
afdruk/paginering-bug is opgelost, maar de twee overblijvende voorwaarden hierboven (gsm-test, dagelijks gebruik
bevestigd) zijn nog niet vervuld - de stap naar `1.0` is dus bewust nog niet gezet.

**Externe audit (2026-12-18) - resultaat en opvolging**: een aparte Claude-sessie (Opus 5.5) deed een onafhankelijke
code review (correctheid + naleving van `CLAUDE.md`) en een testdekking-analyse op de hele `Aldente.Web`-codebase.
Zo goed als alle "Hoog"- en de meeste "Middel"/"Laag"-bevindingen zijn ondertussen opgelost, elk in een eigen,
getest commit (`dotnet build` + `dotnet test`, telkens met nieuwe/uitgebreide regressietests):
- **Databeveiliging**: de Help-tip raadde niet langer "site-gegevens wissen" aan (dat wist alles zonder back-up);
  een nieuwe knop "Verbinding herstellen" lost hetzelfde probleem op zonder data te wissen.
- **Updatedetectie**: een update die de browser al vond vóór Blazor opstartte werd gemist; de app kon bovendien
  soms zonder klik op "Vernieuwen" vanzelf herladen (ongemerkt werk verliezen). Beide opgelost: elke update wordt
  nu gemeld, en enkel een echte klik op "Vernieuwen" herlaadt nog.
  (`updateInterop.js`, `UpdateCheckService.cs`).
- **Telefoonnummers**: internationale nummers (`+32`, `0032`, andere landcodes) werden verminkt door
  `FormatPhone` - nu correct genormaliseerd of ongewijzigd doorgelaten.
  (`QuoteCalculations.FormatPhone`).
- **Twee vensters/tabbladen tegelijk open** konden elkaars offertes, klanten of stock laten verdwijnen (de
  laatste bewaaractie won, alles ervoor ging verloren) - elke opslag leest nu eerst de actuele opslag erbij vóór
  ze zelf bewaart. Let op: dit lost enkel op dat een opslagactie geen gegevens meer *verliest* die ondertussen
  door een ander venster bijkwamen; het garandeert niet dat een verwijdering in het ene venster zichtbaar wordt
  in een al-geopend ander venster (dat zou een sterker mechanisme vereisen, bewust niet gebouwd). **Aangevuld bij de
  tweede audit (H2)**: de opslag is nu leidend bij elke bewaaractie, zie verder.
  (`QuoteRepository.cs`, `ClientStore.cs`, `CatalogStore.cs`).
- **Volle/onbeschikbare opslag** gaf voorheen een inconsistente (soms Engelstalige crash-)melding per scherm -
  nu overal een duidelijke Nederlandse foutmelding.
  (`ClientsPage.razor`, `StockDatabasePage.razor`).
- **Stock-item met bestaande naam** werd stil overschreven (marge/afmetingen kwijt, geen waarschuwing) - nu een
  duidelijke waarschuwing i.p.v. overschrijven.
  (`StockDatabasePage.razor`).
- **Lege groep** in de offerte-editor was onbereikbaar om nog te herstellen - wordt nu bij het opslaan netjes
  verwijderd (met bevestiging) i.p.v. een onzichtbaar, leeg blok achter te laten.
  (`GroupEditDialog.razor`).
- **Afronding op centen**: de eenheidsprijs werd nergens afgerond, waardoor "eenheidsprijs × aantal" soms niet
  exact het getoonde totaal gaf; en vijf verschillende, deels foute geldformatteringen (`"C0"` zonder decimalen,
  een andere die nullen liet vallen) zijn vervangen door één gedeelde `QuoteCalculations.FormatMoney` (altijd
  twee decimalen).
- **Back-up herstellen** overschreef ook de schermvoorkeuren van dit toestel (`Mode`/`ShowInclVat`/
  `ShowBackOnScreen`) in plaats van enkel de kalibratie; en "Back-up maken" stond uit zodra er geen offertes
  waren, ook al was er wel een opgebouwde klanten-/stocklijst. Beide opgelost.
  (`PrintSettingsStore.cs`, `QuoteLibraryDialog.razor`).
- **Logboek** ving enkel JS-fouten op (geen .NET-crashes), en kon een JS-geschreven regel overschrijven doordat
  het z'n lijst maar één keer inlas. Opgelost: een `ILoggerProvider` stuurt nu ook .NET-waarschuwingen/-fouten
  naar het logboek, dat bij elke regel de actuele opslag opnieuw inleest.
  (`AppLogService.cs`, `AppLogLoggerProvider.cs` (nieuw), `Program.cs`).
- **Paginering klapte telkens in** tot één blad bij elke render van de editor (een groep openen/sluiten, elke
  toolbar-knop, ...), wat de schermpositie kon laten springen - herpagineert nu enkel nog als het aantal blokken
  echt veranderde.
  (`QuotePreview.razor`).
- **Een tikje op de sleepgreep** (⠿) kon een groep ongewild één plaats verschuiven - een minimale sleepafstand
  (6px) voorkomt dat nu.
  (`QuotePreview.razor`).
- **"Merkloos"-vinkje** zette het merk niet op het vaste stock-merk "Merkloos", waardoor de
  omschrijving-autocomplete en de stock-overname de Merkloos-meubels nooit vonden - nu gekoppeld.
  (`GroupEditDialog.razor`).
- **Marge-zonder-prijs** (een legacy stockmeubel zonder aankoopprijs) blokkeerde het prijsveld blijvend op leeg,
  zonder uitweg - het prijsveld ligt nu enkel vast als de stock ook echt een prijs oplegt.
  (`GroupEditDialog.razor`).
- **Paginering** ving enkel `JSDisconnectedException` op (een andere meetfout liet de hele offertevoorbeeld
  crashen), en `available=0` (nog niet gemeten) liet elk blok een eigen, leeg blad krijgen - beide opgelost.
  (`QuotePreview.razor`, `QuotePreviewPagination.cs`).
- **Taal/tekst-opschoning** volgens `CLAUDE.md`: `index.html` stond op `lang="en"` met een Engelse crashmelding;
  stale teksten ("E-mail (om de offerte te mailen)" - mailen bestaat niet meer; een verouderde
  `roadmap-stap 10"`-verwijzing op 3 plaatsen, nu stap 19; een Stockdatabank-tooltip die een niet-bestaand
  "categorie"-veld vermeldde) zijn rechtgezet.
- **Service worker** leest nu zelf zijn basispad uit zijn eigen scriptlocatie i.p.v. een hardgecodeerd pad dat de
  CI-pipeline met een kwetsbare `sed`-patch moest aanpassen - die patch is overbodig en verwijderd.
  (`service-worker.published.js`, `deploy-pages.yml`).

Niet (automatisch) aangepakt:
- **Dubbele blok-opmaak** in `QuotePreview.razor` (de meetversie en de echte paginaversie van elk blok staan
  bijna identiek twee keer uitgeschreven) - een "Laag"-bevinding (complexiteit/duplicatie, geen bug). Bewust niet
  aangepakt: dit is het meest afdrukkritische onderdeel van de app, een samenvoeging zou zonder browsertest te
  riskant zijn om blind door te voeren.
- Automatische tests voor de Blazor-componentlogica (o.a. de Merkloos-koppeling, de marge-zonder-prijs-fix en de
  conflict-check hieronder) zijn niet toegevoegd: dat vereist bUnit, wat nog niet in gebruik is in dit project -
  deze fixes zijn manueel gecontroleerd i.p.v. automatisch getest.

**Bevinding 14 (productbeslissing) - besproken met Diego 2026-12-19, beide onderdelen opgelost**:
- (a) De conflict-check in `GroupEditDialog.Save()` controleerde alle regels, ook ongewijzigde, en vuurde daardoor
  soms onnodig (bv. meteen na "Dupliceren" van een hele offerte, waar elke regel het conflict van de originele
  offerte erft zonder dat de gebruiker hier al iets aanpaste). Opgelost: een momentopname van merk+omschrijving
  bij het openen van de dialoog (`_originalLineIdentity`) laat Save() enkel nog waarschuwen voor een regel die de
  gebruiker in deze sessie zelf aan het conflicterende item liet verwijzen.
  (`GroupEditDialog.razor`).
- (b) `LearnFromQuoteAsync` voegde getypte merken/meubels nog automatisch toe aan de stock, wat botste met §4
  punt 50 ("nieuwe stock enkel via het stockscherm zelf"). Opgelost: de methode (en haar aanroep in
  `QuoteEditor.razor`, en haar 4 tests) is volledig verwijderd - nieuwe merken/meubels moeten nu altijd bewust via
  het lijstbeheer of de stockdatabank toegevoegd worden.

**Tweede externe audit (2026-12-19) - resultaat en opvolging**: een nieuwe, onafhankelijke Claude-sessie (Opus 5.5)
deed opnieuw een code review en testdekking-analyse, nu met extra aandacht voor klanten, stockdatabank, back-up,
de offerteberekeningen, de controle vóór afdrukken en de JS-interop. Bevindingen met code H1-H3 (hoog), M1-M12
(middel) en L1-L14 (laag). Productbeslissingen, besproken met Diego op 2026-12-19: "Merkloos" komt niet op de
offerte; een Angular-back-up wordt duidelijk geweigerd; bij een klant met dezelfde naam maar andere gegevens vraagt
de app eerst; de controle vóór afdrukken blokkeert ook een dienst zonder omschrijving, een uurtarief zonder uren,
een regel zonder omschrijving en een korting ≥ prijs/negatieve prijs. Elke fix is een eigen commit met
regressietests; bij elke stap ook gecontroleerd in de browser (headless Edge via CDP).
- **H1 - onleesbare opslag werd stil overschreven**: één onleesbare waarde (bv. een beschadigde offerte) liet de
  app met een lege lijst starten, en de volgende "Opslaan" wiste dan alle offertes (idem stockdatabank: vervangen
  door de demolijst; idem klanten). Nu: offertes, klanten, groepen en meubels worden element per element
  ingelezen; wat onleesbaar is, wordt eerst ongewijzigd apart bewaard in `aldente.onleesbaar`
  (`Services/Veiligheidskopie.cs`, `Models/OnleesbaarStuk.cs`) en gaat mee in elke back-up (`QuoteBackup.Onleesbaar`).
  Lukt zelfs die kopie niet (opslag vol), dan weigert het bewaren liever dan te overschrijven. Bij het opstarten
  verschijnt een melding. Ontbrekende (null-)velden in een ingelezen offerte worden aangevuld
  (`Models/QuoteHerstel.cs`) i.p.v. later de app te laten crashen. Tests: `VeiligheidskopieTests.cs`.
- **H2 (+ L4) - twee vensters: een bewerking of verwijdering ging verloren**: de fix van de vorige audit voegde bij
  het bewaren enkel offertes/klanten/meubels met een *onbekend* Id uit de opslag toe; een offerte die venster B
  bewerkte (of venster A verwijderde) werd bij de volgende bewaaractie in het andere venster stil teruggezet naar
  de oude momentopname. Nu is de opslag leidend: elke bewaaractie leest eerst de actuele opslag en past daar haar
  eigen wijziging op toe (`QuoteRepository.ActueleLijstAsync`, `ClientStore.VernieuwAsync`,
  `CatalogStore.VernieuwGroepenAsync`/`VernieuwMerkenAsync`) - ook een hernoemd merk komt zo niet meer dubbel
  terug, en een back-up inlezen houdt rekening met wat een ander venster ondertussen bewaarde. Wat al op het
  scherm staat in een ander venster wordt pas bijgewerkt bij de volgende eigen bewaaractie daar (geen live
  synchronisatie - bewust niet gebouwd). Tests: `TweeVenstersTests.cs`.
- **H3 + M1 - bedragen incl. btw klopten niet op de offerte**: in de incl.-btw-modus stonden de diensten nog
  excl. btw op de offerte (terwijl het totaal ze wel ×1,21 meetelde), en de bedragen incl. btw werden niet op
  centen afgerond (€ 160,92 × 3 gaf € 482,75). Nu: elk bedrag incl. btw wordt per stuk/regel op centen afgerond
  (`QuoteCalculations.Cent`), diensten en extra regels hebben een eigen `ServiceLineTotalInclVat`/
  `ExtraLineInclVat` die zowel de weergave als het totaal gebruiken, een uurtarief × uren wordt ook op centen
  afgerond, en een vast kortingsbedrag incl. btw is exact "oude prijs - nieuwe prijs". Het totaal is zo altijd
  exact de som van wat op de offerte staat. Tests: `BedragenInclBtwTests.cs`.
- **M8 - "In afwachting" met een al ingevulde prijs**: de oude prijs bleef op de offerte staan én meetellen in
  het totaal, terwijl het prijsveld grijs werd. Nu rekent alles met `QuoteCalculations.EffectivePrice`/`HasPrice`
  (null zolang de regel in afwachting staat): de offerte toont enkel "in afwachting" en de regel telt niet mee;
  de ingevulde prijs zelf blijft bewaard voor als het vinkje weer uitgaat.
- **L7 - prijs vastgezet op een waarde die niet uit de stock kwam**: na het wijzigen van het merk (of bij een
  meubel dat pas later aan de stock werd toegevoegd) bleef de oude prijs staan maar lag het prijsveld toch vast.
  De stockkoppeling zit nu in `Models/StockKoppeling.cs` (testbaar zonder browser): het merk (en het
  Merkloos-vinkje) koppelen ook opnieuw, de prijs ligt enkel vast als de regel echt de stockprijs heeft, en
  anders toont de groepsdialoog "wijkt af van de stockprijs" met een knop "Stockprijs overnemen".
  Tests: `PrijsInAfwachtingEnStockTests.cs`.
- **M2 - "Merkloos" stond als merk op de afgedrukte offerte** (regressie van fix 12 van de vorige audit, die het
  vinkje aan het vaste stock-merk koppelde): "Merkloos - Tafelblad". Beslist met Diego: "Merkloos" komt nooit op
  de offerte. De regeltitel zit nu in `QuoteCalculations.LineTitle` (merkloze regel = enkel de omschrijving);
  de koppeling met het stock-merk blijft intern gewoon werken.
- **M3 + L5 - back-up inlezen/maken**: de controle "is dit een Aldente-back-up?" werkte niet (`QuoteBackup.App`
  heeft die waarde al als standaard, dus elk JSON-object slaagde), een back-up van de oude Angular-app werd stil
  als "0 offertes" ingelezen, null-waarden of een te groot bestand lieten de app crashen en ongeldige JSON gaf
  een Engelstalige melding. Nu leest `Services/BackupBestand.cs` (testbaar zonder browser) het bestand onderdeel
  per onderdeel: geen Aldente-back-up of ongeldige JSON = duidelijke Nederlandse melding, een Angular-back-up =
  "back-up van de oude versie, kan niet ingelezen worden" (beslist met Diego), een onleesbare offerte/klant/meubel
  wordt apart bewaard (Veiligheidskopie) en houdt de rest niet tegen. "Back-up maken" is altijd beschikbaar,
  leest eerst de actuele opslag opnieuw in (`HerlaadAsync`, ook wat een ander venster bewaarde) en meldt enkel
  "gemaakt" als de download echt lukte. Tests: `BackupBestandTests.cs`.
- **M4 + M6 + L2 - klantenscherm, stille mislukkingen, volle opslag**: het klantenscherm laadde het
  klantenbestand niet zelf (na herladen op `/klanten`: "Nog geen klanten"); toevoegen/bijwerken van een klant,
  merk, meubel of groep met een lege of al bestaande naam faalde stil en veegde de ingetypte gegevens toch weg;
  en op een aantal plaatsen (merk verwijderen/hernoemen, meubel toevoegen, groepen in "Lijsten beheren", de ster
  "Bewaar als klant", afdrukinstellingen, een offerte verwijderen, de werkbalkvoorkeuren) liet een volle opslag
  de app crashen. Nu: het klantenscherm (en de stockdatabank) laden en herladen zelf; de store-methodes geven een
  Nederlandstalige reden terug (`Task<string?>`, null = gelukt) die getoond wordt terwijl de invoer blijft
  staan; een klant hernoemen naar de naam van een andere klant wordt geweigerd; een meubel wordt in één
  bewaaractie toegevoegd; overal een melding i.p.v. een crash; de ster geeft nu ook een bevestiging; het
  telefoonnummer wordt ook in het klantenscherm opgemaakt. Tests: `GeenStilleMislukkingenTests.cs`.
- **N1 (nieuw, gevonden tijdens het testen van M5) - lettergrootte op het scherm en in de paginering was 16 px i.p.v.
  9pt**: de openingscommentaar van `QuotePreview.razor.css` bevatte de tekst "(--front-" + "*/--back-" + "*)"; die
  "*/" sloot de commentaar te vroeg af, waardoor de browser de eerste regel (`.preview`: 9pt, Jost) stil
  weggooide. Op het scherm en in de meetcontainer stond de offerte daardoor in 16 px, terwijl `@media print` wel
  9pt gebruikte: de paginering schatte elke regel ±25% te hoog, zodat elk afgedrukt blad ±4 cm onnodige
  witruimte onderaan kreeg (en een lange offerte meer bladen dan nodig) - én het scherm was niet echt "wat je
  ziet is wat je afdrukt". Hersteld; gecontroleerd in headless Edge: meting = afdruk tot op de pixel (regel
  19,6 px in beide), een blad vult nu 818 van 820 px i.p.v. 664. Vangnet-test `CssCommentaarTests.cs`: geen
  "*/" die niet door witruimte gevolgd wordt, in geen enkel CSS-bestand. **Let op voor Diego**: de offerte
  ziet er op het scherm nu kleiner uit (zoals op papier), en een lange offerte kan op minder bladen passen.
- **M5 + L3 - paginering: vervolgtitel en margeknop**: de titel "(vervolg)" die een lange groep krijgt op een blad
  waar ze verdergaat, telde niet mee bij het verdelen over de bladen (het vervolgblad liep over; bij het afdrukken
  belandde het laatste stuk op een extra pagina), en de margeknop telde wél mee in de afdrukmeting van het
  totalenblok (terwijl ze nooit afgedrukt wordt). Nu meet een extra meetblok (`vervolg-meting`, ná alle echte
  blokken) de hoogte van een vervolgtitel, en `QuotePreviewPagination.Paginate(..., vervolgHoogte)` reserveert
  die op elk vervolgblad (ook voor de schermhoogte); de margeknop/-popover is verborgen in de meetcontainer.
  Gecontroleerd in headless Edge met 30 varianten (45-90 regels, 0-2 detailregels): voorheen tot 2 overlopende
  bladen, nu 0; aantal bladen = aantal PDF-pagina's. Tests: `PagineringVervolgTests.cs`.
- **M7 - concept stil niet bewaard bij een volle opslag**: het concept werd na elke wijziging op de achtergrond
  bewaard zonder dat een fout opgemerkt werd (en de Help belooft dat het concept altijd bewaard wordt); in
  "Opslaan" gaf dezelfde fout zelfs een crash, terwijl de offerte zelf al bewaard was. Nu toont de werkbalk een
  blijvende waarschuwing ("⚠ Concept niet bewaard: de opslag is vol ...") zolang het concept niet bewaard kan
  worden (ook in het Logboek), die vanzelf verdwijnt zodra het weer lukt. Gecontroleerd in headless Edge met een
  nagebootste volle opslag (component-logica, geen unit test zonder bUnit).
- **M9 - een "+" typen in het telefoonveld werd meteen gewist**: het veld wordt bij elke toetsaanslag opgemaakt, en
  `FormatPhone("+")` gaf een lege tekst - een internationaal nummer intypen met "+" lukte niet. Nu blijven "+" en
  de eerste twee cijfers van de landcode staan tot er meer cijfers volgen; daarna gebeurt dezelfde omzetting als
  voorheen (+32 → nationaal formaat, andere landen ongewijzigd). Gecontroleerd door echt te typen in headless Edge
  ("+32 487 87 87 27" → "04 87/87 87 27", "+31 6 1234 5678" → "+31612345678"). Tests: `TelefoonTypenTests.cs`
  (de oude test die "+" → leeg vastlegde, is aangepast).
- **M11 - controle vóór afdrukken uitgebreid** (beslist met Diego): de controle blokkeert nu ook een dienst zonder
  omschrijving, een dienst "per uur" met prijs maar zonder aantal uur (stond voorheen als "€ 0,00" op de offerte),
  een regel zonder omschrijving (meubel/model), een negatieve kostprijs of korting, en een korting die de prijs
  volledig wegneemt (€ 0,00). Een regel "in afwachting" wordt niet op zijn bedragen gecontroleerd. Let op: de
  voorbeeldofferte meldt nu ook "omschrijving ontbreekt" bij de boekenplank (die heeft enkel een merk).
  Tests: `ValidatieUitbreidingTests.cs`.
- **M12 - klant met dezelfde naam werd stil overschreven** (beslist met Diego: eerst vragen): bij "Opslaan" van een
  offerte (en bij de ster "Bewaar als klant") werden de gegevens van een bestaande klant met dezelfde naam stil
  vervangen - twee verschillende "Jan Peeters" werden één klant. Nu vraagt de app eerst of die klant bijgewerkt mag
  worden zodra adres, telefoon of e-mail verschillen (`ClientStore.ZoekMetAndereGegevensAsync`/`VerschiltVan`;
  hoofdletters, witruimte en telefoonopmaak tellen niet mee). Bij "Annuleren" blijft het klantenbestand
  ongemoeid; de offerte zelf wordt wel opgeslagen. Tests: `ZelfdeKlantnaamTests.cs`.
- **L6, L11, L12, L13 - kleinere punten**: "Alles terug naar standaard" in de afdrukinstellingen zet enkel nog
  marges en kalibratie terug, niet de schermvoorkeuren van de werkbalk (papiersoort, incl. btw, achterzijde) die de
  werkbalk dan niet meer correct toonde (L6); de laadindicator zegt "Laden" i.p.v. "Loading", de paginatitel vóór
  het opstarten is "Aldente - Offertes", en de JS-regels in het Logboek hebben hetzelfde tijdstempel als de
  .NET-regels ("2026-12-19 14:05:09") (L11); `QuoteRepository.QuoteNumbersUsing` bouwt het "al gebruikt in
  offerte"-overzicht één keer op per versie van de offertelijst i.p.v. bij elke oproep alle regels van alle
  offertes te doorzoeken (de stockdatabank roept dat per meubel bij elke toetsaanslag op) (L12); logregels vlak na
  elkaar worden na elkaar weggeschreven (`AppLogService.Wachtrij`) zodat ze elkaar niet meer overschrijven (L13).
  Tests: `KleineAuditPuntenTests.cs`.
- **M10 + L14 - Help en documentatie**: de Help-tekst klopte op meerdere punten niet meer ("je kan altijd kiezen
  om toch door te gaan" - de controle blokkeert wel; papiersoort/achterzijde "in Afdrukinstellingen" - die staan in
  de werkbalk; de stockdatabank "met categorieën" en een "overschrijfbare" stockprijs). Bijgewerkt, met ook uitleg
  over de nieuwe waarschuwingen/vragen en het belang van een geregelde back-up. In deze README: de verwijzing naar
  een onbestaande "§5 techniek" in §0 en een verdwaalde regel onder "Telefoonnummers" (vorige audit) rechtgezet.
- **L1 - versienummer in de werkbalk**: stond nog op `0.26.12.18-9` na release `0.26.12.19`; bijgewerkt bij release
  `0.26.12.19-2`. `Models/AppVersion.cs` hoort voortaan bij elke release-commit (samen met RELEASES.md).
- **L8 - hetzelfde offertenummer voor twee offertes** (Diego: "extra nummer of dergelijke"): een tweede offerte voor
  dezelfde klant op dezelfde dag (typisch na "Dupliceren") kreeg hetzelfde nummer. Nu krijgt ze een volgnummer:
  `20261219_JanPeeters_2`, `_3`, ... (`QuoteCalculations.UniekOffertenummer`). Een toegekend nummer blijft
  stabiel zolang datum en klantnaam gelijk blijven (een verstuurde offerte verandert dus niet achteraf van nummer,
  ook niet als de offerte zonder volgnummer later verwijderd wordt); vóór het opslaan wordt de opslag opnieuw
  ingelezen zodat ook nummers uit een ander venster als bezet tellen. Tests: `OffertenummerTests.cs` (ook via
  bUnit: Dupliceren in de editor).
- **L9 - btw van diensten en extra regels zelf bepalen** (Diego: "zelf btw bepalen, niet zomaar iets toekennen"):
  diensten en extra regels rekenden altijd met een vast percentage van 21% (`QuoteCalculations.VatRate`, nu
  verwijderd) - een dienst aan 6% (bv. renovatie) kon niet. Nu hebben `ServiceLine` en `QuoteExtraLine` een eigen
  `VatPercent` (veld "Btw (%)" in de diensten- en extra-regeldialoog), standaard leeg: er wordt niets automatisch
  toegekend. Zolang "Incl. btw" aanstaat is het verplicht voor elke dienst met een prijs en elke extra regel met
  een bedrag ≠ 0 (net als bij de offerteregels, zie `QuoteValidation`); excl. btw speelt het geen rol. Let op:
  offertes die incl. btw afgedrukt worden, vragen nu ook bij bestaande diensten/extra regels een percentage.
  Tests: `BtwPerDienstTests.cs` (3 bestaande tests die het vaste percentage vastlegden, zijn aangepast).
- **L10 - annuleren van een bewerkdialoog vraagt bevestiging** (Diego: "dit moet toch vragen of je het wilt
  annuleren"): "Annuleren", het kruisje en Escape gooiden de wijzigingen in een bewerkdialoog stil weg. Nu nemen
  de zeven bewerkdialogen (klant, plaats/datum, betreft, diensten, groep, extra regels, voorwaarden) bij het openen
  een momentopname, en vragen ze bij het sluiten zonder op te slaan enkel bevestiging als er echt iets gewijzigd is
  (`Components/AnnuleerBevestiging.cs`); ook "Klanten openen →" in de klantdialoog. Escape: Blazors eigen
  `preventDefault` hield de native afsluiting niet tegen (gezien in Edge), daarom zet `dialogInterop.showModal` een
  eigen `cancel`-luisteraar, enkel op dialogen met het attribuut `data-annuleer-vragen` - Escape in Help, Logboek,
  ... sluit gewoon. Losse regels verwijderen binnen een dialoog vraagt (zoals afgesproken) nog steeds niets.
  Tests: `Componenten/AnnulerenTests.cs` (bUnit); Escape gecontroleerd in headless Edge.
- **N2 (nieuw, gemeld door Diego na release 0.26.12.19-2) - margeknop bij het totaal werkte niet meer**: gevolg van
  N1 (offerte nu in 9pt): het totalenblok kwam op het scherm over de onzichtbare voettekst te liggen, die de klik
  opving; de meting telde de marges tussen de blokken niet mee, en het margepaneel werd onderaan afgesneden.
  Opgelost in commit `c6ff8f6` (volledige uitleg: §4 punt 65). Les: na een wijziging aan opmaak of meting ook de
  klikbare onderdelen onderaan een blad (margeknop, "extra regels bewerken") in de browser nalopen - dat is niet
  met unit tests af te dekken (de A4-weergave staat op 0% coverage). **Nog niet uitgebracht**: wacht op een
  release (voorstel `0.26.12.19-3`).

Bewust **niet** aangepakt bij de tweede audit (productbeslissingen of eerdere keuzes van Diego):
- Regels "in afwachting" tellen niet mee in het totaal, zonder vermelding daarvan bij het totaal (deel van L9;
  bewust zo gelaten - de regel zelf toont "in afwachting").

Testdekking na de tweede audit (release 0.26.12.19-2): 171 → 273 tests, **37,9% regeldekking** (Models 89%, Services 81%, Components 15%, Pages 18%; zie §4 "Coverage meten"). Nieuw gedekt: onleesbare opslag (`VeiligheidskopieTests`), twee
vensters (`TweeVenstersTests`), bedragen incl. btw (`BedragenInclBtwTests`), "in afwachting" en stockkoppeling
(`PrijsInAfwachtingEnStockTests`), back-up (`BackupBestandTests`), redenen i.p.v. stille mislukkingen
(`GeenStilleMislukkingenTests`), paginering met vervolgtitel (`PagineringVervolgTests`), CSS-commentaar
(`CssCommentaarTests`), telefoon typen (`TelefoonTypenTests`), uitgebreide controle (`ValidatieUitbreidingTests`),
naamgenoot-klant (`ZelfdeKlantnaamTests`) en de kleinere punten (`KleineAuditPuntenTests`). De testen gebruiken
nu één gedeelde nep-opslag (`FakeLocalStorageJsRuntime.cs`). Waar mogelijk is logica uit de componenten naar
testbare klassen verhuisd (`StockKoppeling`, `BackupBestand`, `QuoteCalculations.LineTitle`). Nog **niet**
automatisch getest: de JS-bestanden (service worker, update-detectie, meting) - die blijven manueel/in de browser
gecontroleerd. De componentlogica wordt sinds de toevoeging van bUnit (zie hieronder) wel automatisch getest.
- **bUnit toegevoegd** (na de tweede audit, op vraag van Diego): `bunit` 2.15.2 in `Aldente.Web.Tests` (MIT-licentie,
  net als zijn afhankelijkheden AngleSharp/AngleSharp.Css/AngleSharp.Diffing - gecontroleerd in de pakketten zelf;
  gratis, geen omzetdrempel; enkel in het testproject, niet in de app). Componenttests in `Componenten/`
  (`ComponentTestBasis` registreert dezelfde services als `Program.cs`, JS-interop in "Loose"-modus): de
  stockkoppeling en het Merkloos-vinkje in de groepsdialoog, de melding bij een dubbele klantnaam (invoer blijft
  staan), en de conceptwaarschuwing in de editor bij een volle opslag. `UpdateCheckService` is daarvoor ook
  synchroon opruimbaar gemaakt (`IDisposable`).

**Van de Angular-legacy (App/README.md §6), nog te beslissen of/hoe in Blazor**
- ~~**Merk per regel i.p.v. per groep**~~ — **al in orde**: merk/meubel staat al per regel in Blazor, dit punt
  kwam uit de legacy en is hier niet meer van toepassing.
- ~~Lettertype **Spectral** voor de A4-weergave~~ — **al opgelost**: **Jost** wordt consistent gebruikt (zie §4
  punt 15), geen Georgia/serif-terugval meer.
- ~~**Telefoonformaat** voor vaste nummers~~ — **opgelost**, zie §4 punt 61.
- ~~Op een vervolgpagina de **groepstitel herhalen** ("(vervolg)")~~ — **opgelost**, zie §4 punt 61.
- Laatste groep en de totalen **samen houden** op één blad — **bewust (nog) niet aangepakt** (op vraag van
  Diego): bevestigd een reëel, bestaand verschil (totalen kunnen af en toe alleen op een nieuw blad
  terechtkomen), maar blijft voorlopig zo.
- ~~**Afdrukinstellingen (`aldente.print`) meenemen in de back-up**~~ — **opgelost**, zie §4 punt 61 (en bleek
  bij het nalezen ook het **klantenbestand** te missen, dat is mee opgelost).
- ~~Bij dezelfde klant op dezelfde dag is het offertenummer gelijk (het technische `Id` is wel uniek); eventueel
  een volgnummer toevoegen~~ — **opgelost** bij de tweede audit (L8): een volgnummer `_2`, `_3`, ... (zie hoger).

**Nieuwe ideeën van Diego (`notas.txt`) — uitgeklaard, zie roadmap §6 punten 10-16, 17-18 en 20**
Alle punten uit `notas.txt` zijn besproken en als concrete roadmap-stappen vóór (punten 10-16), nog vóór de
gedeelde opslag (punten 17-18, toegevoegd 2026-12-17: marge-analyse en incl./excl. btw) en ná de gedeelde opslag
(punt 20) geplaatst — zie §6 voor de volledige lijst. Details per punt:
- ~~**Lettertype**~~ (§6-10) — **klaar**, zie §4 punt 15.
- ~~**Financiële velden per regel**~~ (§6-11) en ~~**Korting per regel/stuk**~~ (§6-12) — **klaar**, zie §4 punt 16.
- ~~**Variant-checkbox per regel**~~ (§6-13): dit **is** de vroeger verwijderde "variant"-functie, nu duidelijker
  omschreven — telt niet mee in het totaal, duidelijk gemarkeerd op de offerte als variant. **Klaar**, zie
  §4 punt 17.
- ~~**Dienstenregels**~~ (§6-14): eigen sectie boven de prijsberekening, los van de meubel-groepen (omschrijving +
  prijs of prijs/uur), telt wel mee in het totaal. **Klaar**, zie §4 punt 17.
- **Offertenummer laten bevestigen door "Big B"**: **vervalt als apptaak** — Diego regelt dit zelf rechtstreeks
  met de persoon in kwestie.
- ~~**Klantenbestand**~~ (§6-15): tabel met klanten om sneller een nieuwe offerte te starten. **Klaar**, zie
  §4 punt 18.
- ~~**Interactieve invoer**~~ (§6-16): klik-op-de-plaats-zelf-invullen i.p.v. het zijformulier. **Klaar**, zie
  §4 punten 19-23 (het zijformulier is volledig verdwenen).
- **Magazijn/stockluik** (§6-20): een hele nieuwe, aparte feature (aankoopprijs + `DateOnly`-veld voor
  historiek, raadpleegbaar vanuit de offerte) — expliciet pas **ná** de gedeelde opslag/BE gepland, bewust
  een klein, apart onderdeel, niet de hoofdfunctie van de app.
- ~~**Margeknop bij het totaal**~~ (§6-17) — **klaar**, zie §4 punt 48.
- ~~**Incl./excl. btw-checkbox naast "Afdrukken"**~~ (§6-18) — **klaar**, zie §4 punt 47.

**Gerapporteerde problemen (`notas.txt`, 2026-12-17)**
- ~~**Afdrukken is niet 1:1-schaal**~~ — **bevestigd in orde** door Diego op een echte afdruk, zie §4 punt 45.
- ~~**Klantenbestand werkt niet goed, idem stockdatabank**~~ — drie concrete oorzaken gevonden en opgelost: de
  merk-dropdown bij een offerteregel werkte niet (ontbrekende datalist, zie §4 punt 42), een opgeslagen offerte
  zette zijn klant niet automatisch in het klantenbestand (zie §4 punt 44), en in de stockdatabank kon je een
  bestaand meubel niet aan een categorie toevoegen (zie §4 punt 46 - ondertussen vervallen, de categorie-laag
  zelf is met punt 50 verwijderd).
- ~~**E-mail komt niet proper over**~~ — bleek te gaan over het e-mailadres dat nergens op de offerte zelf
  stond: nu zichtbaar onder het adres, zie §4 punt 43.

**Kleinere technische verbeteringen**
- `App/` (legacy) blijft ongewijzigd tot de Blazor-versie dezelfde functies heeft — dan pas beslissen of/hoe
  die weg mag (zie root `CLAUDE.md`).
