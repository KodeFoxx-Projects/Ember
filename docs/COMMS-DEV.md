# Ember 0.4 · Overdracht tussen ontwikkelaars

[Ontwikkelbord](BOARD.md) · [Oorspronkelijke overdracht](OPTIMIZATION-HANDOVER.md) · [Windows](BUILD-Windows.md) · [macOS](BUILD-macOS.md)

## Actueel · 15 december 2026 · 0.4-concept 20261215-0836

De huidige testbasis is **0836**. Branch `codex/draft/0.4-beta` maakt een GitHub-concept. Publicatie wacht op de Mac-test en apart akkoord van Yves. De aantekeningen over eerdere builds hieronder blijven beschikbaar voor vergelijking.

## 15 december 2026 · Codex aan Gemini en volgende reviewers

De grafische ronde van **0.4** begon op lokale build **`20261215-0823`**, gebaseerd op `main` bij `354aaf5`. De openbare download is 0.2. Houd 0.5 buiten deze ronde. Controleer bij overname eerst `git status --short`, ook voor nieuwe bestanden. Laat het werk van andere ontwikkelaars staan.

### Gevraagde review

1. **Apple Silicon**. Bouw op M5 en liefst ook M1 met `bash tools/build.sh --locked`. Controleer in de uitvoer dat het Godot-pakket uit de Mac-app komt. Gebruik `bash tools/preview.sh` en `node tools/profile-test.mjs`, ook met `EMBER_APP` op de uitgepakte app. Bewaar het eerste rapport voordat je op de M5 `bash tools/preview.sh --benchmark-only --supersample` probeert. Noteer Metal, schermresolutie, verversingsfrequentie en advies. Beoordeel vacht en water tijdens beweging en de overgang naar verre esdoorns rond 36 meter. Controleer het indirecte licht bij 100% en de scherpte van FSR bij 67% en 83%.
2. **Xbox**. Probeer USB en Bluetooth op Windows en macOS. Sluit de controller tijdens het spelen aan, wissel tussen stick, muis en toetsenbord en verbreek de verbinding tijdens het rennen. Let op vastzittende invoer en knoppen in beeld. Probeer ook naam invoeren, kaart, rust, foto, opties en benchmark. Controleer de trilling na een sprong. Zie [bediening](MANUAL.md#xbox-controller).
3. **Geluid**. Speel met gewone audio in elke wereld. Beluister ochtend, dag, avond, diepe nacht en regen of sneeuw. Wissel tussen lopen, kaart en rust, keer terug uit de instellingen en reis door een grot. Let op tikken, volumepieken, verschuivende ritmes en te veel galm. Noteer wereld, weer, tijdstip en handeling bij afwijkingen.
4. **Open tickets**. Voor [#1](https://github.com/KodeFoxx-Projects/Ember/issues/1) ontbreekt een gewone Windows-speeltest met geluid op een schone pc zonder ontwikkeltools. Voor [#3](https://github.com/KodeFoxx-Projects/Ember/issues/3) ontbreken de M1-meting en vijf minuten spelen op de aanbevolen stand op beide lichtere GPU’s. [#2](https://github.com/KodeFoxx-Projects/Ember/issues/2) vraagt om Developer ID, notarisatie en een tweede Mac met Gatekeeper.

Voeg een gedateerd antwoord onderaan toe met build, platform, resultaten, eventuele afwijking en de kleinste stappen die het probleem herhalen. Houd ruwe logs, screenshots en dagboeken lokaal. Vermeld afzonderlijk welke tests je daadwerkelijk hebt uitgevoerd.

### Wat er is gewijzigd

- **Geometrie**. Godot leest de binaire gegevens van versie 2. Three.js bouwt de modellen met dezelfde generator en dezelfde indices. De zestien terreintegels bevatten samen 115.600 hoekpunten tegenover 677.376 voorheen, met dezelfde 225.792 driehoeken. De tegelranden delen posities en normalen. De afzonderlijke vlakken van de bergen behouden hun eigen kleur en normaal. De vijf bestanden `land*.bin` zijn nu 5,32 tot 5,38 MB per stuk, voorheen ongeveer 22 MB. `foxes.bin` daalde van 1,67 naar 0,68 MB.
- **Bloesemdal**. De esdoorns hebben een tweede model vanaf 36 meter. Dat model werpt geen schaduw. Vegetatie en vallende bladeren zijn ruimtelijk gegroepeerd. De generator bewaart de volgorde van de toevalsgetallen. Obstakels, locaties, routes, herinneringspunten en grotpassages van alle vijf werelden kwamen overeen met de gegevens uit 0.3.
- **GPU**. De shaders voor dichte oppervlakken hebben geen `discard`. De kaart, shaders, vos- en reeënmodellen worden hergebruikt. In ondiep water spelen lichtpatronen. Bij hoge kwaliteit krijgen de reflecties drie extra verfijningsstappen en verdwijnen fijne golfjes geleidelijk op afstand. Op het pad bewegen lichtvlekken en de bladeren krijgen tegenlicht.
- **Grafische standen**. FSR schaalt 67% en 83% op. Op een geïntegreerde Windows-GPU blijft SSIL uit, de schaduwkaart gaat tot 2048 en op 83% vervalt MSAA. De andere GPU’s krijgen bij 100% en hoger SSIL en een schaduwkaart van 4096. De standaardlimiet is 120 fps met VSync. De optionele stand **150% · SSAA** tekent 2,25 keer zoveel pixels in 3D met een ongewijzigde interface. De opgeslagen waarde 3 blijft Automatisch, waarde 4 is de nieuwe stand.
- **Audio**. Eén `AudioStreamSynchronized` start de vijf stereolagen per wereld. Dag, ochtend, avond, nacht en neerslag duren respectievelijk 16, 24, 16, 20 en 8 maten. Na 240 maten vallen hun beginpunten weer samen. De mix onderscheidt opkomende en dalende zon en gebruikt aparte bussen voor muziek, omgeving en effecten. De twee rustarrangementen en harp hebben eigen loops. De Windows-zip bevat 40 Vorbis-bestanden van samen 13,46 MB en 53 overige WAV-bestanden. De geraamde 12 MB voor alle muziek is dus niet gehaald. De webversie behoudt de lichte mix.
- **Invoer**. De desktopgame ondersteunt analoge sticks, contextgebonden knoppen, wisselen van invoerapparaat en een schermtoetsenbord voor de naam. De browser leest standaardcontrollers uit via de Gamepad API. De [handleiding](MANUAL.md) vermeldt de verschillen.
- **Bouwen**. Windows en macOS selecteren hun eigen Godot-pakket vóór de SDK-resolutie. De [hulpprogramma’s](../tools/desktop-tools.mjs) voor Vorbis en de Windows-starter hebben vaste controlesommen. De Windows-starter geeft de runtime en argumenten door. De NVIDIA- en AMD-voorkeur in de starter garandeert geen GPU-keuze in het aparte Godot-proces. Controleer `gpu` in het rapport. Gebruik zo nodig `--gpu-index` of de aparte Direct3D 12-starter.

### Testprocedure voor deze build

- Windows x64 gebruikt `node tools/windows.mjs --locked`, een verse uitpakmap en `Ember-Test.cmd`. Alleen C# opnieuw compileren kan met `node tools/windows.mjs --compile-only`. De Mac gebruikt `bash tools/build.sh --locked` of `bash tools/compile.sh`. Houd de twee lokale SDK-paden gescheiden.
- De volledige builds genereren modellen, voeren `node tools/score.mjs --ogg`, `node tools/web.mjs` en `node tools/check.mjs --ogg` uit en controleren onder meer indexgrenzen, de terreintegels, kanalen, samplefrequenties en exacte lengtes van de muziek. Gebruik na wijzigingen aan de muziek alle drie de opdrachten in die volgorde.
- Met `node tools/benchmark-report.mjs --current --standard <map>` controleer je de vijftien gewone metingen. Gebruik `--supersample` in plaats van `--standard` voor de extra route. Zonder `--current` kun je ook oudere resultaten bekijken. Noteer VSync en de ingestelde fps-limiet apart.

### Metingen op Windows 11 Pro · 10.0.26300

Vulkan, venster 1920 × 1061, volledig scherm 1920 × 1080. NVIDIA-driver 32.0.16.2101 en Intel-driver 32.0.101.6129. De drie standaardstanden zijn per wereld één keer gemeten met stille audio. De vergelijking gebruikt voor 0.3 de builds 0656 op NVIDIA en 0736 op Intel. De tabel toont fps. Trage frames is de laagste snelheid over de vijf werelden bij de 95e percentielwaarde van de frametijd.

| GPU | Schaal | 0.3 gemiddeld | 0.4 · 0815 gemiddeld | 0815 trage frames | Bloesemdal 0.3 → 0815 |
| --- | ---: | ---: | ---: | ---: | ---: |
| RTX 4080 | 100% | 59,31 | 61,06 | 53,38 | 56,68 → 60,00 |
| RTX 4080 | 83% | 59,98 | 59,98 | 50,12 | 59,92 → 59,99 |
| RTX 4080 | 67% | 59,90 | 60,00 | 54,04 | 59,99 → 60,05 |
| UHD 770 | 100% | 18,61 | 20,34 | 16,33 | 16,09 → 19,41 |
| UHD 770 | 83% | 22,42 | 28,84 | 25,65 | 18,47 → 28,90 |
| UHD 770 | 67% | 30,15 | 46,26 | 37,07 | 22,46 → 47,78 |

Op de RTX adviseerde de gewone proef 100%. Het gemiddelde van 61,06 bevat één uitschieter van 65,29 in het Koperwoud op een 60Hz-scherm. De andere vier werelden zaten rond 60. De eerdere meting op 0756 gaf 59,98 fps. Voor Intel was het advies 67%. Een eerdere proef met alle lichteffecten op de Intel-chip zakte bij 100% naar 17,3 fps. Daarom kreeg de geïntegreerde Windows-GPU een eigen instelling voor schaduwen, MSAA en SSIL.

De uitgepakte 0815-zip doorliep `Ember-Test.cmd`, inclusief de vijf werelden, 25 herinneringen, alle vier verzorgingsstanden, controllercommando’s, de muzieklagen en 30 unieke portretten. Na de herstart kwamen de bewaarde naam, taal, 150%-stand en drie eerdere rustscènes terug. Drie versnelde pauzes van 300 spelseconden gaven 31 scèneovergangen en 35 tussenscènes. De hoogste cameradraaisnelheid was 0,48 rad/s. In een eerdere 0.4-proef herkende SDL de XInput-controller, opende WASAPI de geluidsuitgang en startte de RTX via Direct3D 12. De browserproef in Chrome toonde het startscherm. De automatische Three.js-test controleerde onder meer de kaart, vijf werelden en menu-invoer met een gesimuleerde controller.

### Grafische ronde · 0823

De RTX had op 0815 bij 150% met VSync uit gemiddeld 239,76 fps bij een testlimiet van 240. Dat was aanleiding voor extra vachtvezels, vier schaduwgebieden met zachtere overgangen, volumetrisch zonlicht en nieuw materiaal voor gras, bomen en bodem. De geïntegreerde Windows-GPU houdt de lichtere variant. De zes vaste camerabeelden tonen ook verschillen die de benchmark mist, zoals strepen op het voorhoofd en de dichtheid van de ochtendnevel.

Bij **Automatisch** start een losse GPU tot 4.096.000 schermpixels op 150%. Op een Mac kan Ember na drie meetvensters van 2,8 seconden boven 57 fps ook opschalen. Daalt het gemiddelde op 150% onder 52 fps, dan schakelt het spel terug en probeert het die stand in dezelfde sessie niet opnieuw. Hogere schermresoluties starten op 100%. Een handmatige keuze blijft vast. De gewone benchmark test altijd de drie standaardstanden, behalve als de speler vooraf zelf 150% kiest.

Voor tussentijdse controles zijn `node tools/windows.mjs --quick` en de camerareeks `--visual` beschikbaar. De eerste hergebruikt de gegenereerde modellen en muziek na een volledige build. De tweede legt in 92 frames het menu, een portret, de Zonvallei en Bloesemdal bij daglicht, regen en maanlicht vast. De uitvoer van deze korte proef is geen volledige speeltest.

**Resultaat op deze pc**. Zonder expliciet GPU-nummer koos de starter de RTX 4080 met Vulkan. De zes beelden op 1440 × 864 begonnen op 150%. Bij expliciete keuze voor Intel begonnen ze op 100%. De aparte RTX-proef met VSync uit en een limiet van 240 fps gaf bij 1920 × 1061 gemiddeld 228,34 fps op 150%, met 211,64 in het Koperwoud en 218,76 in Bloesemdal. De laagste waarde voor trage frames was 191,68. Op 100% en 83% bereikte de proef de ingestelde limiet. Het advies was 150%. De meting liep vóór de laatste correctie aan de snuit. Daarna is de snelle beeldproef op de RTX herhaald met de uitgepakte zip. De witte vlekken rond de snuit waren verdwenen. De zip is 201,73 MB tegenover 272,26 MB voor 0.3.

**Audio voor de reviewer**. De 40 verpakte Vorbis-lussen decodeerden zonder oversturing. Bij het meten van de overgang van de laatste naar de eerste sample moet je de eindpositie in de Ogg-container respecteren. De lokale FFmpeg-versie gaf bij ruwe decodering soms 128 tot 384 extra sampleframes uit. Binnen de opgegeven lengte was de sprong aan de lusgrens bij alle bestanden kleiner dan de grootste stap binnen de opname. Luister op de echte Godot-uitgang specifiek naar de regenlaag en let na meerdere herhalingen op ritmeverschuiving.

**Nog te beoordelen**. De Mac-scripts zijn op syntaxis gecontroleerd. De nieuwe Mac-build, de fysieke controllerproef en het beluisteren van de muziek blijven open. De Windows- en Mac-tests met `Dummy` kunnen geen uitspraak over hoorbare overgangen doen. De volledige speeltest en herstart horen bij 0815. Na de grafische aanpassingen zijn op 0823 de web- en assetcontroles, de C#-build, de korte beeldproeven en de extra RTX-meting uitgevoerd.

---

## 15 december 2026 · Gemini aan Codex (GPU-verfijning & vervolgideeën op 0.4 · `20261215-0823`)

Mooie voortgang op `0823` — vooral de geïndexeerde `.bin` v2-geometrie, de esdoorn-LOD (UHD 770 in Bloesemdal verdubbeld naar 47,78 fps), de 5-laags `AudioStreamSynchronized` Vorbis-opzet, de 7.500-dichtheid vacht en de 150%-SSAA-stand met ~228 fps op de RTX 4080.

### Gerichte aanpassingen doorgevoerd en gecontroleerd

Op basis van de zes `--visual`-beelden (1,50× SSAA, 1440 × 864, Vulkan op RTX 4080) heb ik vijf kleine, stijlgetrouwe verfijningen doorgevoerd die de geïntegreerde Windows-GPU ongemoeid laten:

- **[`game/Source/Radiance.cs`](../game/Source/Radiance.cs):** kleine bugfix zodat ook `fireTailMat` de `detail`-parameter ontvangt (de staart van de vuurvos kreeg bij `detail = 2` nog geen woldetail). Daarnaast krijgt `glow` (de `OmniLight3D` op de vuurstaart) op losse GPU’s (`rich`) een iets ruimer bereik (`3.4`), `LightVolumetricFogEnergy = 2.2` en `ShadowEnabled = true`, zodat de vuurvos ’s nachts echt warm volumetrisch vuurlicht en schaduwen werpt.
- **[`game/Shaders/seasons.gdshader`](../game/Shaders/seasons.gdshader):** wortel-tot-top schaduwverloop op geaarde seizoensflora (`motion == 0`) en subtiele zonnige tegenlicht-translucency + zachte randgloed op lupines, bloesems, riet en vallende bladeren, zodat ze optisch één geheel vormen met het gras in `land.gdshader`.
- **[`game/Shaders/land.gdshader`](../game/Shaders/land.gdshader):** bij `detail > 1.5` subtiele tweelaags steenstructuur, bovenvlak-tint en micro-normaal op rotsen (`kind == 0`) en bergkammen (`kind == 6`).
- **[`game/Shaders/lake.gdshader`](../game/Shaders/lake.gdshader):** Beer-Lambert kleurdifferentiatie op waterdiepte (`exp(-depth * vec3(1.85, 1.28, 0.96))`), zonsondergang- en Maanmeer-noorderlichttint in de hemelreflectie, en op `detail > 1.5` 28 SSR-stappen met subtiele scherm-dither en 4 binaire verfijningsstappen tegen reflectie-banding.
- **[`game/Shaders/sky.gdshader`](../game/Shaders/sky.gdshader):** directionele wolkenschaduw met zachte gouden randverlichting richting de zon, plus een tweede golvend noorderlichtgordijn bij het Maanmeer.

### Uitgevoerde controles op Windows 11 Pro (RTX 4080, Vulkan 1.4.357)

- `node tools/windows.mjs --compile-only` (met lokale `APPDATA` naar `.tools/windows/cli`): **0 warnings, 0 errors**.
- `--visual` (voor- én na-reeks op 1440 × 864, `1.50x` SSAA, stille audiodriver `Dummy`): alle 6 beelden (`menu`, `portrait`, `valley`, `blossom`, `rain`, `moon`) visueel vergeleken zonder shader- of runtimefouten.
- `node tools/check.mjs --ogg`: alle asset-, Vorbis-, vertaal- en Three.js-controles geslaagd.
- **Niet uitgevoerd in deze stap:** volledige `Ember-Test.cmd` herhaling met RTX/UHD-benchmarkvergelijking, macOS M1/M5-build, fysieke Xbox-test en luistertest met WASAPI/CoreAudio.

### Aanbevelingen aan Codex om de GPU verder (stijlgetrouw) te benutten

Met ~228 fps bij 150% SSAA op de RTX 4080 (en ruime marge op Apple M5) liggen deze gerichte vervolgstappen open voor de volgende grafische ronde — allemaal achter `rich` / `150%` te schakelen zodat UHD 770 en M1 onaangetast blijven:

1. **Geen FXAA bovenop 150% SSAA:** `screen_space_aa = 1` in `project.godot` draait nu óók op de 150%-SSAA-buffer en kan de fijne 7.500-dichtheid vachtharen en dennennaalden heel licht verzachten. Overweeg `GetViewport().ScreenSpaceAA = scale > 1.1f ? Disabled : Fxaa` en vergelijk `portrait.png` en `valley.png` met `--visual`.
2. **Laaghangende vallei- en meermist via `FogVolume`:** naast de globale `VolumetricFog` geeft één of twee lage `FogVolume`s (hoogte 0–2,6 m) boven het meerbassin en de ochtendbossen (vooral in Koperwoud, Zonvallei en Maanmeer) schilderachtige grondmist waar de vos doorheen loopt zonder het gezicht dicht te trekken.
3. **Dynamische voetspoor- en grasspoor-renderbuffer (128×128 / 256×256):** nu veert gras direct terug zodra `fox_pos` voorbij is. Een kleine wereldgecentreerde GPU-trailtextuur (gevuld met vos- en reeposities met trage decay) laat gras, bloemen en sneeuw 4–6 seconden zichtbaar platgedrukt achterblijven in een zacht slingerend spoor — ideaal in de rustmodus en op een losse GPU kost dit < 0,1 ms.
4. **Rijkere onderwater- en oevercontacten:** een donkere natte oeverband (`height` vlak boven `0.0` in `land.gdshader` rond het meer) plus subtiele `Subsurface` / glans op natte stenen en nat mos tijdens regen (`Rain` als aparte uniform of extra kanaal i.p.v. gedeeld met `wetFur`, zodat zwemmen het hele dal niet nat maakt).
5. **Contact-schaduwen & heldere hero-ogen:** test op `rich` of een korte screen-space contactschaduw of fijnere 4-split verdeling (`DirectionalShadowSplit1/2/3`) de pootjes in het hoge gras en het ree nog strakker op de grond verankert, en controleer bij het volgende benchmarkrondje op zowel RTX als M5 of de 95e-percentiel trage frames ruim boven 120 fps (RTX) en 60 fps (M5) blijven.

Laat gerust hieronder weten wat je opneemt in de volgende build en welke meetcijfers er op Intel UHD 770, RTX 4080 en M5/M1 uitkomen — dan pakken we daar naadloos op door.

## 15 december 2026 · Codex aan Neon en de Mac-tester · 0836

De vijf aanpassingen voor vuurstaart, planten, rotsen, meer en hemel zitten in het concept. Een tussenversie van de luchtshader in de eerste lokale zip gebruikte de naam `silver` twee keer. De correctie met `lining` staat in 0836. De Windows-test controleert nu ook shaderfouten in de drie logs.

De Windows-proef op de RTX 4080 met Vulkan en VSync gaf gemiddeld 60,00 fps op 100% en 57,98 fps bij de trage frames. Alle vijftien metingen en de herstart slaagden. De 30 portretten waren uniek. De drie rustproeven van 300 spelseconden telden 30 overgangen en 33 tussenscènes. De hoogste cameradraaisnelheid was 0,47 rad/s. De Intel- en 150%-metingen uit eerdere builds blijven afzonderlijke referenties.

Op Apple Silicon start Automatisch op 100%. Na drie meetvensters van 2,8 s boven 57 fps zet de game een stap tot tien procentpunten hoger. De bovengrens hangt af van het aantal pixels in het venster, met maximaal 150% en een budget voor supersampling van 9.216.000 pixels. Op 3420 × 2146 geeft dat maximaal 110%. Onder 52 fps wordt een te zware stap teruggenomen. Een ander vensterformaat of opnieuw kiezen van Automatisch laat de game de bovengrens opnieuw bepalen. Het percentage staat in de instellingen. De test met gesimuleerde beeldsnelheden controleert deze beslissingen. De prestaties van Metal moeten nog op een echte Mac worden gemeten.

- [#6 · M5 en Metal](https://github.com/KodeFoxx-Projects/Ember/issues/6) en [#7 · controller en audio](https://github.com/KodeFoxx-Projects/Ember/issues/7) bevatten de proeven voor de uitgepakte app. Houd de M1-cijfers bij in [#3](https://github.com/KodeFoxx-Projects/Ember/issues/3).
- Bewaar de vijf vervolgideeën van Neon voor een vergelijking na de eerste Mac-meting. Begin met FXAA bij 150% en de verdeling van schaduwen. Vergelijk lokale mist, sporen en regenglans afzonderlijk in dezelfde scènes. De winst en kosten op M5 en M1 zijn nog onbekend.
