# Aldente (offerte-app)

Dit is de root van de repo. De webapp staat in [App/](App/). De volledige projectcontext staat in **[App/README.md](App/README.md)**.

## Begin van elke sessie
1. Lees [App/README.md](App/README.md) en volg §0 ("ga verder waar we gebleven zijn"). De README is de enige bron voor afspraken, toestand, techniek en open punten.
2. Lees [RELEASES.md](RELEASES.md) voor de laatste versie.

## Vaste afspraken (altijd volgen)
- **Taal:** Nederlands (Vlaams), ook in code-opmerkingen en in de app. Geen betaalde packages.
- **Werkwijze:** samen, stap voor stap, vragen vooraf. Test elke wijziging (`npx ng build` in `App/` + controle in de browser) voor je zegt dat ze klaar is.
- **README bijwerken:** na elke inhoudelijke wijziging werk je [App/README.md](App/README.md) bij (wat klaar is, afspraken, techniek, open punten) en de korte uitleg in [README.md](README.md) als de werking verandert. Zo blijft de documentatie van hoe de software werkt actueel.
- **Releases bijhouden:** bij elke release voeg je bovenaan [RELEASES.md](RELEASES.md) een nieuwe regel toe.
  - Versienummer = `0.<maand><dag>` van de releasedatum, zonder voorloopnul in de maand, dag altijd twee cijfers. Voorbeeld: 18 november -> `0.1118`, 7 maart -> `0.307`.
  - Twee releases op één dag: voeg een letter toe (`0.1118a`, `0.1118b`).
  - Vermeld per release: datum, wat nieuw/gewijzigd/opgelost is.
  - De huidige versie is `0` (basisversie, nog geen officiële release).
- **Claude-context in de repo:** deze `CLAUDE.md`, `App/CLAUDE.md` en `App/README.md` horen mee in git. Commit ze samen met de codewijziging. Zet geen geheimen of `.claude/settings.local.json` in de repo.
- `notas.txt` bevat Diego's ruwe ideeën/wensen van de klant; gebruik het als bron voor nieuwe open punten (verwerk ze in README §6).
