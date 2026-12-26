# Eén bron voor Windows, macOS en web

Wie de oren van de haas wil veranderen, werkt in [resident-models.json](../game/Data/resident-models.json). De Windows- en Mac-app lezen dat bestand rechtstreeks. De browser leest dezelfde data via de webserver of uit de offline HTML. Er is geen tweede tekening van de haas om bij te houden.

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

De controle vergelijkt per desktoppakket 63 bestanden met SHA-256. De offline pagina wordt gecontroleerd op twee generatoren, de diermodellen, vijf ademritmes, twee tekstcatalogi en 51 opnamen. Een opzettelijk veranderde byte in een kopie in het geheugen moet worden afgekeurd. De originele bestanden blijven intact. De ontmoetingsproef vergelijkt de posities en soorten van alle zes kaarten en test de reacties in Three.js. Controleer in het spel ook de animaties, belichting en leesbaarheid.

## Bewijs bij sluiten

Plaats op het GitHub-issue de build of commit, het gewijzigde gedrag en de geteste omgeving. Voeg een relevante uitslag toe, bijvoorbeeld een logregel, meetwaarde, schermafbeelding of een link naar de geslaagde workflow. Leg uit welke acceptatiepunten daarmee zijn afgedekt. Houd een vereiste hardwaretest open tot die echt is uitgevoerd.
