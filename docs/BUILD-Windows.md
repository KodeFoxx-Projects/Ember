# Ember bouwen op Windows x64

[Startpagina](../README.md) · [macOS](BUILD-macOS.md) · [Spelhandleiding](MANUAL.md) · [Releases](RELEASING.md)

Mac en Windows gebruiken dezelfde C#-game, shaders, modellen, muziek en vertalingen. Het Windows-pakket bevat de x64-versies van Godot .NET en de .NET-runtime. De pakketstructuur en de uitvoerbare bestanden worden tijdens de build gecontroleerd. De uitvoering op een echte Windows-pc moet in deze bèta nog worden bevestigd.

**Alleen spelen?** Pak de [Windows-download](https://github.com/KodeFoxx-Projects/Ember/releases) volledig uit en dubbelklik op `Ember\Ember.cmd`. Houd de mappen `engine`, `dotnet` en `Valley` naast het startbestand.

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

## Uitpakken en spelen

De build maakt `build/Ember-Windows-x64.zip` en `build/Ember.html`. Het script genereert de modellen en audio, test de Three.js-versie, compileert het C#-project en controleert de architectuur van de gebundelde programma’s.

Pak de zip voor iedere test uit in een nieuwe map. Zo gebruik je geen bestanden van een oudere versie.

```powershell
$testMap = Join-Path $env:TEMP ("Ember-" + [guid]::NewGuid().ToString("N"))
Expand-Archive -LiteralPath .\build\Ember-Windows-x64.zip -DestinationPath $testMap
Start-Process -FilePath (Join-Path $testMap "Ember\Ember.cmd")
```

## Checklist op de doelmachine

1. Start de game uit de uitgepakte map. Wissel met **O** van taal. Sluit de game en open haar opnieuw om de opgeslagen keuze te controleren.
2. Test in venster en met **G** op volledig scherm. Start op het keuzescherm met **K** de benchmark, wacht op alle vijftien proeven en probeer **Advies toepassen**.
3. Wandel met de pijltjes, ren met **Shift** en spring met **Spatie**. Kijk of de camera soepel meedraait en of je kunt zoomen. Probeer **M**, **E**, **T** en **X** bij fruit, water en dieren. Luister ook naar de wisselende muziek.
4. Test **P** en **Enter**. De PNG en `journal.cfg` staan in `%APPDATA%\Godot\app_userdata\Ember\`. Ga met **V** terug naar het startscherm, schakel de demo in met **D** en druk op **Enter**. Controleer met **Esc** of je eigen voortgang behouden blijft.
5. Open `build/Ember.html` in een actuele desktopbrowser met WebGL 2 voor een afzonderlijke visuele controle van de browserversie.

Bij een fout zijn de buildcode, Windows-versie, GPU, driverversie, resolutie en reproductiestappen nuttig voor een [ticket](https://github.com/KodeFoxx-Projects/Ember/issues). Controleer logfragmenten op privégegevens voordat je ze deelt.

## Windows-pakket samenstellen op de Mac

Voer na een geslaagde [Mac-build](BUILD-macOS.md) in de projectmap de volgende opdrachten uit.

```sh
node tools/windows.mjs
unzip -tq build/Ember-Windows-x64.zip
```

Op de Mac neemt het script de al gecompileerde platformonafhankelijke C#-assemblies over. Het voegt de Windows-engine en de Windows-runtime uit `versions.json` toe. Bouw dus eerst de Mac-game opnieuw na bronwijzigingen. Test het resultaat vervolgens op Windows met de checklist hierboven.

Zie [Releases](RELEASING.md) voor het bèta- en buildnummer, de releasebranch en de downloadbestanden.
