# Numerion

**[0.78.1 - Dielňa](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.78.1) · Dobrodružná hra pre 7. až 9. ročník ZŠ**

Na plávajúcich ostrovoch akadémie riešiš úlohy priamo počas výprav, trénuješ spoločníkov a pretekáš s kamarátmi. Pri Prasknutej bráne sa rozhodneš, či s Iskrou zaútočíš, alebo budeš kryť Miru. Zlomky, ktoré použiješ pri ladení kompasu, ti neskôr pomôžu odhadnúť, kedy Prílivník vyšle vlnu.

[Stiahnuť hru](#stiahnuť-a-hrať) · [Trailery](#trailer) · [Prvé kroky](#prvé-kroky) · [Pre učiteľov](#pre-učiteľov) · [Spustenie zo zdrojov](#spustenie-zo-zdrojov) · [Galéria verzií](#verzie-v-obrazoch)

## Stiahnuť a hrať

Na hranie nepotrebuješ Unity Editor. Stiahni si **jeden z dvoch ZIP-ov** a rozbaľ ho celý. Na počítači s Windows je najjednoduchšie spustiť prvý balík.

| Numerion 0.78.1 | Ako spustiť hru |
| --- | --- |
| [Windows x64 · 349 MiB](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/v0.78.1/Numerion-0.78.1-Windows-x64.zip) | Otvor `Spustit.cmd`. Ak obraz trhá, po zatvorení hry skús `Spustit-DX11.cmd`. Oba používajú rovnaký profil. |
| [Prehliadač · 128 MiB](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/v0.78.1/Numerion-0.78.1-Web.zip) | Potrebuješ Python 3.8+ a WebGL 2. Na Windows otvor `Spustit.cmd`, na Linuxe spusti `sh Spustit.sh` a na macOS `sh Spustit.command`. Okno lokálneho servera nechaj otvorené. |

**Kde ostane postup?** Windows 0.78.1 nadviaže na pôvodné zostavy 0.77.1, 0.77.2 a 0.78.0. Pred spustením zavri starú hru. Nové archívne balíky týchto verzií majú cez `Spustit.cmd` vlastné profily. V prehliadači použi rovnaký profil aj adresu.

**Webový ZIP je na sólo hranie.** Na [hodinu s učiteľom](#pre-učiteľov) alebo [hru s priateľmi](#hra-s-priateľmi) potrebuješ spoločný server. Ak chceš rovno vyskúšať novú výbavu, na námestí otvor [Obchod > Dielňa](#dielňa).

[Poznámky k vydaniu a SHA-256](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.78.1) · [Staršie verzie podľa platformy](docs/vydania.md) · [Zmeny od 0.66.0](CHANGELOG.md#od-prasknutej-brány-po-dielňu)

<details>
<summary>Numerion 0.66.0 pre Linux, Windows a prehliadač</summary>

| Numerion 0.66.0 | Ako spustiť hru |
| --- | --- |
| [Windows x64 · ZIP](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/v0.66.0/Numerion-0.66.0-Windows-x64.zip) | Zvoľ **Extrahovať všetko** a otvor `Spustit.cmd`. Ponechaj pri ňom všetky priečinky a knižnice. |
| [Linux x86_64 · TAR.GZ](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/v0.66.0/Numerion-0.66.0-Linux-x64.tar.gz) | V rozbalenom priečinku spusti `./Spustit.sh`. Grafická karta a ovládač musia podporovať Vulkan. |
| [Prehliadač · ZIP](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/v0.66.0/Numerion-0.66.0-Web.zip) | Potrebuješ Python 3.8+ a WebGL 2. Na Windows otvor `Spustit.cmd`, na Linuxe spusti `sh Spustit.sh` a na macOS `sh Spustit.command`. Okno servera nechaj otvorené. |

Spúšťače pre Windows a Linux ukladajú postup pre 0.66.0 oddelene od ostatných verzií.

- **Mira ťa sprevádza po akadémii.** Na prvej ceste má 16 slovenských replík. Hlas prepneš cez **Nastavenia > Zvuk > Hovorené rady Miry**. Pokyny zostávajú aj v texte.
- **Ostrovy spoznáš aj podľa hudby.** Vlastnú hudbu dostalo 14 miest. V príbehu zaznie osem tém. Kým riešiš otázku, rytmus ustúpi. Po návrate do súboja pokračuje.
- **V pretekoch počuješ nástup posledného kola.** Na každej zo štyroch tratí sa vtedy k hudbe pridá ďalšia vrstva.

Od 0.54.0 pribudlo aj **21 kapitol a 42 otázok**, [výprava s Mirou](#prvé-kroky), [učiteľský editor](#pre-učiteľov) a [jazdecká licencia](#nebeské-preteky-a-pulzná-aréna). [Prehľad zmien so zábermi z jednotlivých verzií](CHANGELOG.md#od-dielne-po-mirin-hlas)

[Staršie vydania](docs/vydania.md)

</details>

## Dielňa

Na štarte ti súperi ujdú, ale v zákrutách ich dobehneš? Skús najprv **zotrvačník**. Prvý stupeň pridá 8 % k zrýchleniu, kým nedosiahneš 60 % maximálnej rýchlosti. Ak strácaš čas po nárazoch, viac ti pomôžu **tlmiče**.

1. V Akadémii otvor **Obchod > Dielňa**. Pri výbere motokáry alebo vysielača nájdeš aj skratku **Diely za mince**.
2. Vyber diel a prepni **Teraz** a **Po kúpe**. Na modeli a číslach uvidíš rozdiel ešte pred zaplatením.
3. Použi mince, ktoré máš aj na tréning a výbavu spoločníkov. Ak ich nemáš dosť, vyber **Zákazku**. Za tri vyriešené merania dostaneš **40 mincí**, presne na prvý stupeň. Pri prvej chybe pomôže nápoveda, pri druhej uvidíš aj postup výpočtu.
4. Skontroluj zostatok a potvrď **Kúpiť**. Diel sa hneď namontuje. Vyraz **Proti akadémii** a sleduj, čo sa zmenilo.

| Čo vylepšuješ | Čo sa v hre zmení | Cena ďalšieho stupňa |
| --- | --- | --- |
| Všetky motokáry | Zotrvačník zlepší rozjazd, pneumatiky podržia rýchlosť v drifte, tlmiče skrátia spomalenie po náraze a kondenzátor predĺži turbo za trik. | 40 / 90 / 150 mincí |
| Vybraný pulzný vysielač | Zásobník pridá jeden alebo dva pulzy. Cievka skráti dobíjanie o 12 % alebo 24 %. Iskra, Ozvena, Prizma, Vektor a Kvazar majú každý svoje diely. | 40 / 90 mincí |
| Osobný štít v aréne | Štít môže mať štyri alebo päť dielikov. Obnova raz za život vráti jeden dielik po ôsmich alebo piatich sekundách bez zásahu. Funguje so všetkými vysielačmi. | 40 / 90 mincí |

Pečate sa ďalej počítajú do jazdeckej licencie. Čas na trati kúpu dielu nepodmieňuje. Diely pomáhajú iba v sólo hre proti súperom z akadémie. V online hre, časovke, Svetelnej stope a tréningu na terče hrá každý so základnou výbavou.

V 0.78.1 sa pri otočení displeja znova rozložia tlačidlá aj nákres merania. Po vysvetlení sa ďalšia úloha otvorí na začiatku zadania.

## Trailer

[Prehrať filmy z Numerionu](https://numerion-filmy.vezen.chatgpt.site/) · [Stiahnuť všetky strihy](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/trailery)

Kliknutím na záber otvoríš film. Dabing a slovenské titulky sa zapínajú samostatne. Filmy v časti [Plánované aktualizácie](#plánované-aktualizácie) predstavujú rozšírenia mimo základnej hry.

| **[Kým príde vlna](https://numerion-filmy.vezen.chatgpt.site/#vlna)** · 2:20 | **[Šesť záberov](https://numerion-filmy.vezen.chatgpt.site/#zabery)** · 2:06 |
| --- | --- |
| [![Iskra a Prílivník čakajú na prvú vlnu](docs/media/vlna.jpg)](https://numerion-filmy.vezen.chatgpt.site/#vlna) | [![Mira za volantom pred pretekovou bránou](docs/media/zabery.jpg)](https://numerion-filmy.vezen.chatgpt.site/#zabery) |
| Štít má jedinú štvrtinu. Stihneš s Iskrou doplniť ďalšie dve, kým udrie Prílivník? | Na mape je desať políčok. Mire vraj stačí šesť záberov. S Tobim si vyskúšaj cestu z knižnice na rieku aj na okruh. |
| [Slovenský dabing](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/trailery/Numerion-Kym-pride-vlna-SK-1440p60.mp4) · [Bez dabingu](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/trailery/Numerion-Kym-pride-vlna-Hudba-1440p60.mp4) | [Slovenský dabing](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/trailery/Numerion-Sest-zaberov-SK-1440p60.mp4) · [Bez dabingu](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/trailery/Numerion-Sest-zaberov-Hudba-1440p60.mp4) |

| **[Dve šestiny?](https://numerion-filmy.vezen.chatgpt.site/#sestiny)** · 2:08 | **[Kým zvon mlčí](https://numerion-filmy.vezen.chatgpt.site/#ticho)** · 1:56 |
| --- | --- |
| [![Klára a jej spoločník pred Akadémiou](docs/media/sestiny.jpg)](https://numerion-filmy.vezen.chatgpt.site/#sestiny) | [![Mira si zakrýva uši pri spomienke na zvon](docs/media/ticho.jpg)](https://numerion-filmy.vezen.chatgpt.site/#ticho) |
| Trieda má 85 % správnych odpovedí. Prečo polovica žiakov zvolila tú istú chybnú možnosť? Klára v skúšobnej hodine ukáže rozbor aj opravný test. | Ako spoznáš domov so zavretými očami? Mira to vždy vedela. Potom sa zdvihla rieka a v Akadémii stíchol zvon. |
| [Slovenský dabing](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/trailery/Numerion-Dve-sestiny-SK-1440p60.mp4) · [Bez dabingu](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/trailery/Numerion-Dve-sestiny-Hudba-1440p60.mp4) | [Slovenský dabing](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/trailery/Numerion-Kym-zvon-mlci-SK-1440p60.mp4) · [Bez dabingu](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/trailery/Numerion-Kym-zvon-mlci-Hudba-1440p60.mp4) |

### Plánované aktualizácie

Atlas a Ročné obdobia sú samostatné rozšírenia. Zábery pochádzajú zo skúšobných verzií. Balíky 0.78.1 obsahujú základnú hru.

| **[Za dverami Atlasu](https://numerion-filmy.vezen.chatgpt.site/#dvere)** · 2:24 | **[Rok v Akadémii](https://numerion-filmy.vezen.chatgpt.site/#rok)** · 2:40 |
| --- | --- |
| [![Tobi drží fotoaparát na brehu pri Akadémii](docs/media/dvere.jpg)](https://numerion-filmy.vezen.chatgpt.site/#dvere) | [![Mira a Iskra pri adventnom domčeku medzi jedličkami](docs/media/rok.jpg)](https://numerion-filmy.vezen.chatgpt.site/#rok) |
| Iskra chce od Tobiho osem pohľadníc. Kým nájdu poslednú, rozsvietia ulicu, preletia cez prstence a ponoria sa osemnásť metrov pod hladinu. | Mira si pod stromček praje ešte raz zažiť jeden deň. Iskra skúša uhádnuť ktorý. Cez kraslice, letné brány a poštu v hmle sa spolu vrátia k okienku číslo 14. |
| [Slovenský dabing](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/trailery/Numerion-Za-dverami-Atlasu-SK-1440p60.mp4) · [Bez dabingu](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/trailery/Numerion-Za-dverami-Atlasu-Hudba-1440p60.mp4) | [Slovenský dabing](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/trailery/Numerion-Rok-v-Akademii-SK-1440p60.mp4) · [Bez dabingu](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/trailery/Numerion-Rok-v-Akademii-Hudba-1440p60.mp4) |

<details>
<summary>Staršie trailery</summary>

### Pôvodná štvorica

| **[Jeden ťah](https://numerion-filmy.vezen.chatgpt.site/#tah)** · 2:00 | **[Prvá výprava](https://numerion-filmy.vezen.chatgpt.site/#vyprava)** · 1:36 |
| --- | --- |
| [![Iskra na palube pred príchodom vlny](docs/media/tah.jpg)](https://numerion-filmy.vezen.chatgpt.site/#tah) | [![Motokára vychádza na trať v Akadémii](docs/media/vyprava.jpg)](https://numerion-filmy.vezen.chatgpt.site/#vyprava) |
| Čo má štít spoločné s hladinou rieky? Hlavný trailer sleduje Iskru až k Prílivníkovi. | Tobi ťa prevedie od voľby spoločníka cez knižnicu až na štart pretekov. |
| [Slovenský dabing](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/trailery/Numerion-Jeden-tah-SK-1440p60.mp4) · [Bez dabingu](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/trailery/Numerion-Jeden-tah-Hudba-1440p60.mp4) | [Slovenský dabing](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/trailery/Numerion-Prva-vyprava-SK-1440p60.mp4) · [Bez dabingu](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/trailery/Numerion-Prva-vyprava-Hudba-1440p60.mp4) |

| **[Šesť odpovedí](https://numerion-filmy.vezen.chatgpt.site/#odpovede)** · 1:40 | **[Návrat k bráne](https://numerion-filmy.vezen.chatgpt.site/#navrat)** · 1:00 |
| --- | --- |
| [![Klára predstavuje hodinu zlomkov](docs/media/odpovede.jpg)](https://numerion-filmy.vezen.chatgpt.site/#odpovede) | [![Strážca v svetle Prasknutej brány](docs/media/navrat.jpg)](https://numerion-filmy.vezen.chatgpt.site/#navrat) |
| Klára pripraví triedny test a na jednej chybnej odpovedi ukáže spoločné precvičovanie. | Mira sa vracia k bráne, pri ktorej jej pokazený kompas raz ukázal správne. |
| [Slovenský dabing](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/trailery/Numerion-Sest-odpovedi-SK-1440p60.mp4) · [Bez dabingu](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/trailery/Numerion-Sest-odpovedi-Hudba-1440p60.mp4) | [Slovenský dabing](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/trailery/Numerion-Navrat-k-brane-SK-1440p60.mp4) · [Bez dabingu](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/trailery/Numerion-Navrat-k-brane-Hudba-1440p60.mp4) |

| **[Osem svetov Atlasu](https://numerion-filmy.vezen.chatgpt.site/#svety)** · 1:32 | **[Štyri ročné obdobia](https://numerion-filmy.vezen.chatgpt.site/#obdobia)** · 1:40 |
| --- | --- |
| [![Loď zo Slnečných plachiet prelieta prstencami nad Aurigou](docs/media/svety.jpg)](https://numerion-filmy.vezen.chatgpt.site/#svety) | [![Vianočné stromčeky pri zasneženej fontáne](docs/media/obdobia.jpg)](https://numerion-filmy.vezen.chatgpt.site/#obdobia) |
| Osem sólo hier. Pod hladinou sleduj sonar, nad Aurigou prevezmi kormidlo. | Adventné okienka, lampióny a Stopy roka na námestí. Každé ročné obdobie má vlastnú skladbu. |
| [Hudba a ruchy](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/trailery/Numerion-Osem-svetov-Atlasu-Hudba-1440p60.mp4) · [Slovenský dabing](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/trailery/Numerion-Osem-svetov-Atlasu-SK-1440p60.mp4) | [Hudba a ruchy](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/trailery/Numerion-Styri-rocne-obdobia-Hudba-1440p60.mp4) · [Slovenský dabing](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/trailery/Numerion-Styri-rocne-obdobia-SK-1440p60.mp4) |

[Prvá ukážka Atlasu](https://numerion-filmy.vezen.chatgpt.site/#atlas) · 1:24 · [Stiahnuť MP4](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/trailery/Numerion-Atlas-Planovany-obsah-1080p60.mp4)

https://github.com/user-attachments/assets/53950e6f-55f2-4dee-8e75-ee33f529ba68

[Pôvodný trailer s hudbou bez komentára (0:32)](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/trailery/Numerion-povodny.mp4)

| Prasknutá brána · 0:45 | Na hodine · 1:12 | Ako sa hrá · 1:18 |
| --- | --- | --- |
| [![Iskra pred Strážcom brány](docs/media/prasknuta-brana.webp)](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/trailery/Numerion-prasknuta-brana.mp4) | [![Žiak zadáva kód hodiny a prezývku](docs/media/na-hodine.webp)](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/trailery/Numerion-na-hodine.mp4) | [![Hráč vychádza na pretekový okruh](docs/media/ako-sa-hra.webp)](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/trailery/Numerion-ako-sa-hra.mp4) |
| Prvé stretnutie so Strážcom a matematika pri bráne. | Ako učiteľ pripraví hodinu a čo po pripojení vidí žiak. | Od učebnice cez súboj s Iskrou až na pretekový okruh. |

[Všetky trailery na stiahnutie vrátane pôvodného dabingu](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/trailery)

</details>

## Prvé kroky

[Ovládanie](#ovládanie-v-akadémii) · [Učivo a testy](#učivo-a-testy) · [Spoločníci a súboje](#spoločníci-a-súboje) · [Príbeh](#kronika-prasknutej-brány) · [Výpravy](#výpravy-a-divočina) · [Preteky a aréna](#nebeské-preteky-a-pulzná-aréna) · [Hra s priateľmi](#hra-s-priateľmi)

Strážca zablokoval Prasknutú bránu. Kým ju Mira otvára, vyberieš Iskre prvý ťah. Kompas má tri štvrtiny energie a jeden záblesk spotrebuje štvrtinu celej kapacity. Koľko ti ostane? S tou istou bránou sa stretneš aj neskôr, tentoraz s vlastným spoločníkom.

1. Pri prvom štarte si vyber slovenský dabing alebo iba titulky. Zvoľ **Nová výprava**, vyber ročník a stlač **Vstúpiť do akadémie**. Pri bráne pomôž Mire s obranou a nalaď kompas. Ak už úvod poznáš, cez **Voľnú hru** vojdeš priamo na námestie.
2. Na **Námestí objavov** oslov Miru klávesom **E**. Na dotykovej obrazovke použi **Objav**. V knižnici si otvor prvú kapitolu pre svoj ročník a vyskúšaj príklad.
3. Na trhu otvor cvičnú truhlicu. Potom sa vydaj na výpravu **Príliv zlomkov**. Pri bode A nájdeš zadanie, pri bode B ho vyriešiš. Cez portál sa vráť do akadémie.
4. V **Kronike** pokračuj kapitolou **Svetlo vo fontáne**. Ak nevieš, kam ísť, otvor **Denník úloh**, vyber výpravu a stlač **Ukázať cestu**. Mapu otvoríš klávesom **M**.

<details>
<summary>Prvá cesta v projekte 0.54.0</summary>

Po výbere spoločníka prejdi cez most do pavilónu **Čísla a zlomky**. Pri kvízovom kiosku vyrieš úlohu a vráť sa ku knihe na námestí. Otvor prvú kapitolu pre svoj ročník. Za dokončenie úvodu získaš 120 mincí, 20 XP a vajíčko.

</details>

### Ovládanie v akadémii

| Akcia | Klávesnica a myš |
| --- | --- |
| Pohyb, beh, skok | WASD alebo šípky, ľavý Shift, medzerník |
| Rozhliadnutie a priblíženie | Podrž pravé tlačidlo myši a pohni myšou. Vzdialenosť uprav kolieskom. |
| Osloviť postavu alebo použiť stanovište | E |
| Mapa, denník, učivo | M, J, K |
| Gestá, chat, ponuka | B, Enter, Esc |

Na mobile ovládaš pohyb virtuálnou páčkou. **Objav** použije blízky objekt alebo osloví postavu. V nastaveniach si môžeš prehodiť dotykové ovládanie na ľavácke rozloženie.

## Učivo a testy

Stlač **K** alebo zájdi do centrálnej knižnice. Vyber ročník, predmet a tému. Knihu nájdeš aj podľa časti názvu. Ak si už na predmetovom ostrove, na miestnej polici sú kapitoly k danému predmetu.

Knižnica 0.78.1 má **124 kapitol a 415 otázok**. Matematika má v každom ročníku 20 kapitol a 88 otázok. Ďalších 64 kapitol a 151 otázok patrí chémii, fyzike, biológii, geografii a dejepisu.

V [Dielni](#dielňa) je navyše **24 zákaziek so 72 meraniami**. Každý ročník má osem zákaziek. Odmenu za tú istú zákazku v jednom ročníku získaš raz, aj keď vymeníš vysielač. Pokusy môžeš opakovať bez zmeny známky či odovzdaného testu.

| Ročník | Čo si otvoriť | Čo treba zistiť |
| --- | --- | --- |
| 7. | Koľko vody ostane pri bráne? | Nádrž je plná do 5/6. Ak odtečie 1/4 kapacity nádrže, je to to isté, ako keď odtečie 1/4 vody v nej? |
| 8. | Ktorý čas vystihuje kolo? | Päť kôl trvalo 40, 39, 61, 41 a 39 sekúnd. V treťom bola zastávka v depe. Zmenila viac priemer alebo medián? |
| 9. | Lano ponad roklinu | Kotvy sú od seba vodorovne 12 m a výškovo 5 m. Aké dlhé má byť lano, keď na každom konci potrebuješ ešte pol metra? |

<details>
<summary>Skontrolovať riešenia</summary>

- **Nádrž.** Pri odtoku štvrtiny kapacity zostane `5/6 - 1/4 = 7/12` nádrže. Pri odtoku štvrtiny vody ostanú tri štvrtiny pôvodného množstva, teda `5/6 × 3/4 = 5/8` nádrže.
- **Okruh.** Časy 40, 39, 61, 41 a 39 sekúnd majú priemer 44 s. Po zoradení je uprostred 40 s. Dlhá zastávka teda posunula priemer nad medián.
- **Roklina.** Priama vzdialenosť je `√(12² + 5²) = 13 m`. S dvoma polmetrovými úsekmi na uchytenie potrebuješ 14 m.

</details>

**Vyskúšaj si postup v knihe.** V kapitole *Zlomky bez hádania* vyznač jednu tretinu ako dva zo šiestich dielikov a pridaj ďalšiu šestinu. Vyfarbená je polovica. Na chémii v kapitole *Čo sa dá oddeliť zo zmesi?* rozhoduješ, ako získať piesok a soľ zo slanej vody. Filter zachytí piesok, po odparení vody zostane soľ.

**Rozpracovaný tematický test** môžeš dokončiť neskôr. Na úspech potrebuješ aspoň 70 %, teda päť zo šiestich správnych odpovedí. Pri chybe si porovnáš svoju voľbu so správnym riešením, prečítaš vysvetlenie a môžeš sa vrátiť ku knihe. Prvý úspešný celý test v danej téme a ročníku prináša **50 XP, 40 mincí a 25 XP pre spoločníka**. Ďalšie pokusy slúžia na precvičenie.

## Spoločníci a súboje

V zbierke je **14 druhov**. Každý má vlastnú matematickú špecializáciu. Kvapka pracuje so zlomkami, Iskrovec s percentami a Krysolit s geometriou. Aktívny spoločník s tebou chodí po akadémii. Môžeš ho nechať čakať, privolať späť alebo sa s ním pohrať.

V súboji vyberajú obaja tréneri ťah pre rovnaké kolo. Sleduj zdravie, energiu a to, či sa súper práve kryje alebo sústredí.

| Ťah | Kedy sa oplatí |
| --- | --- |
| Útok spoločníka | Stojí 2 energie a má základnú silu 26. Vyrieš zadanie, aby útok zasiahol. Správne riešenie z vlastnej špecializácie zvýši účinok. |
| Rýchly výpad | Pri nedostatku energie môžeš zaútočiť aj bez úlohy. Má silu 8, súperov štít ho môže zachytiť a do podmienky správnych odpovedí sa nepočíta. |
| Ochranný štít | Pri správnej odpovedi zachytí až 14 poškodenia a vráti 2 energie. Hodí sa pred ohláseným silným zásahom. |
| Sústredenie a Obnova | Sústredenie stojí 1 energiu a posilní ďalší úspešný útok o polovicu. Obnova stojí 3 energie a pri úspechu vráti 30 zdravia. |
| Vystriedať | Ak máš v tíme ďalšieho spoločníka, môžeš ho poslať do súboja. Výmena prebehne pred útokmi a využije tvoj ťah v tomto kole. |

Prvý tréning si môžeš dať na **Ostrove spoločníkov**, kde pri vstupe čaká Tobi. Tobi sa kryje a lieči, Klára pripravuje zosilnený útok a Ema mení spoločníkov podľa výhody. Pre dlhšiu výzvu otvor **Cestu poznania**. Má šesť etáp. Na postup potrebuješ v jednom súboji vyhrať a aspoň dvakrát správne odpovedať. Odmenu za etapu získaš v danom ročníku raz.

### Výbava, mince a odmeny

Za správne riešenia získavaš skúsenosti, mince a výbavu. Spoločník môže naraz nosiť talizman, čelenku, jadro a náramok. Nová čelenka nahradí tú, ktorú už má nasadenú. Artefakty zlepšuješ za prach. Opakovaním už odmenenej otázky ďalšiu odmenu nezískaš.

V denníku si môžeš sledovať napríklad dennú úlohu **Päť správnych**. Za päť nových správnych odpovedí prináša 45 mincí. V **Obchode** pri geste vidíš potrebnú úroveň a cenu. V šatníku potom môžeš kombinovať oblečenie a doplnky a pozrieť si postavu v 3D. Gestá zahráš klávesom **B**.

### Zvonkohra na trhu

V ponuke **Obchod** si cez **Obchod na mape** nájdi stánok a prejdi k nemu. Až priamo pri ňom sa objaví **Zvonkohra**. Stlač **Vypočuť zvony**, vyrieš zadanie a vyber zvon s výsledkom. Ak má zvonkohra hrať tri štvrtiny zo 16 dôb, vyber zvon s číslom 12. Pri nesprávnej voľbe dostaneš radu a môžeš skúsiť ďalší zvon. Za prvé dokončenie všetkých troch taktov dostaneš **30 mincí a 12 XP**.

## Kronika Prasknutej brány

V ponuke zvoľ **Príbeh akadémie > Začať príbeh**. Prvá kapitola sa začína pri fontáne, kde Tobi našiel úlomok kompasu. Kapitoly sa odomykajú postupne. Keď už má hra pri vhodnej téme aspoň dve tvoje odpovede, môže pri ďalšom stretnutí uprednostniť učivo, v ktorom si robil chyby.

| Kapitola | Čo si v súboji všimnúť |
| --- | --- |
| Svetlo vo fontáne | Tobi ťa učí striedať útok so štítom, aby ti nedošla energia. |
| Ticho pod kupolou | Keď sa Klárin Rovnik sústredí, jeho ďalší výpad zosilnie. |
| Návrat k bráne | Strážca má dve fázy. Oplatí sa šetriť energiu aj na čas po rozbití kryštálového obalu. |
| Srdce prílivu | Pri plnej nádrži (4/4) príde vlna. Na Ochrannom štíte už svieti 1/4. Doplň ho na 3/4 a potvrď ťah. Správny štít zruší prílivový bonus +9. Bežný útok sa stále vyhodnotí podľa sily útoku a obrany. |
| Zrkadlový archív | Spojené zrkadlá tlmia útok. Vyčkaj na rozostúpenie alebo vyrieš úlohu na Sústredenie. |
| Veža štyroch signálov | Počet červených svetiel napovedá pravdepodobnosť výboja. Podľa nej sa rozhodni, či riskneš útok alebo sa budeš brániť. |

## Výpravy a Divočina

**Signály majáka a Prúdy.** Otvor knižnicu (**K**) a vyber **Signály majáka**. Na každej zo šiestich trás ťa čakajú tri úseky. Hodnotu nastavíš na stupnici alebo tlačidlami plus a mínus. Cez **Prúdy** sa dostaneš na deväť máp, kde pri plánovaní ďalšieho ťahu musíš počítať aj so smerom vody.

**Keď stíchne Akadémia.** V sólo hre otvor **Príbeh > Keď stíchne Akadémia**. S Mirou a Iskrou sa pokúsiš znovu rozozvučať zvon. Máš dvanásť dielov energie. Čerpadlo potrebuje aspoň osem, stabilizátor sedem. Jeden stroj otvorí kanál s nádržami, druhý sprístupní veternú lávku. Kým sa ani jeden nerozbehne, môžeš energiu znova rozdeliť. Výpravu môžeš začať aj bez dokončenej Kroniky.

**Terénne výpravy** spájajú pozorovanie s výpočtom. V denníku si vyber jednu zo šiestich úloh. K trom sa ide pešo po akadémii, k trom cez ostrovné portály. Navštív postupne stanovište A a B a až potom vyrieš zadanie. Pri kalibrácii observatória napríklad hľadáš hodnotu `x` v rovnici `2x + 3 = 11`. Pri zásobovaní zas počítaš, koľko zostane zaplatiť po zľave.

**Divočinu** nájdeš pod **Herné zóny > Divočina**. Na prvej výprave *Za hranicou mapy* si vo Vstupnom háji prečítaj odkaz hliadky. Dovedie ťa k jazierku so Zlomkom. Pri stretnutí môžeš skúsiť priamy odchyt alebo so spoločníkom najskôr bojovať. Keď divokému tvorovi klesne zdravie na 60 % alebo menej, máš na presný hod širšie časové okno. Vyber **Chytiť spoločníka** a stlač **Hodiť kapsulu**, keď značka prechádza úspešným pásmom.

Vo výprave **Po stopách kartografa** hľadaj tri orientačné body. Na vyhliadke siedmak počíta, koľko percent času fúkal severný vietor, a ôsmak určuje priemer zo štyroch meraní. Za dokončenie mapy získaš **Kartografický vak**. Opakované riešenie toho istého záznamu nezvýši odmenu.

**Majáky svetlušiek.** V Divočine otvor denník (**J**) a vyber prvú trasu vo Vstupnom háji. Otáčaj zrkadlá tak, aby lúč prešiel všetkými hviezdami a skončil vo veži. Potom si miesto označ na mape a pri terénnom zápise rozsvieť maják. Ak sa lúč stratí, posledné otočenie vrátiš cez **Krok späť**.

V **Atlase spoločníkov** zistíš, ktoré druhy si stretol, ktoré už vlastníš a ktoré si sám chytil. Mapa a terénne zápisky ti napovedia, kde pokračovať. Niektoré vzácne stretnutia sa sprístupnia až po splnení príslušnej výpravy. V spoločnej Divočine môžete s kamarátmi naladiť tri signály. Aspoň jeden musí vyriešiť ďalší člen výpravy.

## Nebeské preteky a Pulzná aréna

**Preteky.** Z ponuky otvor **Preteky**, vyber jednu zo štyroch motokár a trať. Na prvú jazdu sa hodí dvojkolový **Oblačný okruh**. Režim **Na čas** meria osobný rekord, **Proti akadémii** postaví na štart súperov a **S priateľmi** otvorí spoločné preteky.

- Klávesom **W** pridáš plyn, **S** brzdí a **A/D** zatáča. Na rovinke medzerníkom skočíš. V zákrute stlač medzerník a podrž plyn aj smer, aby si driftom nabil krátke turbo.
- V bráne s boxmi si vyber jeden box. Spoločník použije predmet klávesom **E**, na mobile tlačidlom **Pet** alebo **Použiť**. Medzi ôsmimi predmetmi je turbo, štít, pasca aj magnet.
- Zlaté značky upozorňujú na skratky, tyrkysové šípky na rampy a oranžový kríž na prekážku. Po páde z trate ťa záchranný dron vráti k bráne. V poslednom kole sa k hudbe pridá ďalšia vrstva.
- Prvá pečiatka z každej trate posunie **jazdeckú licenciu** o stupeň. V depe vidíš, ktoré okruhy ti chýbajú. Postupne získaš tituly **Jazdec**, **Navigátor**, **Pilot** a **Majster okruhov**. Opakovaním rovnakej trate si môžeš zlepšiť čas, ďalší stupeň licencie tým nezískaš.

**Pulzná aréna.** Pod **Herné zóny > Pulzná aréna** môžeš začať tréningom na terče, zahrať si proti botom alebo vytvoriť zápas pre kamarátov. Vyberáš z troch máp a piatich pulzných zbraní. Pohybuješ sa cez **WASD**, mieriš myšou, kliknutím vystrelíš, **R** dobije a **V** prepne pohľad. V režime **2 na 2** vyradený hráč čaká na ďalšie kolo. Zápas vyhrá tím, ktorý ako prvý získa štyri kolá.

## Hra s priateľmi

**Miestnosti s kódom** fungujú cez spoločný server zodpovedajúci verzii klienta. Kód hernej miestnosti patrí spoluhráčom. Na [hodinu s učiteľom](#pre-učiteľov) slúži iný kód.

1. Na Windows aj na webe používajte rovnakú verziu hry a rovnaký server. Každý hráč potrebuje vlastný profil.
2. V ponuke **Online > Hrať s priateľmi** (na mobile **Hrať spolu**) jeden hráč zvolí **Vytvoriť miestnosť**. Ostatní použijú **Pripojiť sa kódom** a zadajú šesťznakový kód. V akadémii sa môžete rozprávať cez **Enter**, používať gestá a vyraziť do Divočiny.
3. Pri spoločných pretekoch alebo v Pulznej aréne otvor čakáreň a pri mene spoluhráča stlač **Pozvať**. Na prijatie (**Y**) alebo odmietnutie (**N**) má spoluhráč 30 sekúnd. Pri písaní do chatu použi tlačidlá pozvánky.
4. Každý vrátane organizátora potvrdí **Som pripravený**. Organizátor spustí hru. Po skončení otvor **Rebríčky miestnosti**. Časy sa porovnávajú podľa trate a režimu. Aréna má vlastné skóre.

**Brána troch chodníkov pre dvoch.** V spoločnej Divočine otvorte obaja denník. Jeden hráč vyberie **Vziať mapu**, druhý **Pridať sa ako stopár**. Kartograf prepočíta dĺžky podľa mierky, stopár porovná výsledky s údajmi z cesty. Dohodnite sa na jednom chodníku, kým sa brána zavrie.

**Dvaja hráči na jednej sieti vo Windows** môžu cez **Hrať spolu > Priamy ostrov cez LAN** preskúmať ostrov s majákmi aj bez spoločného servera. Jeden hráč vytvorí hru a druhý sa k nemu pripojí. Preteky, Divočina a aréna používajú miestnosti s kódom.

## Pre učiteľov

### Hodina so šesťznakovým kódom

Na spoločnú hodinu potrebuješ web s editorom a triednou službou. Učiteľ aj žiaci použijú ten istý server. **Lokálny webový ZIP z Releases neobsahuje editor ani triednu službu.**

1. Otvor **Pre učiteľa** (`/ucitel.html`). Vyber ročník a tému z 33 predlôh. Na kartách **Učebnica** a **Otázky** uprav výklad, príklad, štyri možnosti a vysvetlenie správnej odpovede.
2. Na karte **Test** vyber presne šesť otázok v požadovanom poradí alebo nechaj hru vybrať šesť náhodne. Cez **Otvoriť v 3D** skontroluj, čo uvidí žiak.
3. Klikni na **Spustiť hodinu**. Trieda dostane kód, odkaz alebo QR kód. Kartu s učiteľským prehľadom nechaj otvorenú.
4. Žiak otvorí **Kód hodiny**, zadá kód a prezývku a zvolí **Vstúpiť do hodiny**. Vo Windows ide cez **Učivo > Učivo od učiteľa > Pripojiť sa k hodine**. Hra mu otvorí pridelenú knihu aj test.
5. Sleduj, kto už odovzdal test. V časti **Čo zopakovať s triedou** nájdeš úlohy, pri ktorých žiaci chybovali. Pri konkrétnom žiakovi porovnaj jeho odpoveď so správnym riešením a vysvetlením.
6. Zvoľ **Ukončiť hodinu** a **Stiahnuť výsledky**. Prehľad sa uloží ako CSV. Miestnosť má najviac 40 žiakov, po štyroch hodinách sa uzavrie a výsledky sú dostupné 24 hodín od začiatku hodiny.

**Príklad na spoločnú opravu.** V siedmackej téme *Čísla a zlomky* vyber otázku o Iskre, ktorá prešla ráno 1/4 trasy a popoludní 1/2. Ak niekto zvolí 2/6, rozdeľ trasu na štyri rovnaké úseky. Nech vyznačí jeden úsek za ráno a ďalšie dva za popoludnie. Spolu prešla 3/4 trasy.

**Pri tabuli alebo na papieri.** Keď má trieda jeden počítač, otvor **Hra pri tabuli**. Na papierový test použi **Tlačiť test**. Cez **Zošit pre žiaka (HTML)** pripravíš samostatnú úlohu do prehliadača aj pre zariadenie bez 3D hry.

**Bez živej miestnosti** použi v editore **Stiahnuť pre triedu (ZIP)**. Vo Windows žiak zvolí **Učivo od učiteľa > Vybrať súbor od učiteľa** a po teste stlačí **Výsledok pre učiteľa**. Na jeho kontrolu slúži **Otvoriť výsledky žiakov**. Tento ZIP obsahuje učivo. Hru si žiak stiahne [osobitne](#stiahnuť-a-hrať).

[Formát učiva a príprava vlastných kapitol v Unity pre 0.66.0](https://github.com/UCM-MS/Amogus67-Numerion/blob/ivan/v0.66.0/unity/Assets/Lumen/Resources/Content/README.md)

<details>
<summary>Editor učiva v Unity pre zdrojovú verziu 0.54.0</summary>

| Krok | Postup |
| --- | --- |
| Príprava kapitoly | V Unity otvor **Numerion > Editor učebníc**. Vyber predmet a ročník. Zadaj výklad, riešený príklad, zhrnutie a zdroj. |
| Príprava otázok | V **Editore otázok** vyplň zadanie, štyri rôzne odpovede, správnu možnosť a vysvetlenie. V **Editore testov** vyber šesť otázok v požadovanom poradí. Ak vlastný výber neuložíš, hra zostaví test z dostupnej banky. |
| Odovzdanie | Po uložení učiva vytvor aktualizovanú zostavu pre žiakov. Žiak dokončí test a zvolí **Výsledok pre učiteľa**. Prehliadač ponúkne súbor JSON, Windows skopíruje výsledok do schránky. |
| Hodnotenie | V **Numerion > Hodnotenie žiakov** zadaj dohodnutý kód žiaka, načítaj výsledok zo súboru alebo zo schránky a skontroluj odpovede oproti verzii učiva použitej v teste. Známku od 1 do 5 prideľuje učiteľ. Hodnotenia môžeš exportovať do CSV. |

Pri oprave preklepu zachovaj ID otázky. Ak meníš správnu odpoveď alebo poradie možností, založ novú otázku s novým ID, aby sa dali vyhodnotiť aj staršie výsledky. [Formát učiva a podrobný návod](unity/Assets/Lumen/Resources/Content/README.md)

</details>

## Spustenie zo zdrojov

**Hra a zdrojové súbory majú samostatné vydania.** [Numerion 0.78.1](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.78.1) je zostavený v Unity 6000.7.1f1. Hrateľné balíky nájdeš v časti **Assets**. Automatické prílohy **Source code** pri značkách od 0.66.1 po 0.78.1 obsahujú dokumentáciu a zábery. Školská vetva `main` zahŕňa aj zmeny z 0.66.0. Nasledujúci návod používa konkrétnu revíziu **0.54.0**, aby sa dal postup zopakovať aj po ďalších úpravách tímu.

### Zdrojový projekt 0.54.0

Otvor [revíziu 6efd796](https://github.com/UCM-MS/Amogus67-Numerion/tree/6efd79636f617fb228f7d79f02804a03efc21b7a) a zvoľ **Code > Download ZIP**. Prehľad neskorších úprav je aj vo vetvách [herných pravidiel a učiva](https://github.com/UCM-MS/Amogus67-Numerion/tree/ivan/v0.66.0) a [rozhrania a editora](https://github.com/UCM-MS/Amogus67-Numerion/tree/alexander/v0.66.0).

Ak používaš Git, otvor PowerShell a spusti nasledujúce príkazy.

```powershell
git clone https://github.com/UCM-MS/Amogus67-Numerion.git
Set-Location -LiteralPath .\Amogus67-Numerion
git switch --detach 6efd79636f617fb228f7d79f02804a03efc21b7a
Get-Content .\unity\ProjectSettings\ProjectVersion.txt
```

Pre **Numerion 0.54.0** nainštaluj cez Unity Hub **Unity 6000.6.8f1**. Pri staršom vydaní sa riaď riadkom `m_EditorVersion` v súbore [ProjectVersion.txt](https://github.com/UCM-MS/Amogus67-Numerion/blob/6efd79636f617fb228f7d79f02804a03efc21b7a/unity/ProjectSettings/ProjectVersion.txt) z príslušnej revízie.

| Čo chceš urobiť | Čo potrebuješ |
| --- | --- |
| Hrať v editore alebo zostaviť Windows aplikáciu | Windows, Git, Unity Hub s aktívnou licenciou a zodpovedajúci Unity Editor pre Windows. Projekt vytvára 64-bitový Windows Player s backendom Mono. |
| Zostaviť a spustiť web | V Hube pri tej istej verzii editora otvor **Installs > Manage > Add modules** a pridaj **Web Build Support**. V PowerShelli musia fungovať `python --version` (Python 3.10+) a `node --version` (Node.js 24+). Na hranie stačí prehliadač s WebGL 2. |
| Overiť pravidlá hry samostatne | .NET 10 SDK pre testy v C#, Node.js 24+ pre testy webu. |

### Hra v Unity Editore

1. V Hube vyber **Projects > Add > Add project from disk** a označ priečinok `unity` z klonu. Obsahuje `Assets`, `Packages` aj `ProjectSettings`.
2. Otvor projekt. Pri prvom importe nechaj Unity stiahnuť balíky a dokončiť kompiláciu. V okne **Project** otvor [Assets/Lumen/Generated/Academy.unity](https://github.com/UCM-MS/Amogus67-Numerion/blob/6efd79636f617fb228f7d79f02804a03efc21b7a/unity/Assets/Lumen/Generated/Academy.unity). Ak potrebuješ scénu a jej nastavenia znova pripraviť, použi **Numerion > Prepare Academy**.
3. Stlač **Play** a klikni do okna **Game**. Ďalším stlačením **Play** sa vrátiš do editora. Pred spustením zostavovacích skriptov tento projekt v editore zatvor.

### Zostavenie pre Windows

V PowerShelli spusti z koreňového priečinka repozitára tieto dva príkazy. Prvý pripraví scénu akadémie, spustí kontroly a zostaví aplikáciu. Druhý otvorí hru.

```powershell
.\unity\Tools\Build-Unity.ps1 -Action Build
.\unity\Builds\Windows\LumenAcademy.exe
```

Ak chceš skontrolovať scénu, pravidlá a rozhranie bez zostavenia aplikácie, spusti `.\unity\Tools\Build-Unity.ps1 -Action Validate`. V súbore `unity/Artifacts/validate.log` hľadaj `LUMEN_VALIDATION_PASSED`. Sieťové testy v editore spustíš cez `.\unity\Tools\Build-Unity.ps1 -Action Test`. Výsledky nájdeš v `unity/Artifacts/editmode-results.xml`.

Na ďalší počítač zabaľ obsah `unity/Builds/Windows` so zachovanou štruktúrou. Vedľa `LumenAcademy.exe` ponechaj `LumenAcademy_Data`, `MonoBleedingEdge`, `D3D12` aj sprievodné DLL. Priečinok s príponou `_BackUpThisFolder_ButDontShipItWithYourGame` je záloha pre vývojára a z hráčskeho ZIP-u ho vynechaj. Úspech skript zaznamená ako `LUMEN_BUILD_SUCCEEDED` v `unity/Artifacts/build.log`. [Zostavovací skript pre Windows](https://github.com/UCM-MS/Amogus67-Numerion/blob/6efd79636f617fb228f7d79f02804a03efc21b7a/unity/Tools/Build-Unity.ps1)

### Zostavenie pre prehliadač

V Unity Hube pridaj k editoru 6000.6.8f1 modul **Web Build Support**. Príkazy spusti z toho istého klonu ako pre Windows, aby obaja hráči používali rovnakú verziu hry a učiva.

```powershell
.\unity\Tools\Build-Web.ps1
.\unity\Tools\Start-Lumen.ps1 -Mode Web
```

Prvý príkaz pripraví webový projekt v `lumen-unity-web`, zostaví ho a prenesie súbory do `web/public/unity`. Druhý spustí server a otvorí `http://127.0.0.1:4174/`. Ak si upravil C# alebo učivo, zopakuj zostavenie a obnov stránku. Samotné dvojkliknutie na `index.html` neposkytne Unity dátové súbory cez HTTP. [Zostavovací skript pre web](https://github.com/UCM-MS/Amogus67-Numerion/blob/6efd79636f617fb228f7d79f02804a03efc21b7a/unity/Tools/Build-Web.ps1) · [Technické poznámky k WebGL](https://github.com/UCM-MS/Amogus67-Numerion/blob/6efd79636f617fb228f7d79f02804a03efc21b7a/unity/docs/WEB.md)

**Spoločná hra na školskej Wi-Fi.** Na hostiteľskom PC priprav oba buildy a pre LAN spusti server na voľnom porte. Napríklad nasledujúci príkaz otvorí Windows aj webový klient na porte 4180. Na ďalšom zariadení otvor adresu s IP hostiteľa, ktorú vypíše skript. Vzdialený Windows klient používa rovnakú adresu v ponuke **Hrať spolu**. Každý hráč si vyberie vlastný profil a pripojí sa kódom miestnosti.

```powershell
.\unity\Tools\Start-Lumen.ps1 -Mode Both -LAN -Port 4180
```

### Keď sa spustenie zastaví

| Čo vidíš | Čo skontrolovať |
| --- | --- |
| Skript nenašiel Unity Editor | Porovnaj verziu v Hube s `ProjectVersion.txt`. Pri vlastnom umiestnení pridaj k zostavovaciemu príkazu napríklad `-UnityPath 'D:\Unity\Editor\Unity.exe'` s cestou k svojej inštalácii. |
| Unity píše, že projekt už používa iný proces | Zatvor okno editora s týmto projektom a zopakuj príkaz. Podrobnosti pre Windows sú v `unity/Artifacts/build.log` a pre web v `lumen-unity-web/Artifacts/build-6.6.log`. |
| Server beží, ale hra sa nenačíta | Skontroluj úspešné dokončenie `Build-Web.ps1` a prítomnosť výstupu v `web/public/unity/Build`. Chyby lokálneho servera sa zapisujú do `unity/Artifacts/local-server-errors.log`. |
| Hra ide na hostiteľovi, spolužiak ju neotvorí | Použi `-LAN` na voľnom porte. Obe zariadenia musia byť v rovnakej sieti. Na druhom zariadení použi IP hostiteľa a povoľ aplikácii Node.js prichádzajúce spojenia na súkromnej sieti hostiteľa. |

Nastavenia PC grafiky závisia od konkrétnej zostavy a GPU. Podporované konfigurácie ponúkajú DLSS Super Resolution, FSR 2 alebo Intel XeSS. Ray tracing pri hraní a path tracing vo fotorežime vyžadujú kompatibilnú kartu a DirectX 12. Web používa WebGL 2. [Nastavenie miestností a servera](https://github.com/UCM-MS/Amogus67-Numerion/blob/6efd79636f617fb228f7d79f02804a03efc21b7a/web/UNITY-ONLINE-LOCAL.md)

### Štruktúra projektu a kontroly

| Oblasť | Kam siahnuť pri úprave |
| --- | --- |
| Pravidlá a postup hráča | [Herné jadro v C#](https://github.com/UCM-MS/Amogus67-Numerion/blob/6efd79636f617fb228f7d79f02804a03efc21b7a/unity/Assets/Lumen/Core/API.md) vyhodnocuje odpovede, ťahy, odmeny a stav zbierky. Dá sa testovať samostatne cez .NET 10 SDK. |
| Učivo | [Dátové súbory](https://github.com/UCM-MS/Amogus67-Numerion/tree/6efd79636f617fb228f7d79f02804a03efc21b7a/unity/Assets/Lumen/Resources/Content) obsahujú kapitoly, otázky a vysvetlenia pre jednotlivé predmety. |
| Svet a ovládanie | [World](https://github.com/UCM-MS/Amogus67-Numerion/tree/6efd79636f617fb228f7d79f02804a03efc21b7a/unity/Assets/Lumen/World) skladá ostrovy a stanovištia. [Runtime](https://github.com/UCM-MS/Amogus67-Numerion/tree/6efd79636f617fb228f7d79f02804a03efc21b7a/unity/Assets/Lumen/Runtime) prepája scénu s pohybom, interakciami a rozhraním. |
| Online hra | [Webový server](https://github.com/UCM-MS/Amogus67-Numerion/tree/6efd79636f617fb228f7d79f02804a03efc21b7a/web/worker) obsluhuje spoločné miestnosti a vyhodnocovanie online udalostí. |

```sh
dotnet run --project unity/Tests/MathHarness/MathHarness.csproj
dotnet run --project unity/Tests/CoreHarness/CoreHarness.csproj
dotnet run --project unity/Tests/CompanionHarness/CompanionHarness.csproj
node web/scripts/sync-unity-curriculum.mjs --check
node --test web/tests/unity-chat.test.mjs web/tests/unity-hosting.test.mjs web/tests/unity-release.test.mjs
```

V Unity spusti aj **Numerion > Validate Academy**. Chybu môžeš nahlásiť cez [GitHub Issues](https://github.com/UCM-MS/Amogus67-Numerion/issues). Uveď použitú verziu, platformu a kroky, ktorými sa dá zopakovať. Pri úlohe prilož aj ročník a presné znenie zadania.

## Verzie v obrazoch

Kliknutím na obrázok si ho zväčšíš. Číslo verzie otvorí vydanie s návodom a súbormi na stiahnutie. [Všetky hrateľné zostavy](docs/vydania.md) · [História zmien a príspevky tímu](CHANGELOG.md)

[Prvý ostrov](#prvý-ostrov-a-spoločníci) · [Príbeh a trieda](#príbeh-a-trieda) · [Hlasy a ostrovy](#hlasy-a-ostrovy) · [Divočina a Atlas](#divočina-a-atlas) · [Plavby a búrka](#plavby-a-búrka) · [Preteky a Dielňa](#preteky-a-dielňa)

### Prvý ostrov a spoločníci

| [LUMEN](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/lumen-og) | [0.7.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.7.0) |
| --- | --- |
| [![Štart pôvodnej akadémie v prehliadači](docs/media/history/lumen.webp)](docs/media/history/lumen.webp) | [![Vysvetlenie správnej odpovede pri násobení mocnín](docs/media/history/0.7.0.webp)](docs/media/history/0.7.0.webp) |
| Prvý ostrov a úloha, ktorá viedla hráča k vlastnému spoločníkovi. | Po odpovedi hra ukázala, prečo sa pri násobení mocnín s rovnakým základom exponenty sčítajú. |

| [0.11.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.11.0) | [0.13.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.13.0) |
| --- | --- |
| [![Editor postavy s 3D náhľadom a výberom farieb](docs/media/history/0.11.0.webp)](docs/media/history/0.11.0.webp) | [![Denník výpravy Príliv zlomkov](docs/media/history/0.13.0.webp)](docs/media/history/0.13.0.webp) |
| Zmeny farieb bolo vidieť priamo na postave. | Denník spojil návštevu ostrova, otvorenie učebnice a test do jednej výpravy. |

| [0.15.1](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.15.1) | [0.19.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.19.0) |
| --- | --- |
| [![Fontána, smerovník a portály na námestí akadémie](docs/media/history/0.15.1.webp)](docs/media/history/0.15.1.webp) | [![Iskra a fialový súper pri zásahu v súbojovej aréne](docs/media/history/0.19.0.webp)](docs/media/history/0.19.0.webp) |
| Zo smerovníka pri fontáne sa dalo zorientovať medzi portálmi. | Záber zo súbojovej kamery zachytáva okamih zásahu. V tejto verzii pribudli traja offline tréneri. |

| [0.21.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.21.0) · Šatník | [0.22.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.22.0) · Knižnica |
| --- | --- |
| [![Letecká a turistická súprava na postave spredu a zozadu](docs/media/history/0.21.0.webp)](docs/media/history/0.21.0.webp) | [![Hráč so spoločníkom pri matematickej knižnici na námestí](docs/media/history/0.22.0.webp)](docs/media/history/0.22.0.webp) |
| Pri leteckej súprave je zozadu vidieť plášť. Pri turistickej batoh pod kapucňou. | Hráč mohol pri fontáne otvoriť knižnicu klávesom E. V [ponuke učiva](docs/media/history/0.22.0-grades.webp) vybral ročník a tému alebo pokračoval v rozpracovanom teste. |

| [0.29.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.29.0) · Prvý Oblačný okruh | Jazda na čas |
| --- | --- |
| [![Motokára za štartovou čiarou, pred jazdcom je prvá zákruta a brána](docs/media/history/0.29.0.webp)](docs/media/history/0.29.0.webp) | Krátko po štarte ukazuje časomiera 2,33 sekundy a prvé z dvoch kôl. Jazdec mieri k ďalšej bráne. Modrý pás na trati mu pridá turbo. |

| [0.34.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.34.0) · Fotorežim pred úpravou | [0.35.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.35.0) · Fotorežim po úprave |
| --- | --- |
| [![Pohľad od vstupu na námestie s fontánou pri nastavení 256 vzoriek](docs/media/history/0.35.0-before.webp)](docs/media/history/0.35.0-before.webp) | [![Rovnaký pohľad na námestie v novom fotorežime s pokynom na návrat cez Esc](docs/media/history/0.35.0.webp)](docs/media/history/0.35.0.webp) |
| Windows, path tracing s 256 vzorkami. Rovnaké miesto sme použili aj pre nasledujúci záber. | Počet vzoriek klesol na 64. Pohyb sa pri fotení pozastavil a na obrazovke bolo vidieť, ako sa cez Esc vrátiť k hraniu. |

| [0.40.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.40.0) · Mapa Divočiny | Sedem biotopov |
| --- | --- |
| [![Mapa troch prepojených ostrovov Divočiny so siedmimi očíslovanými miestami a polohou hráča](docs/media/history/0.40.0.webp)](docs/media/history/0.40.0.webp) | Biela bodka ukazuje hráča. Podľa čísel na mape nájde Jazierko, Jantárovú lagúnu aj Hranolovú jaskyňu. Vyznačená je aj brána späť do akadémie. |

| [0.44.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.44.0) · Profil | [0.45.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.45.0) · Prvé kroky |
| --- | --- |
| [![Panel Priprav sa na výpravu s prezývkou a výberom ročníka](docs/media/history/0.44.0.webp)](docs/media/history/0.44.0.webp) | [![Prvý krok tutoriálu pri fontáne so štyrmi z ôsmich prejdených metrov](docs/media/history/0.45.0.webp)](docs/media/history/0.45.0.webp) |
| Ešte pred vstupom do akadémie si hráč zvolil meno a ročník pre svoje úlohy. | Tutoriál ukazoval prejdené metre. V ponuke *Kam vyrazíš?* sa vyberala ďalšia zóna. [Denník Prílivu zlomkov na mobile](docs/media/history/0.45.0-mobile.webp) ponúkol cestu k portálu aj priamy vstup na ostrov. |


### Príbeh a trieda

| [0.46.1](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.46.1) | [0.50.1](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.50.1) |
| --- | --- |
| [![Listovanie v kapitole Atómy, molekuly a ióny](docs/media/history/0.46.1.webp)](docs/media/history/0.46.1.webp) | [![Stretnutie s divokým Voltom v lese](docs/media/history/0.50.1.webp)](docs/media/history/0.50.1.webp) |
| Druhá strana učebnice chémie pre 8. ročník. | Hráč v lese našiel Volta a mohol s ním nadviazať kontakt. |

| [0.53.1](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.53.1) | [0.54.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.54.0) |
| --- | --- |
| [![Tobi a hráč pri výbere ťahu v prvom príbehovom súboji](docs/media/history/0.53.1.webp)](docs/media/history/0.53.1.webp) | [![Príchod na Námestie objavov s fontánou a navigáciou](docs/media/history/0.54.0.webp)](docs/media/history/0.54.0.webp) |
| Prvý súboj s Tobim v kapitole Svetlo vo fontáne. | Po prológu sa hráč vrátil do akadémie, kde ho šípky viedli k ďalšiemu cieľu. |

| [0.56.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.56.0) | [0.58.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.58.0) |
| --- | --- |
| [![Iskra a prebudený Strážca pred Prasknutou bránou](docs/media/history/0.56.0.webp)](docs/media/history/0.56.0.webp) | [![Polica so šiestimi predmetmi, vyhľadávaním a výberom ročníka](docs/media/history/0.58.0.webp)](docs/media/history/0.58.0.webp) |
| Mira potrebuje čas na otvorenie brány. Prvý ťah patrí Iskre. | Na jednej polici pribudol výber ročníka a hľadanie medzi šiestimi predmetmi. |

| [0.59.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.59.0) | [0.61.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.61.0) |
| --- | --- |
| [![Zlomkový prieskumník a prach po otvorení truhlice](docs/media/history/0.59.0.webp)](docs/media/history/0.59.0.webp) | [![Pohľad od vstupu na fontánu a bránu s hodinami](docs/media/history/0.61.0.webp)](docs/media/history/0.61.0.webp) |
| Truhlica po otvorení ukáže názov predmetu aj získaný prach. | Fontána stojí na osi vstupu. Za ňou vidno bránu s hodinami. |

| [0.62.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.62.0) | [0.63.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.63.0) |
| --- | --- |
| [![Príprava kapitoly a testu v učiteľskom editore](docs/media/history/0.62.0.webp)](docs/media/history/0.62.0.webp) | [![Žiacka učebnica otvorená na kapitole Meranie na moste](docs/media/history/0.63.0.webp)](docs/media/history/0.63.0.webp) |
| Učiteľ skladá hodinu v prehliadači. | Žiak po zadaní kódu otvorí pripravenú kapitolu *Meranie na moste*. |

| [0.64.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.64.0) | [0.66.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.66.0) |
| --- | --- |
| [![Vyfarbenie dvoch šestín pri úlohe o tretinách](docs/media/history/0.64.0.webp)](docs/media/history/0.64.0.webp) | [![Motokára vchádza do druhého kola Oblačného okruhu](docs/media/history/0.66.0.webp)](docs/media/history/0.66.0.webp) |
| Tretinu žiak vyznačí ako dva zo šiestich dielikov. | Prejazd cieľovou čiarou spustí hudbu posledného kola. |

### Hlasy a ostrovy

| [0.66.1 · Mira a Iskra](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.66.1) | [0.66.2 · Voľba dabingu](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.66.2) |
| --- | --- |
| [![Iskra pred Prasknutou bránou počas Mirinej rady](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.66.1/zaber.webp)](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.66.1/zaber.webp) | [![Voľba medzi titulkami a slovenským dabingom pri prvom spustení](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.66.2/zaber.webp)](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.66.2/zaber.webp) |
| Iskra stojí pred Strážcom. Mirin pokyn, čo urobiť s kompasom, si môžeš vypočuť aj prečítať. | Hneď na začiatku si vyberáš titulky alebo slovenský dabing. Voľbu môžeš neskôr zmeniť. |

| [0.66.3 · Ostrov rovníc](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.66.3) | [0.66.4 · Návrat k Mire](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.66.4) |
| --- | --- |
| [![Rovnica 2x + 3 = 11 medzi kruhmi na ostrove rovníc](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.66.3/zaber.webp)](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.66.3/zaber.webp) | [![Stanovište tematického testu a návrat do Akadémie na ostrove geometrie](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.66.4/zaber.webp)](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.66.4/zaber.webp) |
| Zadanie 2x + 3 = 11 vidíš priamo medzi kruhmi. O pár krokov ďalej je tematický test. | Po cvičení z geometrie sa pri bráne zobrazí možnosť vrátiť sa do Akadémie. |

| [0.67.0 · Skleník](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.67.0) | [0.68.0 · Lodenica zlomkov](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.68.0) |
| --- | --- |
| [![Model rastliny so žltým kvetom na ostrove biológie](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.67.0/zaber.webp)](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.67.0/zaber.webp) | [![Tri štvrtiny lana skrátené o jednu osminu na treťom móle](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.68.0/zaber.webp)](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.68.0/zaber.webp) |
| Pri skleníku spoznáš učivo podľa veľkého modelu rastliny. | Tri štvrtiny lana zaberajú šesť osmín. Keď odrežeš jednu, zostane päť. |

### Divočina a Atlas

| [0.69.0 · Brána troch chodníkov](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.69.0) | [0.70.0 · Majáky svetlušiek](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.70.0) |
| --- | --- |
| [![Mapa s mierkou a dĺžkami troch ciest pre kartografa v Divočine](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.69.0/zaber.webp)](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.69.0/zaber.webp) | [![Lúč prechádza cez zrkadlá a hviezdy vo Vstupnom háji](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.70.0/zaber.webp)](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.70.0/zaber.webp) |
| V Bráne troch chodníkov dostane kartograf mapu, stopár vzdialenosti. Cestu musia vybrať spolu, kým vyprší čas. | Otáčaš zrkadlá, kým lúč nerozsvieti všetky hviezdy. Potom musíš nájsť maják v teréne. |

| [0.71.0 · Hodiny prílivu](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.71.0) | [0.71.1 · Prvý rozhovor](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.71.1) |
| --- | --- |
| [![Pohľad z pobrežia na maják nad prístavom](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.71.0/zaber.webp)](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.71.0/zaber.webp) | [![Mira víta hráča na námestí pred výberom spoločníka](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.71.1/zaber.webp)](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.71.1/zaber.webp) |
| Maják nad prístavom dostal kamennú terasu, ochoz a pohyblivé svetlo. Na bránach pribudli znaky cieľov. | Stačí prísť rovno k Mire. Prvá úloha sa započíta aj pri kratšej ceste cez trh. |

| [0.71.2 · Šípky v zákrutách](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.71.2) | [0.72.0 · Atlas](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.72.0) |
| --- | --- |
| [![Svetelné šípky pri zákrute na fialovej trati s kockami](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.71.2/zaber.webp)](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.71.2/zaber.webp) | [![Potápač nad zatopeným archívom s hĺbkomerom, sonarom a kyslíkom](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.72.0/zaber.webp)](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.72.0/zaber.webp) |
| Svetlo na šípkach postupuje v smere zákruty. Na každom zo štyroch okruhov tak vidíš, kam zatočiť. | V jednej z ôsmich hier ukrytých v Atlase sa potápaš k zatopenému archívu. Na návrat si musíš nechať dosť kyslíka. |

### Plavby a búrka

| [0.73.0 · Prúdy](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.73.0) | [0.74.0 · Keď stíchne Akadémia](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.74.0) |
| --- | --- |
| [![Plánovanie plavby na ôsmej mape Proti prúdu](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.73.0/zaber.webp)](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.73.0/zaber.webp) | [![Rozdelenie dvanástich jednotiek energie medzi čerpadlo a stabilizátor v búrke](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.74.0/zaber.webp)](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.74.0/zaber.webp) |
| Kam ťa voda odnesie po ďalšom ťahu? V Prúdoch si trasu plánuješ na deviatich mapách. | Dvanásť jednotiek na oba stroje nestačí. Čerpadlo otvorí kanál, stabilizátor sprístupní veternú lávku. |

| [0.75.0 · Sovia pošta](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.75.0) | [0.76.0 · Kalendár Akadémie](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.76.0) |
| --- | --- |
| [![Doručovanie prvého listu po zasneženom moste cez svetelné kruhy](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.75.0/zaber.webp)](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.75.0/zaber.webp) | [![Adventný kalendár s 24 okienkami v sezónnej ukážke](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.76.0/zaber.webp)](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.76.0/zaber.webp) |
| V zimnej skúške posielaš so sovou Tíliou tri listy. V snehu rozhoduje vietor, v hmle smer. | V sezónnej ukážke má domček pri stromčeku 24 okienok. Po rozbalení darčeka sa jedno rozsvieti. |

### Preteky a Dielňa

| [0.77.0 · Štartová listina](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.77.0) | [0.77.1 · Cesty Akadémie](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.77.1) |
| --- | --- |
| [![Dojazd za 39,71 sekundy a nový osobný rekord na Oblačnom okruhu](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.77.0/zaber.webp)](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.77.0/zaber.webp) | [![Pokus o odchyt Zlomka na lúke v Divočine](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.77.1/zaber.webp)](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.77.1/zaber.webp) |
| Na Oblačnom okruhu padol nový rekord 39,71 s. Pomalšie kolo ho z profilu nevymaže. | Pri odchyte Zlomka čakáš, kým sa ručička dostane medzi značky. V Divočine sa upravil aj pohyb spoločníkov. |

| [0.77.2 · Mosty a námestia](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.77.2) | [0.78.0 · Prvé zákazky](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.78.0) |
| --- | --- |
| [![Prechod z mosta od matematiky na centrálne námestie](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.77.2/zaber.webp)](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.77.2/zaber.webp) | [![Meranie rýchlosti pri zákazke na zotrvačník v Dielni](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.78.0/zaber.webp)](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.78.0/zaber.webp) |
| Opravené spoje mostov a dlažby obmedzili blikanie. Windows a WebGL už používajú rovnakú verziu Unity 6.7.1. | Zotrvačník pomáha do 60 % z maximálnych 50 km/h. Hranicu najskôr vypočítaš v zákazke, potom ju vyskúšaš na trati. |

| [0.78.1 · Dielňa motokár](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.78.1) | [0.78.1 · Pulzná aréna](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.78.1) |
| --- | --- |
| [![Náhľad zotrvačníka pred prvou zákazkou](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.78.1/dielna.png)](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.78.1/dielna.png) | [![Výber zásobníka pre vysielač Iskra](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.78.1/arena.png)](https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/v0.78.1/arena.png) |
| Meranie v zákazke pomôže zarobiť na lepší rozjazd. | Pred montážou vidíš, koľko pulzov vystrelíš na jedno nabitie. |

[Naspäť na stiahnutie hry](#stiahnuť-a-hrať) · [Zmeny od 0.54.0 po 0.66.0](CHANGELOG.md#od-dielne-po-mirin-hlas) · [Zmeny od 0.66.0 po 0.78.1](CHANGELOG.md#od-prasknutej-brány-po-dielňu)

## Tím a pôvodná akadémia

Numerion je školský projekt tímu **Amogus, tím 3**. Ivan Beneda pracuje na učive a herných pravidlách, Peter Baláž na integrácii, multiplayeri a zostaveniach, Aleksandra Talyzina na prostredí a spoločníkoch a Alexander Brezina na rozhraní a ovládaní.

Prvý prehliadačový prototyp **LUMEN · Akadémia objavov** si môžeš spustiť aj bez Unity. V priečinku `prototypy/og` spusti `node serve.mjs` a otvor `http://127.0.0.1:4173/`. Začínaš na ostrove so 150 mincami, lúčne vajce stojí 40 mincí a o prvého spoločníka sa postaráš v liahni. [Príručka pôvodnej akadémie](prototypy/og/README.md) · [Vývoj hry a príspevky členov tímu](CHANGELOG.md)
