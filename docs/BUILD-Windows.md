# Ember bouwen op Windows x64

[Startpagina](../README.md) · [macOS](BUILD-macOS.md) · [Spelhandleiding](MANUAL.md) · [Releases](RELEASING.md)

Mac en Windows gebruiken dezelfde C#-game, shaders, modellen, muziek en vertalingen. Het Windows-pakket bevat de x64-versies van Godot .NET en de .NET-runtime. De pakketstructuur en de uitvoerbare bestanden worden tijdens de build gecontroleerd. Zie het [ontwikkelbord](BOARD.md) voor de automatische Windows-test en de resterende speelproeven.

Deze gids hoort bij de ontwikkelversie van **Ember 0.4**. Voor een oudere download is er de [gids van 1416](https://github.com/KodeFoxx-Projects/Ember/blob/v0.4-beta.20261215-1416/docs/BUILD-Windows.md).

Start de uitgepakte 0.4-game met **`Ember.exe`**. Deze gebruikt de meegeleverde .NET-runtime en geeft extra argumenten zoals `--gpu-index 1` door aan Godot. Controleer het GPU-nummer op je eigen pc. De voorkeurssymbolen voor NVIDIA en AMD in de starter garanderen geen adapterkeuze in het aparte Godot-proces. Bij problemen met Vulkan kun je `Ember-D3D12.cmd` proberen. `Ember.cmd` blijft de directe Godot-route.

**Alleen spelen?** Pak de [Windows-download](https://github.com/KodeFoxx-Projects/Ember/releases/latest) volledig uit en dubbelklik op `Ember\Ember.exe`. Houd de mappen `engine`, `dotnet` en `Valley` naast het startbestand.

## Eerste build op een pc

Gebruik Windows x64 met PowerShell, Git, Node.js 24 of hoger, `curl.exe` en `tar.exe`. Je hebt internet nodig voor de eerste downloads. Controleer de omgeving in PowerShell.

```powershell
Get-Command git.exe, node.exe, curl.exe, tar.exe
node --version
node -p "process.platform + ' ' + process.arch"
```

De laatste opdracht hoort `win32 x64` te tonen. Kies voor de werkkopie een korte, schrijfbare map. Sla de eerste twee opdrachten over als je al in de projectmap staat.

```powershell
git clone https://github.com/KodeFoxx-Projects/Ember.git
Set-Location Ember
node tools/versions.mjs check
node tools/windows.mjs
```

De controle geeft exitcode **2** als er stabiele updates beschikbaar zijn. De gewone build werkt de versies bij, controleert de archieven en zet de SDK, runtime, Godot en de lokale NuGet-bron in `.tools/windows/`. Alle benodigde pakketten worden door de scripts opgehaald. Je hoeft geen globale Godot- of .NET-installatie te kiezen.

Gebruik `node tools/windows.mjs --locked` om te bouwen met de versies uit `versions.json`. Deze variant hergebruikt de gedownloade archieven en kan zonder netwerk draaien zodra de volledige cache voor die versies aanwezig is. Ontbrekende archieven vereisen internet.

De eerste volledige build haalt ook FFmpeg voor Vorbis en Zig voor de x64-starter op. [De downloadadressen en controlesommen](../tools/desktop-tools.mjs) liggen vast. Beide programma’s blijven in `.tools/`. Een volledige build met `--locked` hergebruikt de archieven. Bij het bouwen van de Windows-starter op een Mac worden de tien afbeeldingen in `Ember.ico` rechtstreeks in `Ember.res` verpakt. Windows gebruikt `Ember.rc`. Beide routes controleren de ingesloten pictogrammen. Na wijzigingen aan muziek kun je ook `node tools/score.mjs --ogg`, `node tools/web.mjs` en `node tools/check.mjs --ogg` achter elkaar uitvoeren.

## Dagelijks ontwikkelen

Voor wijzigingen aan C# of shaders na een volledige build maakt `node tools/windows.mjs --quick` een nieuwe zip met de lokale SDK, bestaande modellen en muziek. De snelle route slaat het genereren en de uitgebreide webtest over. Gebruik na wijzigingen aan de generatoren en vóór een release `node tools/windows.mjs --locked`.

Voor een korte beeldcontrole open je PowerShell naast de uitgepakte `Ember.exe`. Hiermee krijg je zes beelden, de automatisch gekozen GPU en de beginschaal. De test gebruikt een eigen map en stille audio.

```powershell
$map = (New-Item -ItemType Directory -Path (Join-Path $env:TEMP ("Ember-beeld-" + [guid]::NewGuid()))).FullName
Start-Process -FilePath .\Ember.exe -Wait -ArgumentList "--resolution 1440x864 --audio-driver Dummy --log-file `"$map\engine.log`" -- --capture `"$map`" --visual"
Get-Content "$map\engine.log"
```

Voer na een eerste volledige build `node tools/windows.mjs --compile-only` uit om alleen C# te compileren. Deze opdracht toont het gevonden Godot-pakket en gebruikt de al uitgepakte tools zonder downloads. Ze werkt de zip en een eerder uitgepakte game niet bij. Gebruik voor een nieuwe speeltest opnieuw `node tools/windows.mjs --locked` en pak de nieuwe zip uit.

Bij **MSB4236** controleer je de regel `Godot SDK`. Het pakket hoort onder `.tools/windows/godot-…/` in `GodotSharp/Tools/nupkgs` te staan. Ontbreekt het, voer dan de volledige build met `--locked` uit. Het Windows-script zet `EMBER_GODOT_NUPKGS` vóór het starten van .NET. Zo leest MSBuild via `NuGet.Config` de juiste bron zodra het de SDK zoekt. Alleen `--configfile` meegeven aan de herstelstap is daarvoor te laat. De [Mac-build](BUILD-macOS.md) kiest zijn eigen bron.

## Uitpakken en testen

De build maakt `build/Ember-Windows-x64.zip` en `build/Ember.html`. Het script genereert de modellen en audio, test de Three.js-versie, compileert het C#-project en controleert de architectuur van de gebundelde programma’s.

Pak de zip voor iedere test uit in een nieuwe map. Zo gebruik je geen bestanden van een oudere versie.

```powershell
$testMap = Join-Path $env:TEMP ("Ember-" + [guid]::NewGuid().ToString("N"))
Expand-Archive -LiteralPath .\build\Ember-Windows-x64.zip -DestinationPath $testMap
Start-Process -FilePath (Join-Path $testMap "Ember\Ember-Test.cmd") -Wait
```

## Controle op Windows

1. Controleer op de pc de SHA-256 van de zip en start de uitgepakte `Ember.exe`. Vergelijk het buildnummer onder **I** met dat van de download. Voer de automatische test hieronder uit. Noteer GPU, driver, beeldscherm, resolutie, Vulkan of D3D12 en de aanbevolen stand bij [#1](https://github.com/KodeFoxx-Projects/Ember/issues/1). Meet zo mogelijk ook een geïntegreerde GPU voor [#3](https://github.com/KodeFoxx-Projects/Ember/issues/3).
2. Controleer in `field.log` de regels met `70 distinct paw sounds`, `30 varied calls`, `5 cave round trips`, `waterfalls`, `ice footsteps` en `eight crystal cave returns`. Vergelijk `after-rain.png` met `dry-trail.png` en bekijk `spring-4.png`, `below-map.png` en `frozen-lake.png`.
3. Luister bij een gewone start met geluid. Kies met **R** regen en laat de bui minstens twintig seconden vallen. Schakel naar zon en wandel door de plassen. Vergelijk je voetstappen met sneeuw, ijs, zand en grotsteen. Roep meermaals met **T**, begroet een ree en blijf vervolgens een tijdje rustig staan. Loop de zeegrot in en uit en controleer of de waterval wegvalt.
4. Test **E** bij de ingang, het geurspoor naar een ondergrondse vondst, **M → R** en de terugweg via **E**. Open via **H** een gevonden kaart en controleer de bron met **U**. Wissel van taal en ga na een herstart na of de ontdekking bewaard is. Test daarna ook de controller en de wissel terug naar toetsenbord en muis.
5. Controleer in een gewone sessie met geluid of de [veldgids](VELDGIDS.md) 23 hoofdstukken met samen 115 kaarten telt. Reis via **G** of **R3** naar een genummerde bestemming op de kaart en daarna via de gids naar een vondst in het wortelgewelf. Ga met **E** bij het blauwe licht de mijn in. Roep met **T** en controleer de lichtreactie en de muzikale echo. Probeer **G** op de mijnkaart, **E** bij de deur terug naar het gewelf en **M → R** naar buiten.

### Stadsrand

De veldgidsproef bevat ook de Stadsrand. Om alleen dit deel te testen, gebruik je de uitgepakte map uit de vorige stap.

```powershell
$city = (New-Item -ItemType Directory -Path (Join-Path $testMap "city-$([guid]::NewGuid())")).FullName
Start-Process -FilePath "$testMap\Ember\Ember.exe" -Wait -ArgumentList "--resolution 1600x960 --audio-driver Dummy --log-file `"$city\engine.log`" -- --capture `"$city`" --city-test"
Select-String -LiteralPath "$city\engine.log" -Pattern 'Stadsrand, five cards','ERROR:','WARNING:'
```

Vergelijk `city-edge.png`, `city-vista.png`, `city-map.png` en `city-guide.png`. Reis ook zelf met **M → 6** naar dit extra gebied van Koperwoud en met **M → 2** terug. Controleer hoofdstuk 22, de vijf vondsten, de terugkeer uit de grot en je profiel na herstart.

### Web en telefoon

Voer na een volledige build vanuit de projectmap `node tools/web.mjs` en `node tools/check.mjs --ogg` uit. Voor de browserproef gebruikt `node tools/mobile-test.mjs` het pakket `playwright-core` in `.tools/webtest/node_modules` en de bijbehorende Chromium-versie. De proef start een lokale webserver en opent ook `build/Ember.html` offline. Bekijk de staande en liggende beelden in `artifacts/mobile/`.

Test op een echte telefoon met Safari op iOS en Chrome op Android. Stuur links en draai de camera rechts. Probeer **Doorlopen**, onderbreek met de kaart of een appwissel en controleer of de vos stopt. Tik op **Zitten → Samen ademen**. Luister in NL, EN en FR en controleer ritme, timer, pauze en hervatting. De automatische proef dempt het geluid. Noteer de uitkomst bij [#24](https://github.com/KodeFoxx-Projects/Ember/issues/24).

## Automatische test op een fysieke Windows-pc

Wil je alleen de herstart controleren, gebruik dan vanuit de projectmap de onderstaande opdrachten. Wijs `EMBER_APP` naar de map met de uitgepakte `Ember.exe`. De proef start die launcher tweemaal, leest het tijdelijke dagboek en vergelijkt de hashes van de dertig portretten.

```powershell
$env:EMBER_APP = (Resolve-Path "$testMap\Ember").Path
node tools/profile-test.mjs
```

Dubbelklik op `Ember\Ember-Test.cmd` als je de test nog niet met PowerShell hebt gestart. Voor deze stap zijn Godot en .NET al in de zip aanwezig. Laat het spel op de voorgrond staan tot het zelf sluit. De test start op 1920 × 1152, controleert onder meer volledig scherm en doorloopt de vijf werelden in drie kwaliteitsstanden. Daarna start het spel twee keer met een apart dagboek voor naam, taal, de vier verzorgingsstanden en de variatie van de rustscènes. Het simuleert per kwaliteitsstand vijf minuten rust en maakt dertig portretten van vossen. Vervolgens simuleert `--intro-test` een vertraging van negen seconden en controleert het of alle vijf landschappen en de voskeuze verschijnen. Kijk in `intro.log` en vergelijk de zestien beelden. De laatste stap voert `--guide-test` uit voor de veldgids, fruitsoorten en meditaties. Bekijk `field.log`, `island-map.png`, `field-guide.png`, `guide-en.png`, `guide-fr.png`, `drift.png`, `foundry.png` en `mine-map.png` in dezelfde tijdelijke map. Je eigen dagboek blijft ongemoeid.

Na een geslaagde test opent Verkenner een nieuwe map onder `%TEMP%` met een naam als `Ember-test-1234-5678`. Bekijk de schermafbeeldingen en controleer `engine.log`, `benchmark.json`, `write.log` en `read.log`. Bij een fout toont het opdrachtvenster het pad naar het logbestand. De automatische test gebruikt de stille audiodriver `Dummy`. Voor een geluidscontrole gebruik je de gewone starter.

Zoek in `engine.log` naar `Upscaler`. Op Windows blijft Ember met Forward+ bij 83% en 67% **FSR** gebruiken. De volledige proef controleert de beide schalen en de terugkeer naar 100%. De keuze voor MetalFX Spatial geldt alleen voor Metal op de Mac.

De laatste stap van `Ember-Test.cmd` controleert ook het roodborstje, de route door beide deuren van de mijn en het antwoord op een eigen melodie. Vergelijk `robin-offer.png`, `robin-guide.png`, `choir.png` en `open-pass.png` in de testmap. Speel met echte audio twee keer dezelfde steen en nog twee andere. Roep en controleer of je de vier tonen in de juiste volgorde hoort.

De proef volgt het geurspoor naar de uitgangen ook lopend. Zoek in `read.log` naar `restart at Moon Lake OK`. Bekijk `breath-in.png`, `breath-out.png` en `breath-pause.png`. De vijftien beelden `exercise-0-0.png` tot en met `exercise-2-4.png` tonen de vijf oefeningen in het Nederlands, Engels en Frans. Test de pauzeknop daarna met een fysieke controller tijdens een uitademing.

Vanuit de bronmap kun je het rapport met `node tools/benchmark-report.mjs --current --standard "pad-naar-testmap"` controleren. Gebruik `--supersample` in plaats van `--standard` voor de extra proef met 150%. Geef meerdere mappen mee om de resultaten onder elkaar te zien. Laat `--current` weg voor de vergelijking met een oudere build.

## Checklist op de doelmachine

1. Start `Ember\Ember.exe`. Controleer versie en buildnummer met **I**. Wissel met **O** van taal en geef je vos een naam. Controleer na herstart of beide keuzes bewaard zijn.
2. Test in venster en met **F11** op volledig scherm. Start op het keuzescherm met **K** de benchmark, wacht op de drie korte proeven en probeer **Advies toepassen**.
3. Wandel met de pijltjes, ren met **Shift** en spring met **Spatie**. Kijk of de camera soepel meedraait en of je kunt zoomen. Probeer **M**, **E**, **T** en **X** bij fruit, water en dieren. Luister ook naar de wisselende muziek.
4. Test **P** en **Enter**. De PNG en `journal.cfg` staan in `%APPDATA%\Godot\app_userdata\Ember\`. Ga met **V** terug naar het startscherm, schakel de demo in met **D** en druk op **Enter**. Controleer met **Esc** of je eigen voortgang behouden blijft.
5. Open `build/Ember.html` in een actuele desktopbrowser met WebGL 2 voor een afzonderlijke visuele controle van de browserversie.

Met `Ember-Benchmark.cmd` start alleen de korte meting, zonder de hele speelproef. Gebruik `Ember-Benchmark.cmd --full-benchmark` of **Shift + K** als je alle vijf eilanden wilt vergelijken.

De gewone benchmark met **K** bewaart `%APPDATA%\Godot\app_userdata\Ember\benchmark.json` naast het dagboek. Elke volledige meting via **K** vervangt dit rapport. De tijdelijke testmap van `Ember-Test.cmd` blijft apart. Beide rapporten blijven lokaal en bevatten de build, het platform, de GPU, de resolutie, de drie of vijftien metingen en het advies.

Wissel tijdens **K** met **Alt + Tab** naar een andere app en keer terug. De route en de meting pauzeren zolang Ember op de achtergrond staat. Zodra het venster weer actief is en een nieuw beeld heeft getekend, gaat de proef verder. De wachttijd telt niet mee in de fps. Het veld `interruptions` in het rapport telt de onderbrekingen. Laat voor een vergelijking tussen machines de benchmark één keer zonder onderbreking lopen.

Voor [ticket #1](https://github.com/KodeFoxx-Projects/Ember/issues/1) zijn beide routes op een fysieke Windows-pc nodig. Noteer de buildcode, Windows-versie, GPU, driverversie, resolutie en eventuele reproductiestappen. Gebruik voor [ticket #3](https://github.com/KodeFoxx-Projects/Ember/issues/3) een pc met geïntegreerde GPU en vergelijk het advies met vijf minuten gewoon spelen. Controleer logfragmenten op privégegevens voordat je ze deelt.

### Meten op een pc met twee GPU’s

Controleer het veld `gpu` in `benchmark.json`. Godot kan automatisch de losse videokaart kiezen. Wil je de geïntegreerde chip meten, open dan PowerShell in de uitgepakte map naast `Ember.cmd`. Vraag eerst de lijst met GPU’s op.

```powershell
$env:DOTNET_ROOT = (Resolve-Path .\dotnet).Path
$env:DOTNET_ROOT_X64 = $env:DOTNET_ROOT
$env:PATH = "$env:DOTNET_ROOT;$env:PATH"
$godot = (Get-ChildItem .\engine\*_mono_win64_console.exe).FullName
& $godot --path .\Valley --verbose --audio-driver Dummy --quit
```

Zoek de regel met `Integrated`. Vul het nummer van die regel in bij `$gpu`. Op de test-pc was dit 1. De eerste opdracht na het aanmaken van de rapportmap voert de stille benchmark uit. De laatste start de gewone game met geluid op dezelfde GPU.

```powershell
$gpu = 1
$rapport = (New-Item -ItemType Directory -Path (Join-Path $env:TEMP ("Ember-GPU-" + [guid]::NewGuid()))).FullName
& $godot --path .\Valley --gpu-index $gpu --resolution 1920x1152 --audio-driver Dummy --log-file "$rapport\engine.log" -- --capture $rapport --benchmark-only
Get-Content "$rapport\benchmark.json"
& $godot --path .\Valley --gpu-index $gpu --resolution 1920x1152
```

### Herhaalbare speelproef en grotbeelden

Voer in dezelfde uitgepakte map de volgende proeven uit met de hierboven gekozen adapter. Gebruik een nieuwe map per meting. De eerste opdracht geeft geluid, past het advies van **K** toe en loopt een minuut per eiland. Houd het venster vooraan. De tweede opdracht gebruikt de stille driver.

```powershell
$walk = (New-Item -ItemType Directory -Path (Join-Path $rapport "walk-test")).FullName
$views = (New-Item -ItemType Directory -Path (Join-Path $rapport "landscape-test")).FullName
& $godot --path .\Valley --gpu-index $gpu --resolution 1920x1152 --log-file "$walk\engine.log" -- --capture $walk --walk-test --measure
& $godot --path .\Valley --gpu-index $gpu --resolution 1440x864 --audio-driver Dummy --log-file "$views\engine.log" -- --capture $views --landscape-test
```

Vergelijk de eerste vijftien seconden op de geadviseerde stand met de volgende 45 seconden op Automatisch. Vanaf eiland twee blijft Automatisch actief. Het logbestand toont het gemiddelde en de snelheid op de grens van de traagste 5%. Onder `excluded unfocused` zie je hoeveel frames Ember tijdens de wandeling buiten de meting liet omdat een ander venster actief was. De wandeling en de automatische schaalregeling pauzeren dan ook.

Haal bij `Ember measurement paused` het spel weer naar voren. Een automatische proef stopt na 30 seconden onafgebroken wachten op een nieuw zichtbaar beeld of op terugkeer naar het spel. De gewone benchmark via **K** mag zo lang gepauzeerd blijven als je wilt.

Gebruik voor een losse minuut in Koperwoud `--copper` in plaats van `--measure`. Er is geen toegang tot je dagboek. De gemeten pieken in de muziek en effecten tonen of er signaal is. Beluister zelf de mix en probeer de fysieke knoppen.

Vergelijk in de beeldproef de 30 paren `door` en `call`. Het eerste cijfer is het eiland van 0 tot 4 en het tweede het bezoek van 0 tot 2. Elke indeling verschijnt op Laag en Hoog. De andere twaalf beelden volgen sneeuw, regen en de landing op de snuit bij dag en nacht. Gebruik op de Mac [dezelfde proeven](BUILD-macOS.md#proeven-voor-de-04-kandidaat).

Bij `Identical captures` noemt de proef twee opnamen met exact hetzelfde beeld. Houd het spel zichtbaar en herhaal de betrokken proef. Bij `camera mismatch` verschillen de camerastand of de beeldhoek tussen Laag en Hoog.

Controleer de werkelijke venstergrootte in beide rapporten. Windows kan het venster verkleinen om het op het scherm te laten passen. Gebruik **K** en vergelijk het advies met vijf minuten spelen.

Voor de extra proef op een krachtige GPU kun je een aparte rapportmap gebruiken en `--supersample` achter `--benchmark-only` zetten. Deze proef meet 150%, 100% en 83%. De twee opties vóór `--` voor VSync en de limiet van 240 fps gelden alleen voor dit proces. Laat ze weg voor de gewone meting met de instellingen van je beeldscherm.

```powershell
$rapport = (New-Item -ItemType Directory -Path (Join-Path $env:TEMP ("Ember-SSAA-" + [guid]::NewGuid()))).FullName
& $godot --path .\Valley --disable-vsync --max-fps 240 --resolution 1920x1152 --audio-driver Dummy --log-file "$rapport\engine.log" -- --capture $rapport --benchmark-only --supersample
Get-Content "$rapport\benchmark.json"
```

## Windows-pakket samenstellen op de Mac

Voer na een geslaagde [Mac-build](BUILD-macOS.md) in de projectmap de volgende opdrachten uit.

```sh
node tools/windows.mjs
unzip -tq build/Ember-Windows-x64.zip
```

Op de Mac neemt het script de al gecompileerde platformonafhankelijke C#-assemblies over. Het voegt de Windows-engine en de Windows-runtime uit `versions.json` toe. Bouw dus eerst de Mac-game opnieuw na bronwijzigingen. Test het resultaat vervolgens op Windows met de checklist hierboven.

Zie [Releases](RELEASING.md) voor het bèta- en buildnummer, de releasebranch en de downloadbestanden.
