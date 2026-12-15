# Ember · ontwikkelbord

[Spelen](../README.md) · [Open tickets](https://github.com/KodeFoxx-Projects/Ember/issues?q=is%3Aissue%20is%3Aopen) · [Releaseprocedure](RELEASING.md)

**Ontwikkelversie 0.3 · build `20261215-0600`** op `main`. De [downloadbare bèta 0.2](https://github.com/KodeFoxx-Projects/Ember/releases/tag/v0.2-beta.20261215-0516) blijft apart beschikbaar. Controleer in **Over Ember** met **I** welke versie je test.

## Vier prioriteiten van Yves voor 0.3

| Prioriteit | Waar letten we op tijdens het spelen? |
| --- | --- |
| 1. Onvoorspelbaar uitrusten | **Hoogste prioriteit.** Ga meermaals met **X** op dezelfde plek zitten. Controleer dat de laatste drie openingen ook na een herstart worden overgeslagen en dat de vier recentste scènes tijdens één rustpauze niet meteen terugkomen. Ook binnen een scène variëren de animaties, bezoekers, muziek en camera met de omgeving, tijd, het weer en de conditie van de vos. |
| 2. Geleidelijk weer | Motregen groeit uit tot een bui. Aan het Maanmeer gaat lichte sneeuw over in zware sneeuw. Wind maakt af en toe blad los, vaker in het Koperwoud. Dieren schuilen en wachten tot het opklaart. |
| 3. Verzorging naar keuze | De vos krijgt bij rennen eerder honger en wordt sneller moe. Test **Honger** en **Vermoeidheid** afzonderlijk en samen onder **O → Verzorging**, ook na herstart. |
| 4. Detail en prestaties | Bekijk ogen, pupillen en oogleden van dichtbij en vergelijk de modellen in alle kwaliteitsstanden. Raadpleeg per dier minimaal zes fotoreferenties en een wiki over de soort. De bronnen staan bij de [vossen](FOX-STUDIES.md) en [andere dieren](ANIMAL-STUDIES.md). |

## Getest op de Mac met M5 · 0.3

- De keuzeproef doorliep 450 momenten in wisselende omstandigheden. Alle veertien scènes kwamen aan bod. De test controleert opeenvolgende scènes, herhaald opstaan en weer gaan zitten en het uitlezen van bewaarde openingen.
- De speeltest controleerde de sneeuwvlok op de snuit, de rekbeweging en het snuffelen in de wind. De bladeren en vuurvliegjes verdwijnen bij opstaan. De strijkers en harp pauzeren samen in de instellingen.
- Honger en vermoeidheid werken in alle vier combinaties. De dekking van de lokale boomzoekfunctie is vergeleken met de volledige lijst. Op de geteste posities bleven van 1.689.480 mogelijke controles 7.789 kandidaten over. Dit telt kandidaten voor botsingen en zegt niets over de totale beeldsnelheid.
- De uitgepakte app doorliep alle vijftien benchmarkproeven en volledig scherm bij 3420 × 2146. In de eerste automatische opname bleven enkele opeenvolgende beelden gelijk. We hebben de bijbehorende cijfers verworpen. De testscripts controleren nu ook op identieke beelden.
- Bij de herhaling op de M5 met Metal en het scherm actief waren de acht rustbeelden verschillend. Op 1920 × 1152 was het advies **100%**. De vijf werelden haalden op die stand gemiddeld 87,8 fps. De zwaarste wereld haalde 82,5 fps en de laagste waarde voor de trage frames was 50,3 fps. De test gebruikt een stille audiodriver en de game begrenst de beeldsnelheid op 90 fps. Herhaal de benchmark op het apparaat waarop je speelt.

- De SHA-256-controle van alle drie de bestanden slaagde. De 123 gedeelde bestanden zijn byte voor byte vergeleken tussen de Mac-app en het Windows-pakket. De uitvoering op Windows is nog open.

## Te controleren op andere machines

| Ticket | Volgende controle |
| --- | --- |
| [#1 · Windows x64](https://github.com/KodeFoxx-Projects/Ember/issues/1) | **Open.** Test de uitgepakte 0.3-zip op een fysieke Windows-pc met `Ember-Test.cmd`. Start daarna `Ember.cmd` voor geluid, de vijf gebieden, taal, vosnaam en het toepassen van het benchmarkadvies. Zie [Windows](BUILD-Windows.md). |
| [#2 · Developer ID en notarisatie](https://github.com/KodeFoxx-Projects/Ember/issues/2) | **Open.** De lokale audit is uitgevoerd en de optionele [hulpmiddelen voor ondertekening en notarisatie](SIGNING.md) zijn klaar. Nog te doen zijn ondertekenen met Developer ID, notarisatie door Apple en de download testen op een tweede Mac met Gatekeeper. |
| [#3 · Oudere GPU’s](https://github.com/KodeFoxx-Projects/Ember/issues/3) | **Open.** Meet op een M1-Mac en een Windows-pc met geïntegreerde GPU. Vergelijk het advies met vijf minuten spelen. Let op vacht, ogen, water bij regen, de muizensprong en de camera boven de boomgrens. |

De automatische speeltest gebruikt op beide platforms de stille audiodriver `Dummy`. Beluister stemmen, muziek en omgeving ook in een gewone sessie. De volledige test schrijft `benchmark.json` op de Mac naar `artifacts/` en op Windows naar een nieuwe map `%TEMP%\Ember-test-…\`. De gewone benchmark met **K** bewaart het rapport naast `journal.cfg`. De rapporten blijven lokaal.

## Archief · 0.2 afgerond

[#5 · Ontwikkelbord voor 0.2](https://github.com/KodeFoxx-Projects/Ember/issues/5) is afgerond. De drie open controles hierboven lopen door in 0.3.

- [x] [#4 · Interactieve Three.js-kaart en fruitnavigatie](https://github.com/KodeFoxx-Projects/Ember/issues/4). Getest met de muis en het toetsenbord in een WebGL-browser.
- [x] Bloesemdal, Duinbaai, een onregelmatige grens per wereld, tien grotpassages en 25 herinneringen.
- [x] Persoonlijke vosnamen, bewegende gewrichten, vacht, vuurstaart, natte haren, stapgeluiden en pootafdrukken.
- [x] Reeën, roodborstjes, vlinders, hazen, springende visjes en de veldmuis. Een dier kan op je reageren en je een eind volgen.
- [x] Nieuwe camerabewegingen en muziek, poetsen en slapen in de zenmodus.
- [x] Automatisch en zelf te kiezen weer, dag en nacht, waterreflecties, brede geursporen en langzamer teruggroeiend fruit.
- [x] Drie grafische profielen en een meetroute door alle vijf werelden.

### Speeltest van 0.2 · build 20261215-0516

Op een Mac met M5 en Metal doorliep de desktopgame alle vijftien metingen in de regen bij 1920 × 1152. In deze sessie was het gemiddelde in elke stand 60,0 fps. De waarde voor trage frames was 57,2 fps op 100%, 57,3 fps op 83% en 57,8 fps op 67%. De game adviseerde 100%. De aparte test voor volledig scherm op 3420 × 2146 slaagde ook. De geautomatiseerde test gebruikt een stille audiodriver.

## Overdracht

De [tickets met acceptatiecriteria](tickets.json) zijn ook offline beschikbaar. Met `node tools/tracking.mjs list` lees je de titels lokaal. Met `node tools/tracking.mjs issues` maakt een beheerder ontbrekende tickets aan. Bestaande tickets worden op titel herkend en houden hun huidige tekst. `node tools/tracking.mjs board` koppelt de tickets aan een GitHub Project als de GitHub CLI schrijfrechten voor Projects heeft.
