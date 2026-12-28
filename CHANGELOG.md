# Numerion - história vývoja

[Od 0.66.0 po 0.78.1](#od-prasknutej-brány-po-dielňu) · [Verzie v obrazoch](README.md#verzie-v-obrazoch) · [Hrateľné vydania](docs/vydania.md)

## LUMEN · Akadémia objavov | 8. október 2026

V prvom prehliadačovom prototype si hráč za 40 mincí kúpil lúčne vajce a odniesol ho do liahne. Kým mu vyliahnutý spoločník zarábal mince, mohol vyraziť do troch pavilónov. Za riešenie 24 otázok získaval poznatky, ktoré mu otvorili prístup k vzácnejším vajciam a astrálnej bráne.

| Člen tímu | Časť pôvodnej akadémie |
| --- | --- |
| Ivan Beneda | Otázky, výpočet odmien, liahnutie, ukladanie postupu a test celého herného cyklu. |
| Peter Baláž | Pohyb a kamera, vstup z klávesnice aj dotyku, prepojenie pravidiel so scénou a lokálny server. |
| Aleksandra Talyzina | Rozloženie ostrova, tri pavilóny a modely postáv a spoločníkov. |
| Alexander Brezina | Úvodná obrazovka, ukazovatele mincí a poznatkov, panely a dotykové tlačidlá. |

Prototyp je v repozitári ako spoločná verzia tímu a dá sa dodnes spustiť samostatne. [Spustenie a pôvodné súbory podľa autorov](prototypy/og/README.md)

## 0.7.0 | Matematická akadémia v Unity

V akadémii už výber ročníka určoval, čo sa bude hráč učiť. Siedmaci, ôsmaci a deviataci dostali po 36 úloh. K témam patrili učebnicové kapitoly a hráč mohol matematiku použiť aj v ťahovom súboji spoločníkov.

- **Ivan Beneda** pripravil výber a vyhodnotenie otázok, 18 kapitol, pravidlá výbavy a súbojové ťahy.
- **Peter Baláž** prepojil herné jadro so scénou Unity a pripravil sieťovú vrstvu aj postup zostavenia.
- **Aleksandra Talyzina** vytvorila podobu akadémie v Unity a pripravila textúry prostredia.
- **Alexander Brezina** vytvoril prvé obrazovky štúdia, výbavy a súbojov aj ovládacie prvky pre dotyk.

[Matematické jadro](https://github.com/UCM-MS/Amogus67-Numerion/commit/467e362212ec5f6f16d539793472949a775f5e66) · [Prvé herné rozhranie](https://github.com/UCM-MS/Amogus67-Numerion/commit/afea5792d4480071654df1cad4840b027bdb6793)

## 0.11.0 | Ostrovy, mapa a spoločná miestnosť

Z akadémie sa otvorila cesta na tri expedičné ostrovy. Hráč si mohol upraviť postavu v 3D náhľade, nájsť cieľ na mape a po pripojení napísať spoluhráčovi.

- **Ivan** pridal 36 matematických úloh. Banka tak mala 144 otázok. Doplnil test, ktorý preveruje, že hráč dostane v jednej téme všetkých osem otázok.
- **Peter** prepojil chat miestnosti medzi klientom v Unity a webovým serverom a upravil pohyb postavy.
- **Aleksandra** vytvorila prostredie troch expedičných ostrovov.
- **Alexander** doplnil interaktívnu mapu, navigáciu a editor vzhľadu postavy.

[Sprievodca verziou 0.11.0](https://github.com/UCM-MS/Amogus67-Numerion/blob/7e46df352518b880a24955bd18d0d23dc1dd5ebd/README.md)

## 0.13.0 | Mira a prvý terénny denník

Mira previedla nového hráča ôsmimi krokmi. Na výprave už záležalo aj na tom, čo hráč na ostrove urobil. Denník si zapamätal návštevu, otvorenie príslušnej učebnice a dokončenie testu. Odmenu za tú istú výpravu si hráč vyzdvihol raz pre svoj ročník.

- **Ivan** napísal pravidlá sprievodcu, podmienky dokončenia výpravy a priznania odmeny.
- **Peter** napojil výpravy na uložený profil a upravil kameru pri prekážkach.
- **Aleksandra** oživila záhrady a pridala pohyb mentorov a bubliny nad postavami.
- **Alexander** pripravil obrazovky tutoriálu a denníka a navádzanie po mape.

[Pravidlá sprievodcu](https://github.com/UCM-MS/Amogus67-Numerion/commit/b837448bc91d2d6e1741629cbfbd188fbbc2d052) · [Kampus a mentori](https://github.com/UCM-MS/Amogus67-Numerion/commit/c469abcee849ebb91625993077f56be086ff68c2)

## 0.15.1 | Spoločník reaguje na hráča

Hráč mohol nechať spoločníka čakať, privolať ho späť alebo sa s ním pohrať. Pohyb a zvuk v súboji ukázali, kedy útok zasiahol a kedy ho súper zachytil štítom.

- **Peter** prepojil príkazy spoločníka s hrou a doplnil nastavenia ovládania.
- **Aleksandra** animovala reakcie spoločníkov a pripravila zvukové efekty súbojov.
- **Alexander** upravil zobrazenie útokov, súbojové efekty a rozloženie ovládania na mobile.
- Hra používala **Ivanove** pravidlá z predchádzajúcej verzie. V tomto míľniku nemal samostatnú zmenu jadra.

[Animácie a zvuk](https://github.com/UCM-MS/Amogus67-Numerion/commit/35c083eb7a0f519970d09ea02965f991e42ad267) · [Súbojové rozhranie](https://github.com/UCM-MS/Amogus67-Numerion/commit/ba8f8563f0d3fa6bab6a9ac6890fe733fb388a03)

## 0.19.0 | Tréneri a výpravy pre jedného hráča

Tobi sa kryl a liečil, Klára si pripravovala silný útok a Ema vedela vymeniť spoločníka podľa jeho výhody. Na postup v šesťetapovej **Ceste poznania** musel hráč vyhrať a počas súboja aspoň dvakrát správne odpovedať. Mimo arény pribudlo šesť terénnych výprav. K trom sa chodilo pešo, k ostatným cez portál.

- **Ivan** napísal rozhodovanie trénerov, podmienky postupu a odmeny za výpravy.
- **Peter** zapojil výpravy do scény a upravil chat aj zobrazovanie pohybu spoluhráčov.
- **Aleksandra** vytvorila terénne exponáty, figúry a animácie gest.
- **Alexander** rozšíril výber gest a upravil obrazovky výprav aj súbojov.

[Spoločná verzia 0.19.0 a postup spustenia](https://github.com/UCM-MS/Amogus67-Numerion/blob/8a459e84abd757865879074e158da9fe650dc39a/README.md)

## Medziverzie medzi 0.19.0 a 0.54.0

Medzi spoločnými školskými verziami pribudli preteky, Divočina aj listovanie v učebniciach. V tabuľkách nižšie vidno, kedy sa tieto mechaniky objavili. Konkrétnu zostavu si môžeš stiahnuť podľa čísla verzie a platformy. [Katalóg hrateľných vydaní](docs/vydania.md)

### Od šatníka ku knižnici

| Verzia | Čo sa dalo v hre robiť |
| --- | --- |
| 0.20.0 | V šatníku si hráč za zarobené mince kúpil nové oblečenie. |
| 0.21.0 | Oblečenie a doplnky sa dali kombinovať v šiestich slotoch. Za splnené denné úlohy získal hráč ďalšie mince. [Letecká a turistická súprava spredu aj zozadu](docs/media/history/0.21.0.webp) |
| 0.22.0 | Ku knižnici sa dalo prísť pešo popri fontáne a otvoriť ju klávesom E. Klávesom K si hráč otvoril ponuku, vybral si ročník a jednu zo šiestich tém. V ponuke našiel aj návrat k rozpracovanému testu z iného ročníka. [Knižnica na námestí](docs/media/history/0.22.0.webp) · [Výber ročníka](docs/media/history/0.22.0-grades.webp) |
| 0.24.0 | Úlohy prepojili matematiku s tým, čo hráč našiel na ostrove. Pri bazéne počítal, koľko vody zo 64-litrovej nádrže odčerpať, aby hladina klesla z troch štvrtín na päť osmín. |
| 0.26.0 | V denníku (J) si hráč vybral jednu úlohu na sledovanie a na mape sa označilo miesto, kde ju mohol začať. |
| 0.28.0 | Mapa rozlíšila cestu cez mosty od presunu portálom. Po výbere cieľa ukázala vlastnú polohu bielou šípkou, cieľ zlatým terčom a prechod portálom prerušovanou modrou čiarou. |

### Od jazdy na čas k pretekom proti akadémii

| Verzia | Čo sa dalo v hre robiť |
| --- | --- |
| 0.29.0 | Oblačný okruh sa jazdil na čas. Hráč prechádzal očíslovanými bránami, na modrých pásoch zrýchlil a po dvoch kolách videl svoj čas. Pri zásobovaní akadémie zároveň pribudla úloha s pomerom zásob a zľavou. [Oblačný okruh po štarte](docs/media/history/0.29.0.webp) |
| 0.30.0 | Za dve kolá sa dali získať medaily. Bronzová hranica bola 40 sekúnd, strieborná 28 a zlatá 20. |
| 0.31.0 | Hráč si pred štartom vybral motokáru. V ponuke porovnal jazdné vlastnosti aj zvuk motora a videl najlepší čas s vybraným vozidlom. |
| 0.32.0 | Do výberu tratí pribudol Krištáľový hrebeň. Kamaráti sa pripojili cez kód miestnosti a spoločné preteky mohli odštartovať, keď v nej boli aspoň dvaja jazdci. |
| 0.33.0 | V režime *Preteky proti akadémii* nastúpili na štart súperi z akadémie. Po zbere predmetu sa na dotykovej obrazovke zobrazilo tlačidlo na jeho použitie. |
| 0.34.0 / 0.35.0 | Na rovnakej ceste pri fontáne sme na Windows porovnali fotorežim s path tracingom. Zostava 0.34.0 používala 256 vzoriek, 0.35.0 ich používala 64. V novšej sa pohyb počas fotenia pozastavil a na obrazovke pribudol pokyn na návrat cez Esc. [Záber 0.34.0](docs/media/history/0.35.0-before.webp) · [Záber 0.35.0](docs/media/history/0.35.0.webp) |
| 0.36.0 | Na trati bolo vidieť výsledok použitia predmetu. Štít zachytil zásah, pasca za motokárou spomalila súpera a po páde vrátil jazdca k bráne záchranný dron. |

### Divočina, spoločná hra a učebnice

| Verzia | Čo sa dalo v hre robiť |
| --- | --- |
| 0.37.0 | V Pulznej aréne sa dalo trénovať proti trom súperom. Prvá Divočina mala tri stanovištia, na ktorých mohol hráč získať spoločníka vyriešením úlohy. |
| 0.38.0 | Do arény aj Divočiny sa dalo vstúpiť s kamarátmi z miestnosti. V Divočine sa hráči videli navzájom a každý zbieral spoločníkov do vlastnej zbierky. |
| 0.40.0 | Divočina sa rozrástla na sedem biotopov. Spoločná výprava žiadala naladiť tri signály. Aspoň jeden musel vyriešiť ďalší člen skupiny. [Mapa siedmich biotopov](docs/media/history/0.40.0.webp) |
| 0.41.0 | Pri prejazde pretekovou bránou si jazdec vyzdvihol len jeden z troch boxov. Medzi predmetmi pribudli pružina a dvojitý štít. |
| 0.43.0 | V učebnici sa dalo listovať od výkladu k riešenému príkladu a potom k vlastnému cvičeniu. Posledná strana *Zapamätaj si* zhrnula učivo. |
| 0.44.0 | Pred vstupom do akadémie sa na jednom paneli nastavovalo meno postavy aj ročník. [Profil pred začiatkom hry](docs/media/history/0.44.0.webp) |
| 0.45.0 | Tutoriál pri fontáne ukazoval, koľko z prvých ôsmich metrov hráč už prešiel. Ponuka *Kam vyrazíš?* spojila výpravy, Divočinu, preteky, arénu a duely. Na mobile sa dal pri výprave *Príliv zlomkov* zobraziť portál alebo rovno vstúpiť na ostrov. [Prvé kroky](docs/media/history/0.45.0.webp) · [Mobilný denník](docs/media/history/0.45.0-mobile.webp) |
| 0.46.1 | Po výbere chémie a ročníka sme prelistovali učebnicu, vyriešili šesť otázok s vysvetleniami a získali výsledok pre učiteľa. |
| 0.50.1 | Podľa denníka sme prešli Hmlistým lesom a Kryštálovou kotlinou a v Divočine chytili Volta aj Astru. |
| 0.53.1 | Po prológu sme od Miry prešli k príbehovej kapitole **Svetlo vo fontáne** a správnym riešením úlohy zosilnili ťah v súboji. |

## 0.54.0 | Príbeh akadémie a učivo ďalších predmetov

Od Prasknutej brány vedie príbeh cez šesť kapitol. Súboje sa vedia vrátiť k učivu, v ktorom hráč chyboval. Matematika má 36 kapitol a 216 otázok. Chémia, fyzika, biológia, geografia a dejepis pridali spolu ďalších 34 kapitol a 91 otázok. Učiteľ si môže v Unity zostaviť vlastný test a pri hodnotení si pozrieť odpovede žiaka.

Mimo príbehu si hráč v atlase sleduje, ktoré zo 14 druhov spoločníkov už našiel. S kamarátmi môže vyraziť do Divočiny, na motokárové preteky alebo do Pulznej arény, kde sa zápas dvoch dvojíc hrá na štyri víťazné kolá.

- **[Ivan](https://github.com/UCM-MS/Amogus67-Numerion/commit/abd1e2530cbbb1f93712a8e1f5d46c138a743c73)** rozšíril učivo a pravidlá príbehových súbojov, chytania divokých spoločníkov a odomykania odmien.
- **[Peter](https://github.com/UCM-MS/Amogus67-Numerion/pull/12)** prepojil scény s online miestnosťami a pripravil editory otázok, učebníc a testov aj nástroj na hodnotenie žiakov.
- **[Aleksandra](https://github.com/UCM-MS/Amogus67-Numerion/pull/14)** rozpracovala prostredia Divočiny a vzhľad spoločníkov. Pripravila aj odlišné zvuky pre trhovisko, prístav či kryštálovú oblasť.
- **[Alexander](https://github.com/UCM-MS/Amogus67-Numerion/pull/13)** spracoval rozhranie kroniky, atlas spoločníkov a listovanie v učebniciach. Na mape a v herných ponukách sprístupnil nové aktivity vrátane pretekov a Pulznej arény.

[Zdrojové súbory 0.54.0](https://github.com/UCM-MS/Amogus67-Numerion/tree/6efd79636f617fb228f7d79f02804a03efc21b7a) · [Spustenie zo zdrojov](README.md#spustenie-zo-zdrojov) · [História commitov tímu](https://github.com/UCM-MS/Amogus67-Numerion/commits/main/)

V [priebežnej verzii](https://github.com/UCM-MS/Amogus67-Numerion/tree/5fb3cb2723b96b289f6e6862f3d69c630d07b1a6) ešte bežali nové pravidlá so scénou z [0.19.0](https://github.com/UCM-MS/Amogus67-Numerion/tree/8a459e84abd757865879074e158da9fe650dc39a). Po spojení všetkých štyroch častí prechádza aj kontrola offline trénerov a hru možno zostaviť priamo z vetvy `main`.

## Od dielne po Mirin hlas

Počas novembra 2026 dostala prvá výprava jasnú trasu. Od Prasknutej brány viedla Mira hráča ku knihe, na trh a napokon na ostrov so zlomkami. O niekoľko verzií neskôr už učiteľ mohol poslať vlastnú kapitolu celej triede.

Dátumy patria pôvodným webovým verziám. Kliknutím na číslo otvoríš hrateľné vydanie, v poslednom stĺpci je záber z danej verzie. Triedne funkcie vyžadujú server. Webové ZIP-y v archíve sú určené na sólo hranie.

### Mira a prvá výprava

| Verzia | Dátum | Čo sa zmenilo | Záber |
| --- | --- | --- | --- |
| [0.55.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.55.0) | 16. 11. | V dielni artefaktov sa dali spracovať odmeny za úlohy. Pri truhlici už hráč videl, že po otvorení získa výbavu alebo prach na jej vylepšenie. | [Truhlica vedomostí](docs/media/history/0.55.0.webp) |
| [0.56.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.56.0) | 16. 11. | Mira a Iskra sa pri Prasknutej bráne prvýkrát postavili pred oživeného Strážcu. Scéna dostala vlastný zvuk a možnosť preskočenia. | [Prebudenie Strážcu](docs/media/history/0.56.0.webp) |
| [0.57.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.57.0) | 16. 11. | Mira začala hráča viesť cez knižnicu, trh a výpravu Príliv zlomkov až k prvému príbehovému súboju. Na trhu mohol pokračovať aj bez mincí. | [Svetlo vo fontáne](docs/media/history/0.57.0.webp) |
| [0.58.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.58.0) | 17. 11. | Do jednej knižnice sa presťahovalo všetkých šesť predmetov. Knihy sa dajú filtrovať podľa ročníka a hľadať podľa názvu. | [Šesť predmetov](docs/media/history/0.58.0.webp) |

### Truhlice a cesty po hlavnom ostrove

| Verzia | Dátum | Čo sa zmenilo | Záber |
| --- | --- | --- | --- |
| [0.59.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.59.0) | 22. 11. | Medzi otvorením truhlice a prevzatím odmeny pribudlo losovanie výbavy. Pri predmete sa zobrazí aj prach. Na úzkej obrazovke sa výsledok zmestí pod truhlicu. | [Otvorená truhlica](docs/media/history/0.59.0.webp) |
| [0.60.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.60.0) | 22. 11. | Fontána sa stala orientačným bodom na ceste k východnému nádvoriu. Od nej vidno most smerom k dejepisu. | [Námestie zhora](docs/media/history/0.60.0.webp) |
| [0.60.1](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.60.1) | 25. 11. | Šatník zakrýval časť trasy. Po presunutí k obchodu opäť vidno šípky, ktoré vedú z námestia k mostu. | [Cesta pred úpravou a po nej](docs/media/history/0.60.1.webp) |
| [0.61.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.61.0) | 25. 11. | Pri príchode na ostrov hráč vidí za fontánou hodiny a kryštál. Z námestia sa dá rozoznať odbočka na trh aj nástup na mosty. | [Vstup do akadémie](docs/media/history/0.61.0.webp) |

[![Priamy priechod na most pred presunom šatníka a po ňom](docs/media/history/0.60.1.webp)](docs/media/history/0.60.1.webp)

### Od učebnice ku kódu triedy

| Verzia | Dátum | Čo sa zmenilo | Záber |
| --- | --- | --- | --- |
| [0.62.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.62.0) | 25. 11. | Učiteľ prvýkrát zostavil kapitolu a vybral otázky do testu v prehliadači. Hru v lokálnej sieti sme vyskúšali v dvoch klientoch. | [Príprava hodiny](docs/media/history/0.62.0.webp) |
| [0.63.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.63.0) | 26. 11. | Žiaci zadali kód triedy a otvorila sa im pripravená učebnica. V skúšobnej hodine s výsledkom 5/6 sa pri jedinej chybe dalo zistiť, čo žiak vybral a ako mal príklad vyriešiť. | [Meranie na moste](docs/media/history/0.63.0.webp) |
| [0.63.1](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.63.1) | 26. 11. | Po odovzdaní testu sa žiak mohol vrátiť priamo k učivu od učiteľa. Nemusel znovu prechádzať celý výber kníh. | [Úloha z triedneho testu](docs/media/history/0.63.1.webp) |

### Kreslenie, preteky a hudba

| Verzia | Dátum | Čo sa zmenilo | Záber |
| --- | --- | --- | --- |
| [0.63.2](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.63.2) | 26. 11. | Pri dôležitom zvuku v popredí sa pozadie na chvíľu stíši a potom sa plynulo vráti na pôvodnú hlasitosť. | [Ovládanie zvuku](docs/media/history/0.63.2.webp) |
| [0.64.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.64.0) | 26. 11. | V kapitole *Zlomky bez hádania* si žiak vyznačí 1/3 ako 2/6 a pridá 1/6. V pretekoch sa prvá pečiatka z každej trate začala počítať do jazdeckej licencie. | [Tretina na šiestich dielikoch](docs/media/history/0.64.0.webp) |
| [0.65.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.65.0) | 26. 11. | V knihe pribudol zvuk ťahov pri kreslení. Štúdium, Divočina a aréna získali vlastný hudobný sprievod. V depe sa dá skontrolovať, z ktorých tratí ešte chýbajú pečiatky. | [Výber okruhu](docs/media/history/0.65.0.webp) |
| [0.66.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.66.0) | 26. 11. | Na každej zo štyroch tratí pribudne pri nájazde do posledného kola ďalšia hudobná vrstva. V akadémii a jej okolí dostalo 14 miest vlastnú hudbu. | [Začiatok posledného kola](docs/media/history/0.66.0.webp) |

### Čo pribudlo do 0.66.0

Mira sprevádza hráča od Prasknutej brány šestnástimi slovenskými replikami. Osem hudobných tém odlišuje príbehové strety vrátane premeny na Astru. Pri otázke hudba ustúpi a po návrate k súboju nadviaže.

| Knižnica | 0.54.0 | 0.66.0 | Prírastok |
| --- | ---: | ---: | ---: |
| Matematika | 36 kapitol, 216 otázok | 42 kapitol, 228 otázok | 6 kapitol, 12 otázok |
| Chémia, fyzika, biológia, geografia a dejepis | 34 kapitol, 91 otázok | 49 kapitol, 121 otázok | 15 kapitol, 30 otázok |
| **Spolu** | **70 kapitol, 307 otázok** | **91 kapitol, 349 otázok** | **21 kapitol, 42 otázok** |

V siedmackej kapitole *Koľko vody ostane pri bráne?* záleží na tom, z čoho sa počíta štvrtina. Keď strážca odoberie štvrtinu vody z nádrže naplnenej do dvoch tretín, zostane v nej polovica objemu. Žiak si ten istý rozdiel medzi časťou a celkom precvičí aj pri ďalšom zadaní.

**[Ivan Beneda](https://github.com/UCM-MS/Amogus67-Numerion/commit/6daca7fe71e548cfd8c382130887f45cc07ceda6)** doplnil terénne kapitoly a otázky, 33 predlôh pre triedu, pravidlá kartografickej výpravy a hudobnej úlohy na trhu. Jazdecká licencia sa počíta z rôznych okruhov. Kontroly overujú aj obnovenie priebežného testu a to, že opakované riešenie nepridelí druhú odmenu.

[Stiahnuť 0.66.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.66.0) · [Katalóg vydaní](docs/vydania.md) · [Zdrojové súbory na samostatnej vetve](https://github.com/UCM-MS/Amogus67-Numerion/tree/ivan/v0.66.0)

## Od Prasknutej brány po Dielňu

Pri Prílivníkovi žiak skladá štít zo štvrtín. V búrke už musí rozhodnúť, kam pošle energiu, keď jej na obe cesty nemá dosť. V Dielni mu tri merania zaplatia prvý diel do motokáry alebo do arény.

Dátumy sú z pôvodných webových zostáv z decembra 2026. Archívne balíky pribudli na GitHub neskôr. Číslo verzie otvorí vydanie. Odkaz v popise zobrazí záber z hry. Na spoločné miestnosti a hodiny s kódom je potrebný server.

### Hlasy postáv a predmetové ostrovy

| Verzia | Čo sa zmenilo |
| --- | --- |
| [0.66.1](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.66.1)<br>8. 12. | Mirin pokyn má aj titulky. Pri [Prasknutej bráne](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.66.1/zaber.webp) tak hráč rozumie prvému ťahu aj s vypnutým hlasom. |
| [0.66.2](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.66.2)<br>8. 12. | Pribudla [voľba hlasov](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.66.2/zaber.webp) pri prvom štarte. Po úvode počuť okrem Miry aj Tobiho, Emu a Kláru. |
| [0.66.3](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.66.3)<br>8. 12. | Medzi veľkými kruhmi na ostrove rovníc hráč vidí [rovnicu aj jej riešenie](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.66.3/zaber.webp). Učebnica a tematický test majú vlastné miesta. |
| [0.66.4](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.66.4)<br>8. 12. | Mira pri [návrat](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.66.4/zaber.webp)e z ostrova ukazuje cestu do Akadémie. Na hranici stanovišťa sa dá návrat potvrdiť rovno pri bráne. |
| [0.67.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.67.0)<br>8. 12. | Pri skleníku sa dá obísť [model rastliny](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.67.0/zaber.webp). Pred štartom pretekov si hráč prezrie aj vybranú motokáru. |
| [0.68.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.68.0)<br>8. 12. | V Lodenici zlomkov žiak [skracuje lano](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.68.0/zaber.webp). Pri príklade 3/4 − 1/8 vidí, koľko z ôsmich dielov ostalo po odstrihnutí. |

### Štít, svetlušky a Hodiny prílivu

| Verzia | Čo sa zmenilo |
| --- | --- |
| [0.69.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.69.0)<br>8. 12. | Štít z troch štvrtín zruší Prílivníkov bonus +9. V Divočine pribudla [Brána troch chodníkov](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.69.0/zaber.webp) pre dvoch. Učiteľ môže z chybných odpovedí vybrať príklad na spoločnú opravu. |
| [0.70.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.70.0)<br>12. 12. | Pri štyroch majákoch hráč najskôr [otočí zrkadlá](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.70.0/zaber.webp) a potom vyhľadá miesto podľa mapy. Pri prvom vyriešení každého majáka získa 18 XP a 12 mincí. |
| [0.71.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.71.0)<br>12. 12. | [Hodiny prílivu](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.71.0/zaber.webp) ponúkajú príbeh, krátky návod aj voľný vstup na námestie. V učebnici sa dá overiť výpočet na modeli, napríklad skladaním kociek do vrstiev. |
| [0.71.1](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.71.1)<br>12. 12. | [Rozhovor s Mirou](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.71.1/zaber.webp) sa započíta aj pri kratšej ceste cez trh. Kamera sa zdvihne pred stĺpikmi a pri prístrešku hľadá voľný výhľad. |
| [0.71.2](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.71.2)<br>12. 12. | Po chybe zostáva v cvičení viditeľná aj správna odpoveď. V aréne vidno tabuľu ponad prekážky a na štyroch tratiach sa rozsvietia [šípky v smere zákruty](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.71.2/zaber.webp). |
| [0.72.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.72.0)<br>13. 12. | V skrytom Atlase vzniklo osem samostatných hier. Pri [prieskume pod vodou](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.72.0/zaber.webp) sleduje hráč kyslík a hĺbku, vo vesmíre si vyberá úlohu v posádke. |

### Maják, búrka a ročné obdobia

| Verzia | Čo sa zmenilo |
| --- | --- |
| [0.73.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.73.0)<br>14. 12. | Signály majáka obsahujú šesť trás. V Prúdoch sa plánuje pohyb lode na [deviatich mapách](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.73.0/zaber.webp). Triedna verzia dostala QR pripojenie, tlač a opravné testy. |
| [0.74.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.74.0)<br>14. 12. | V príbehu Keď stíchne Akadémia treba [rozdeliť 12 jednotiek energie](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.74.0/zaber.webp). Ak pošleš 8 jednotiek čerpadlu a 4 stabilizátoru, odčerpáš vodu z kanála. Pri rozdelení 5 ku 7 prejdeš po veternej lávke. |
| [0.75.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.75.0)<br>14. 12. | [Sovia pošta](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.75.0/zaber.webp) skúša odhad vzdialenosti vo vetre a smeru v hmle. V tréningovej aréne pribudli pohyblivé terče a odmeny za míľniky. |
| [0.76.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.76.0)<br>14. 12. | V sezónnej ukážke sa výzdoba, hudba a úlohy menia podľa dátumu. [Adventný domček](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.76.0/zaber.webp) má 24 okienok a po otvorení darčeka sa príslušné okno rozsvieti. |

### Od štartovej listiny k nákupom za mince

| Verzia | Čo sa zmenilo |
| --- | --- |
| [0.77.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.77.0)<br>15. 12. | Pozvánka na preteky alebo do Pulznej arény platí 30 sekúnd. Hráči po prijatí potvrdia pripravenosť. [Osobné rekordy](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.77.0/zaber.webp) sa ukladajú aj mimo poradia miestnosti. |
| [0.77.1](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.77.1)<br>20. 12. | Pred súbojom vidno podmienku na dokončenie kapitoly. [V Divočine](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.77.1/zaber.webp) sa upravil pohyb spoločníkov. Atlas a Ročné obdobia sa oddelili od základnej hry. |
| [0.77.2](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.77.2)<br>20. 12. | [Pri mostoch a na námestiach](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.77.2/zaber.webp) sa upravili prekryté povrchy. Oba balíky v archíve vznikli v Unity 6000.7.1f1. |
| [0.78.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.78.0)<br>27. 12. | Dielňa prepojila mince z učenia s výbavou do pretekov a Pulznej arény. Za prvé splnenie [zákazky](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.78.0/zaber.webp) získa hráč 40 mincí. Na kúpu dielu už nepotrebuje stanovený čas na okruhu. |
| [0.78.1](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.78.1)<br>27. 12. | Po otočení displeja sa rozloženie [nákresu a ovládania](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.78.1/dielna.png) prispôsobí šírke obrazovky. Po vysvetlení sa ďalšie meranie otvorí na začiatku zadania. |

[Stiahnuť Dielňu](README.md#stiahnuť-a-hrať) · [Porovnať zábery](README.md#hlasy-a-ostrovy) · [Vybrať staršiu verziu](docs/vydania.md#od-mirinho-hlasu-po-dielňu)
