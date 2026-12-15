# Ember

- De primaire game is Godot .NET voor Apple Silicon, daarna Windows x64. Houd gameplay, assets, shaders en audio gedeeld. De lichtere Three.js-client gebruikt dezelfde modellen, werelden en tekstcatalogus.
- Gebruik voor builds de nieuwste stabiele versies van de .NET SDK, Godot .NET en Three.js. Controleer de officiële feeds met `node tools/versions.mjs check`. Werk via `node tools/versions.mjs update` bij en test zowel de macOS-game als de webversie. Kies geen previews zonder toestemming.
- Houd de versies, controlesommen en projectbestanden synchroon. Bewaar de toolchains lokaal in .tools en respecteer offline builds. Commit geen gegenereerde media, lokale configuratie, certificaten of tokens.
- Begin alle C#-namespaces met `kf.ember.`. De bestaande spelcode gebruikt `kf.ember.game`. Respecteer de opgeslagen vos-ID’s en de 15 bits in het dagboek.
- Nederlands is de standaard. Voeg spelersteksten toe aan `game/Data/locale.txt` met Nederlands, Engels en Frans per regel. Test direct wisselen en herstarten. Houd documentatie in het Nederlands.
- Lees voor het bouwen [macOS](docs/BUILD-macOS.md) of [Windows](docs/BUILD-Windows.md). Test met `node tools/check.mjs` na assetgeneratie en met `bash tools/preview.sh` op de Mac. Een verpakte Windows-build is geen bevestiging van een geslaagde speeltest op Windows.
- Gebruik per push een nieuwe build in Brusselse tijd en per bètareeks een eigen releasebranch. Volg [de releaseprocedure](docs/RELEASING.md). Werk [de wijzigingen](CHANGELOG.md) en [het bord](docs/BOARD.md) bij. Publiceer alleen als de gebruiker daarom vraagt.
- Controleer bij overdracht de huidige branch, remote, gitstatus, laatste release en open tickets. De GitHub-repo gebruikt SHA-256. Gebruik een verse clone met een recente Git-versie. Controleer met `git rev-parse --show-object-format`. Gebruik relatieve projectpaden en de lokale scripts. Laat werk van andere ontwikkelaars intact.
