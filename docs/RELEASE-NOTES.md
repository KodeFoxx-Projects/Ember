# Ember 0.3 bèta · releasekandidaat 20261215-0736

Ga in het Koperwoud met **X** zitten. Misschien rekt de vos zich uit en kijkt hij een dwarrelend blad na. Probeer het nog eens bij het Maanmeer. Een sneeuwvlok kan precies op zijn neus belanden.

- Vijftien rustscènes met vijf rustige camerabewegingen. De vos kan zijn kin op de voorpoten leggen en even één oog openen. Pootjes wassen, slapen en de bezoekjes van de vlinder en het roodborstje komen eerder terug als je ze lang gemist hebt. De game onthoudt de laatste drie openingen, ook na opnieuw opstarten. De strijkers en harp veranderen mee met het landschap en de bui.
- Motregen, windvlagen en sneeuwbuien komen geleidelijk op en verschillen per wandeling. Na een bui wachten dieren even voordat ze hun schuilplaats verlaten.
- Sprinten maakt de vos sneller moe en hongerig. Rustig wandelen helpt om weer op adem te komen. Zet beide effecten apart aan of uit met **O → Verzorging**.
- De vossen en hun buren hebben fijnere ogen en nieuwe vacht-, veren- en vleugeldetails. De game zoekt hindernissen in de directe omgeving en past verre dieren minder vaak aan.
- Test de beeldkwaliteit met **K**. Je vindt de vijftien metingen in `benchmark.json` naast je dagboek. Gebruik **I** voor het verhaal van Yves, het buildnummer en de link om Ember te forken.

## Spelen

De [laatste publieke download](https://github.com/KodeFoxx-Projects/Ember/releases/tag/v0.2-beta.20261215-0516) is 0.2. Voor 0.3 kun je [op een Mac](BUILD-macOS.md) of [op Windows](BUILD-Windows.md) zelf bouwen vanaf `main`.

| Platform | Starten |
| --- | --- |
| Mac met Apple Silicon | Pak de Mac-zip uit en open Ember.app. Deze bèta is ad hoc ondertekend en nog niet door Apple genotariseerd. |
| Windows x64 | Pak de volledige zip uit en open Ember.cmd. De automatische speeltest op Windows 11 met een RTX 4080 is geslaagd. |
| WebGL 2 | Open het HTML-bestand in je browser. Deze lichtere versie bevat de vijf werelden, kaart, grotten, fruit, muziek en demo. De uitgebreide dieren, weerscyclus, zenmodus en benchmark horen bij de desktopgame. |

De buildscripts voor Windows en macOS kiezen nu elk hun eigen Godot-pakketten. De automatische Windows-test gebruikt stille audio. Een gewone speelsessie met geluid en een Mac-build met de nieuwe configuratie staan nog open. Bekijk de [testresultaten](BOARD.md).

[Handleiding](https://github.com/KodeFoxx-Projects/Ember/blob/main/docs/MANUAL.md) · [Wijzigingen](https://github.com/KodeFoxx-Projects/Ember/blob/main/CHANGELOG.md) · [Probleem melden](https://github.com/KodeFoxx-Projects/Ember/issues/new/choose)
