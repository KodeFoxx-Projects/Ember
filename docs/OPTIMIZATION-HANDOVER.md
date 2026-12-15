# Ember · Analyse, optimalisaties & Codex-overdrachtsplan

[Startpagina](../README.md) · [Ontwikkelbord](BOARD.md) · [Windows bouwen](BUILD-Windows.md) · [macOS bouwen](BUILD-macOS.md)

> Dit is de oorspronkelijke overdracht vanuit 0.3. Lees voor de uitvoering, meetresultaten en open controles van **0.4** eerst [COMMS-DEV.md](COMMS-DEV.md). De ramingen en hardwareverwachtingen hieronder dateren van vóór de tests.

Dit document bundelt de volledige technische analyse van Ember (releasekandidaat 0.3), de reeds doorgevoerde optimalisaties op Windows x64 en macOS, en het concrete vervolgplan voor overdracht aan Codex. De opzet van het spel, de vijf werelden, de vos-ID’s, de 25 herinneringsbits en het dagboekformaat blijven volledig intact.

---

## 1. Overdrachtscontrole (huidige status)

- **Branch:** `main` (tracking `origin/main` op `https://github.com/KodeFoxx-Projects/Ember.git`, basiscommit `354aaf5`)
- **Objectformaat:** `sha256` (`git rev-parse --show-object-format`)
- **Laatste openbare release-tag:** `v0.2-beta.20261215-0516`
- **Build- en releasebestanden van eerdere commit (`354aaf5`) intact gelaten:** `CHANGELOG.md`, `NuGet.Config`, `README.md`, `docs/BOARD.md`, `docs/BUILD-Windows.md`, `docs/BUILD-macOS.md`, `game/Data/release.json`, `game/Ember.csproj`, `tools/compile.sh`, `tools/env.sh`, `tools/mac/Info.plist`, `tools/versions.mjs`, `tools/windows.mjs`.
- **Open hardwaretickets op het bord:**
  - `#1 · Windows x64` (schone pc zonder Godot/.NET + gewone geluidssessie)
  - `#2 · Developer ID en notarisatie` (macOS Gatekeeper)
  - `#3 · Oudere GPU’s` (M1-Mac en Windows-pc met geïntegreerde GPU)

---

## 2. Grondige analyse & reeds geïmplementeerde verbeteringen

### 2.1 Performance & onnodige codepaden (Windows & macOS)

| Bevinding uit code-audit | Oorzaak & impact | Status |
| --- | --- | --- |
| **Shader-recompilatie bij elke wereldwissel** | `LoadLand`, `Seasons`, `Radiance`, `Experience`, `Pond`, `Flame`, `AnimalCoats` en `Fur` lazen en compileerden bij elke `Enter(id)` opnieuw `new Shader { Code = ... }` van schijf (PSO-stutter op Vulkan en Metal). | **Geïmplementeerd:** centrale `shaderCache` in `Landscape.cs`, gedeeld door alle modules. |
| **Herladen van `foxes.bin` bij wereldwissels** | Elke wereldwissel gooide `foxParts` weg en parseerde opnieuw 1,66 MB + 35 `ArrayMesh`es. | **Geïmplementeerd:** `foxParts` en de zeven `land`-materialen worden eenmalig gebouwd en hergebruikt over wereldwissels. |
| **Hardware Early-Z / Apple Silicon HSR geblokkeerd** | `land.gdshader` bevatte `discard;` (voor gras, bloemen en overhangende takken) op één gedeelde shader voor álle 7 materiaaltypen, waardoor `ground` (225k tris), `mountain` (23k tris), `solid` en `fox` geen Early-Z / HSR konden gebruiken. | **Geïmplementeerd:** automatische splitsing in `opaque` (zonder `discard` voor terrein, bergen, rotsen en vos) en `cutout` (alleen gras, bloemen, bomen). |
| **Per-fragment `pow(COLOR.rgb, vec3(2.2))`** | Miljoenen `pow()`-instructies per frame in `land`, `fur`, `animal_coat` en `seasons`. | **Geïmplementeerd:** verplaatst naar `vertex()` met `varying vec3 v_color`. |
| **Oversized meer-vlak & inactieve rimpels** | `PlaneMesh` was `136×136 m` op `(0,0,0)` terwijl alle vijf meren ruim binnen `48×44 m` rond `LakeCenter` liggen (~88% overbodig oppervlak); `lake.gdshader` berekende altijd 5 rimpels en 25 SSR-stappen ook bij luchtreflecties (`r.y > 0.72`). | **Geïmplementeerd:** watervlak gecentreerd op `LakeCenter` (`48×44 m`), skip voor inactieve rimpels (`age >= 1.8`), skip SSR voor steile hemelstralen (`r.y >= 0.72`), geoptimaliseerde stapcounts (`10/16/22`). |
| **Kaartgeneratie-stutter bij eerste keer M** | `OpenAtlas()` berekende `640×640` pixels (~800.000 `Height()`-aanroepen) enkel-threaded op de main thread (~150–400 ms hapering). | **Geïmplementeerd:** `Parallel.For` over de rijen van de kaart (pure read-only wiskunde, 4–8× sneller). |
| **Per-frame GPU-roundtrips & `StringName`-allocaties** | `Fur.cs` en `Den.cs` riepen elk frame `GetInstanceShaderParameter().AsVector4()` aan; tientallen `SetShaderParameter("...")`-aanroepen alloceerden elk frame `StringName`s; `Atlas.Menu()` alloceerde ~1.000 `Vector2[3]`-arrays per frame voor boompjes. | **Geïmplementeerd:** `partBend`/`pawPoses` gecachet in C#, gecachete `static readonly StringName`s, directe materiaalvelden en hergebruikte polygoon-buffers in `Hud`. |
| **Hoge ree-mesh tessellatie & herbouw per wereld** | `ShapeRoe()` bouwde elke wereldwissel nieuwe lofts met `108×64` op de romp (~28k tris per ree). | **Geïmplementeerd:** `roeSkinCache` per wereld + verfijnde tessellatie (`72×40` romp, `40×30` kop, `28×22` hals, `24×18` oren) zonder zichtbaar silhouetverlies. |
| **Vacht op grote camera-afstand** | Vos-dekharen bleven op volle dichtheid renderen tijdens verre luchtshots (`Above`, `ValleyView`). | **Geïmplementeerd:** automatische afstands-culling op dekharen buiten `14 m`. |
| **Sky cubemap updates** | `WeatherStep` werkt sky-uniforms elke 88 ms bij, terwijl `AmbientLightSource = Color` en `ReflectedLightSource = Disabled` geen real-time IBL gebruiken. | **Geïmplementeerd:** `Sky.ProcessMode = Sky.ProcessModeEnum.Incremental`. |

### 2.2 3D-modellen, shaders & visuele verfijning

- **Reeds toegevoegd in shaders:**
  - Subtiele **ondiep-water zoncaustics** in `lake.gdshader` op `83%` en `100%` (hergebruikt bestaande golfruis `a` en `b`, vrijwel gratis op de GPU).
  - Subtiel **sterrenfonkelen** in `sky.gdshader` tijdens heldere nacht.
  - Iets rijkere **zon-translucency** op gras en bloemen in `land.gdshader`.
  - **Subtiele SSIL** (`SsilEnabled = true`, radius `3.2`, intensiteit `0.42`) uitsluitend op het hoogste profiel (`100%`, bijv. RTX 4080 en Apple M5) voor zachte indirecte lichtweerkaatsing in weiden, herfstbladeren en rond de vuurstaart.
  - **FSR 1.0 + RCAS sharpening (`FsrSharpness = 0.25`)** automatisch actief wanneer de 3D-schaal onder 100% zakt (`67%` of `83%`), zodat lagere profielen op geïntegreerde GPU’s en M1 aanzienlijk scherper ogen dan bilineaire upscaling.

### 2.3 Windows GPU-benutting (analyse & aanbevelingen)

Uit de lokale Windows-testlog (`artifacts/audio-check/audio.log` en `benchmark.json`):
- Op een desktop met RTX 4080 selecteert Godot 4.8 Forward+ al correct **Vulkan 1.4.357 op Device #0 (`NVIDIA GeForce RTX 4080`)**, met werkende 16,4 MiB PSO-cache.
- **Let op voor Windows-laptops (NVIDIA Optimus / AMD Switchable):** omdat `Ember.cmd` direct `Godot_v4.8-stable_mono_win64.exe` start, kan Windows op hybride laptops onbekende executables naar de iGPU routeren (zoals Intel UHD 770). Zie het vervolgplan in sectie 3.3 voor een kleine native Windows-launcher (`NvOptimusEnablement` / `AmdPowerXpressRequestHighPerformance`) en optionele `--rendering-driver d3d12`-fallback bij problematische Vulkan-overlays (zoals `GalaxyOverlayVkLayer` uit de log).
- **Schaalbare GPU-inzet nu al actief per profiel:**
  - **67% (iGPU / M1):** FSR 1.0 upscaling, `Msaa.Disabled` (FXAA blijft aan), `DirectionalShadowMode.Orthogonal` (1 split = helft van de schaduw-drawcalls), 10 SSR-stappen, geen SSAO/SSIL/Glow, geen vachtharen.
  - **83% (Midrange):** FSR 1.0 upscaling, 2× MSAA, `Parallel2Splits`, 16 SSR-stappen, SSAO, caustics, middelgrote vachtdichtheid.
  - **100% (RTX 4080 / M5):** Native 100% resolutie, 2× MSAA, `Parallel2Splits` (43 m), 22 SSR-stappen, SSAO + subtiele **SSIL**, volledige vachtdichtheid en caustics.

### 2.4 Xbox-controller (Windows & macOS) + UI/UX-icoontjes

Godot 4.8 gebruikt **SDL3** op zowel Windows (XInput / Xbox Wireless / USB / Bluetooth) als macOS (Apple GameController.framework + SDL3 HID). De volledige implementatie staat in [`game/Source/Gamepad.cs`](../game/Source/Gamepad.cs):

- **Direct bruikbaar & hot-plug:** aangesloten controllers worden bij opstarten en via `JoyConnectionChanged` meteen herkend.
- **Naadloos gelijktijdig schakelen:** toetsenbord/muis en Xbox-controller werken **altijd tegelijk**. Zodra de speler een knop, stick of trigger gebruikt, schakelt de HUD direct naar kleurgecodeerde Xbox-icoontjes; zodra een toets, muisklik of muisbeweging (>6 px) binnenkomt, schakelen de prompts direct terug naar toetsenbord-keycaps.
- **Besturingsschema (Xbox):**
  - **LS (analoog):** vloeiend stappen/draven (radiale deadzone `0.18` met zachte snelheidscurve)
  - **RS (analoog):** camera rondkijken (en vos draaien op het startscherm)
  - **A:** springen / bevestigen · **X:** onderzoeken / fruit / naam / startplek · **Y:** zitten (rustmodus) / demo · **B:** roepen / ree begroeten / terug / opstaan
  - **RB:** ruiken / benchmark / volgende wereld op kaart · **LB / RT:** rennen (en vorige wereld op kaart) · **L3:** rennen wisselen (`toggleRun`)
  - **D-Pad ↑↓:** zoomen & menunavigatie · **D-Pad →:** weer · **D-Pad ←:** vos kiezen · **R3:** fotomodus
  - **View (`⧉`):** kaart & dagboek / Over Ember · **Menu (`☰`):** instellingen
- **Subtiele haptiek (`Input.StartJoyVibration`):** korte, zachte puls bij landen na sprong, herinnering vinden, neus-aan-neus met ree en boom schudden.
- **UI/UX-icoontjes:** kleurgecodeerde vector-icoontjes (**A** groen, **B** koraalrood, **X** blauw, **Y** goud, **LB/RB** bumpers, **LT/RT** triggers, **LS/RS** sticks, **D-Pad**, **View**, **Menu**), verduidelijkte keycap-randen voor toetsenbord, status-indicator (`Xbox-controller`) op start- en instellingenscherm, en automatische omschakeling van de rechterkolom in Instellingen tussen `T O E T S E N` en `C O N T R O L L E R` (in NL/EN/FR in `game/Data/locale.txt`).

### 2.5 Seamless muziek-loops per wereld & mood

In [`tools/score.mjs`](../tools/score.mjs) en [`game/Source/Experience.cs`](../game/Source/Experience.cs) zijn twee nieuwe, fase-gesynchroniseerde polymetrische stems per wereld toegevoegd (12 kHz compact mono in `game/Data/Sound/`, zodat de webversie `build/Ember.html` licht blijft en oudere offline pakketten volledig compatibel blijven via `FileAccess.FileExists`):

- **`music{w}.wav` (16 maten):** harmonische hoofdlaag van de wereld.
- **`Sound/dawn{w}.wav` (24 maten — `kgv(16, 24) = 48` maten):** pastorale fluit + harp-bovenstemmen die opbloeien bij **Dawn (ochtendgloren)** en helder **Daglicht**.
- **`Sound/night{w}.wav` (20 maten — `kgv(16, 20) = 80` maten):** nocturne-pad + heldere celesta/klok-constellaties die traploos opkomen bij **Nightfall (avondschemering)** en **Diepe nacht**, terwijl de daglaag zacht terugwijkt (`-6,5 dB`).
- **Polymetrische macro-cyclus:** door de 16-, 20- en 24-maten loops vallen de drie lagen pas na **240 maten (~16–20 minuten)** weer identiek samen, met 0 ms crossfade-naden.

---

## 3. Vervolgplan voor Codex-overdracht (geprioriteerd)

Onderstaande verbeteringen raken gedeelde bestandsformaten (`.bin` / Three.js) of platformspecifieke pakketbouw en zijn bewust klaargezet als vervolgtaken voor Codex:

### Fase A · Geïndexeerde 3D-meshes & Bloesemdal-optimalisatie (grootste prestatiewinst voor iGPU & M1)
1. **Geïndexeerde `.bin`-geometrie (`tools/valley.mjs`, `tools/geometry.mjs`, `game/Source/Landscape.cs`, `web/play.mjs`, `tools/check.mjs`):**
   - Momenteel worden terrein (`225.792` driehoeken), bergen (`23.520` driehoeken) en vossen als niet-geïndexeerde triangle-soups opgeslagen (`land*.bin` is ~22 MB per wereld).
   - Het terrein gebruikt daardoor `677.376` vertices in plaats van `113.569` gedeelde vertices (**6× te veel vertex-shaderwerk** en 4× grotere bestanden).
   - **Actie:** voeg optionele indexbuffers toe aan het `.bin`-formaat (voor zowel Godot `ArrayMesh` als Three.js `BufferGeometry.setIndex`), zodat `land*.bin` krimpt van ~22 MB naar ~5–6 MB en de laadtijd én GPU-vertexlast sterk dalen.
2. **Esdoorn-geometrie (`maple`) en Bloesemdal-dichtheid (`tools/valley.mjs`):**
   - Bloesemdal was de zwaarste wereld op RTX 4080 (`56,7 fps` op 100%) omdat 79% van de bomen esdoorns zijn (~3.800 tris per boom door 60 sub-bollen + 610 losse bladdriehoeken met `CastShadow = On`).
   - **Actie:** verlaag sub-bollen in `maple()` van `(6, 4)` naar `(5, 3)` en combineer losse kroondriehoeken tot clusters, óf genereer een lichte 2e LOD voor bomen > 35 m (zonder schaduwworp voorbij `DirectionalShadowMaxDistance`).
3. **Ruimtelijke cellen voor `Seasons.cs`:**
   - Splits `verge` (lupines/paddenstoelen) en `leaves` (vallende bladeren) net als `grass`/`plant` in ruimtelijke MultiMesh-cellen met `VisibilityRangeEnd` zodat verre bloemvelden buiten beeld volledig geculled worden.
4. **Houd `run/max_fps` en VSync in balans (`game/project.godot`):**
   - Overweeg `run/max_fps=120` (of `0` met VSync aan) zodat 120 Hz ProMotion-Macs en 120/144 Hz Windows-monitoren geen 90-fps frame-pacing-jitter hebben.

### Fase B · Muziek-architectuur 2.0 (OGG Vorbis + Godot AudioBus DSP)
1. **OGG Vorbis voor desktop-stems (8–10× kleiner):**
   - De huidige ongecomprimeerde PCM16 WAV-map is ~95 MB. Godot 4.8 kan direct `AudioStreamOggVorbis.LoadFromFile(...)` inladen zonder Editor-import.
   - Met OGG (kwaliteit ~0,6) kunnen per wereld moeiteloos **5 rijke stereo mood-stems** meegeleverd worden (**Dawn**, **Day**, **Golden Hour / Nightfall**, **Deep Night**, **Storm/Snow**) plus een tweede **Zen-variatie**, in minder dan ~12 MB totaal.
2. **Dynamische AudioBus-effecten in `Experience.cs`:**
   - Voeg aparte `AudioServer`-bussen toe (`Music`, `Ambience`, `Sfx`) met:
     - subtiele `AudioEffectLowPassFilter` op `Music` die zachtjes sluit tijdens **Diepe nacht**, zware **Regen** of open **Instellingen/Kaart**;
     - subtiele `AudioEffectReverb` die iets opengaat tijdens **Rustmodus (Zen)** en **Sneeuwval**.
3. **Extra compositierijkdom in `tools/score.mjs`:**
   - Voeg per wereld een eigen toonladder-accent toe voor *Dawn* vs *Nightfall* (bijv. Lydische kwint/kwart-kleuring bij dageraad, Dorische/natuurlijke kleine terts-schaduw bij diepe nacht) en houd `tools/check.mjs` uitgebreid met controles voor alle nieuwe mood-stems.

### Fase C · Windows GPU-selectie & pakketverbetering (`tools/windows.mjs`)
1. **Native discrete-GPU launcher (`Ember.exe` i.p.v. alleen `.cmd`):**
   - Een kleine C-launcher (vergelijkbaar met `tools/mac/launcher.c`) die `NvOptimusEnablement = 1` en `AmdPowerXpressRequestHighPerformance = 1` exporteert, dwingt Windows-laptops met hybride graphics automatisch naar de NVIDIA/AMD-GPU.
2. **D3D12-fallback & schone Vulkan-omgeving:**
   - Documenteer of voeg een optionele `Ember-D3D12.cmd` / `--rendering-driver d3d12` fallback toe voor Windows-pc’s waarop derde-partij Vulkan-overlays (`GalaxyOverlayVkLayer`, RivaTuner, Overwolf) waarschuwingen of haperingen veroorzaken.
3. **Samenvoegen van `Ember.csproj` / build-test:**
   - Let op: in sandboxed/CI-omgevingen waar `%APPDATA%\NuGet\NuGet.Config` niet leesbaar is, kan `APPDATA` lokaal naar `.tools/windows/cli` gezet worden.

### Fase D · Hardware- & speeltestverificatie (Windows + macOS)
1. **Windows x64 (`Ember-Test.cmd` + gewone sessie met Xbox-controller):**
   - Bouw een verse zip met `node tools/windows.mjs --locked`, pak uit in een schone map en vergelijk de nieuwe `benchmark.json` (vooral Bloesemdal op 100% en 83%/67% met FSR 1.0) met de baseline (`56,68 fps` in Bloesemdal).
   - Controleer met fysieke Xbox-controller (USB & Bluetooth) dat gelijktijdig schakelen tussen stick/knoppen en muis/toetsenbord soepel verloopt op alle schermen, inclusief rustmodus (`Y`/`B`/LS), kaart (`View`, `LB`/`RB`), instellingen (`Menu`) en haptiek.
   - Controleer tijdens een volledige dag-nachtcyclus (of met weertoets `R` / `D-Pad →`) de overgangen tussen `music`, `dawn` en `night` op de gewone WASAPI-uitgang.
2. **macOS Apple Silicon (`bash tools/build.sh --locked` + `bash tools/preview.sh` + `node tools/profile-test.mjs`):**
   - Verifieer de nieuwe `Sound/dawn*.wav` en `Sound/night*.wav` bestanden, de C#-build op arm64 en de Metal-prestaties (inclusief SSIL op 100% en FSR 1.0 op 67%/83%).
   - Test een Xbox Series/One Bluetooth-controller op macOS 14+ (SDL3 / GameController.framework): knoppenmapping, linker/rechter stick, triggers, rumble en icoonwissel.
3. **Webclient (`node tools/web.mjs` + `node tools/check.mjs`):**
   - Overweeg als optionele vervolgstap ook HTML5 Gamepad API-ondersteuning in `web/play.mjs` met dezelfde knopindeling als desktop.
