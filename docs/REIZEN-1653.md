# Ember 0.4 · Wereldwissels in bèta 1653

Op deze Windows-pc daalde in het lokale HTML-bestand de mediaan van zeven reizen van 695 naar 98 ms. De meeste winst komt van het voorbereiden van een volgende bestemming tijdens het spelen. Een eerste reis naar een gebied dat nog niet klaarstaat, kan langer duren. [Meetgegevens op GitHub](https://github.com/KodeFoxx-Projects/Ember/issues/38#issuecomment-8097265822).

## Web · vanaf de bestemmingstoets tot de eerste tekenronde

Op 26 december 2026 startte Chrome met een leeg profiel, een tekenbuffer van 1920 × 1080 en de GeForce RTX 4080 via Direct3D 11. De reisproef opent de kaart met **M** en kiest een bestemming met een cijfer. De tijd loopt tot de eerste reeks WebGL-opdrachten met de nieuwe wereldnaam. De vorige kaart moet gesloten zijn, de opgeslagen wereld moet kloppen en er moet een tweede beeld volgen. Daarna loopt de vos vooruit en draait de speler de camera. De proef controleert de positie en het kompas. De meting omvat geen fysieke schermuitvoer.

| Bestemming | HTML 1339 | HTML 1653 | Meteen doorreizen in 1653 |
| --- | ---: | ---: | ---: |
| 2 · Koperwoud | 680 ms | 113 ms | 110 ms |
| 6 · Stadsrand | 779 ms | 140 ms | 170 ms |
| 2 · Koperwoud | 695 ms | 78 ms | 94 ms |
| 3 · Maanmeer | 597 ms | 86 ms | 90 ms |
| 4 · Bloesemdal | 660 ms | 95 ms | 92 ms |
| 5 · Duinbaai | 895 ms | 112 ms | 111 ms |
| 1 · Zonvallei | 812 ms | 98 ms | 82 ms |
| **Mediaan** | **695 ms** | **98 ms** | **94 ms** |

In de eerste twee kolommen wacht het script 1,4 seconde per bestemming vóór het de kaart opent. De tijd om de kaart te openen wordt apart gemeten. De mediaan daarvan daalde van 14 naar 10 ms. Bij direct doorreizen vervalt de extra wachttijd. Elke kolom is één korte reeks.

Via localhost was de mediaan 91 ms. Zonder achtergrondwerker steeg die bij direct doorreizen naar 402 ms. De browser gebruikt dan dezelfde generator op de hoofdthread. Ook bij die proef bleven alle zeven aankomsten en de bediening correct.

### Sprinten en draaien

Met zeven seconden per route testte Chrome ook de Zonvallei, het Koperwoud en de Stadsrand op 1920 × 1080 en 3840 × 2160. Alle zes de proeven kwamen op gemiddeld 60 fps. Het langste van 2.525 gemeten beeldintervallen duurde 18,5 ms. De wereldwissels vallen buiten die meting. Op 4K meldde Chrome tijdelijk tot 451,4 MiB JavaScript-geheugen. Het voorbereiden van meerdere kaarten kost extra geheugen. Controleer langdurig spelen op de doelhardware bij [#34](https://github.com/KodeFoxx-Projects/Ember/issues/34).

### Herhalen in PowerShell

Bewaar de vorige HTML vóór het bouwen apart als `artifacts/web-perf/travel1339.html`. De browserproef gebruikt de lokale Playwright-installatie in `.tools/webtest`.

```powershell
$env:EMBER_BROWSER='chrome'
node tools/travel-test.mjs artifacts/web-perf/travel1339.html old
node tools/web.mjs
node tools/travel-test.mjs build/Ember.html local --require-worker
node tools/travel-test.mjs build/Ember.html direct --require-worker --direct
node tools/travel-test.mjs build/Ember.html fallback --no-worker --direct
node tools/travel-test.mjs web/index.html live --http --require-worker
```

De meetbestanden staan in `artifacts/web-perf`. Voeg `--visible` toe om de proef op de voorgrond te volgen. Met `node tools/mobile-test.mjs` test je de kaart ook met aanrakingen. Zodra de kaart dicht is en de bestemming klopt, moet de virtuele stick de vos tot aan de stadsbraam brengen.

### Geheugen en hergebruik

[De browser](../web/worlds.mjs) bewaart de gegevens van maximaal twee gebieden op aanraakapparaten of bij herkende softwareweergave. Op andere systemen zijn dat drie gebieden of, bij minstens 8 GB gerapporteerd geheugen, alle zes. De overdraagbare buffers beslaan per gebied 21,5–25,4 MiB. Het totale proces gebruikt daarnaast geheugen voor onder meer de zichtbare wereld, audio en de browser. De achtergrondwerker stopt na het voorbereiden van de kaarten. Eén gekozen bestemming krijgt voorrang op een andere voorspelling. De actuele scène blijft staan tot de overgang kan beginnen.

[De begroeiing](../web/vegetation.mjs) krijgt haar tekenmatrices pas in de buurt van de vos. De selectie van nabije vakken wordt vernieuwd na vijf meter, een sprong over de kaart of een gewijzigde grafische stand. De marge houdt ook de bomen aan de rand van een vak in beeld. Controleer met `node tools/renderer-test.mjs` en `node tools/generation-test.mjs` ook de terugweg, een vertraagd antwoord en uitval van de achtergrondwerker.

## Windows en Mac · verwerking van de bestemming

De [desktopproef](../game/Source/TravelTest.cs) gebruikt de kaartcommando’s en meet de synchrone verwerking vóór het tekenen. De tijden zijn daardoor alleen vergelijkbaar met dezelfde proef in Godot. De Windows-proef gebruikte Vulkan, de RTX 4080, 900 × 720, een tijdelijk profiel en een stille audiodriver.

Twee rondes van **2 → 6 → 3 → 2 → 6 → 1** controleren ook de camera, de muziekstatus, de 37 fruitplekken, het dagboek en het loskoppelen van inactieve landschappen. In de tweede ronde daalde het gemiddelde van 239,45 naar 91,82 ms en de mediaan van 236,65 naar 34,2 ms. De twee terugreizen naar de Stadsrand duurden 28,9 en 30,5 ms. Maanmeer en Zonvallei pasten toen niet meer bij de drie recente landschappen. Opnieuw opbouwen kostte respectievelijk 230,1 en 193,0 ms.

Gebruik op de uitgepakte app `--resolution 900x720 --audio-driver Dummy -- --capture <absolute aparte rapportmap> --travel-test`. Vergelijk op Apple Silicon ook de camera en schaduwen na terugkeer, het geheugengebruik na meerdere rondes en de muziekovergang met geluid. Test op een echte telefoon zowel direct doorreizen als starten vanuit een bewaard profiel. Houd de fysieke controles bij [#25](https://github.com/KodeFoxx-Projects/Ember/issues/25), [#24](https://github.com/KodeFoxx-Projects/Ember/issues/24) en [#29](https://github.com/KodeFoxx-Projects/Ember/issues/29).
