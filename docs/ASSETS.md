# Eén bron voor Windows, macOS en web

Wie de oren van de haas wil veranderen, werkt in [resident-models.json](../game/Data/resident-models.json). De Windows- en Mac-app lezen dat bestand rechtstreeks. De browser leest dezelfde data via de webserver of uit de offline HTML. Er is geen tweede tekening van de haas om bij te houden.

## Dezelfde wereld bij vertrek en terugkeer

De [terreingenerator](../tools/valley.mjs) levert de geometrie voor de desktopbestanden en de twee webpaden. De [achtergrondwerker](../web/worldworker.mjs) geeft kaartgegevens door aan de browser met overdraagbare buffers. De HTML-bundel sluit dezelfde broncode in. Ontbreekt de Worker, dan draait de generator op de hoofdthread. Spelersgegevens en levende objecten horen niet bij deze gegevens. De [reisproef](REIZEN-1653.md) beschrijft wat je controleert na een wijziging. Gebruik ook `node tools/generation-test.mjs` en `node tools/renderer-test.mjs`.

## De Stadsrand horen en zien

[De stadsgenerator](../tools/city.mjs) plaatst het reuzenrad, de lampen van het viaduct en het interieur van lijn 8. Windows en Mac krijgen de geometrie in `land-city.bin`. De webversie draait dezelfde generator. Godot gebruikt zes plaatselijke lichtbronnen. Three.js berekent de belichting op de grond vooraf en past die met de schemering aan.

[De geluidsgenerator](../tools/city-audio.mjs) maakt het verkeer, het avondgeluid, de tram en het viaduct. Na `node tools/score.mjs --ogg` gebruiken de twee apps en het HTML-bestand dezelfde vier mono-WAV's. De richting ontstaat tijdens het spelen. Test met `node tools/city-audio-test.mjs --web` en `node tools/city-web-test.mjs` na het bouwen van de webversie. Draai ter plekke een halve slag, ga zitten, loop de grot in en verlaat het gebied. Controleer met een hoofdtelefoon ook de balans en of de stad stilvalt bij het verlaten.

## Oogst per gebied

In [valley.mjs](../tools/valley.mjs) kiest `cropKind` de vrucht per vindplaats. Het soortnummer van de oude interactie blijft bepalen of de vos plukt of een boom schudt. De lijsten `crops` en `cropLabels` volgen de 37 vindplaatsen in de kaart. Godot leest ze uit de kaartbestanden en de browser uit dezelfde generator. De veldgids gebruikt de bestaande soortnamen als vaste sleutels. De Stadsrand en het Koperwoud gebruiken ieder een eigen oogstklok per vrucht.

Controleer na een wijziging eerst `node tools/geometry.mjs`, `node tools/web.mjs` en `node tools/check.mjs --ogg`. De laatste proef vergelijkt de steeltjes met de takken en de soort en positie met de pakketgegevens. Met `node tools/orchard-visual.mjs` krijg je in `artifacts/orchard` drie vergelijkingsbladen. Controleer ook twee exemplaren van dezelfde soort in hetzelfde gebied. De proef gebruikt de echte modelgegevens en een neutrale belichting.

Speel daarna met `node tools/harvest-camera-test.mjs` het lokale HTML-bestand in Chromium. De proef gebruikt dezelfde browser als de telefoonproef. Bekijk de 18 beelden in `artifacts/orchard/play`. Per wereld zie je de eerste struik, de plukactie en de dichtstbijzijnde fruitboom vanaf die struik. Controleer of takken en aanwijzingen de snuit vrijlaten. Beoordeel de Zonvallei direct na de start. Een nieuwe reis naar dezelfde wereld kon een fout bij het opbouwen van de eerste kaart maskeren.

## Waar wijzig je iets?

| Onderdeel | Bron | Toepassing |
| --- | --- | --- |
| Vijf vossen, terrein, planten, fruit, ijs, grotopeningen | [valley.mjs](../tools/valley.mjs) | [geometry.mjs](../tools/geometry.mjs) schrijft voor Godot de geïndexeerde meshes en kaartgegevens in zeven binaire bestanden. Three.js roept dezelfde generator aan. Zo hoeft een telefoon niet alle zes kaarten te downloaden bij het opstarten. |
| Skyline, tram, viaduct, stadspark | [city.mjs](../tools/city.mjs) | Dezelfde uitbreiding op de kaart van Koperwoud in beide engines. De vijf vondsten van de Stadsrand hebben eigen sleutels. |
| Veertien ontmoetingen | Functie `encounters` in [valley.mjs](../tools/valley.mjs) | Soort en coördinaten staan in de kaart. [Greetings.cs](../game/Source/Greetings.cs) en [residents.mjs](../web/residents.mjs) lezen ze. De eerste plek ligt bij de start, de andere bij de tweede en vierde stenen. |
| Haas en ree | [resident-models.json](../game/Data/resident-models.json) | Beide clients gebruiken dezelfde kleuren, lichaamsdelen, oogdetails en profielen. Posities zijn in meters ten opzichte van het gewricht, hoeken in radialen, vooruit is −Z. |
| Veldgids en bediening | [fieldnotes.txt](../game/Data/fieldnotes.txt), [locale.txt](../game/Data/locale.txt) | Dezelfde teksten in NL, EN en FR. De sleutel blijft bij de ontdekking horen. Voeg nieuwe kaarten achteraan toe. |
| Ademlicht en gesproken begeleiding | [breathing.json](../game/Data/breathing.json), [Guide](../game/Data/Guide/) | Een rij bevat de titel, beide tijden, twee opnamecodes, twee aanwijzingen, uitleg, link en bronnaam. Controleer in drie talen dat de stem eindigt voor de fase wisselt. |
| Muziek en effecten | [score.mjs](../tools/score.mjs), [web.mjs](../tools/web.mjs) | De desktopmix gebruikt Vorbis. Web gebruikt een selectie uit dezelfde audiobronnen, met kortere mono-effecten in de offline versie. |

## Welke verschillen blijven bestaan?

Godot deelt ook de shaders, animatiecode en audiomix tussen Windows en macOS. De browser heeft een eigen renderer, animaties en lichtere effecten. De geometrie van ondergrondse kamers en sommige kleinere dieren, zoals vogels en vlinders, wordt nog per engine opgebouwd. De webgids toont de gevonden kaarten. Het dagboek en je ontdekkingen blijven lokaal per apparaat.

## Verificatie

Voer na een wijziging in de kaartgenerator `node tools/geometry.mjs` en `node tools/check-paths.mjs` uit. Bouw de offline pagina met `node tools/web.mjs`. De volgende opdrachten werken na de [Windows-build](BUILD-Windows.md) of de [Mac-build](BUILD-macOS.md).

```sh
node tools/check.mjs --ogg
node tools/residents-test.mjs
node tools/assets-test.mjs
```

Geef voor een pakketcontrole een of meer uitgepakte mappen mee aan `node tools/assets-test.mjs`. Gebruik op Windows de map `Ember/Valley/Data` uit de zip en op macOS `Ember.app/Contents/Resources/Valley/Data`. De [releaseworkflow](../.github/workflows/beta.yml) voert dit na het uitpakken uit.

De controle vergelijkt per desktoppakket 67 bestanden met SHA-256. De offline pagina wordt gecontroleerd op twee generatoren, de diermodellen, vijf ademritmes, twee tekstcatalogi, 51 opnamen en vier stadsgeluiden. Een opzettelijk veranderde byte in een kopie in het geheugen moet worden afgekeurd. De originele bestanden blijven intact. De ontmoetingsproef vergelijkt de posities en soorten van alle zes kaarten en test de reacties in Three.js. Controleer in het spel ook de animaties, belichting en leesbaarheid.

## Bewijs bij sluiten

Plaats op het GitHub-issue de build of commit, het gewijzigde gedrag en de geteste omgeving. Voeg een relevante uitslag toe, bijvoorbeeld een logregel, meetwaarde, schermafbeelding of een link naar de geslaagde workflow. Leg uit welke acceptatiepunten daarmee zijn afgedekt. Houd een vereiste hardwaretest open tot die echt is uitgevoerd.
