# Aldente (offerte-app)

Dit is de root van de repo. De app wordt herbouwd: de **actieve ontwikkeling** gebeurt in [Aldente.Web/](Aldente.Web/) (Blazor
WebAssembly, .NET/C#); de werkende versie in [App/](App/) (Angular) is **legacy** en blijft ongewijzigd staan als referentie
voor functionaliteit, tot de nieuwe versie dezelfde functies heeft. De volledige projectcontext staat in
**[Aldente.Web/README.md](Aldente.Web/README.md)** (nieuw, leidend) en **[App/README.md](App/README.md)** (legacy, afspraken/domeinkennis
blijven geldig tenzij anders vermeld).

## Begin van elke sessie
1. Lees [Aldente.Web/README.md](Aldente.Web/README.md) en volg §0 daarin. Voor domeinkennis/afspraken die nog niet overgenomen zijn, zie [App/README.md](App/README.md).
2. Lees [RELEASES.md](RELEASES.md) voor de laatste versie.

## Vaste afspraken (altijd volgen)
- **Taal:** Nederlands (Vlaams), ook in code-opmerkingen en in de app. Geen betaalde packages (let bij .NET-packages ook op licenties die boven een omzetdrempel betalend worden — meld dat expliciet vóór gebruik).
- **Werkwijze:** samen, stap voor stap, vragen vooraf, **commit per commit, feature per feature**, zodat elke stap na te lezen is. Test elke wijziging (`dotnet build` in `Aldente.Web/FE/` + `dotnet test` in `Aldente.Web/Aldente.Web.Tests/` (coverage: zie Aldente.Web/README.md §4) + controle in de browser; `npx ng build` in `App/` enkel nog als legacy-referentie) voor je zegt dat ze klaar is. **Commit nooit zelf** (git add/commit): bereid de wijziging voor, laat de gebruiker nalezen en zelf committen, tenzij hij het uitdrukkelijk vraagt.
- **README bijwerken:** na elke inhoudelijke wijziging werk je [Aldente.Web/README.md](Aldente.Web/README.md) bij (wat klaar is, afspraken, techniek, open punten) en de korte uitleg in [README.md](README.md) als de werking verandert. Zo blijft de documentatie van hoe de software werkt actueel.
- **Releases bijhouden:** een release hoort bij een **afgeronde feature of een logisch pakket wijzigingen**, **niet bij elke commit**. Commits mogen zo vaak als nodig zonder nieuwe versie.
  - **Versienummer = `0.<jaar>.<maand>.<dag>`** van de releasedatum, jaar als 2 cijfers (YY), zonder voorloopnullen bij maand en dag. Voorbeelden: 18 november 2026 -> `0.26.11.18`, 7 maart 2027 -> `0.27.3.7`. Zo blijft het nummer ook over de jaren heen eenduidig.
  - De **hoofdversie** (eerste getal) blijft `0` tot de overstap naar `1.0` (zie onder). Een gewone release verhoogt de hoofdversie dus nooit.
  - Twee releases op dezelfde dag: voeg `-2`, `-3`, ... toe (`0.26.11.18-2`).
  - Elke release: nieuwe regel bovenaan [RELEASES.md](RELEASES.md) (datum, nieuw/gewijzigd/opgelost), en zet `Aldente.Web/FE/Models/AppVersion.cs` (het nummer in de werkbalk) op hetzelfde nummer, in dezelfde release-commit. **RELEASES.md is de bron van waarheid** voor de versie. `App/package.json` blijft op `0.0.0`, want npm vereist `x.y.z` (3 delen) en past dus niet bij dit 4-delige schema.
  - De huidige versie is `0` (basis, nog geen officiële release).
  - **Zelf signaleren (proactief):** let tijdens het werk op wanneer een nieuwe versie op zijn plaats is en zeg dat zelf hardop, zonder dat de gebruiker erom vraagt. De gebruiker hoeft het dus niet aan te geven; hij/zij beslist wel of het doorgaat. Een release is op zijn plaats wanneer een feature uit README §6 of `notas.txt` af, getest en bruikbaar is, bij een duidelijke bugfix die gebruikers raakt, of bij een wijziging aan het datamodel of de opslag. Stel dan voor: "Dit lijkt me een release (`0.<jj>.<m>.<d>`): zal ik RELEASES.md en de README bijwerken?" Doe dit **niet** voor kleine tussenstappen, refactors, tekstjes of halve features.
  - **Naar `1.0`:** stel dit zelf voor zodra kalibratie op echt papier gedaan is, de echte test op printer en gsm gelukt is, de gedeelde opslag werkt (of bewust niet nodig is) en de klant de app dagelijks gebruikt. Daarna: nieuwe hoofdversie enkel bij ingrijpende wijzigingen waarbij bestaande data/werkwijze niet meer klopt.
- **Claude-context in de repo:** deze `CLAUDE.md`, `Aldente.Web/README.md`, `App/CLAUDE.md` en `App/README.md` horen mee in git. Commit ze samen met de codewijziging. Zet geen geheimen of `.claude/settings.local.json` in de repo.
- `notas.txt` bevat Diego's ruwe ideeën/wensen van de klant; gebruik het als bron voor nieuwe open punten (verwerk ze in README §6).
