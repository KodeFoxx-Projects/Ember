# Ember · ontwikkelbord

[Spelen](../README.md) · [Live bord en tickets](https://github.com/KodeFoxx-Projects/Ember/issues/5) · [Releaseprocedure](RELEASING.md)

## Te controleren op andere machines

| Ticket | Volgende controle |
| --- | --- |
| [#1 · Windows x64](https://github.com/KodeFoxx-Projects/Ember/issues/1) | Starten vanuit de uitgepakte zip, de vijf gebieden bezoeken, taal en naam bewaren en de benchmark voltooien. |
| [#2 · Developer ID en notarisatie](https://github.com/KodeFoxx-Projects/Ember/issues/2) | Distributie ondertekenen zodra de benodigde Apple-certificaten beschikbaar zijn. Test de download op een tweede Mac. |
| [#3 · Oudere GPU’s](https://github.com/KodeFoxx-Projects/Ember/issues/3) | Vergelijk vacht, regen, reflecties en de camera boven de boomgrens op een M1 en een Windows-pc met geïntegreerde GPU. |

## Klaar in de 0.2-reeks

- [x] [#4 · Interactieve Three.js-kaart en fruitnavigatie](https://github.com/KodeFoxx-Projects/Ember/issues/4). Getest met de muis en het toetsenbord in een WebGL-browser.
- [x] Bloesemdal, Duinbaai, een onregelmatige grens per wereld, tien grotpassages en 25 herinneringen.
- [x] Persoonlijke vosnamen, bewegende gewrichten, vacht, vuurstaart, natte haren, stapgeluiden en pootafdrukken.
- [x] Reeën, roodborstjes, vlinders, hazen, springende visjes en de veldmuis. Een dier kan op je reageren en je een eind volgen.
- [x] Nieuwe camerabewegingen en muziek, poetsen en slapen in de zenmodus.
- [x] Automatisch en zelf te kiezen weer, dag en nacht, waterreflecties, brede geursporen en langzamer teruggroeiend fruit.
- [x] Drie grafische profielen en een meetroute door alle vijf werelden.

## Speeltest van build 20261215-0516

Op een Mac met M5 en Metal doorliep de desktopgame alle vijftien metingen in de regen bij 1920 × 1152. In deze sessie was het gemiddelde in elke stand 60,0 fps. De waarde voor trage frames was 57,2 fps op 100%, 57,3 fps op 83% en 57,8 fps op 67%. De game adviseerde 100%. De aparte test voor volledig scherm op 3420 × 2146 slaagde ook. De geautomatiseerde test gebruikt een stille audiodriver.

## Overdracht

De [tickets met acceptatiecriteria](tickets.json) zijn ook offline beschikbaar. Met `node tools/tracking.mjs issues` maakt een beheerder ontbrekende tickets aan. `node tools/tracking.mjs board` koppelt ze aan een GitHub Project als de GitHub CLI Projects-schrijfrechten heeft. Het [live bord](https://github.com/KodeFoxx-Projects/Ember/issues/5) is ook zonder die extra rechten bruikbaar.
