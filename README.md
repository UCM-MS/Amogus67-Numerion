# Numerion

Numerion je matematická hra pre 7. až 9. ročník ZŠ. Na ostrovoch akadémie zbieraš spoločníkov, vyberáš im výbavu a bojuješ s nimi v ťahových súbojoch. Pri silnejšom útoku riešiš úlohu zo svojej témy. Keď si ešte neveríš, môžeš zvoliť slabší výpad bez otázky alebo si postup precvičiť v učebnici.

**Chceš si zahrať hneď?** Posledná spoločne zostavená a overená verzia je **W05 · 0.19.0**. Obsahuje 144 matematických úloh, 18 kapitol, desať spoločníkov, troch trénerov a šesť terénnych výprav. [Overená verzia W05](https://github.com/UCM-MS/Amogus67-Numerion/tree/8a459e84abd757865879074e158da9fe650dc39a) · [Pôvodná akadémia bez Unity](#pôvodná-akadémia)

**W06 · 0.54.0** je ďalší tímový míľnik. Ivanova časť dodáva učivo a pravidlá. Peter pripája scénu, editor pre učiteľa, sieť a zostavenia. Aleksandra dodáva prostredia, modely a zvukové podklady. Alexander pripája hráčske obrazovky a ovládanie. Nasledujúci prehľad opisuje spoločnú W06 po spojení. Overenie celej hry pre Windows a web nasleduje po zlúčení všetkých štyroch častí.

## Čo prináša W06

| Čo chceš robiť | Kam ísť a čo si vyskúšať v spoločnej verzii |
| --- | --- |
| Prejsť príbeh s Mirou a spoločníkmi | V úvodnej scéne používaš kompas. Ak je nabitý na 3/4 a záblesk spotrebuje 1/4 celej kapacity, ostane polovica. Po návrate do akadémie ťa vedie Mira. V denníku otvor **Príbeh Akadémie** a sleduj **Kroniku Prasknutej brány**. Šesť kapitol sa otvára postupne. |
| Pripraviť sa na bossa | Keď má hra dosť odpovedí z tvojho ročníka, môže vybrať učivo, v ktorom si častejšie chyboval. Inak použije tému kapitoly. Prílivníkovi stúpa nádrž po štvrtinách. Pri plnej nádrži pomôže správne vyriešený štít. V Zrkadlovom archíve sleduješ osi odrazu a vo Veži štyroch signálov odhaduješ riziko výboja podľa rozsvietených svetiel. |
| Objavovať Divočinu | V denníku Divočiny vyber stopu alebo terénny zápis a označ ho na mape. Pri stretnutí môžeš divokého spoločníka oslabiť v súboji a načasovať hod kapsulou. Oslabenie rozšíri úspešnú zónu hodu. Atlas rozlišuje videné a chytené druhy a uvádza ich výskyt. Nájdeš aj vzácne stretnutia a spoločnú výpravu, v ktorej hráči ladia tri signály. |
| Pretekať | V ponuke **Preteky** vyber motokáru a okruh. **Na čas** sleduje osobný rekord, **Proti akadémii** pridá súperov a **S priateľmi** využíva spoločnú miestnosť. Štyri okruhy a štyri motokáry majú rôzne zákruty, zrýchlenie a zvuk motora. Na trati nájdeš skratky, prekážky, skokové rampy a boxy s ôsmimi druhmi predmetov vrátane turba, štítu, pasce a magnetu. Po vypadnutí z trate sa motokára vráti do pretekov. |
| Vyskúšať Pulznú arénu | Začni **Tréningom na terče** alebo si nastav mapu, pulznú zbraň a obťažnosť botov. Aréna má tri mapy a päť zbraní. Okrem voľného zápasu ponúka tímový režim **2 na 2** do štyroch vyhraných kôl. Pri hre s kamarátmi vstúpte do rovnakej miestnosti a otvorte **Arénu s priateľmi**. |
| Upraviť si postavu | V šatníku skombinuj čiapku, okuliare, šatku, bundu a ďalšie doplnky. V obchode sa gestá odomykajú podľa úrovne, mincí alebo splneného cieľa. Príbehové kolekcie odkazujú na Príliv, Archív a Signály. Pri skúšaní gest uvidíš pohyb postavy a počuješ jeho rytmus. |

**Spoločníci.** K pôvodným desiatim druhom pribudli Machor, Kvapka, Iskrovec a Krysolit. Ak chceš skúsiť súboj skôr, než vyrazíš na lov, v sólo hre navštív **Ostrov spoločníkov**. Pri vstupe čaká Tobi. Oslov ho klávesom **E** alebo dotykovým tlačidlom **Objav**.

Na orientáciu slúži minimapa, značka sledovanej úlohy, mapa akadémie a samostatná mapa Divočiny. V prístave počuješ iné ruchy než v záhrade. Počas pretekov hudba reaguje na drift aj zrýchlenie a v poslednom kole sa vystupňuje. Do zbierky pečatí z tratí patria tri motívy - Kompas, Oblak a Iskra.

### Učebnice, testy a práca učiteľa

Matematika vo W06 obsahuje **216 otázok a 36 kapitol** pre 7., 8. a 9. ročník. Chémia, fyzika, biológia, geografia a dejepis majú spolu ďalších **34 kapitol a 91 otázok**. V učebnici môžeš listovať, skočiť cez obsah na konkrétnu časť a odpovedať pri čítaní. Výsledok testu sa dá otvoriť znova aj s vysvetlením chýb.

1. **Učiteľ** otvorí v spojenom projekte Unity položku **Numerion > Editor učebníc**. Vyberie predmet a ročník, doplní výklad, vyriešený príklad, zhrnutie a zdroj.
2. V **Editore otázok** pripraví zadanie, možnosti, správnu odpoveď a vysvetlenie. V **Editore testov** vyberie šesť otázok danej témy a ročníka. Hra vie test zostaviť aj automaticky.
3. Po uložení zmien tím vytvorí novú zostavu. **Žiak** otvorí **Učivo** klávesom **K**, zvolí ročník a tému a absolvuje test. Web dovolí stiahnuť výsledok pre učiteľa ako JSON. Na počítači ho možno skopírovať do schránky. [Súbory učiva a postup úprav](unity/Assets/Lumen/Resources/Content/README.md)
4. Učiteľ otvorí **Numerion > Hodnotenie žiakov**, zadá dohodnutý kód žiaka a načíta výsledok zo súboru alebo zo schránky. Skontroluje konkrétne odpovede, vyberie známku od 1 do 5 a môže exportovať hodnotenie do CSV. Výsledok je lokálna kópia, ktorú žiak odovzdáva učiteľovi.

### Čo pridáva Ivanova časť

Matematické jadro obsahuje nový obsah učebníc, vyhodnocovanie testov, pravidlá prológu a šiestich príbehových kapitol. Ďalšie moduly určujú podmienky chytania a evidencie druhov v atlase, odomykanie gest a výstroja aj pretekárske pečate. Pravidlá sa dajú čítať a testovať mimo scény. Obrazovky a herné objekty, ktoré ich používajú, pribudnú pri spojení s ostatnými časťami. [Herné pravidlá](unity/Assets/Lumen/Core/API.md) · [Učivo a otázky](unity/Assets/Lumen/Resources/Content)

Pri spojení Ivanovho jadra s W05 prešli samostatné testy matematiky, postupu aj spoločníkov. Skripty sa skompilovali v Unity 6000.6.6f1. **Kým sa spoja zvyšné časti, vyber si pri offline trénerovi jednu zo šiestich matematických tém.** Menu z W05 ponúkne aj päť ďalších školských predmetov, pre ktoré tento tréner nevie založiť súboj. Alexandrova W06 zúži ponuku a Petrova W06 upraví kontrolu **Validate Offline Trainers** podľa rovnakého pravidla. Po ich pridaní spusti **Numerion > Validate Academy** a potom [hernú skúšku celej verzie](#herná-skúška-po-spojení-w06).

## Spustenie v Unity

1. Stiahni projekt a otvor jeho priečinok.

   ```sh
   git clone https://github.com/UCM-MS/Amogus67-Numerion.git
   cd Amogus67-Numerion
   ```

2. Pre overenú **W05** spusti `git worktree add --detach ../Numerion-W05 8a459e84abd757865879074e158da9fe650dc39a`. V Unity Hube vyber **Projects > Add > Add project from disk**, pridaj priečinok `Numerion-W05/unity` a otvor ho v **6000.6.6f1**.
3. Keď sa spoja všetky časti **W06**, aktualizuj hlavný klon pomocou `git pull --ff-only`. Do Hubu pridaj `Amogus67-Numerion/unity`. Spoločná W06 používa **6000.6.8f1**. Pred importom vždy skontroluj verziu uvedenú v [ProjectVersion.txt](unity/ProjectSettings/ProjectVersion.txt) daného klonu.
4. Po prvom importe otvor v okne **Project** scénu [Assets/Lumen/Generated/Academy.unity](unity/Assets/Lumen/Generated/Academy.unity) a stlač **Play**. Ak potrebuješ znova pripraviť scénu a jej nastavenia, v editore vyber **Numerion > Prepare Academy**.

Ak chceš otvoriť **spoločnú W02 (0.11.0)**, v koreni klonu spusti `git worktree add ../Numerion-W02 7e46df3`. V Unity Hube potom vyber `Numerion-W02/unity`. Obe verzie tak môžeš otvoriť vedľa seba.

## Prvé minúty v akadémii vo W05

Na titulnej obrazovke stlač **Hrať** a vyber si ročník. Prejdi po nádvorí k Mire a oslov ju klávesom **E**. Vyber si prvého spoločníka, nasaď ho, otvor mapu a nájdi pavilón **Čísla a zlomky**. Úvod dokončíš správnou odpoveďou na prvý príklad. Za prvé dokončenie dostaneš 120 mincí, 20 XP a vajíčko.

V menu otvor **Výprava > Učebnice a testy**, zvoľ si tému a prečítaj si riešený príklad. V siedmackej kapitole *Zlomky bez hádania* uvidíš, prečo 1/3 + 1/6 dáva polovicu. Tematický test vyberie šesť otázok. Päť správnych odpovedí stačí na úspech. Po teste si môžeš prejsť chyby aj s vysvetlením.

Mapu otvoríš klávesom **M**. Nájdeš na nej pavilóny aj portály na **Príliv zlomkov**, do **Geometrických ruín** a do **Observatória rovníc**. V menu **Výprava > Výpravy** sleduj tri ciele vybraného ostrova. Navštív ho, otvor tematickú učebnicu a zvládni celý test z príslušnej témy. Tlačidlo navigácie ťa nasmeruje k ďalšiemu cieľu. Odmenu 100 mincí, 35 XP a 15 XP pre spoločníka si môžeš vyzdvihnúť raz za každý ostrov a ročník.

Ak chceš vyzvať spoluhráča, v menu otvor **Spoločne > Hrať s priateľmi**, založ miestnosť a daj mu jej šesťznakový kód.

| Akcia | Klávesnica a myš |
| --- | --- |
| Pohyb, beh a skok | WASD alebo šípky, ľavý Shift, medzerník |
| Rozhliadnutie a vzdialenosť kamery | Podrž pravé tlačidlo myši a pohni myšou, priblíženie nastav kolieskom |
| Rozhovor alebo použitie stanovišťa | E |
| Mapa, denník, výber učiva | M, J, K |
| Chat a hlavné menu | Enter, Esc |

Na dotykovej obrazovke zapni virtuálne ovládanie. Pohyb ovláda páčka, skok a interakcia majú vlastné tlačidlá. Na menšom displeji odporúčame orientáciu na šírku.

## Zostavenie pre Windows a web

Príkazy spúšťaj v PowerShelli z koreňa repozitára. Pred zostavením zatvor Unity Editor s otvoreným projektom. Pri prvom zostavení potrebuje Unity prístup k svojim balíkom.

| Cieľ | Čo potrebuješ | Výstup |
| --- | --- | --- |
| Windows | Unity pre vybraný míľnik s podporou zostavenia pre Windows | `unity/Builds/Windows/LumenAcademy.exe` |
| Prehliadač | Ten istý editor s modulom **Web Build Support**, Python 3 a Node.js 24 | `lumen-unity-web/Builds/WebGL`, lokálny server ho podáva z `web/public/unity` |

**Windows.** Spusti zostavenie a potom otvor hráča. Pri prenose na druhý počítač skopíruj celý priečinok `unity/Builds/Windows` aj s dátami.

```powershell
.\unity\Tools\Build-Unity.ps1 -Action Build
.\unity\Builds\Windows\LumenAcademy.exe
```

**Web.** Prvý príkaz vytvorí webový projekt zo spoločných zdrojov, zostaví ho a pripraví súbory pre server. Druhý otvorí hru v prehliadači na lokálnej adrese `http://127.0.0.1:4174/`.

```powershell
.\unity\Tools\Build-Web.ps1
.\unity\Tools\Start-Lumen.ps1 -Mode Web
```

**Hra dvoch hráčov.** Po zostavení oboch verzií spusti `.\unity\Tools\Start-Lumen.ps1 -Mode Both`. Otvorí Windows hráča aj web na tom istom serveri. Pre ďalšie zariadenie v rovnakej sieti pridaj `-LAN` a otvor na ňom adresu, ktorú skript vypíše. Každý hráč použije vlastný profil. [Miestnosti a lokálne testovanie](web/UNITY-ONLINE-LOCAL.md)

Vo W06 môže server akadémie, Divočiny, pretekov a Pulznej arény prenášať polohy aj cez WebSocket. Služba zoskupuje pohyb s cieľovou frekvenciou 60 Hz. Skóre, zásahy, predmety a zápis profilu rieši HTTP služba. Šesťznakový kód pri voľbe **Hrať spolu** patrí spoločnej hernej miestnosti.

**Grafika vo W06 na Windows.** Podľa grafickej karty a zostavy si v nastaveniach vyberieš DLSS Super Resolution, FSR 2 alebo Intel XeSS. Ray tracing pri hraní a path tracing vo fotorežime vyžadujú DirectX 12 a kompatibilný hardvér. Ak chceš zostaviť verziu s XeSS, pred otvorením editora spusti v priečinku `unity` skript `.\Tools\Install-IntelXeSS.ps1`, ktorý je súčasťou spoločnej W06.

Ak je Unity nainštalované mimo Unity Hubu, zostavovaciemu skriptu zadaj `-UnityPath` s úplnou cestou k `Unity.exe`. Pri chybe skontroluj `unity/Artifacts/build.log` pre Windows alebo `lumen-unity-web/Artifacts/build-6.6.log` pre web. Podrobnosti o vykresľovaní a voliteľných modeloch sú v [poznámkach k webovej verzii](unity/docs/WEB.md) a [prehľade grafických podkladov](unity/docs/ASSETS.md).

## Pôvodná akadémia

**LUMEN · Akadémia objavov** je prvý hrateľný prototyp. S Node.js 24 ho spustíš z koreňa repozitára.

```sh
cd prototypy/og
node serve.mjs
```

Otvor `http://127.0.0.1:4173/` a vyber **Ideme objavovať**. Začínaš so 150 mincami. Kúp lúčne vajce za 40 mincí a zanes ho do liahne. S prvým spoločníkom sa vydaj do jedného z troch pavilónov. Tri rôzne správne odpovede odomknú vedecké vajce. Postup sa ukladá v prehliadači. [Ovládanie a pravidlá pôvodnej akadémie](prototypy/og/README.md)

## Vývoj hry

| Verzia | Čo pribudlo |
| --- | --- |
| Pôvodná akadémia, 8. október 2026 | Prvý ostrov v prehliadači, tri pavilóny s 24 otázkami, vajíčka a liaheň. |
| Týždeň 1 | Akadémia v Unity, základné rozhranie a sieťová hra. Matematické jadro obsahovalo 108 úloh v šiestich témach, 18 kapitol a pravidlá súbojov spoločníkov. [Matematické jadro prvého týždňa](docs/odovzdavky/w01/ivan-beneda.md) |
| Týždeň 2 | Všetky tri ročníky dostali po 12 úloh navyše. Pribudli expedičné ostrovy, mapa s navigáciou, úprava postavy a chat v miestnosti. Uložené výsledky hráča sa prenášajú aj do rozšíreného učiva. |
| Týždeň 3 · 0.13.0 | Osem krokov s Mirou, navádzanie cez mosty a portály a denník, ktorý si pamätá návštevu, učebnicu, test aj vyzdvihnutú odmenu. |
| Týždeň 4 · 0.15.1 | Pribudli [animácie spoločníkov a zvuk súbojov](https://github.com/UCM-MS/Amogus67-Numerion/commit/35c083eb7a0f519970d09ea02965f991e42ad267) a [nové zobrazenie súbojov, efektov a mobilného ovládania](https://github.com/UCM-MS/Amogus67-Numerion/commit/ba8f8563f0d3fa6bab6a9ac6890fe733fb388a03). |
| Týždeň 5 · 0.19.0 | V denníku otvor **Terénne výpravy** a vyber si zo šiestich úloh. Tri sú na ostrovoch za portálmi a k trom sa dostaneš pešo. V ponuke súbojov pribudli traja tréneri a **Cesta poznania**. [Zmeny herného jadra](https://github.com/UCM-MS/Amogus67-Numerion/commit/c7e9a7211657a324f0a00e2c05edd861436978ab) |
| Týždeň 6 · 0.54.0 | Rozšírené učivo, listovanie v učebniciach, editor pre učiteľa, príbehová kronika, Divočina s atlasom, preteky, Pulzná aréna a nové odmeny. [Priebeh a obsah spoločnej verzie](#čo-prináša-w06) |

### Ako fungujú offline výzvy vo W05

- **Tréningový súboj.** Tobi častejšie bráni a lieči, Klára si pripravuje zosilnený útok a Ema môže vymeniť spoločníka podľa typovej výhody. [Rozhodovanie trénerov](unity/Assets/Lumen/Core/OfflineTrainerRules.cs)
- **Cesta poznania.** Šesť etáp sa otvára postupne pre každý ročník. Na postup potrebuješ vyhrať a počas súboja aspoň dvakrát správne odpovedať. Bonus patrí za prvé splnenie každej etapy v danom ročníku. [Pravidlá etáp](unity/Assets/Lumen/Core/OfflineJourneyRules.cs)
- **Terénna výprava.** Na dvoch stanovištiach postupne zozbieraš pozorovania a pri druhom použiješ zistené údaje v matematickej úlohe pre svoj ročník. Pri prílivovom bazéne napríklad siedmak sčíta 3/8 a 1/4 vody, ôsmak zo známej časti dopočíta objem celého bazéna. [Stanovištia, otázky a podmienky odmeny](unity/Assets/Lumen/Core/OfflineFieldExpeditionRules.cs)

## Úprava hry

| Časť | Kde začať |
| --- | --- |
| Otázky a vysvetlenia | [Postup pre učiteľa a formát dát](unity/Assets/Lumen/Resources/Content/README.md) a [generátor matematického obsahu](unity/Tests/MathHarness/generate_content.py) |
| Učebnice a tematické testy | [Kapitoly a riešené príklady](unity/Assets/Lumen/Core/LessonCatalog.cs), [precvičovanie](unity/Assets/Lumen/Core/LearningService.cs) a [vyhodnotenie testu](unity/Assets/Lumen/Core/StudyTests.cs) |
| Spoločníci, útoky a výbava | [Pravidlá herného jadra](unity/Assets/Lumen/Core/API.md) |
| Ostrovy, portály a prostredie | [World](unity/Assets/Lumen/World) |
| Ovládanie, kamera a rozhranie | [Runtime](unity/Assets/Lumen/Runtime) |
| Spoločné miestnosti | [Server a pravidlá online hry](web/worker) |

Pri úprave existujúcej otázky zachovaj jej ID. Uložený profil podľa neho rozpoznáva vyriešené úlohy.

### Testy

Testy jadra používajú **.NET 10 SDK**, testy prototypu a miestností **Node.js 24**. Spusti ich z koreňa repozitára.

```sh
dotnet run --project unity/Tests/MathHarness/MathHarness.csproj
dotnet run --project unity/Tests/CoreHarness/CoreHarness.csproj
dotnet run --project unity/Tests/CompanionHarness/CompanionHarness.csproj
node prototypy/og/tests/academy-engine.test.mjs
node web/tests/unity-chat.test.mjs
node web/tests/unity-hosting.test.mjs
node web/tests/unity-release.test.mjs
```

Matematický test kontroluje aj výber podľa ročníka a načítanie staršieho profilu. Testy spoločníkov overujú súboj, výbavu a odmeny. Pri hlásení chyby uveď platformu a postup, ktorým ju vieš zopakovať. Pri chybnej matematickej úlohe pomôže jej znenie a zadaná odpoveď. [GitHub Issues](https://github.com/UCM-MS/Amogus67-Numerion/issues)

### Herná skúška po spojení W06

| Skúška | Ako spoznáš, že prešla |
| --- | --- |
| Nový hráč | Na čistom profile dokonči úvod s kompasom. Po návrate do akadémie nájdi Miru a sleduj cieľ na mape. |
| Hodina a test | V editore ulož vlastný výber šiestich otázok, vytvor zostavu a otvor rovnaký ročník a tému. Otázky sa zhodujú s výberom. Po dokončení sa dá prečítať vysvetlenie a odovzdať výsledok. |
| Kronika a Divočina | Dokonči prvú kapitolu, otvor nasledujúcu a potom znovu načítaj profil. V Divočine nájdi druh, chyť ho kapsulou a skontroluj jeho zápis v atlase. |
| Preteky a aréna | Zdvihni jeden box na okruhu, aktivuj predmet a prejdi cieľom. V aréne dokonči kolo a skontroluj skóre oboch tímov. |
| Windows a web spolu | Pripoj dva rôzne profily na rovnaký server. Jeden vytvorí miestnosť, druhý zadá kód. Vyskúšaj správu, pohyb v akadémii a spoločnú aktivitu. |

## Tím 3 · Amogus

| Člen | Zameranie |
| --- | --- |
| Ivan Beneda | Matematické učivo, testy a herné pravidlá |
| Peter Baláž | Integrácia, multiplayer a zostavenia |
| Aleksandra Talyzina | Prostredie, spoločníci a vizuálne efekty |
| Alexander Brezina | Rozhranie a jeho ovládanie |
