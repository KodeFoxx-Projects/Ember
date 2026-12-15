# Een bèta uitbrengen

[Startpagina](../README.md) · [Mac-build](BUILD-macOS.md) · [Windows-build](BUILD-Windows.md) · [Ondertekening](SIGNING.md) · [Bord](BOARD.md)

**0.4 · `20261215-1126` is de kandidaat met de veldgids.** Gebruik `main` en `codex/draft/0.4-beta` voor dezelfde geteste commit. Het oudere concept 0836 bevat de kleinere eilanden. Controleer de doelcommit voor je een concept kiest. De [publieke bèta 0.2](https://github.com/KodeFoxx-Projects/Ember/releases/tag/v0.2-beta.20261215-0516) blijft de huidige download. Het [bord van 0.2](https://github.com/KodeFoxx-Projects/Ember/issues/5) is gearchiveerd. Houd verdere controles bij op het [ontwikkelbord](BOARD.md).

Gebruik `main` voor de geïntegreerde ontwikkeling van 0.4. De gepubliceerde branches voor 0.1 en 0.2 blijven bestaan. Een correctie binnen dezelfde reeks krijgt een nieuw buildnummer in de tijdzone Europe/Brussels.

## Concept voor de Mac-test

De huidige opdracht voor 0.4 is een **concept**. Controleer de build en commit volgens de stappen hieronder. `node tools/release.mjs draft` geeft de aparte conceptbranch. Stuur de geteste commit naar main en de conceptbranch.

```sh
git push --atomic origin HEAD:refs/heads/main HEAD:refs/heads/codex/draft/0.4-beta
```

GitHub Actions bouwt op een Apple Silicon-runner, controleert handtekeningen en hashes en plaatst de vier bestanden in een GitHub-concept. Verifieer in de samenvatting van de workflow de doelcommit en de bestanden. De branch en broncode zijn zichtbaar in de repo. Voor het concept heb je schrijfrechten nodig. Test de Mac-zip via [#6](https://github.com/KodeFoxx-Projects/Ember/issues/6) en [#7](https://github.com/KodeFoxx-Projects/Ember/issues/7).

Publiceer na expliciet akkoord de al gecontroleerde bestanden via het bestaande concept. Gebruik voor hetzelfde buildnummer geen tweede release. De route `codex/release/*` hieronder publiceert onmiddellijk en is bedoeld voor een nieuwe openbare bèta zonder bestaand concept.

## Voor een push

1. Werk `CHANGELOG.md` en `docs/RELEASE-NOTES.md` bij. Controleer de stabiele versies met `node tools/versions.mjs check`. Verwerk beschikbare updates en test opnieuw.
2. Gebruik voor een nieuwe 0.4-build `node tools/release.mjs stamp 0.4`. De opdracht verwerkt het buildnummer `yyyymmdd-hhmm` in `game/Data/release.json`, de .NET-versie en de Mac-plist. `node tools/release.mjs check` vergelijkt die gegevens.
3. Bouw en test op het doelplatform volgens de bouwgids. Controleer de bestandslijst met `git status --short` en `git diff --cached --check`. Commit de gewijzigde bronbestanden en versiegegevens samen. Stuur een ontwikkelbuild alleen naar main. Kies voor een concept de route hierboven. Gebruik een gewone fast-forward en behoud de bestaande geschiedenis.
4. Controleer in [Actions](https://github.com/KodeFoxx-Projects/Ember/actions) of de workflow **Ember beta** is geslaagd. Controleer op [Releases](https://github.com/KodeFoxx-Projects/Ember/releases) de tag, de doelcommit en de vier bijlagen. Een push naar main alleen publiceert geen release.

## Direct openbaar publiceren zonder bestaand concept

Gebruik dit alleen na expliciet akkoord voor publicatie. Controleer de branchnaam eerst met `node tools/release.mjs branch`.

```sh
git push origin HEAD:refs/heads/main HEAD:refs/heads/codex/release/0.4-beta
```

## Pakketten controleren op Apple Silicon

```sh
bash tools/build.sh --locked
node tools/mac/sign.mjs audit build/Ember.app
bash tools/preview.sh
node tools/windows.mjs --locked
node tools/release.mjs pack
cd "build/releases/$(node tools/release.mjs tag)"
shasum -a 256 -c SHA256SUMS.txt
```

Het pakket bevat een Mac-zip, Windows-zip, zelfstandige webversie en `SHA256SUMS.txt`. Controleer in **Over Ember** met **I** dat versie en buildnummer op alle platforms overeenkomen. Builds uit verschillende omgevingen kunnen door timestamps en handtekeningen verschillende hashes hebben.

- Test de Mac-zip na uitpakken. De lokale audit is uitgevoerd voor de ontwikkelbuild. De optionele [Developer ID- en notarisatiestappen](SIGNING.md) werken op afzonderlijke kopieën. `pack` verpakt standaard `build/Ember.app`. Gebruik bij distributie van een genotariseerde kopie het definitieve, gecontroleerde archief en bereken de SHA-256 opnieuw.
- Pak de Windows-zip uit op een fysieke pc zonder ontwikkeltools. Voer `Ember-Test.cmd` uit en controleer daarna met `Ember.exe` of de game met geluid speelt en de voortgang bewaart.
- De automatische tests gebruiken de stille audiodriver `Dummy`. Het lokale `benchmark.json` staat op de Mac in `artifacts/` en op Windows in de tijdelijke testmap. De gewone benchmark met **K** schrijft het rapport naast `journal.cfg`. Controleer de build en alle vijftien metingen. Vermeld het geteste platform, de meetroute en bekende beperkingen in de releaseopmerkingen.

## Handmatig publiceren

Voer deze opdrachten vanaf de projectroot uit met een aangemelde GitHub CLI en een schone, reeds gepushte releasecommit. Controleer eerst of de tag nog vrij is. Gebruik deze route alleen als er geen automatische publicatie loopt.

```sh
tag="$(node tools/release.mjs tag)"
gh release create "$tag" "build/releases/$tag/"* --target "$(git rev-parse HEAD)" --prerelease --title "Ember $tag" --notes-file docs/RELEASE-NOTES.md
gh release view "$tag" --json url,assets
```

Een optionele gameplayvideo maak je op macOS met `bash tools/reel.sh`. Dit neemt 600 frames uit het spel op en monteert ze met de eigen muziek tot `build/Ember-Preview.mp4`. Voor een tweede film met vier rustscènes, strijkers en harp gebruik je `bash tools/reel.sh --rest`. De uitvoer heet `build/Ember-Rust.mp4`. Beide films blijven lokaal. De opnamen gebruiken gekozen fragmenten uit de game zodat je de montage kunt herhalen.

## Beelden voor de README

Voer na de speeltest en beide opnamen van dezelfde build op de Mac `bash tools/showcase.sh` uit. Het script maakt tien schermafbeeldingen en negen korte GIF’s in `docs/media`, waaronder vijf fragmenten uit de rustmodus. De drie extra beelden voor 0.3 komen uit `artifacts/about.png`, `artifacts/rest-roe.png` en `artifacts/rest-storm.png`. Bekijk de resultaten voor je ze commit. Controleer bij montagewijzigingen in `Reel.cs` het eerste en laatste frame van elk fragment opnieuw.
