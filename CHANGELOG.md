# Wijzigingen in Ember

## 0.4 · Bèta 20261226-1653

- De webversie bereidt kaartgegevens op de achtergrond voor, ook in het losse HTML-bestand. De browser bouwt gras en bloemen in de buurt van de vos op en gebruikt die gegevens opnieuw tijdens het lopen.
- Windows en Mac bewaren maximaal drie landschappen en pakken de geometrie parallel uit. Koperwoud en Stadsrand behouden elk hun eigen vindplaatsen en oogst.
- [De reisproef](docs/REIZEN-1653.md) controleert de bestemming, het eerste beeld, de bediening en het profiel. Ook de terugval bij een geblokkeerde achtergrondwerker is getest.

## 0.4 · Bèta 20261226-1339

- In de Stadsrand zie je een verlicht reuzenrad, lampen onder het viaduct en de stoelen van lijn 8. Vier gedeelde omgevingsgeluiden reageren op afstand, kijkrichting, weer en rust.
- De webversie tekent minder driehoeken in de verte. De automatische resolutie herkent langdurige haperingen en softwareweergave. **I** toont de recente beeldtijd en de grafische kaart.
- [Testverslag](docs/WEB-1339.md) met de vergelijking op 4K, de proef zonder hardwareversnelling en de resterende pauze bij het reizen.

## 0.4 · Bèta 20261226-1234

- Op een telefoon houdt de pluktekst ruimte voor de knoppen. De [aanraakproef](tools/mobile-test.mjs) loopt naar het bramenrek van de Stadsrand en controleert vier schermformaten, zowel via HTTP als in het losse HTML-bestand.

## 0.4 · Bèta 20261226-1224

- In de browser zie je de fruitbomen, struiken en vruchten al bij de eerste start. Eerder kon de eerste wereld onzichtbare planten bevatten tot je plukte of terugkeerde.
- Bij aankomst via de kaart staan de vos en de oogst naast elkaar in beeld. Bij het plukken kun je de camera altijd overnemen. Met verminderde beweging blijft de camera bij een gewone plukactie op zijn plek.
- De [speelproef](tools/harvest-camera-test.mjs) volgt het pad van de eerste struik naar een fruitboom in elk van de zes gebieden.

## 0.4 · Bèta 20261226-1208

- Twaalf soorten fruit met verschillende groeivormen op zes kaarten. De 150 struiken en 72 bomen houden hun vindplaatsen en alle 5.160 oogstposities.
- Bramen verschillen in lengte, kleur, opbouw van de vrucht en groeiwijze. In de Stadsrand vind je een klimrek en verwilderde fruitbomen. In de Duinbaai volgt de kroon de wind. Aan het Maanmeer hangen sneeuwranden aan de takken.
- Windows, macOS en web lezen soort, pluktekst en veldgidskaart uit dezelfde kaartgegevens. Plukken in de Stadsrand beïnvloedt de voorraad in het Koperwoud niet meer.
- De controle vergelijkt de posities en modellen in de desktopbestanden met de webclient en zoekt loshangende steeltjes. De [visuele proef](tools/orchard-visual.mjs) zet struiken, bomen en vruchten op vaste schaal naast elkaar.

## 0.4 · Bèta 20261226-1156

De GitHub-bundel voert de rendertest uit zodra Three.js geïnstalleerd is. De eerste poging met 1144 stopte vóór publicatie. Beide builds gebruiken dezelfde spelcode.

- De webversie herkent een standaardcontroller tijdens het spelen. Aanwijzingen wisselen per scherm tussen Xbox, aanraking en toetsenbord. Na loskoppelen of focusverlies blijft de vos staan.
- Gedeelde vegetatiebuffers en een afzonderlijke selectie voor de schaduw van bomen beperken het tekenwerk. De kaart en het geurspoor gebruiken het hoogteraster van het terrein. De 3D-resolutie kan automatisch mee veranderen met de beeldtijd.
- De vijf ademritmes hebben elk hun eigen lichtkleur. De grotten pauzeren ook het tekenen als de kaart openstaat.
- [Meetresultaten en reproduceerbare browserproeven](docs/WEB-1144.md). De releaseworkflow bouwt op macOS 26 voor arm64 en controleert nog steeds de minimale systeemversies in de uitgepakte app.

## 0.4 · Ontwikkelbuild 20261226-0956

- **K** meet drie schalen op een versnelde route in het Koperwoud. **Shift + K** vergelijkt alle vijf eilanden. Op Windows draait `Ember-Benchmark.cmd` alleen de meting en de schermcontrole.
- Elk gebied heeft één tot drie ontmoetingsplekken. Volg het roodborstje in de Stadsrand, lok de vlinder in Bloesemdal of roep de meeuw in Duinbaai.

- **Stadsrand** krijgt een eigen kaart naast het Koperwoud. Bezoek de tram, het spoorviaduct, de reiger, het bankje en de moestuin. Met de vijf nieuwe vindplaatsen en vijf dierbegroetingen telt de veldgids 115 kaarten. Bestaande herinneringen blijven behouden.
- **Buikadem en Adem tellen** brengen de keuze op vijf ritmes. Windows, Mac en web gebruiken dezelfde [bronbestanden](docs/ASSETS.md) voor de oefeningen, haas, ree en ontmoetingsplekken.
- De kaart heeft zes reisvakken. De Stadsrand krijgt 7,63 hectare, vijf genummerde borden en een uitkijkheuvel. Bij nummer 4 kijkt de vos vanaf het bankje uit over de stad.
- De vlinder en het roodborstje hebben elk vier vliegroutes. Ze draaien en remmen af vóór de landing. De rustcamera biedt meer ruimte. Bij een ademoefening volgen de beeldrand en de lens de lichtbloem.
- Regen trekt in de vacht en bomen. Sneeuw blijft liggen en de vos schudt de vlokken los. Fruitbomen en struiken hebben gevarieerde takken en vruchten op de vertrouwde plekken.
- Three.js 0.188.0 ondersteunt hier ook aanraakbediening, doorlopen, de ondergrondse kamers, de mijn, de klankstenen, drijvende vondsten, de rustbezoekers en de 51 gesproken aanwijzingen. Xbox gebruikt **Y** voor zitten en **RB** om te starten.
- De Mac-starter gebruikt de minimale systeemversie uit het appbestand. De bouwcontrole vergelijkt alle ingepakte Mach-O-bestanden met die versie. [Controle op een tweede Mac](https://github.com/KodeFoxx-Projects/Ember/issues/23) staat open.

## 0.4 · Ontwikkelbuild 20261217-0023

- **Samen ademen** en de vier andere ontgrendelde meditaties krijgen 51 korte, offline gesproken aanwijzingen in het Nederlands, Engels en Frans. De stem volgt het ritme, laat stiltes vallen en heeft een eigen volumeregelaar. Vrije rust blijft stil. De README toont één ademcyclus uit het spel.
- De automatische wandeling laat de ademklok één keer per frame lopen. De oefentijd komt daarmee overeen met een gewone speelsessie.
- Op Metal gebruikt de game bij 83% en 67% MetalFX Spatial als de GPU dit ondersteunt. De terugvaloptie is bilineaire filtering. Windows met Forward+ behoudt FSR.
- De benchmark en de meetwandeling pauzeren zodra Ember de focus verliest. De tijd op de achtergrond telt niet mee. De Mac-proeven openen de app via LaunchServices en controleren ook de foutuitvoer en de beelden van de rustscènes.

## 0.4 · Ontwikkelbuild 20261216-2355

- De beeldproef voor grotten herstelt na elke roep de oorspronkelijke camera-afstand. Voorheen kon de volgende opname van de ingang te ver ingezoomd zijn. De proef vergelijkt nu bij elke ingang en roep de positie, kijkrichting en beeldhoek op Laag en Hoog. De camera tijdens het spelen blijft ongewijzigd.
- De proeven voor de veldgids, grotten, het weer en de portretten stoppen als twee opnamen exact hetzelfde beeld bevatten. De foutmelding noemt beide opnamen.

## 0.4 · Releasekandidaat 20261216-1050

- **De vos blijft in beeld bij de eerste vondst in de ijsgrot.** De ijszuilen groeien tegen de oever en de camera blijft ervoor. De vindplaats en het geurspoor liggen nog op dezelfde plek.

- **Minder haperingen bij het inschakelen van Automatisch.** Als je op een geïntegreerde Windows-GPU het advies van **K** toepast, gebruikt de game dat in dezelfde sessie als beginstand bij de gemeten venstergrootte. De beeldkwaliteit kan daarna weer stijgen.
- Twee nieuwe proeven helpen bij het vergelijken van Windows en Mac. De wandeling meet een minuut per eiland met geluid, een vossenroep en een adempauze. De beeldproef toont dezelfde dertig grotbezoeken en het weer bij het Maanmeer overdag en 's nachts.
- De herstartproef kan op Windows rechtstreeks via de meegeleverde `Ember.exe` lopen en vergelijkt net als op de Mac alle dertig portretten.
- De [releasenotities](docs/RELEASE-NOTES.md) verzamelen ook de veranderingen uit 0848, 0929 en 1015 sinds de vorige openbare bèta.

## 0.4 · Ontwikkelbuild 20261216-1015

- **Samen ademen** heeft een eigen pauzeknop. Met **Spatie** of **A** op Xbox kun je op elk moment pauzeren en op hetzelfde punt verdergaan.
- **Drie ritmes naast elkaar.** Open de uitleg met **H** of **R3**. Vergelijk de ademritmes met de pijltjes, het richtingspad of de muis. De toelichting bij elke oefening werkt offline.
- **Een volle minuut of vijf minuten.** De timer begint bij je keuze. Van oefening wisselen behoudt je resterende tijd. Na afloop blijft de vos zitten.
- De automatische spelproef controleert nu de wandeling naar de grotuitgang en herstart de game nadat je via de klankkamer het Maanmeer bereikt.

## 0.4 · Ontwikkelbuild 20261216-0929

- **Het roodborstje vliegt voorop.** Blijf even staan wanneer het je bezoekt. Met een tweede roep kun je vragen waar nog iets te ontdekken valt.
- **Na vijf herinneringen** kun je verder ruiken naar onbekende vindplaatsen. Op de desktop loopt het spoor zo nodig door tot in de mijn. Ook de browser geeft je een volgend spoor naar de stenen.
- **De berg zingt terug.** Na het raadsel in Bloesemdal kun je de stenen blijven bespelen. Roep om de laatste vier tonen terug te horen en kijk hoe de kristallen oplichten. De doorgang blijft open.

## 0.4 · Ontwikkelbuild 20261216-0848

- **Samen ademen** kan vanaf de eerste wandeling. Ga zitten met **X** en druk op **F**, of gebruik **Y → RB** op Xbox. Drie oefeningen volgen de beweging van de vos, een lichtbloem en telpunten. Lees de uitleg op je eigen tempo en kies vrij ademen, één minuut of vijf minuten.
- **Een andere route door de berg.** De bochten en vindplaatsen variëren per bezoek. Zoek nesten vol lichtjes, hangende wortels, ijsaders, kristalbloemen en golvend zeewier. De onderste regel op de grotkaart brengt je naar een andere uitgang.
- **De klankkamer** ligt dieper dan de vier vondsten in Bloesemdal. Vind de vier tonen op drie stenen en roep om een aanwijzing. Je kunt altijd terug naar buiten.
- **Sneeuw** draait met de wind. Nabije vlokken hebben zes takken. Kijk tijdens een rustpauze ook eens naar de snuit van je vos.
- **Bediening** ondersteunt de nieuwe functies op toetsenbord, muis en controller. Bij focusverlies of ontkoppelen wordt de invoer van de controller losgelaten.

De [spelhandleiding](docs/MANUAL.md) beschrijft de bediening en bronnen. De [gids voor spelplezier](BIBLE.md) en de [praktijkgids](docs/SPELLBOOK.md) helpen bij de volgende speelproef.

## 0.4 bèta · Mac en grotten · 20261215-1416

- De openingsfilm houdt elk landschap in beeld als het laden of de eerste Metal-render langer duurt. De test simuleert een wachttijd van negen seconden en controleert de voskeuze na Esc, een klik en de A-knop.
- Het Finder-icoon blijft ook klein herkenbaar. De draaiende Mac-app heeft nu de naam en het pictogram van Ember. De pakketbouw verifieert de originele engine en ondertekent de aangepaste kopie lokaal.
- Op het Maanmeer blijven nu kort pootafdrukken op het ijs achter. Verse sneeuw verlengt hun levensduur. De waterval stopt meteen bij het verlaten van een grot.
- De Mac-bouwroute koppelt de tien Windows-icoonformaten rechtstreeks aan de starter. Dit verhelpt een fout in de lokale verwerking van `Ember.rc` op Apple Silicon.
- De veldgidsproef controleert alle vijf routes via de kaart, het zwemmen naast de ijsplaat en acht terugtochten uit de kristalgrot. De Windows-test voert nu ook de introproef uit.

## Ontwikkeling · 20261215-1405

- De startpagina toont de drie downloads, bewegende spelbeelden en twee opnamen uit de nieuwe grotten. GitHub markeert de uitgave van 1347 als **Latest**. De tag, de spelbestanden en de controlesommen zijn ongewijzigd.

## 0.4 · de vos en de vonk · 20261215-1347

- De vos kijkt naar een gouden vonk op het nieuwe pictogram van Ember. Je ziet het op de Windows-starter, in het spelvenster en op de Mac-app.
- De desktopgame opent met twintig seconden door de vijf werelden. De camera scheert over het water en het ijs en komt tussen de bloemen bij de vos. Met **Esc**, een klik of **A** sla je de intro over. Je komt altijd in de voskeuze.
- Volg op de kaart de ingang van elke grot of kies bij het Maanmeer de sneeuwvlok en druk op **G** of **R3** om meteen naar het ijs te gaan.
- De vijf grotten hebben ruwere rotsen, donkerdere kamers en geslepen edelstenen. Roep voor een echo en een golf van licht. In de kristalgrot en zeegrot wordt je vos nat onder de waterval en droogt hij daarna geleidelijk op.
- Iedere vos wisselt vijf verschillende roepen af. Wandelen geeft je vos ademruimte, stilstaan kost geen voedsel en de melding over uitrusten toont **Y** op de Xbox-controller.

## 0.4 · van de rivier tot onder de grond · 20261215-1158

- De vijf werelden beslaan samen 32,13 hectare. Alleen de Zonvallei heeft nog een volledig middenpad. Volg de rivier in het Koperwoud, loop over een bevroren meer, verken de eilandjes in het Bloesemdal en zoek getijdenpoelen in Duinbaai. De 155 vertrouwde fruitplekken kregen er 30 bij.
- Elke wereld heeft een eigen ondergrondse wandeling. Volg het geurspoor naar de ingang. Ga met **E** naar binnen, open de plattegrond met **M** en zoek de vier vondsten. Ontdek zwammen, smeltwater, kristallen, muisjes en krabben.
- De [veldgids](docs/VELDGIDS.md) bevat 105 kaarten in 21 hoofdstukken met 95 verschillende bronlinks. Vondsten uit eerdere versies blijven bewaard. Drijvende bladeren, ijs en ander materiaal reageren op de wind en op de vos.
- In het wortelgewelf opent een tweede deur naar de verlaten mijn. **T** laat de mijn muzikaal antwoorden. De vijf andere grotten hebben elk een eigen arrangement, watergeluiden en stenen die op je nabijheid reageren.
- **T** begroet ook hazen, vlinders, veldmuizen, krabben en scholen visjes. Benader ze rustig om te zien wat ze doen. Druk op **G** in de kaart of bij een vindplaats in de veldgids om snel te reizen.
- De desktopgame mengt 70 stapgeluiden voor 14 ondergronden en weersomstandigheden. Na regen drogen plassen langzaam op. Verse sneeuw dempt je passen. De vos roept op vier manieren, beweegt zijn bek mee en spint soms tijdens het rusten of bij een begroeting.
- Three.js deelt de nieuwe eilanden en 68 vindbare kaarten. Roep met **T** en luister hoe de stapjes veranderen. De zelfstandige HTML bevat ook de korte geluiden.

## 0.4 · veldgids en eilanden · 20261215-1126

- De [veldgids](docs/VELDGIDS.md) heeft 50 drietalige natuurkaarten met bronverwijzingen. Je ontdekt ze door je vos te kiezen, fruit te proeven, een plek te vinden of een dier te observeren. Tijdens een rustpauze blijven meldingen uit beeld.
- Elk eiland is bijna drie keer zo groot. De vijf landschappen hebben 25 nieuwe vindplaatsen, drie extra plassen en 155 fruitplekken waarvan 110 op hun vertrouwde plek. De kaart toont de nieuwe kustlijnen, grotten en stapeltjes stenen.
- De eerste steenstapel van elk eiland ontgrendelt een meditatie. Wissel tijdens het zitten met **Z** of het richtingspad tussen vrije rust, Ademlicht, Bosklanken, Winterdroom, Bloesemblik en Duinvlucht. De camera, bewegingen en muziek gaan geleidelijk in elkaar over.
- Het dagboek bewaart veldnotities apart van de 25 herinneringen. De demo en benchmark tellen niet mee. De Three.js-versie deelt de eilanden, geurroutes en 43 vindbare kaarten.
- De tests controleren droge paden naar alle 190 bestemmingen, oude dagboeken, toetsenbordindeling, de twaalf fruitsoorten en alle 32 combinaties van vrijgespeelde meditaties.

## 0.4 · ontwikkelbuild 20261215-1112

- De automatische beeldkwaliteit wisselde in het Koperwoud en op een volledig Retina-scherm soms om de 2,8 seconden tussen 83% en 100%. Na een terugval wacht Ember op aanhoudend hoge prestaties voordat het opnieuw opschaalt. De wachttijd geldt apart voor 67% en 83%.
- Bij een nieuw gebied of vensterformaat mag de game opnieuw meten. Handmatige standen en bestaande dagboeken behouden hun waarden.
- De speeltest controleert nu ook herhaald terugschakelen, onderbroken herstel en het wisselen van gebied en schermformaat. Zie de [Mac-metingen](docs/COMMS-DEV.md).

## 0.4 · concept voor de Mac-test · 20261215-0836

- De Mac kiest de 3D-schaal op basis van gemeten beeldsnelheid en schermgrootte. De instellingen tonen het actieve percentage. Op Retina-schermen kan de game ook een tussenstand boven 100% kiezen.
- De vuurstaart werpt licht en schaduwen in de nevel. Planten laten tegenlicht door. Wolken, noorderlicht, rotsen en de diepte van het meer hebben meer detail.
- De conceptbranch bouwt en controleert de vier releasebestanden voor de Mac-test. De openbare download blijft 0.2.

- Bij hoge kwaliteit krijgen de vossen meer en fijnere haren, de boomkruinen en paden meer structuur en de schaduwen zachtere randen. Zonlicht valt door de nevel tussen de bomen. Een korte beeldtest legt zes vaste scènes vast.

- De desktopgame wisselt de bedieningstips tussen toetsenbord en controller. Het naamveld heeft een schermtoetsenbord. De webversie leest ook standaardcontrollers uit.
- Gedeelde terreinindices, compacte plaatsingsgegevens en een tweede esdoornmodel op afstand verminderen opslag en tekenwerk. De spelwereld, fruitplekken, grotten en opgeslagen herinneringen blijven gelijk.
- De game hergebruikt de vossen, de reeën, de kaart en de shaders. FSR schaalt het 3D-beeld op bij 67% en 83%. Op 100% zijn de reflecties preciezer. Op een losse GPU en op de Mac komt daar indirect licht bij.
- De handmatige stand **150% · SSAA** tekent de wereld op een hogere resolutie en verkleint die voor het scherm. Wie deze stand kiest, kan met **K** de prestaties vergelijken met 100% en 83%. Automatisch kan op een krachtige GPU ook zelf naar 150% gaan.
- Vijf gesynchroniseerde muzieklagen per wereld reageren op dageraad, dag, avond, nacht en neerslag. De rustmodus krijgt een tweede arrangement. De desktopversie gebruikt Vorbis, een muziekfilter en galm.
- Het Windows-pakket bevat een native starter en een aparte Direct3D 12-optie. De oorspronkelijke starter blijft beschikbaar.

## 0.3 bèta · releasekandidaat 20261215-0736

- Windows en macOS kiezen elk hun eigen lokale Godot-pakketten voordat .NET de SDK zoekt. Windows kan nu ook met een lege NuGet-cache bouwen. Na de eerste build compileert `node tools/windows.mjs --compile-only` alleen de C#-code. Op de Mac gebruik je `bash tools/compile.sh`.
- De uitgepakte Windows-game doorliep de automatische speeltest op een RTX 4080. De [meetresultaten en resterende controles](docs/BOARD.md) staan per platform op het ontwikkelbord.

## 0.3 bèta · releasekandidaat 20261215-0656

- De vijftiende rustscène laat de vos met de kin op de voorpoten liggen. Een oor draait en soms gaat één oog open. Het ritme varieert, ook bij het gapen. Als een dier wegloopt komt de vos rustig terug in beeld.
- Pootjes wassen, slapen en de bezoekjes van vlinder en roodborstje krijgen meer kans als ze uitblijven. We bewaren ook gemiste kansen. Een vlucht die halverwege afbreekt door regen telt niet als landing. De tong volgt de opgetilde voorpoot.
- Gras en bloemen wijken in lage camerastanden voor de snuit van de vos.
- De eerste bui en het verdere weer variëren per sessie, streek en speldag. Hazen en reeën zoeken langs een droge route een schuilplaats en komen na een bui op verschillende momenten terug.
- Na ongeveer zestien seconden sprinten raakt een uitgeruste vos vermoeid. Wandelen geeft weer adem. Honger en vermoeidheid blijven afzonderlijk instelbaar. Ook fracties blijven bij opslaan bewaard.
- Vernieuwde snuiten, oren, tenen, staartkleuren en oogleden. De [fotogalerijen](docs/REFERENCE-REVIEW.md) geven kijktips voor de vijf vossen en acht andere dieren.
- Minder tekenwerk bij een stilstaand rustscherm. De benchmark negeert vensters die geen nieuw beeld tekenen. Een afzet op de grens van twee beelden kan de sprong niet meer voortijdig beëindigen.
- Nieuwe herstartproef voor Mac en Windows met een eigen dagboek, alle vier verzorgingsstanden, vijftien gesimuleerde minuten rust en dertig portretten.

## 0.3 in ontwikkeling · 20261215-0600

- **Over Ember** op desktop en web vertelt waarom Yves Schelpe het spel maakte en toont de volledige versie, het buildnummer en een link naar de repository.
- Veertien rustscènes en vijf camerabewegingen. De vos rekt zich uit, snuffelt in de wind en kan een sneeuwvlok op zijn neus krijgen. Ember onthoudt de laatste drie openingen. Bij een lange pauze slaat het spel de vier recentste scènes over.
- Een aparte klok stuurt windvlagen, vuurvliegjes, geritsel, lichtpuntjes en bewegingen in de slaap. De demo heeft een eigen reeks rustscènes.
- Vijf nieuwe harppartijen. De strijkers en harp komen na 48 maten weer bij hetzelfde beginpunt. Het weer en de houding van de vos bepalen hoe duidelijk de harp klinkt.
- Geleidelijke buien, lichte en hevige sneeuw, windvlagen en vallend blad. Dieren zoeken dekking en wachten even tot het opklaart.
- Sprinten, zwemmen en springen kosten meer conditie. Honger en vermoeidheid zijn onafhankelijk uit te schakelen onder **Verzorging**.
- Aangepaste gezichten, oogleden, pupillen en diermodellen op basis van [vossenstudies](docs/FOX-STUDIES.md) en [onderzoek naar acht andere dieren](docs/ANIMAL-STUDIES.md).
- Obstakels worden per gebied opgezocht. De regendruppels delen één buffer. Verre reeën en hazen hebben minder vaak een nieuwe houding nodig.
- De desktopbenchmark schrijft de vijftien metingen lokaal naar `benchmark.json`. De Windows-zip bevat een aparte teststarter. Op de Mac zijn de handtekeningen van alle onderdelen apart te controleren. Ondertekening met Developer ID en notarisatie zijn optionele vervolgstappen.

## 0.2 bèta · 20261215-0516

- De reeën kregen vloeiende contouren, vlekken in de vacht en nieuwe ogen. Het roodborstje vouwt zijn vleugels op en kijkt opzij. Vlinders hebben nu getekende vleugels en gebogen voelsprieten.
- Vijf visjes per gebied zwemmen langs de oever. Als er eentje opspringt, zie je belletjes en rimpels rond de landing.
- De eerste regenbui begint eerder. De weerklok loopt door tussen werelden. **R** wisselt tijdens het spelen en rusten tussen regen, sneeuw, nacht, zon en automatisch weer. De keuze blijft bewaard.
- De benchmark vergelijkt de drie kwaliteitsstanden bij dezelfde regenbui. De speeltest controleert nu ook de vorm van het ree, de weerkeuze en het opspringen van de visjes.

## 0.2 lokale testbuild · 20261215-0508

- De volgcamera van de vuurvos staat iets hoger en opzij. De vlammen zijn doorzichtiger zodat je het pad en de oren van de vos blijft zien.
- De grafische test schakelt tussen de drie profielen en controleert de vacht en omgevingsschaduwen.
- De README toont de rustmodus en de vijf werelden met beelden uit de Mac-game.

## 0.2 lokale testbuild · 20261215-0439

### Verkennen

- Bloesemdal en Duinbaai krijgen een eigen landschap, flora, licht en muziek. De vijf grotere werelden hebben onregelmatige randen, elk twee grotingangen en samen 25 herinneringen. De voortgang uit 0.1 blijft geldig.
- De desktopkaart toont de grotten. **F** legt een lichtspoor naar je markering of de dichtstbijzijnde nieuwe herinnering. De 110 fruitplekken hebben een langere groeitijd.
- De Three.js-versie heeft nu ook een interactieve kaart met kompas, fruit, hergroei, grotten en Nederlandse, Engelse en Franse bediening. [Ticket #4](https://github.com/KodeFoxx-Projects/Ember/issues/4) is getest in een WebGL-browser.

### Dieren en rust op desktop

- Elke vos kan een eigen naam krijgen. De ogen, oren, knieën, spronggewrichten en staart bewegen afzonderlijk. Afdrukken en geluiden volgen de voetstappen. De vuurvos draagt een bewegende vlammenstaart met vonken.
- Begroet een ree, kijk hoe een vogel landt of volg de vlucht van een haas. De dieren hebben vacht of veren en reageren op de omgeving. Een ontmoeting met een ree krijgt een apart teken per wereld.
- De rustcamera gaat van een close-up tot boven de bomen. De vos poetst zich, kijkt op, valt in slaap en krijgt soms bezoek op zijn neus of tussen zijn oren. De opnamen hebben nieuwe strijkerspartijen, zachte ademhaling en gesnurk.
- Lucht, wind, neerslag, licht, schaduw en het water veranderen tijdens je wandeling. Na het zwemmen schudt de vos zijn natte vacht uit.

### Techniek

- Vijftien benchmarkproeven vergelijken drie profielen. Ook de vacht, veren, schaduwen, omgevingslicht en waterreflecties schalen mee. Sneeuwvlokken en lichtdeeltjes bewegen op de GPU.
- De Mac-test controleert onder meer naamopslag, de dierenontmoeting, grotten, weer, zenposes en het advies. De browsertest controleert de tien richtingen tussen de vijf kaarten, rijp fruit, het kompas en oude dagboeken.
- Op Windows is het pakket samengesteld en gecontroleerd. De [speeltest op hardware](https://github.com/KodeFoxx-Projects/Ember/issues/1), [Apple-notarisatie](https://github.com/KodeFoxx-Projects/Ember/issues/2) en [controle op oudere GPU’s](https://github.com/KodeFoxx-Projects/Ember/issues/3) blijven open.

## 0.1 bèta · 20261215-0424

- GitHub Actions neemt het SHA-256-formaat van de repository over bij het klonen.
- De installer herhaalt tijdelijke downloadfouten tot drie keer. De gepubliceerde hashes blijven verplicht.

## 0.1 bèta · 20261215-0414

Eerste speelbare desktopbèta met een lichtere Three.js-versie.

### Spel

- Vijf vossen met eigen modellen, roepjes en eetgeluiden. Je vos kan honger krijgen, moe worden en weer op krachten komen.
- Drie vrij te verkennen landschappen, vijftien herinneringen, een aanklikbare kaart, een kompas en geursporen.
- Fruitstruiken en bomen met afzonderlijke vruchten die teruggroeien. De vos schudt hoog fruit los en eet het na de val.
- Muizensprongen, vluchtende dieren, vlinders, opspattend water en een rustmodus met bewegende camera en eigen muziek per wereld.
- Volgcamera, zoom, fotomodus, volledig scherm en directe taalwissel tussen Nederlands, Engels en Frans.

### Techniek

- Godot .NET met gedeelde C#-code en assets voor macOS op Apple Silicon en Windows x64.
- Demoroute, automatische 3D-resolutie en benchmark met negen proeven en een optioneel advies.
- Reproduceerbare builds met vaste toolchainversies, lokale tests, versiecontrole en SHA-256 per download.

### Bekende beperkingen

- De macOS-bèta is ad hoc ondertekend. Gatekeeper kan een gedownloade app tegenhouden.
- Windows x64 is verpakt en gecontroleerd op macOS. De grafische uitvoering op een pc moet nog worden bevestigd.
- De webversie heeft een eigen besturing en dagboek. De interactieve kaart, de verzorging, de zenmodus en de benchmark zijn desktopfuncties.
