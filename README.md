# Ember

**Een rustig 3D-avontuur door de ogen van een vos.** Volg een geurspoor door het hoge gras, schud een appel uit een boom of blijf aan het water zitten tot er een vlinder op je neus landt.

[Spelhandleiding](docs/MANUAL.md) · [Bèta’s en downloads](https://github.com/KodeFoxx-Projects/Ember/releases) · [Wijzigingen](CHANGELOG.md) · [Ontwikkelbord](docs/BOARD.md)

![Een rode vos springt van het bospad naar het meer in de Zonvallei](docs/media/valley.jpg)

## Je eerste wandeling

Kies een rode vos, grijze vos, poolvos, fennek of vuurvos. Druk op **Enter** en gebruik de **pijltjes**. Met **F** ruik je waar iets te ontdekken valt. **E** laat je eten, drinken of graven. Als je een veldmuis hoort, maak je met dezelfde toets een muizensprong.

| Op pad | Even stilstaan |
| --- | --- |
| ![De kaart van de vallei met fruit en vijf herinneringen](docs/media/map.jpg) | ![Een vogel begroet de zittende vos](docs/media/visitor.jpg) |
| **M** opent je kaart en dagboek. Kies een plek of een rijpe vrucht om de afstand en richting op je kompas te zien. | **X** laat je vos rusten. De camera draait door het landschap terwijl de strijkers inzetten. Roep met **T**. |

**Shift** versnelt, **spatie** springt en het muiswiel zoomt. Met **O** wissel je direct tussen Nederlands, Engels en Frans. **G** schakelt volledig scherm in. Speel op je eigen tempo. Honger en vermoeidheid vertragen je vos zonder een spelronde te beëindigen.

## Bèta 0.1

| Platform | Starten | Status |
| --- | --- | --- |
| macOS 14+ · Apple Silicon | Pak de Mac-zip uit en open `Ember.app` | Getest op Apple Silicon met Metal. Lokaal ondertekend, zonder Apple-notarisatie. |
| Windows x64 | Pak de volledige zip uit en start `Ember.cmd` | Gebundeld met Godot en .NET. Speeltest op Windows staat nog open. |
| Three.js · WebGL 2 | Open het HTML-bestand en klik om geluid te activeren | Lichtere versie met gedeelde modellen, werelden, taalkeuze, muziek en demo. |

Op desktop kun je met **D** de automatische rondleiding inschakelen. Voor een prestatiemeting druk je in het startscherm op **K**. Negen proeven vergelijken drie resoluties in de Zonvallei, het Koperwoud en het Maanmeer. Je kunt de aanbevolen instelling zelf toepassen. Standaard past Ember de 3D-resolutie tijdens het spelen aan.

## Zelf bouwen

| Doel | Gids |
| --- | --- |
| macOS-app, Three.js en gameplaytest | [Bouwen op macOS](docs/BUILD-macOS.md) |
| Windows-pakket en Three.js | [Bouwen op Windows](docs/BUILD-Windows.md) |
| Bètaversies, downloadbestanden en checksums | [Releaseprocedure](docs/RELEASING.md) |

`game/` bevat de Godot-scène, C#-code, shaders en vertalingen. `tools/` genereert de modellen, landschappen en originele muziek en bouwt de programma’s. `web/` bevat de aparte Three.js-spelloop. [versions.json](versions.json) legt de toolchains en hashes vast. De desktoprenderer gebruikt HDR-belichting en ACES-tonemapping voor SDR-uitvoer.

## Achtergrond en licenties

De kenmerken van de [poolvos](https://www.gov.nu.ca/sites/default/files/publications/2022-01/Arctic%20Fox.pdf), [fennek](https://animals.sandiegozoo.org/animals/fennec-fox) en [grijze vos](https://cpw.state.co.us/species/gray-fox) inspireerden de modellen. De vuurvos is een fantasiedier. De stemmen zijn gesynthetiseerd.

De eigen broncode valt onder de [bestaande Unlicense](LICENSE). De licenties van [Godot](https://godotengine.org/license/), [Three.js](web/vendor/LICENSE) en de meegeleverde .NET-runtime blijven van toepassing op hun eigen onderdelen.
