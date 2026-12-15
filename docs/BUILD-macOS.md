# Ember bouwen op macOS

[Startpagina](../README.md) · [Windows x64](BUILD-Windows.md) · [Spelhandleiding](MANUAL.md) · [Releases](RELEASING.md)

Deze gids is voor een **Mac met Apple Silicon**. Het app-pakket richt zich op macOS 14 of hoger en gebruikt Metal. Wil je alleen spelen, pak dan de [Mac-download](https://github.com/KodeFoxx-Projects/Ember/releases) uit. De engine en de .NET-runtime zitten in de app.

## Eerste build

Zorg voor Git, Node.js 24 of hoger, de Xcode Command Line Tools en internettoegang. Controleer in Terminal of de tools beschikbaar zijn.

```sh
uname -m
node --version
xcode-select -p
git --version
```

Verwacht `arm64` bij de eerste opdracht. Ontbreken de Xcode-tools, installeer ze met `xcode-select --install`. Gebruik voor een nieuwe werkkopie de volgende opdrachten. Heb je al een kopie, open dan de hoofdmap van het project.

```sh
git clone https://github.com/KodeFoxx-Projects/Ember.git
cd Ember
node tools/versions.mjs check
bash tools/build.sh
open build/Ember.app
```

De versiecontrole meldt beschikbare updates met exitcode **2**. De gewone build haalt de nieuwste stabiele versies van de .NET SDK, Godot .NET en Three.js op. De scripts controleren de downloads, installeren de tools lokaal in `.tools/` en zetten de browsermodules in `web/vendor/`. Een losse installatie van Godot of .NET en een stap met `npm install` zijn overbodig.

De build genereert modellen, werelden en muziek, maakt `build/Ember.html`, test de Three.js-spellogica en compileert de C#-game. Als laatste bundelt en ondertekent het script `build/Ember.app` lokaal. Deze bèta is nog niet door Apple genotariseerd.

## Dagelijks ontwikkelen

Voer de opdrachten uit vanuit de hoofdmap. Sluit de vorige spelversie voordat je het app-pakket vervangt.

| Doel | Opdracht |
| --- | --- |
| De versies uit `versions.json` reproduceren | `bash tools/build.sh --locked` |
| Opnieuw bouwen met de al geïnstalleerde tools en modules | `bash tools/build.sh --offline` |
| Na een C#-wijziging alleen compileren en de app opnieuw bundelen | `bash tools/compile.sh && bash tools/package.sh` |
| Na een wijziging in shaders of vertalingen de app opnieuw bundelen | `bash tools/package.sh` |
| Browserpakket vernieuwen en testen met bestaande assets | `node tools/web.mjs && node tools/check.mjs` |
| Na een volledige Mac-build ook het Windows-pakket maken | `node tools/windows.mjs` |

Gebruik na wijzigingen in `tools/valley.mjs` of `tools/score.mjs` een volledige build. De app bevat een eigen kopie van de spelbestanden. Losse bewerkingen in `game/` worden pas na opnieuw bundelen zichtbaar in de app.

## Controleren

1. Draai `bash tools/preview.sh` in een grafische sessie. De verpakte app opent op 1920 × 1152, test onder meer alle werelden, de bediening, de demo, de zenmodus en de benchmark en schakelt kort naar volledig scherm. Laat het venster met rust tot het vanzelf sluit. Je eigen dagboek blijft onaangeroerd.
2. Controleer `artifacts/engine.log` en de PNG’s in `artifacts/`. De automatisering gebruikt een stille audiodriver. Luister bij een gewone start ook naar de stemmen, het water en de overgang naar de muziek bij **X**.
3. Open `build/Ember.html` in een desktopbrowser met WebGL 2. Het Node-script test de spelregels en de ingesloten bronnen. De visuele browsercontrole doe je in de browser.
4. Optioneel maakt `bash tools/reel.sh` een gameplayvideo met muziek in `build/Ember-Preview.mp4`. Voor een tweede codering van bestaande beelden gebruik je `bash tools/reel.sh --encode`.

Met `bash tools/preview.sh --short` sla je uitsluitend de benchmark en het omschakelen naar volledig scherm over. Controleer ook `artifacts/gate.png`, `rain.png`, `sky.png`, `zen.png` en `friends.png`. Voor een korte lus uit de videoframes gebruik je na de opname de volgende opdrachten.

```bash
clang -O2 -fobjc-arc -framework Foundation -framework CoreGraphics -framework ImageIO tools/mac/teaser.m -o .tools/teaser
.tools/teaser build/Ember.gif 405 4 388 14
```

De vier getallen bepalen de breedte, de afstand tussen bronframes, het eerste frame en het aantal beelden.

## Als de build stopt

- **Er ontbreken tools of modules bij een offline build.** Draai één keer `bash tools/build.sh --locked` met internettoegang.
- **Een controlesom klopt niet.** Controleer de downloadbron en de verwachte hash in `versions.json`. Haal het getroffen archief opnieuw op en laat de controle intact.
- **C# vindt de Godot SDK niet.** Start vanuit de projectmap met de scripts. Die koppelen de lokale .NET SDK aan de NuGet-pakketten uit de bijpassende Godot-versie. Controleer of `global.json`, `NuGet.Config`, `game/Ember.csproj` en `versions.json` uit dezelfde revisie komen.

Bewaar uitsluitend de geselecteerde README-beelden in `docs/media/`. Houd de volledige opnames, andere testbeelden, lokale toolchains en binaries buiten Git. Zie [Releases](RELEASING.md) voor de bèta- en buildnummers, de releasebranch en de downloads.
