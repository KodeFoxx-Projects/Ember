# Een bèta uitbrengen

[Startpagina](../README.md) · [Mac-build](BUILD-macOS.md) · [Windows-build](BUILD-Windows.md) · [Bord](BOARD.md)

Gebruik `main` voor de geïntegreerde versie en `codex/release/0.2-beta` voor de 0.2-reeks. Laat de 0.1-branch staan voor eerdere builds. Een correctie binnen dezelfde reeks krijgt een nieuw buildnummer. Maak geen tweede build met hetzelfde nummer. De tijdzone is Europe/Brussels.

## Voor een push

1. Werk `CHANGELOG.md` en `docs/RELEASE-NOTES.md` bij. Controleer de stabiele versies met `node tools/versions.mjs check`. Verwerk beschikbare updates en test opnieuw.
2. Geef `node tools/release.mjs stamp 0.2` het gewenste reeksnummer. De opdracht schrijft `yyyymmdd-hhmm` naar `game/Data/release.json`, de .NET-versie en het Mac-plist. `node tools/release.mjs check` vergelijkt die gegevens.
3. Bouw en test op het doelplatform volgens de bouwgids. Controleer de bestandslijst met `git status --short` en `git diff --cached --check`. Commit de gewijzigde bronbestanden en versiegegevens samen. Stuur dezelfde geteste commit naar main en de bijbehorende releasebranch. Gebruik een gewone fast-forward en behoud de bestaande geschiedenis.
4. Controleer in [Actions](https://github.com/KodeFoxx-Projects/Ember/actions) of de workflow **Ember beta** is geslaagd. Controleer op [Releases](https://github.com/KodeFoxx-Projects/Ember/releases) de tag, de doelcommit en de vier bijlagen. Een push naar main alleen publiceert geen release.

Vanuit de geteste commit kun je met Git beide branches bijwerken. Controleer de branchnaam eerst met `node tools/release.mjs branch`. Voor 0.2 is de opdracht als volgt.

```sh
git push origin HEAD:refs/heads/main HEAD:refs/heads/codex/release/0.2-beta
```

## Pakketten controleren op Apple Silicon

```sh
bash tools/build.sh --locked
bash tools/preview.sh
node tools/windows.mjs --locked
node tools/release.mjs pack
cd "build/releases/$(node tools/release.mjs tag)"
shasum -a 256 -c SHA256SUMS.txt
```

Het pakket bevat een Mac-zip, Windows-zip, zelfstandige webversie en `SHA256SUMS.txt`. Test de Mac-zip na uitpakken. Test op Windows ook een pc zonder ontwikkeltools. Sla de resultaten en bekende beperkingen op in het releaselogboek. Builds uit verschillende omgevingen kunnen door timestamps en handtekeningen verschillende hashes hebben.

## Handmatig publiceren

Voer deze opdrachten vanaf de projectroot uit met een aangemelde GitHub CLI en een schone, reeds gepushte releasecommit. Controleer eerst of de tag nog vrij is. Gebruik deze route alleen als er geen automatische publicatie loopt.

```sh
tag="$(node tools/release.mjs tag)"
gh release create "$tag" "build/releases/$tag/"* --target "$(git rev-parse HEAD)" --prerelease --title "Ember $tag" --notes-file docs/RELEASE-NOTES.md
gh release view "$tag" --json url,assets
```

Een optionele gameplayvideo maak je op macOS met `bash tools/reel.sh`. Dit neemt 600 frames uit het spel op en monteert ze met de eigen muziek tot `build/Ember-Preview.mp4`. De video wordt lokaal bewaard.

## Beelden voor de README

Voer na de speeltest en de opname van dezelfde build op de Mac `bash tools/showcase.sh` uit. Het script maakt zeven schermafbeeldingen en zeven korte GIF’s in `docs/media`, waaronder drie fragmenten uit de rustmodus. Bekijk de resultaten voor je ze commit. Bij montagewijzigingen in `Reel.cs` moeten de eerste en laatste frames van elk fragment opnieuw worden gecontroleerd.
