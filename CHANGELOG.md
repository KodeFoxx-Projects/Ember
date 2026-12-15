# Wijzigingen in Ember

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
