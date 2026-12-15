# Ember op macOS ondertekenen en laten controleren door Apple

[Mac-build](BUILD-macOS.md) · [Releaseprocedure](RELEASING.md) · [Issue #2](https://github.com/KodeFoxx-Projects/Ember/issues/2)

Vanaf 0.4-bèta 1416 controleert de gewone build eerst de oorspronkelijke Godot-handtekening. Alleen de kopie in de tijdelijke verpakking krijgt de naam, het pictogram en de versie van Ember. De oude notarisatie van de editor hoort bij de oorspronkelijke bundel en wordt niet meegeleverd. De ingebedde app en de starter krijgen elk een lokale ad-hochandtekening. De Microsoft-bestanden behouden hun handtekeningen. Dat volstaat voor lokale ontwikkeling. Voor distributie buiten de Mac App Store biedt [sign.mjs](../tools/mac/sign.mjs) drie afzonderlijke acties. Alleen `notarize` uploadt de game naar Apple. De twee schrijvende acties maken elk een **nieuwe map** met een kopie. Ze overschrijven geen bestaande uitvoer of bronapp.

Voer de opdrachten uit vanuit de projectmap op een Mac met Node.js 24 of hoger en de Xcode Command Line Tools. Gebruik een vertrouwde Ember-build. Controleer bij een gedownloade release eerst de SHA-256 van het oorspronkelijke archief.

## 1. Controleer de huidige app

```sh
node tools/mac/sign.mjs audit build/Ember.app
```

Zonder argumenten voert het script dezelfde controle uit. Je kunt ook een oudere uitgepakte app opgeven, bijvoorbeeld `build/0.2/Ember.app`. Het script herkent Mach-O-bestanden aan hun binaire header, controleert alle architecturen met `codesign` en controleert de geneste Godot-app en de buitenste Ember-app ook recursief. Symbolische koppelingen, onverwachte bundels en ongeldige handtekeningen stoppen de controle.

De geteste builds 0.2 (`20261215-0516`) en 0.3 (`20261215-0656`) bevatten elk 17 Mach-O-bestanden en twee appbundels. Eén ad-hochandtekening bij de launcher is normaal voor deze lokale builds. Een geslaagde audit bevestigt de handtekeningen. De status van de Apple-notarisatie controleer je afzonderlijk in stap 4.

Meldt een afgeschermde omgeving een ongeldige handtekening bij een externe leverancier, herhaal dan precies dezelfde audit in Terminal op de Mac. Als de fout blijft bestaan, controleer je de herkomst en controlesommen van de build en herstel je de bron voordat je verdergaat.

## 2. Maak een Developer ID-kopie

Gebruik een geldig **Developer ID Application**-certificaat met de bijbehorende privésleutel in de lokale sleutelhanger. Zoek de 40 hexadecimale tekens links van de juiste identiteit en vul die hieronder in. De SHA-1 dient als lokale selectie van het certificaat.

```sh
security find-identity -v -p codesigning
IDENTITEIT='VUL_HIER_DE_40_HEXTEKENS_IN'
node tools/mac/sign.mjs sign build/Ember.app build/ember-signed "$IDENTITEIT"
```

Ondertekenen gebruikt de timestampdienst van Apple. De volgorde loopt van de ingebedde bibliotheken en hulpmiddelen via `dotnet` en `Godot_mono.app` naar `Ember.app`. Daarna controleert het script op één Developer ID-team, tijdstempels, Hardened Runtime en afwezigheid van de debugbevoegdheid. Zie Apples [ondertekeningsvolgorde](https://developer.apple.com/documentation/xcode/creating-distribution-signed-code-for-the-mac/) en [certificaatvereisten](https://developer.apple.com/documentation/technotes/tn3127-inside-code-signing-requirements/).

De [launcher](../tools/mac/launcher.c) start Godot met `execv`. Godot laadt de .NET-runtime in zijn eigen proces. Alleen de twee hosts, Godot en `dotnet`, krijgen [toestemming voor JIT](../tools/mac/host.entitlements). Bibliotheekvalidatie blijft actief. Deze beperkte set wijkt af van de bredere standaardrechten van Microsofts algemene host. Controleer daarom de werkelijk ondertekende app op de doelhardware. Zie [Microsoft over .NET op macOS](https://learn.microsoft.com/en-us/dotnet/core/install/macos-notarization-issues) en [Apple over Hardened Runtime](https://developer.apple.com/documentation/security/hardened-runtime).

```sh
build/ember-signed/Ember.app/Contents/Resources/dotnet/dotnet --list-runtimes
build/ember-signed/Ember.app/Contents/MacOS/Ember --headless --audio-driver Dummy --quit-after 3
open build/ember-signed/Ember.app
```

Controleer de uitvoer op laadfouten van `libhostfxr` of CoreCLR. Start een wereld, loop rond, wissel van vos en sluit het spel. Een volledig ad hoc herondertekende kopie kan alle statische controles doorstaan en toch stuklopen bij het laden van .NET doordat de Apple-teamidentiteit ontbreekt.

## 3. Stuur de goedgekeurde kopie naar Apple

Controleer of de actieve Xcode-tools `notarytool` en `stapler` bevatten. Bewaar de toegangsgegevens eenmalig in de lokale sleutelhanger. Vul bij de interactieve vragen je Apple-account, team en een app-specifiek wachtwoord in. Bewaar wachtwoorden, certificaten en privésleutels buiten de repository.

```sh
xcrun --find notarytool
xcrun --find stapler
xcrun notarytool store-credentials Ember-Notary
```

De volgende opdracht dient de volledige, ondertekende app expliciet bij Apple in. Gebruik een eigen profielnaam als je die in de vorige stap anders hebt gekozen.

```sh
node tools/mac/sign.mjs notarize build/ember-signed/Ember.app build/ember-notary Ember-Notary
```

Het script bewaart de inzending als `submission.zip`, het antwoord in `submission.json` en de log in `notary-log.json`. Alleen bij `Accepted` hecht het script het ticket aan de app, valideert het ticket, controleert opnieuw de handtekeningen en vraagt Gatekeeper om een beoordeling. Pas daarna ontstaat `Ember-notarized.zip`. Zie [Apples notarisatieprocedure](https://developer.apple.com/documentation/security/customizing-the-notarization-workflow).

Bij een afwijzing of onderbreking controleer je de status en het log met het inzendnummer. Gebruik voor een volgende poging een nieuwe uitvoermap.

```sh
xcrun notarytool info INZENDNUMMER --keychain-profile Ember-Notary
xcrun notarytool log INZENDNUMMER --keychain-profile Ember-Notary
```

## 4. Controleer het distributiearchief

```sh
mkdir build/ember-inspect
ditto -x -k build/ember-notary/Ember-notarized.zip build/ember-inspect
node tools/mac/sign.mjs audit build/ember-inspect/Ember.app
xcrun stapler validate build/ember-inspect/Ember.app
spctl --assess --type execute --verbose=4 build/ember-inspect/Ember.app
shasum -a 256 build/ember-notary/Ember-notarized.zip
```

Test het uitgepakte archief ook op een andere Mac met de normale Gatekeeper-instellingen. Gebruik uitsluitend het definitieve archief en de bijbehorende SHA-256 voor een nieuwe release. Het script wijzigt geen bestaande GitHub-release.
