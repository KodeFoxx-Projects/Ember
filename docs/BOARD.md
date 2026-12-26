# Ember · ontwikkelbord

[Spelen](../README.md) · [Open tickets](https://github.com/KodeFoxx-Projects/Ember/issues?q=is%3Aissue%20is%3Aopen) · [Releaseprocedure](RELEASING.md)

**[Ember 0.4 bèta · 20261215-1416](https://github.com/KodeFoxx-Projects/Ember/releases/tag/v0.4-beta.20261215-1416)** bevat de Mac-correcties. De [uitgave van 1347](https://github.com/KodeFoxx-Projects/Ember/releases/tag/v0.4-beta.20261215-1347) blijft beschikbaar. Met **I** zie je welke build je test.

## Stand van 0.4

**Bètabuild 20261226-1653** · [Wereldwissels #38](https://github.com/KodeFoxx-Projects/Ember/issues/38#issuecomment-8097265822). In de lokale HTML ging de mediaan op zeven kaartreizen van 695 naar 98 ms. Windows ging in de tweede ronde voor de verwerking vóór het tekenen van gemiddeld 239 naar 92 ms. [Het verslag](REIZEN-1653.md) scheidt de meetmethoden en beschrijft de proef op andere hardware. [#34](https://github.com/KodeFoxx-Projects/Ember/issues/34) blijft de melding over haperen tijdens het spelen volgen.

**Eerdere metingen**

**Bètabuild 20261226-1339** · [Stadsrand](https://github.com/KodeFoxx-Projects/Ember/issues/29#issuecomment-8093508222) kreeg een verlicht reuzenrad, een nieuwe avondsfeer en vier gedeelde geluiden. De Windows-app doorliep de herstartproef met 30 portretten en de stadsroute. De veldgidsproef meet [de schrikreactie nu vóór de begroeting](https://github.com/KodeFoxx-Projects/Ember/issues/31#issuecomment-8093788105). Chrome herkende de vijf ontdekkingen en de terugweg. Voor [webprestaties](WEB-1339.md) is [#34](https://github.com/KodeFoxx-Projects/Ember/issues/34) heropend. Vergelijk de kaart, beeldtijd en softwareweergave via **I**. De controles op Mac en telefoon blijven open.

**Bètabuild 20261226-1234** · [Bramen plukken op een telefoon](https://github.com/KodeFoxx-Projects/Ember/issues/24#issuecomment-8091983048). De tekst bleef vrij van de aanraakknoppen bij 390 × 844, 320 × 568, 568 × 320 en 844 × 390 in Chromium. De veldgidskaart werd opgeslagen na een wandeling met de virtuele stick via HTTP en in het losse bestand. De fysieke telefoons blijven open. Windows x64 doorliep opnieuw de Stadsrandproef.

**Bètabuild 20261226-1224** · [Webcamera en eerste start](https://github.com/KodeFoxx-Projects/Ember/issues/37). De eerste wereld berekende de beweging van de takken voordat de richting van de vos bekend was. De ongeldige posities bleven in de browser staan. De nieuwe controle onderzoekt de eerste kaart nog vóór de demo en test de camera met gewone en verminderde beweging. De uitgepakte Windows-app doorliep de Stadsrandproef op Vulkan met een RTX 4080. De gekoppelde oogstgegevens en de desktopgame zijn sinds 1208 gelijk gebleven.

**Browserproef 1224** · Drie korte wandelingen in het lokale HTML-bestand op de RTX 4080 met een tekenbuffer van 3840 × 2160. Alle drie kwamen uit op 60 fps en 16,8 ms voor het 95e percentiel. Geen van de bemonsterde stappen duurde langer dan 25 ms. De mediaan bedroeg 157, 154 en 168 tekenopdrachten in de Zonvallei, het Koperwoud en de Stadsrand. De twee wereldwissels duurden afzonderlijk 1.037 en 1.253 ms. De snelle proef meet geen langdurige belasting. De eerder gemelde zware haperingen zijn op deze pc niet gereproduceerd.

**Browserproef 1208** · De drie korte routes in 3840 × 2160 op de RTX 4080 bleven rond 60 fps. De browser deed mediaan 249, 154 en 168 tekenopdrachten voor Zonvallei, Koperwoud en Stadsrand. Vergelijk de eerste route voorzichtig met [de vorige webproef](WEB-1144.md). De ongeldige posities bij de eerste start beïnvloedden ook de selectie van zichtbare modellen.

**Bètabuild 20261226-1208** · [Oogst per gebied](VELDGIDS.md#fruit-herkennen). De gedeelde kaart bepaalt nu per plek de soort, het model, de aanwijzing en de veldgidskaart. De [pakketcontrole van #36](https://github.com/KodeFoxx-Projects/Ember/issues/36#issuecomment-8091748889) bevestigt 222 plekken en 63 bestanden per uitgepakt archief. De Windows- en Mac-app lezen dezelfde zes kaarten als de webgenerator.

**Bèta 1156** is [gepubliceerd met vier bestanden](https://github.com/KodeFoxx-Projects/Ember/releases/tag/v0.4-beta.20261226-1156). De twee uitgepakte desktoparchieven slaagden elk voor alle 63 bronvergelijkingen. De arm64-controle is geslaagd. Test de app nog via Finder op de Mac met de foutmelding. Het [resultaat van de Windows-metingen](https://github.com/KodeFoxx-Projects/Ember/issues/20) onderscheidt het advies van K en de automatische resolutie.

**Bètabuild 20261226-1156** · [Webmeting met de oorspronkelijke en nieuwe HTML](WEB-1144.md). De Xbox-proef slaagde via bestand en HTTP met een gesimuleerde controller. De Windows-zip van 1144 doorliep Ember-Test en de herstartproef. Voor 1156 volgt de rendertest op de installatie van Three.js. De spelcode bleef gelijk. Controleer de [releaseworkflow](https://github.com/KodeFoxx-Projects/Ember/actions/workflows/beta.yml) voor de Mac-zip en de vier bijlagen. De fysieke proeven voor de Mac en telefoon blijven open.

**Stadsrand** · Kies vak 6 met de skyline en daarna stadsontdekking 4 voor het uitzicht. De kaart is 76.270 m² groot tegenover 66.978 m² voor het Koperwoud. De omtrek valt binnen de gedeelde kaart van 400 m. De heuvel bij het bankje is 13,8 m hoog. [Beeld uit de Windows-proef](media/stadsrand.png).

[Gedeelde assets en bewijs per build](ASSETS.md) · [Teamoverzicht met agentnamen en voortgang per ticket](TEAM-0.4.md) · [Testlijst voor de resterende apparaten](ISSUES-0.4.md)

**Benchmark** · **K** meet drie schalen in het Koperwoud. De eerste snelle proef op Windows met de RTX 4080 op 1920 × 1061 duurde 5,53 seconden en adviseerde 100%, net als de lange proef met vijftien metingen. Voor de vergelijking tussen GPU’s blijft **Shift + K** beschikbaar. Vergelijk bij #20 alleen rapporten met dezelfde meetmodus en venstergrootte.

**Ontwikkelbuild 20261226-0956** · [Volledige issuelijst met testcriteria en percentages](ISSUES-0.4.md). De Stadsrand hoort bij 0.4 en gebruikt een aparte kaart binnen de regio Koperwoud. De vijf oude eilanden en hun 25 herinneringen behouden hun volgorde. Gebruik **M → 6** en **M → 2** voor de heen- en terugweg. De controles voor de webversie, de nieuwe rustanimaties, regen en het Mac-pakket staan bij de bijbehorende tickets.

### Ontwikkelbuild 20261217-0023

- [#6 · Beeldkwaliteit op de Mac](https://github.com/KodeFoxx-Projects/Ember/issues/6) — De M5 kiest MetalFX Spatial bij 83% en 67%. De beeldproef controleert ook de terugkeer naar de oorspronkelijke resolutie. Onderbrekingen komen in het lokale meetrapport terecht.
- [#14 · Samen ademen](https://github.com/KodeFoxx-Projects/Ember/issues/14) — De vijf oefeningen hebben Nederlandse, Engelse en Franse spraak. De Mac-proef controleert de duur per ademfase, de pauze, stilte en de overgang naar de vier andere meditaties. Probeer ook het volume met een fysieke controller en een hoofdtelefoon.

### Ontwikkelbuild 20261216-2355

Bij [#15](https://github.com/KodeFoxx-Projects/Ember/issues/15) controleert `--landscape-test` de camera voor elk paar beelden van de ingang en de roep. De eerste ingang op Hoog uit 1050 had een andere zoom dan op Laag. Op de M5 met Metal kwamen bij build 2355 alle dertig paren overeen in camerastand en beeldhoek. De vergelijking met Vulkan staat nog open.

De uitgepakte Mac-app leverde 72 verschillende landschapsbeelden, 52 beelden van de veldgidsproef en 30 portretten op. De herstartproef hervatte op het Maanmeer. Zie [de Mac-gids](BUILD-macOS.md) voor de controle op stilgevallen beelden.

### Releasekandidaat 20261216-1050

Voor de Mac-test hoort bij deze kandidaat een [GitHub-concept](https://github.com/KodeFoxx-Projects/Ember/releases) met de twee desktopbestanden, de webversie en `SHA256SUMS.txt`. Gebruik de [Mac-proeven](BUILD-macOS.md#proeven-voor-de-04-kandidaat) op de uitgepakte app van deze build. Bewaar de ruwe meetgegevens buiten Git.

De functies staan in de desktopcode. De volgende punten blijven open voor een vrije speelproef of een controle op echte hardware.

| Proef | Volgende controle |
| --- | --- |
| [#13 · Is het leuk om te verkennen?](https://github.com/KodeFoxx-Projects/Ember/issues/13) | [Vijf minuten spelen](../BIBLE.md). Noteer de eerste verrassing en waar iemand vrijwillig terugkeert. |
| [#21 · Een nieuw spoor](https://github.com/KodeFoxx-Projects/Ember/issues/21) | Merkt iemand de uitnodiging van het roodborstje op en kiest die speler zelf voor de omweg? Probeer na de vijfde herinnering nog eens te ruiken. |
| [#22 · Jouw melodie](https://github.com/KodeFoxx-Projects/Ember/issues/22) | Blijft de speler na het opengaan van de boog uit zichzelf nog even spelen? Luister naar de echo met twee dezelfde tonen en let op de lichtjes zonder geluid. |
| [#14 · Samen ademen](https://github.com/KodeFoxx-Projects/Ember/issues/14) | Probeer de lichtbloem zonder geluid en met een fysieke Xbox-controller op Windows en Mac. Controleer de overgang van vrij zitten naar de begeleiding en weer terug. Test **A** om te pauzeren, **R3** om te lezen en **B** om de uitleg te sluiten. |
| [#15 · Herkenbare grotten](https://github.com/KodeFoxx-Projects/Ember/issues/15) | Vergelijk drie bezoeken per grot op Windows en Metal. Let op wat een roep verandert. |
| [#7 · Doorgangen en klankkamer op Mac](https://github.com/KodeFoxx-Projects/Ember/issues/7) | Loop zonder snelreizen naar de boog. Luister bij de eilandwissel en start de app opnieuw. Controleer bij de voskeuze of je verder kunt op het Maanmeer. Zie ook [#16](https://github.com/KodeFoxx-Projects/Ember/issues/16) en [#17](https://github.com/KodeFoxx-Projects/Ember/issues/17). |
| [#18 · Sneeuw](https://github.com/KodeFoxx-Projects/Ember/issues/18) | Vergelijk de vlok op de neus en een sneeuwbui op Metal en Vulkan. |
| [#20 · Schaaladvies op RTX 4080](https://github.com/KodeFoxx-Projects/Ember/issues/20) | Herhaal de meting in Koperwoud met dezelfde verversingssnelheid en vergelijk het advies met vrij spelen. |
| [#7 · Xbox op Mac](https://github.com/KodeFoxx-Projects/Ember/issues/7#issuecomment-7763313133) | Volg de [koppelstappen voor de MacBook](BUILD-macOS.md#xbox-op-een-macbook) en test de bediening met geluid en trilling. |

### Gecontroleerd in 1050

- [#3 · Geïntegreerde GPU](https://github.com/KodeFoxx-Projects/Ember/issues/3) · De Intel UHD 770 speelde vijf minuten met WASAPI. Na de correctie schakelde de stille controle van het advies 67% naar Automatisch op 67%. De vergelijkbare M1-proef staat open.
- [#15 · Grotten](https://github.com/KodeFoxx-Projects/Ember/issues/15) en [#18 · Sneeuw](https://github.com/KodeFoxx-Projects/Ember/issues/18) · De 72 opnamen op Vulkan leverden een cameracorrectie op bij de eerste vondst in de ijsgrot. Zie de [meetgegevens en beperkingen](COMMS-DEV.md).
- [#1 · Windows](https://github.com/KodeFoxx-Projects/Ember/issues/1) · De uitgepakte Windows-launcher startte tweemaal met een leeg zoekpad voor ontwikkeltools. Dertig unieke portretten en de automatische opslag op het Maanmeer zijn gecontroleerd. De schone pc en de luisterproef blijven open.

### Gecontroleerd in 1015

- [#19 · Oefeningen en uitleg](https://github.com/KodeFoxx-Projects/Ember/issues/19) · De vijf ritmes en de [bronnen](MANUAL.md#samen-ademen) zijn nagekeken. De Windows-proef toont alle negen combinaties van taal en oefening. De timer loopt onafhankelijk van het gekozen ritme en wacht tijdens pauze en uitleg.
- [#16 · Doorgangen](https://github.com/KodeFoxx-Projects/Ember/issues/16) · De Windows-proef volgt de geur lopend op alle vijf routes en controleert ook snelreizen. Een tweede proces leest de automatische opslag van de oversteek van Bloesemdal naar het Maanmeer.

### Uitgebrachte bèta’s

- [x] [#11 · Intro en pictogram](https://github.com/KodeFoxx-Projects/Ember/issues/11) · Op de M5 miste de eerste start van 1347 twee landschappen. De proef in 1416 controleert de vijf scènes na een gesimuleerde laadpauze, de drie manieren om over te slaan en het herstel van de spelerkeuzes. Het icoon van de actieve app is vergeleken met dat van Finder op 32, 128 en 256 pixels.
- [x] [#12 · Grotten en ijs](https://github.com/KodeFoxx-Projects/Ember/issues/12) · Op Metal zijn de vijf ingangen bereikbaar via de kaart. Echo, pauzeren in fotomodus, twee watervallen, natte vacht, opdrogen, pootafdrukken en de overgang naar zwemmen zijn gecontroleerd. De kristalgrot is acht keer achter elkaar verlaten via de kaart en de deur. Elke keer keerde het aantal knooppunten terug naar 4.328.
- [ ] Herhaal de [Windows-test voor 1050](BUILD-Windows.md#controle-op-windows-voor-1050) op een pc zonder ontwikkeltools. De controles voor de M1, batterij, Developer ID, notarisatie, hardwarecontroller en de volledige luisterproef blijven open.

- [x] [#6 · M5 op netvoeding](https://github.com/KodeFoxx-Projects/Ember/issues/6) · Beide [benchmarkreeksen van 1416](COMMS-DEV.md) adviseerden 100%. Op 1920 × 1152 gaven de standaardmetingen 59,58 fps op 100% en 60,00 fps op 83%.
- [x] [#10 · Releaseworkflow](https://github.com/KodeFoxx-Projects/Ember/issues/10) · De beide taken gebruiken setup-node 7.2.0. Linux en macOS slaagden zonder waarschuwing over Node 20. De vier gedownloade bijlagen kwamen overeen met de SHA-256-waarden. De Windows-download doorliep de intro en de drie manieren om over te slaan.

- [x] 105 veldnotities, 95 verschillende bronnen, 3 talen. De kaarten hebben eigen sleutels en laten bestaande dagboeken intact. Voor de browser zijn 68 kaarten bereikbaar.
- [x] De vijf nieuwe eilanden hebben samen 32,13 hectare inclusief water. De droogtest vindt paden naar alle 50 vindplaatsen, 185 fruitplekken en 10 doorgangen naar buureilanden.
- [x] Op de Mac zijn alle 32 combinaties van vrijgespeelde meditaties en de vijf overgangen van beeld en geluid getest. De tests controleren de landingen, het wassen van de poot en het indommelen in gewone rust.
- [x] [#8](https://github.com/KodeFoxx-Projects/Ember/issues/8) · Bevroren meer, rivieren, drijvende voorwerpen, vijf grotten met een eigen kaart, 20 vondsten, drogende plassen, 70 stapvarianten, afwisselende begroeting en gespin.
- [x] [#9](https://github.com/KodeFoxx-Projects/Ember/issues/9) · Snelreizen, ondergrondse muziek, diergedrag en bezoek aan de verlaten mijn. De Mac-test controleert eerst het wortelgewelf, daarna de kaarten in de mijn, de reactie op T en de reis terug. De webtest ging via Snelreizen naar de bramen in de Zonvallei.
- [x] Windows 1347 doorliep de test vanuit de uitgepakte zip, de profielherstart en alle vijftien metingen. Op de RTX 4080 met Vulkan bij 1920 × 1061 was het advies 100% bij gemiddeld 59,95 fps. De standaardproef meet de vijf werelden. De grotten hebben een afzonderlijke functionele proef.
- [ ] Luister naar de overgangen tijdens een gewone wandeling. Controleer het openen van een bron met **U** en de knoppen op een fysieke controller.

De uitgepakte Mac-app **1158** haalde op de Apple M5 bij 1920 × 1152 gemiddeld **59,48 fps op 100%**. In het Koperwoud was dat 57,64 fps. Op 83% haalden de vijf eilanden samen 60,00 fps. Beide reeksen adviseerden 100%. De [meetgegevens en geluidsproef](COMMS-DEV.md#metingen-op-de-mac-met-1158) staan bij de overdracht.

Met de grotere eilanden haalde **1126** in de standaardproef op Apple M5 bij 1920 × 1152 gemiddeld **57,92 fps op 100%**. Bloesemdal was met 55,64 fps het zwaarst. Op 83% haalden de vijf werelden samen gemiddeld **60,00 fps**. De proef adviseerde 100%. Zie de [twee metingen op 1126](COMMS-DEV.md#metal-en-de-grotere-eilanden).

Op de MacBook Air met M5 (netvoeding, Metal 4, 60 Hz) koos de standaardbenchmark van **1112** bij 1920 × 1152 voor **100%**. De vijf werelden haalden op die stand gemiddeld 57,86 fps. Op 83% was dat 60,00 fps. De extra benchmark met 150% adviseerde **83%** doordat Bloesemdal op 100% onder 55 fps uitkwam. Bij een aanvullende proef in Bloesemdal op volledig scherm (3420 × 2146) bleef de automatische stand na het terugschakelen op 83%. De [Mac-metingen](COMMS-DEV.md#mac-metingen) vergelijken beide builds en beschrijven de testopstelling.

De uitgepakte Windows-zip van **0836** doorliep `Ember-Test.cmd` op de RTX 4080 met Vulkan. Op 1920 × 1061 gaven de vijftien proeven met VSync gemiddeld 60,00 fps bij 100%, 60,01 bij 83% en 60,00 bij 67%. Het advies was 100%. Volledig scherm, de herstart, 30 unieke portretten en de schaalkeuzes bij gesimuleerde Retina-resoluties slaagden. Alle drie de logs waren vrij van shader- en runtimefouten.

- [x] Het terrein en de vossen delen hoekpunten. Verre esdoorns krijgen een eenvoudiger model. De vijf landschappen, routes, obstakels en grotten zijn vergeleken met 0.3.
- [x] Op de Windows-testbank zijn de drie standaardstanden gemeten op de RTX 4080 en Intel UHD 770. Zie [de metingen en overdracht](COMMS-DEV.md).
- [x] Op build 0823 koos Ember op de test-pc automatisch de RTX 4080. De extra proef op 150% haalde gemiddeld 228,34 fps bij 1920 × 1061 met VSync uit en een testlimiet van 240 fps. De zes vaste scènes zijn op beide GPU’s gerenderd.
- [ ] Controleer het wisselen tussen controller en toetsenbord, de trilling en de nieuwe muziekmix tijdens een gewone wandeling op beide platformen.
- [x] Lokale Mac-build op Apple M5, inclusief controle van Metal, beide FSR-standen, indirect licht, 150% en het hervatten van een testdagboek. Zie [de vergelijking tussen 0836 en 1112](COMMS-DEV.md).
- [ ] Rond de [hardware- en distributiecontroles](#resterende-controles) af. Houd de resultaten van 0.3 en 0.4 apart.

## Vier prioriteiten van Yves voor 0.3

| Prioriteit | Waar letten we op tijdens het spelen? |
| --- | --- |
| 1. Onvoorspelbaar uitrusten | **Hoogste prioriteit.** Ga meermaals met **X** op dezelfde plek zitten. Controleer dat de laatste drie openingen ook na een herstart worden overgeslagen en dat de vier recentste scènes tijdens één rustpauze niet meteen terugkomen. Ook binnen een scène variëren de animaties, bezoekers, muziek en camera met de omgeving, tijd, het weer en de conditie van de vos. |
| 2. Geleidelijk weer | Motregen groeit uit tot een bui. Aan het Maanmeer gaat lichte sneeuw over in zware sneeuw. Wind maakt af en toe blad los, vaker in het Koperwoud. Dieren schuilen en wachten tot het opklaart. |
| 3. Verzorging naar keuze | De vos krijgt bij rennen eerder honger en wordt sneller moe. Test **Honger** en **Vermoeidheid** afzonderlijk en samen onder **O → Verzorging**, ook na herstart. |
| 4. Detail en prestaties | Bekijk ogen, pupillen en oogleden van dichtbij en vergelijk de modellen in alle kwaliteitsstanden. Raadpleeg per dier minimaal zes fotoreferenties en een wiki over de soort. De bronnen staan bij de [vossen](FOX-STUDIES.md) en [andere dieren](ANIMAL-STUDIES.md). |

## Getest op de Mac met M5 · 0.3 tot en met build 20261215-0656

De nieuwe NuGet-configuratie uit 0736 is op de Mac gecontroleerd tijdens het bouwen van 0.4. De SDK kwam uit het lokale Godot-applicatiepakket.

- De nieuwe profieltest controleerde de vier verzorgingsstanden na afsluiten en opnieuw starten. Ook de Franse taalkeuze, de naam Étoile, de herinneringen, de drie vorige openingen en het begin van de muziek kwamen terug. Het tijdelijke dagboek staat los van de speler.
- We hebben [fotogalerijen voor alle dertien modellen](REFERENCE-REVIEW.md) geraadpleegd en dertig portretten van vossen vergeleken. De vijf vossen zijn op elk van de drie grafische standen gefotografeerd met de ogen open en dicht.
- De weerproef bekeek per halve spelseconde vijf gebieden met elk vijf verschillende beginwaarden, telkens over twee speldagen. De proef controleerde ook op abrupte overgangen rond middernacht en op het uiteenlopende moment waarop dieren hun schuilplaats verlaten.
- Bij 512 simulaties van telkens 72 keuzes met zonlicht kregen we 21 verschillende volgordes voor de eerste keer wassen, slapen en de twee landingen. Met een lege geschiedenis kwamen wassen, slapen en de vlinder binnen de eerste zes scènes aan bod. Voor de vier samen controleert de proef de eerste negen scènes. Bij regen, sneeuw of duisternis kan een bezoeker langer wegblijven.
- De keuzeproef doorliep 450 momenten in wisselende omstandigheden. Alle vijftien scènes kwamen aan bod. De test controleert opeenvolgende scènes, herhaald opstaan en weer gaan zitten en het uitlezen van bewaarde openingen.
- De speeltest controleerde de sneeuwvlok op de snuit, de rekbeweging, het snuffelen in de wind en de houding met de kin op de poten. De bladeren en vuurvliegjes verdwijnen bij opstaan. De strijkers en harp pauzeren samen in de instellingen.
- Honger en vermoeidheid werken in alle vier combinaties. De dekking van de lokale boomzoekfunctie is vergeleken met de volledige lijst. Op de geteste posities bleven van 1.689.480 mogelijke controles 7.789 kandidaten over. Dit telt kandidaten voor botsingen en zegt niets over de totale beeldsnelheid.
- Op de Mac doorliep de uitgepakte releasekandidaat drie versnelde pauzes van vijf spelminuten, één per kwaliteitsstand. We telden 30 scèneovergangen en 34 kleine gebeurtenissen. De hoogste gemeten draaisnelheid van de rustcamera was 0,46 radiaal per seconde. In een aparte zonnige sessie sliep de vos met gesloten ogen in de eerste scène. De vlinder landde in de vierde op zijn neus. In de vijfde zagen we meerdere likbewegingen tegen de voorpoot en in de zesde landde het roodborstje op zijn kop.
- De uitgepakte app doorliep alle vijftien benchmarkproeven en volledig scherm bij 3420 × 2146. Een proef met een eerdere build die geen nieuwe beelden meer meldde is afgebroken en buiten de resultaten gehouden.
- De M5 met Metal adviseerde op 1920 × 1152 **100%**. Over vijf werelden was het gemiddelde op die stand 60,0 fps. De zwaarste wereld haalde 60,0 fps en de laagste waarde voor de trage frames was 57,6 fps. De test gebruikt een stille audiodriver. Herhaal de benchmark op het apparaat waarop je speelt.
- In de browser zijn op proefbuild 0648 het kiezen van de poolvos, het versiescherm, starten en de kaart van de Zonvallei gecontroleerd. De geautomatiseerde Three.js-proef doorliep de vijf gebieden en de grotten.
- De SHA-256-controle van alle drie de bestanden slaagde. De 126 gedeelde bestanden zijn byte voor byte vergeleken tussen de Mac-app en het Windows-pakket.

## Getest op Windows x64 · 0.3

- De lokale build `20261215-0656` compileerde met een lege NuGet-cache op Windows 11 Pro (10.0.26300). De uitgepakte zip doorliep `Ember-Test.cmd` met de NVIDIA GeForce RTX 4080 (driver 32.0.16.2101, Vulkan). Op deze pc was .NET ook globaal geïnstalleerd.
- Het spel vroeg 1920 × 1152 aan. Het venster mat 1920 × 1061 en volledig scherm werkte op 1920 × 1080. De vijftien metingen met stille audio gaven **100%** als advies. Op die stand was het gemiddelde 59,3 fps. Bloesemdal was het zwaarst met 56,7 fps.
- Na de herstart kwamen de drie eerdere openingen en de vier verzorgingsstanden terug. Drie versnelde rustproeven van vijf spelminuten gaven 30 scèneovergangen en 34 kleine gebeurtenissen. Wassen, slapen en beide landingen slaagden. De dertig portretten hadden elk een andere controlesom.
- Een apart testprofiel opende de normale WASAPI-uitgang op 48 kHz. Het uitgebreide log meldde waarschuwingen over Vulkan-lagen. De geluidskwaliteit en een gewone speelsessie blijven te controleren.

### Geïntegreerde GPU · build 20261215-0736

De uitgepakte Windows-zip draaide de [stille benchmark](BUILD-Windows.md#meten-op-een-pc-met-twee-gpus) op de Intel UHD Graphics 770 (driver 32.0.101.6129, Vulkan). Alle vijftien metingen bij 1920 × 1061 en de controle op volledig scherm bij 1920 × 1080 slaagden. Het advies was **67%**. Bloesemdal was op elke stand de zwaarste wereld.

| Schaal | Gemiddelde over vijf werelden | Bloesemdal |
| --- | ---: | ---: |
| 100% | 18,6 fps | 16,1 fps |
| 83% | 22,4 fps | 18,5 fps |
| 67% | 30,2 fps | 22,5 fps |

## Resterende controles

| Ticket | Volgende controle |
| --- | --- |
| [#6 · MacBook M5](https://github.com/KodeFoxx-Projects/Ember/issues/6) | Herhaal de proef op batterij en vergelijk met vijf minuten handmatig spelen. De M5-metingen op netvoeding en beide benchmarkroutes staan bij de [overdracht](COMMS-DEV.md). |
| [#11 · Icoon en intro](https://github.com/KodeFoxx-Projects/Ember/issues/11) | Controleer Finder, Dock, de camerabewegingen op Retina en alle routes naar de voskeuze. |
| [#12 · Grotten en ijs](https://github.com/KodeFoxx-Projects/Ember/issues/12) | Test het ijs, de grotten met Metal, de lichtgolf en de natte vacht onder beide watervallen. |
| [#7 · Xbox en CoreAudio](https://github.com/KodeFoxx-Projects/Ember/issues/7) | Test Bluetooth, USB en trilling met een echte controller. Beluister de overgangen in de vijf werelden. De CoreAudio-uitvoer en een kort fragment van de spelmix zijn op de Mac gecontroleerd. |
| [#1 · Windows x64](https://github.com/KodeFoxx-Projects/Ember/issues/1) | **Deels getest.** Herhaal op een pc zonder vooraf geïnstalleerde Godot of .NET. Speel via `Ember.exe` met geluid en controleer de vijf gebieden, taal, vosnaam en het toepassen van het benchmarkadvies. Zie [Windows](BUILD-Windows.md). |
| [#2 · Developer ID en notarisatie](https://github.com/KodeFoxx-Projects/Ember/issues/2) | **Open.** De lokale audit is uitgevoerd en de optionele [hulpmiddelen voor ondertekening en notarisatie](SIGNING.md) zijn klaar. Nog te doen zijn ondertekenen met Developer ID, notarisatie door Apple en de download testen op een tweede Mac met Gatekeeper. |
| [#3 · Oudere GPU’s](https://github.com/KodeFoxx-Projects/Ember/issues/3) | **Deels getest.** Meet op een M1-Mac. Vergelijk op de M1 en de Intel UHD 770 het advies met vijf minuten spelen met geluid. Let op vacht, ogen, water bij regen, de muizensprong en de camera boven de boomgrens. |

De automatische speeltest gebruikt op beide platforms de stille audiodriver `Dummy`. Beluister stemmen, muziek en omgeving ook in een gewone sessie. De volledige test schrijft `benchmark.json` op de Mac naar `artifacts/` en op Windows naar een nieuwe map `%TEMP%\Ember-test-…\`. De gewone benchmark met **K** bewaart het rapport naast `journal.cfg`. De rapporten blijven lokaal.

## Archief · 0.2 afgerond

[#5 · Ontwikkelbord voor 0.2](https://github.com/KodeFoxx-Projects/Ember/issues/5) is afgerond. De drie open controles hierboven lopen door in 0.3.

- [x] [#4 · Interactieve Three.js-kaart en fruitnavigatie](https://github.com/KodeFoxx-Projects/Ember/issues/4). Getest met de muis en het toetsenbord in een WebGL-browser.
- [x] Bloesemdal, Duinbaai, een onregelmatige grens per wereld, tien grotpassages en 25 herinneringen.
- [x] Persoonlijke vosnamen, bewegende gewrichten, vacht, vuurstaart, natte haren, stapgeluiden en pootafdrukken.
- [x] Reeën, roodborstjes, vlinders, hazen, springende visjes en de veldmuis. Een dier kan op je reageren en je een eind volgen.
- [x] Nieuwe camerabewegingen en muziek, poetsen en slapen in de zenmodus.
- [x] Automatisch en zelf te kiezen weer, dag en nacht, waterreflecties, brede geursporen en langzamer teruggroeiend fruit.
- [x] Drie grafische profielen en een meetroute door alle vijf werelden.

### Speeltest van 0.2 · build 20261215-0516

Op een Mac met M5 en Metal doorliep de desktopgame alle vijftien metingen in de regen bij 1920 × 1152. In deze sessie was het gemiddelde in elke stand 60,0 fps. De waarde voor trage frames was 57,2 fps op 100%, 57,3 fps op 83% en 57,8 fps op 67%. De game adviseerde 100%. De aparte test voor volledig scherm op 3420 × 2146 slaagde ook. De geautomatiseerde test gebruikt een stille audiodriver.

## Overdracht

De [tickets met acceptatiecriteria](tickets.json) zijn ook offline beschikbaar. Met `node tools/tracking.mjs list` lees je de titels lokaal. Met `node tools/tracking.mjs issues` maakt een beheerder ontbrekende tickets aan. Bestaande tickets worden op titel herkend en houden hun huidige tekst. `node tools/tracking.mjs board` koppelt de tickets aan een GitHub Project als de GitHub CLI schrijfrechten voor Projects heeft.
