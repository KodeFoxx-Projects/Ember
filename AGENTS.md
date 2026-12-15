# Ember

## Prioriteiten van Yves voor 0.3

1. **Geef de rustmodus de hoogste prioriteit.** Houd de volgorde onvoorspelbaar. Vermijd bij **X** de drie laatste openingen, ook na herstart. Sla binnen één rustpauze de vier recentste scènes over. Houd kleine gebeurtenissen los van het cameraritme. Varieer ook binnen elke scène de animaties, bezoekers, muziek en cameravoering volgens plek, tijd, weer en conditie. Test meerdere keren zitten op dezelfde plek. Houd de vaste tijdlijn voor reproduceerbare testopnamen en de trailer apart van de gewone spelervaring.
2. Laat het weer geleidelijk veranderen, van motregen tot een flinke bui en van lichte tot zware sneeuw aan het Maanmeer. Varieer de wind, laat af en toe blad vallen en doe dat vaker in het Koperwoud. Dieren zoeken dekking en komen pas na het opklaren terug.
3. Laat rennen eerder honger en vermoeidheid veroorzaken. Houd beide opties apart schakelbaar in **O → Verzorging**. Test alle vier combinaties, de invloed op bewegen en het bewaren van keuzes na herstart.
4. Verfijn de 3D-modellen, vooral ogen, pupillen en oogleden. Raadpleeg per dier minimaal zes fotoreferenties én een wiki over de soort. Leg bronnen en modelkeuzes vast in de [vossenstudies](docs/FOX-STUDIES.md) en [dierenstudies](docs/ANIMAL-STUDIES.md). Controleer detail en prestaties op de drie grafische standen.

## Ontwikkeling en overdracht

- De primaire game is Godot .NET voor Apple Silicon, daarna Windows x64. Houd gameplay, assets, shaders en audio gedeeld. De lichtere Three.js-client gebruikt dezelfde modellen, werelden en tekstcatalogus.
- Gebruik voor builds de nieuwste stabiele versies van de .NET SDK, Godot .NET en Three.js. Controleer de officiële feeds met `node tools/versions.mjs check`. Werk via `node tools/versions.mjs update` bij en test zowel de macOS-game als de webversie. Kies geen previews zonder toestemming.
- Houd de versies, controlesommen en projectbestanden synchroon. Bewaar de toolchains lokaal in .tools en respecteer offline builds. Commit alleen de geselecteerde beelden voor de README in docs/media. Houd overige gegenereerde media, lokale configuratie, certificaten en tokens buiten Git.
- Begin alle C#-namespaces met `kf.ember.`. De bestaande spelcode gebruikt `kf.ember.game`. Respecteer de opgeslagen vos-ID’s en de oorspronkelijke 15 bits in het dagboek. Extra herinneringen gebruiken bit 15 t/m 24. Namen zijn gekoppeld aan vos-ID’s en reeën hebben een eigen bitmasker.
- Nederlands is de standaard. Voeg spelersteksten toe aan `game/Data/locale.txt` met Nederlands, Engels en Frans per regel. Test direct wisselen en herstarten. Houd documentatie in het Nederlands.
- Lees voor het bouwen [macOS](docs/BUILD-macOS.md) of [Windows](docs/BUILD-Windows.md). Test met `node tools/check.mjs` na assetgeneratie en met `bash tools/preview.sh` op de Mac. Start op een fysieke Windows-pc ook `Ember-Test.cmd`. Beide testroutes gebruiken een stille audiodriver. Controleer het geluid apart bij een gewone start en houd het lokale `benchmark.json` buiten Git.
- Gebruik [de ondertekeningsgids](docs/SIGNING.md) voor de lokale audit, Developer ID en notarisatie. Noteer afzonderlijk welke stappen echt zijn uitgevoerd. Controleer open hardwaretests op [het ontwikkelbord](docs/BOARD.md).
- Gebruik per push een nieuwe build in Brusselse tijd en per bètareeks een eigen releasebranch. Volg [de releaseprocedure](docs/RELEASING.md). Werk [de wijzigingen](CHANGELOG.md) en [het bord](docs/BOARD.md) bij. Publiceer alleen als de gebruiker daarom vraagt.
- Controleer bij overdracht de huidige branch, remote, gitstatus, laatste release en open tickets. In de desktopgame lopen de vijf werelden in een lus. Houd grenzen, grotposities, hoogtes en opslag gelijk in C# en Three.js. De GitHub-repo gebruikt SHA-256. Gebruik een verse clone met een recente Git-versie. Controleer met `git rev-parse --show-object-format`. Gebruik relatieve projectpaden en de lokale scripts. Laat werk van andere ontwikkelaars intact.
