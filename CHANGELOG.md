# Numerion - história vývoja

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
