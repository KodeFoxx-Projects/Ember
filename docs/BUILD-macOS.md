# Ember bouwen op macOS

[Startpagina](../README.md) · [Windows x64](BUILD-Windows.md) · [Spelhandleiding](MANUAL.md) · [Ondertekening](SIGNING.md) · [Releases](RELEASING.md)

## Mac-compatibiliteit

Deze 0.4-build is voor **Apple Silicon** en gebruikt Metal. Kies voor bouwen en spelen bij voorkeur **macOS 15 of nieuwer**. Volgens de [ondersteuningstabel van Microsoft](https://learn.microsoft.com/en-us/dotnet/core/install/macos) ondersteunt .NET 11 macOS 15 en hoger. **Sonoma 14 is experimenteel.** De app bevat Godot en de .NET-runtime.

De arm64-starter krijgt bij het compileren dezelfde ondergrens als `LSMinimumSystemVersion` in [Info.plist](../tools/mac/Info.plist), momenteel 14.0. In [#23](https://github.com/KodeFoxx-Projects/Ember/issues/23) volgen we de melding ‘De app wordt niet ondersteund op deze Mac’. De starter van 1416 vereiste macOS 15 terwijl de app 14 vermeldde.

## Proeven voor de 0.4-kandidaat

Pak de Mac-zip uit en wijs `EMBER_APP` naar de app. Gebruik de scripts van dezelfde commit. Houd het venster vooraan. De laatste proef speelt geluid en duurt na de benchmark vijf minuten.

```bash
export EMBER_APP="/pad/naar/Ember.app"
sw_vers -productVersion
uname -m
node tools/mac/deployment-test.mjs "$EMBER_APP"
bash tools/preview.sh --city-test
bash tools/preview.sh --guide-test
bash tools/preview.sh --landscape-test
bash tools/preview.sh --walk-test
```

`deployment-test.mjs` vergelijkt de systeemvereisten van beide appbundels en controleert de arm64-code van de starter, Godot, .NET en de meegeleverde dynamische bibliotheken. Zonder app-pad draait alleen de proef met voorbeeldbestanden. Open de uitgepakte app ook via Finder op de getroffen Mac. Controleer of je na de intro een vos kunt kiezen en een wereld kunt starten. Noteer chip, macOS-versie, buildnummer en eventuele foutmelding bij [#23](https://github.com/KodeFoxx-Projects/Ember/issues/23). Controleer ondertekening en notarisatie [afzonderlijk](SIGNING.md).

`preview.sh` opent de app via macOS met `open -n -W` en houdt het scherm wakker met `caffeinate -du` tot de app sluit. Als je van venster wisselt, bepaal je zelf wanneer je terugkeert naar Ember.

Met `--city-test` controleer je de Stadsrand los van de volledige veldgidsproef. Vergelijk in `artifacts/city-test/` de beelden `city-edge.png`, `city-vista.png`, `city-map.png` en `city-guide.png`. Test **M → 6** naar dit extra gebied van Koperwoud, **M → 2** terug en **M → R** in de grot. Controleer de vijf vondsten in hoofdstuk 22 en hervat een bewaard profiel.

In `artifacts/landscape-test` horen 60 grotbeelden en 12 beelden van het Maanmeer. Vergelijk per eiland en bezoek de paren `low` en `high` met dezelfde bestandsnamen op Windows. Let bij de overgang van sneeuw naar regen op de voorgrond en de vlok op de snuit. Bij `camera mismatch` verschillen de camerastand of de beeldhoek tussen Laag en Hoog.

In `artifacts/walk-test/engine.log` staat de gekozen schaal per vijftien seconden speeltijd. Controleer het GPU-model en de resolutie. Onder `excluded unfocused` zie je hoeveel frames Ember tijdens de wandeling buiten de meting liet omdat een ander venster actief was. De route gebruikt spelcommando’s en meet de niveaus van de muziek en effecten. Test zelf ook de luidsprekers en de fysieke Xbox-knoppen. Bewaar de rapporten lokaal.

Wil je alleen spelen, pak dan de [Mac-download](https://github.com/KodeFoxx-Projects/Ember/releases/latest) uit en dubbelklik op `Ember.app` in Finder.

Controleer met **I** de versie en het buildnummer. Voor een oudere download is er de [gids van 1416](https://github.com/KodeFoxx-Projects/Ember/blob/v0.4-beta.20261215-1416/docs/BUILD-macOS.md).

Start de uitgepakte app. Controleer onder **O → Beeld → Beeldkwaliteit** het percentage bij Automatisch, eerst in een venster en daarna op volledig scherm. Laat in elke stand minstens een minuut speeltijd voorbijgaan. Noteer de uitkomst in [#6](https://github.com/KodeFoxx-Projects/Ember/issues/6). De Bluetooth- en CoreAudio-proef staat in [#7](https://github.com/KodeFoxx-Projects/Ember/issues/7).

### Xbox op een MacBook

Gebruik bijvoorbeeld een Xbox Wireless Controller met Bluetooth (1708), Series X of S, Elite Series 2 of Adaptive. Druk op de Xbox-knop, houd de koppelknop een paar seconden ingedrukt en selecteer de controller onder **Systeeminstellingen → Bluetooth**. Kijk bij een firmwaremelding op de [ondersteuningspagina van Apple](https://support.apple.com/nl-nl/111101). Voor deze verbinding hoef je geen losse SDL-bibliotheek of andere Ember-driver te installeren. De [Godot-engine gebruikt SDL 3](https://docs.godotengine.org/en/stable/tutorials/inputs/controllers_gamepads_joysticks.html) op beide desktops.

Test met de gewone app en geluid. Koppel eerst vóór de start en daarna tijdens het spelen. Test ook na slaapstand en na een vensterwissel. Controleer of **Y → RB** de ademhaling start, **LB** van ritme wisselt en **R3 → B** de uitleg opent en sluit. Verbreek de verbinding tijdens het sprinten en controleer de toetsenbordtips. Noteer de build, macOS-versie, het model, trilling en geluid in [de checklist voor de fysieke Mac](https://github.com/KodeFoxx-Projects/Ember/issues/7#issuecomment-7763313133).

De eerste volledige build haalt ook de ARM64-versie van FFmpeg op. Het script codeert de muzieklagen met `libvorbis`. Voor een Windows-zip op de Mac gebruikt het script Zig om de x64-starter te compileren. De [downloadadressen en controlesommen](../tools/desktop-tools.mjs) liggen vast. Beide programma’s blijven in `.tools/`. Volg de [controle voor Metal, geluid en controller](COMMS-DEV.md) voordat je deze build als getest op de Mac markeert.

Voor de nieuwe pictogrammen en de overgang naar de voskeuze volg je [#11](https://github.com/KodeFoxx-Projects/Ember/issues/11). Controleer de grotten met Metal en het bevroren meer via [#12](https://github.com/KodeFoxx-Projects/Ember/issues/12). Met de uitgepakte app in `EMBER_APP` kun je de intro apart testen via `bash tools/preview.sh --intro-test`.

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

De build gebruikt de Mac-tool `iconutil` voor Finder en het Dock. De build genereert modellen, werelden en muziek, maakt `build/Ember.html`, test de Three.js-spellogica en compileert de C#-game. Als laatste bundelt en ondertekent het script `build/Ember.app` lokaal. Deze bèta is nog niet door Apple genotariseerd.

## Dagelijks ontwikkelen

Voer de opdrachten uit vanuit de hoofdmap. Sluit de vorige spelversie voordat je het app-pakket vervangt.

| Doel | Opdracht |
| --- | --- |
| De versies uit `versions.json` reproduceren | `bash tools/build.sh --locked` |
| Opnieuw bouwen met de al geïnstalleerde tools en modules | `bash tools/build.sh --offline` |
| Na een C#-wijziging alleen compileren en de app opnieuw bundelen | `bash tools/compile.sh && bash tools/package.sh` |
| Na een wijziging in shaders of vertalingen de app opnieuw bundelen | `bash tools/package.sh` |
| Browserpakket vernieuwen en testen met bestaande assets | `node tools/web.mjs && node tools/check.mjs --ogg` |
| Alle lokale handtekeningen in de app controleren | `node tools/mac/sign.mjs audit build/Ember.app` |
| Na een volledige Mac-build ook het Windows-pakket maken | `node tools/windows.mjs` |

Gebruik na wijzigingen in `tools/valley.mjs` of `tools/score.mjs` een volledige build. De app bevat een eigen kopie van de spelbestanden. Het pakket controleert eerst de oorspronkelijke Godot-bundel. Voor het Dock krijgen de kopie in de app en de starter dezelfde naam, versie en hetzelfde door `iconutil` gemaakte pictogram. Zie de [twee lokale handtekeningen](SIGNING.md). Losse bewerkingen in `game/` worden pas na opnieuw bundelen zichtbaar in de app.

## Controleren

1. Draai `bash tools/preview.sh` in een grafische sessie. De verpakte app opent op 1920 × 1152, test onder meer alle werelden, de bediening, de demo, de zenmodus en de benchmark en schakelt kort naar volledig scherm. Laat het venster met rust tot het vanzelf sluit. Je eigen dagboek blijft onaangeroerd.
2. Controleer `artifacts/engine.log`, `artifacts/benchmark.json` en de PNG’s in `artifacts/`. Bekijk onder meer `about.png`, `rest-roe.png` en `rest-storm.png`. De automatisering gebruikt de stille audiodriver `Dummy`. Start de app ook normaal en luister naar de stemmen, het water en de overgang naar de muziek bij **X**.
3. Open `build/Ember.html` in een desktopbrowser met WebGL 2. Test **Over Ember** met **I** vanaf het startscherm en de instellingen. Sluit met **Esc** en controleer of je naar het juiste scherm terugkeert.
4. Optioneel maakt `bash tools/reel.sh` een gameplayvideo met muziek in `build/Ember-Preview.mp4`. Voor de aparte film over de rustmodus gebruik je `bash tools/reel.sh --rest`. Met `bash tools/reel.sh --visits` maak je `build/Ember-Momenten.mp4` met het wassen, het slapen en de twee landingen. Voor een tweede codering van bestaande gameplaybeelden gebruik je `bash tools/reel.sh --encode`.

Draai `bash tools/preview.sh --guide-test`. De proef controleert ook acht terugtochten uit de kristalgrot, het verdwijnen van de watervalgeluiden bij de uitgang en de oversteek van het ijs naar open water en terug. Deze proef controleert onder meer de oude herinneringen, 50 vindplaatsen, vijf afdalingen en terugtochten, twintig vondsten in de grotten, vijf mijnkaarten, snelreizen, twaalf fruitsoorten, de nieuwe geluidsvarianten en 32 combinaties van meditaties. Vergelijk in `artifacts/field/` de drie talen, de kaart en het beeld van Duinvlucht. Vergelijk ook `after-rain.png` en `dry-trail.png` en bekijk `frozen-lake.png`, `below-map.png`, `foundry.png`, `mine-map.png` en de beelden `spring-0.png` tot en met `spring-4.png`. De test gebruikt een eigen profiel en opent geen externe bronnen.

Vergelijk in dezelfde map `robin-offer.png` en `robin-guide.png` op Metal. Blijven de vogel en het lichtspoor herkenbaar tegen de bomen? Vergelijk daarna `choir.png` en `open-pass.png`. Start de gewone app met geluid en een [gekoppelde Xbox-controller](#xbox-op-een-macbook). Gebruik **X** bij een klanksteen en **B** om de melodie terug te horen. Test na het verlaten van de kamer ook opnieuw binnenkomen.

In de veldgidsmap staan ook `breath-pause.png` en vijftien beelden van de uitleg, van `exercise-0-0.png` tot en met `exercise-2-4.png`. Vergelijk op Retina de vijf ritmes in elke taal. Pauzeer eerst met **A**, open de uitleg met **R3** en keer terug met **B**. De begeleiding mag pas verderlopen als je opnieuw op **A** drukt. Controleer na de profielproef in `read.log` of de regel `restart at Moon Lake OK` verschijnt.

Controleer in een gewone sessie met geluid of de [veldgids](VELDGIDS.md) 23 hoofdstukken met samen 115 kaarten telt. Reis via **G** of **R3** naar een genummerde bestemming op de kaart en daarna via de gids naar een vondst in het wortelgewelf. Ga met **E** bij het blauwe licht de mijn in. Roep met **T** en controleer de lichtreactie en de muzikale echo. Probeer **G** op de mijnkaart, **E** bij de deur terug naar het gewelf en **M → R** naar buiten.

Voer ook `node tools/profile-test.mjs` uit. De app start tweemaal en maakt in een nieuwe map onder `artifacts/` een eigen testdagboek. De tweede start controleert naam, taal, herinneringen, de drie vorige openingen, de muziek en de vier combinaties van honger en vermoeidheid. Daarna volgen drie versnelde rustproeven van elk vijf spelminuten, een zonnige rustpauze zonder vaste scènevolgorde en dertig portretten. Bekijk de [verhoudingen, oogleden en modelkeuzes](REFERENCE-REVIEW.md). Deze versnelde proef meet geen fps.

Om een uitgepakte app te testen zet je voor de testopdrachten `EMBER_APP="/volledig/pad/Ember.app"`. Gebruik de broncode met hetzelfde buildnummer.

Met `bash tools/preview.sh --benchmark-only` herhaal je de snelle meting in het Koperwoud en de controle op volledig scherm. Gebruik `bash tools/preview.sh --benchmark-only --full-benchmark` of **Shift + K** voor alle vijftien metingen. Houd de app zichtbaar en actief tijdens het meten.

Bewaar eerst een kopie van `artifacts/benchmark.json` wanneer je de standaardmeting wilt vergelijken met supersampling. Met `bash tools/preview.sh --benchmark-only --supersample` meet je 150%, 100% en 83%. De twee routes controleren de build en alle vijftien combinaties van wereld en schaal. Met `node tools/benchmark-report.mjs --current` lees je het laatste rapport.

Met `bash tools/preview.sh --short` sla je de benchmark en het omschakelen naar volledig scherm over. Een eerder rapport kan dan nog in `artifacts/` staan. Controleer bij elke vergelijking de build in het rapport.

Voor een snelle controle van belichting, vacht en weer kun je zes beelden laten maken zonder de hele speeltest. Deze korte proef gebruikt de beginschaal en meet geen automatische aanpassingen tijdens een langere wandeling.

```sh
mkdir -p artifacts/visual
build/Ember.app/Contents/MacOS/Ember --resolution 1440x864 --audio-driver Dummy -- --capture "$PWD/artifacts/visual" --visual
```

### Web en telefoon

Voer na een volledige build vanuit de projectmap `node tools/web.mjs` en `node tools/check.mjs --ogg` uit. Voor de browserproef gebruikt `node tools/mobile-test.mjs` het pakket `playwright-core` in `.tools/webtest/node_modules` en de bijbehorende Chromium-versie. De proef start een lokale webserver en opent ook `build/Ember.html` offline. Bekijk de staande en liggende beelden in `artifacts/mobile/`.

Test op een echte telefoon met Safari op iOS en Chrome op Android. Stuur links en draai de camera rechts. Probeer **Doorlopen**, onderbreek met de kaart of een appwissel en controleer of de vos stopt. Tik op **Zitten → Samen ademen**. Luister in NL, EN en FR en controleer ritme, timer, pauze en hervatting. De automatische proef dempt het geluid. Noteer de uitkomst bij [#24](https://github.com/KodeFoxx-Projects/Ember/issues/24).

## Benchmark op de Mac

De gewone benchmark start je met **K** op het startscherm, bij de resolutie waarop je wilt spelen. Een volledige meting schrijft `~/Library/Application Support/Godot/app_userdata/Ember/benchmark.json` naast het dagboek. De volledige automatische test schrijft apart naar `artifacts/benchmark.json`. Beide rapporten blijven lokaal en bevatten de build, het platform, de GPU, de resolutie, drie of vijftien metingen en het advies. Een volgende volledige meting via dezelfde route overschrijft het eerdere rapport.

Wissel tijdens **K** even van app met **⌘ Tab**. Controleer of de route en de voortgangsbalk stilstaan. Keer terug naar Ember. De meting gaat verder zodra het spel weer actief is en een nieuw beeld heeft getekend. De wachttijd telt niet mee in de fps. Het veld `interruptions` in het rapport telt de onderbrekingen. Laat voor een vergelijking tussen machines de benchmark één keer zonder onderbreking lopen.

Controleer bij de volledige proef met `bash tools/preview.sh` de regel `Upscaler` in `artifacts/engine.log`. Bij 83% en 67% gebruikt Ember met Metal en Forward+ **MetalFX Spatial** als de GPU dat ondersteunt. Anders schaalt de Mac het beeld bilineair op. De proef controleert beide percentages en de terugkeer naar 100%. De melding `needs to have the same texture format as the uniform` bij een schaalwissel laat de proef mislukken. Bewaar in dat geval het logbestand met de build en het GPU-model.

Pas het advies toe en speel vijf minuten met de gewone audiodriver. Controleer ogen, vacht, regen, water en de camera bij **X**. Voor [ticket #3](https://github.com/KodeFoxx-Projects/Ember/issues/3) blijft deze vergelijking op een M1-Mac open.

## Ondertekening

Volg de [ondertekeningsgids](SIGNING.md) voor de lokale audit en de optionele stappen voor distributie. Voor [ticket #2](https://github.com/KodeFoxx-Projects/Ember/issues/2) blijven ondertekening met Developer ID, notarisatie door Apple en de downloadtest op een tweede Mac met Gatekeeper open.

## Videofragment

Voor een korte lus uit de videoframes gebruik je na de opname de volgende opdrachten.

```bash
clang -O2 -fobjc-arc -framework Foundation -framework CoreGraphics -framework ImageIO tools/mac/teaser.m -o .tools/teaser
.tools/teaser build/Ember.gif 405 4 388 14
```

De vier getallen bepalen de breedte, de afstand tussen bronframes, het eerste frame en het aantal beelden.

## Als de opname stilvalt

Opnamen wachten op een nieuw zichtbaar beeld. De benchmark en de wandeling wachten ook tot Ember het actieve venster is. Bij `Ember measurement paused` haal je het spel weer naar voren. Een automatische proef stopt na 30 seconden onafgebroken wachten met `Capture stalled`. De gewone benchmark via **K** mag zo lang gepauzeerd blijven als je wilt.

Bij `Identical captures` noemt de proef twee opnamen met exact hetzelfde beeld. Controleer of het scherm wakker is en het spel zichtbaar blijft. Herhaal de proef en gebruik alleen het rapport van een geslaagde meting. Voor de films kun je het scherm tijdelijk wakker houden met `caffeinate -du -t 260 bash tools/reel.sh` en `caffeinate -du -t 260 bash tools/reel.sh --rest`.

## Als de build stopt

- **Er ontbreken tools of modules bij een offline build.** Draai één keer `bash tools/build.sh --locked` met internettoegang.
- **Een controlesom klopt niet.** Controleer de downloadbron en de verwachte hash in `versions.json`. Haal het getroffen archief opnieuw op en laat de controle intact.
- **C# vindt de Godot SDK niet (MSB4236).** Voer `bash tools/compile.sh` uit. De regel `Godot SDK` hoort naar `Godot_mono.app/Contents/Resources/GodotSharp/Tools/nupkgs` te wijzen. Ontbreekt het pakket, draai dan `bash tools/build.sh --locked`. Het script `tools/env.sh` zet `EMBER_GODOT_NUPKGS` voordat MSBuild via `NuGet.Config` de SDK zoekt. De [Windows-build](BUILD-Windows.md) vult dezelfde variabele met een eigen pad. Controleer ook of `global.json`, `NuGet.Config`, `game/Ember.csproj` en `versions.json` uit dezelfde revisie komen.

Bewaar uitsluitend de geselecteerde README-beelden in `docs/media/`. Houd de volledige opnames, andere testbeelden, lokale toolchains en binaries buiten Git. Zie [Releases](RELEASING.md) voor de bèta- en buildnummers, de releasebranch en de downloads.
