# Praktijkgids voor Ember · twintig lessen uit het xQc Spellbook

Begin bij de [gids voor spelplezier en de speelproef van vijf minuten](../BIBLE.md). Kies daarna één werkwijze die past bij wat je tijdens het spelen zag.

Deze voorbeelden zijn geïnspireerd op [The Spells van alucardiox](https://github.com/alucardiox/xqc-spellbook#the-spells). Zoek de Engelse namen op in de [versie die we op 16 december 2026 hebben geraadpleegd](https://github.com/alucardiox/xqc-spellbook/blob/6879686803f8bb426f4654888f9725879640bd70/SPELLBOOK.md). De namen dienen als naslag en activeren geen opdrachten.

## Van spelersfeedback naar een proef

| Wanneer | Les voor Ember | Spells |
| --- | --- | --- |
| Een speler beschrijft wat er mis voelt | Bewaar de observatie en maak het gewenste gedrag toetsbaar. Bij “ik hoor steeds dezelfde roep” controleer je of [elke roep verschilt van de vorige twee](../game/Source/FoxVoice.cs). Luister daarna of dat verschil ook in de spelmix te horen is. | `yap-to-spec`, `lock-in` |
| Een ander model belooft mooiere beelden of meer fps | Verander één instelling. Vergelijk dezelfde camera, resolutie, wereld en weersituatie op dezelfde GPU. Bekijk ook de trage frames. | `heckler-alert`, `show-proof` |
| Er zijn meerdere goede ideeën | Maak korte, duidelijk verschillende proeven. Laat iemand de beelden of geluiden als A en B beoordelen zonder de maker te noemen. Noteer waarom één versie beter werkt. | `five-prototypes`, `youre-fired` |
| Het spelgevoel is onzeker | [Speel vijf minuten](../BIBLE.md#speelproef-van-vijf-minuten). Kijk waar de speler uit zichzelf stopt, terugkeert of de weg kwijtraakt. Noteer één moment om te behouden en één om te veranderen. | [`is-it-fun`](https://github.com/alucardiox/xqc-spellbook/blob/6879686803f8bb426f4654888f9725879640bd70/skills/is-it-fun/SKILL.md) |
| Een kleine aanpassing dreigt uit te groeien | Isoleer de instelling die ertoe doet. Probeer bijvoorbeeld alleen de hoogte van de introvlucht boven het ijs. Houd tijdelijke bediening uit de spelersversie. | `dont-overcook`, `debug-menu` |
| Een correctie komt terug | Leg de beslissing vast bij de bestaande handleiding of overdracht en voeg waar mogelijk een regressietest toe. De [introproef](../game/Source/Opening.cs) controleert bijvoorbeeld dat de voskeuze verschijnt na uitspelen én overslaan. | `save-the-spell`, `game-bible` |

## Voorbeeld met de rustmodus

**“Het voelt telkens hetzelfde als ik ga zitten.”** Ga in de gewone spelmodus op dezelfde plek meermaals zitten met **X** op het toetsenbord of **Y** op Xbox. Noteer per keer de opening, de eerste bezoeker en wat de camera doet. Herstart en vergelijk de volgende opening met de laatste drie. Zo kun je zien of de herhaling in de scène, de timing of de camera zit.

Gebruik de [profielproef](../tools/profile-test.mjs) op de Mac of [Ember-Test.cmd op Windows](BUILD-Windows.md) om opslag en variatie te controleren. Gebruik de vaste traileropname alleen om de beelden te vergelijken. Beluister de muziek bij een gewone start, want de automatische proeven gebruiken stille audio.

## Samenwerken en overdragen

- **Verdelen** (`swarm-it`, `swarm-less`, `the-car-guys`). Bij parallel werk kunnen model, geluid en spelregels los worden uitgewerkt. Spreek gedeelde gegevens zoals de straal van een poel vooraf af. Controleer daarna op dezelfde plek of vacht, voetstappen en rimpels tegelijk reageren.
- **Hervatten** (`let-it-cook`, `back-to-work`, `board-meeting`). Noteer bij een onderbreking in [COMMS-DEV](COMMS-DEV.md) de build, het platform, de laatste geslaagde proef en de eerstvolgende vraag. Zo kan een Mac-test aansluiten op het Windows-resultaat.
- **Controleren** (`make-no-mistakes`). Lees de wijziging terug en kies de relevante [projectproeven](../AGENTS.md). Houd een gesimuleerde druk op **Y** en een fysieke Bluetooth-test apart.
- **Externe hulpmiddelen beoordelen** (`credits-check`, `escape-my-owner`). Kijk welke bestanden een hulpmiddel wijzigt en welke toegang het vraagt. Baseer een kostenvergelijking op geregistreerd verbruik en vermeld welke cijfers ontbreken.
