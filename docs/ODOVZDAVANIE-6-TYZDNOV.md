# Numerion · Šesťtýždňové odovzdávanie

Tím 3 Amogus · plán od 9. novembra do 20. decembra 2026 · stav podkladov 8. novembra 2026

[Školský repozitár UCM-MS](https://github.com/UCM-MS/Amogus67-Numerion) · [Pokyny k cvičeniam](https://moodle.fpvucm.sk/mod/page/view.php?id=3079)

## Ako čítať míľniky

Šesť týždňov je plán priebežného tímového odovzdávania. Každý týždeň vychádza zo skutočnej zdrojovej verzie, ktorá ukazuje jednu etapu vývoja. Dátumy zdrojových revízií patria k pôvodným verziám. Dátumy školských commitov označujú import alebo nové úpravy v školskom repozitári. Po poslednom kole tím odovzdá spoločný build a vlastné výsledky kontrol.

Prvé webové zdroje vznikli 8. októbra. Prvé zdroje Unity sú zo 16. októbra a port WebGL z 19. októbra. Pred míľnikom 0.7.0 sa dajú prejsť aj jednotlivé prototypové revízie. Ich pôvodné dátumy a hashe sú zapísané pri importoch. [História prototypu](https://github.com/UCM-MS/Amogus67-Numerion/tree/historia-prototypu)

## Štyri oblasti práce v prvom prototype

Prvé štyri zdrojové revízie z 8. októbra už označujú každú oblasť podielom 25 %. Podľa obsahu na ne nadväzujú dnešné tímové roly.

| Pôvodná revízia | Zdrojová oblasť | Dnešný vlastník úloh |
| --- | --- | --- |
| `c2f857b` | Rozhranie akadémie a dotykové ovládanie | Alexander Brezina |
| `c2956ab` | 3D svet akadémie | Aleksandra Talyzina |
| `df7bba8` | Vzdelávacie pravidlá a postup | Ivan Beneda |
| `b5b9d80` | Fyzika postavy, kamera a integrácia | Peter Baláž |

Vlastníctvo vyjadruje, kto dnes preberá ďalšiu úpravu a kontrolu. Skutočné individuálne príspevky pribúdajú pri vlastných odovzdávkach.

## Zodpovednosť v tíme

| Člen | Rola | Podiel | Rozsah |
| --- | --- | --- | --- |
| Ivan Beneda | Programátor | 25 % | Matematika, testy, herné pravidlá, súboje a odmeny |
| Peter Baláž | Programátor | 25 % | Profily, sieť, integrácia Windows a webu, zostavenia |
| Aleksandra Talyzina | Grafička | 25 % | 3D svet, postavy, spoločníci, výbava a animácie |
| Alexander Brezina | Grafik | 25 % | UI, HUD, mapa, typografia a mobilné rozloženia |

Podiely označujú zodpovednosť za dodávku a kontrolu. Každý člen k vlastnej zmene uvedie skutočný dátum, rozsah, postup overenia a výsledok.

## Týždeň 1 · 9.-15. novembra · Prototyp a spoločný základ

Zdrojový míľnik **0.7.0**, 2. novembra. Východisko zahŕňa pôvodnú akadémiu a prvý Unity WebGL port.

- **Ivan.** Prejdi výber ročníka, banku úloh a príklady pre tri ročníky. Pridaj kontrolu konkrétneho prípadu.
- **Peter.** Spusť čistý checkout v Unity 6000.6.6f1 a zdokumentuj lokálny štart Windows a webu.
- **Aleksandra.** Priprav skicu centrálneho ostrova a označ orientačné body a prechody.
- **Alexander.** Priprav základ typografie a hierarchie štartovacieho menu.

**Výstup.** Spustiteľný prototyp, čitateľný úvod a prvé drafty GDD, ADD a TDD. Školský termín na založenie repozitára a prvé drafty je 10. novembra o 23:59. [Pokyny k cvičeniam](https://moodle.fpvucm.sk/mod/page/view.php?id=3079)

## Týždeň 2 · 16.-22. novembra · Učivo, mapa a zdieľaný svet

Zdrojový míľnik **0.11.0**, 3. novembra.

- **Ivan.** Over test a vysvetlenie pri chybnej odpovedi pre tri ročníky.
- **Peter.** Over vytvorenie miestnosti, pripojenie druhého klienta a zobrazenie správy v chate.
- **Aleksandra.** Porovnaj siluety miest a čitateľnosť 3D postavy v náhľade.
- **Alexander.** Dolaď mapu, profil a pretekanie popisov na úzkom displeji.

**Výstup.** Prechod od výberu učiva k výsledku a zdokumentovaná skúška dvoch klientov.

## Týždeň 3 · 23.-29. novembra · Tutoriál a výpravy

Zdrojový míľnik **0.13.0**, 4. novembra.

- **Ivan.** Prejdi kroky tutoriálu, postup výpravy a ochranu pred opakovanou odmenou.
- **Peter.** Skontroluj uloženie, načítanie rozpracovaného postupu a navigáciu cez portál.
- **Aleksandra.** Prever NPC, gestá, záhradu a priechodnosť trás. Prilož snímku s označením verzie.
- **Alexander.** Skráť texty sprievodcu a over denník výpravy pri zmene orientácie displeja.

**Výstup.** Opakovateľná výprava s návodom, čitateľnou trasou a uložením postupu.

## Týždeň 4 · 30. novembra - 6. decembra · Spoločníci a súboj

Zdrojový míľnik **0.15.1**, 5. novembra.

- **Ivan.** Over matematický ťah, obranu, zmenu spoločníka a výsledok súboja.
- **Peter.** Skontroluj prenos ťahu, prerušenie spojenia a zostavenie webového klienta.
- **Aleksandra.** Prejdi siluety a pohyb spoločníkov pri tréningu a súboji.
- **Alexander.** Dolaď fázy duelu, čitateľnosť odmien a mobilný HUD.

**Výstup.** Celý tréningový súboj, potvrdený výsledok a vybrané zábery.

## Týždeň 5 · 7.-13. decembra · Offline režimy a integrácia

Zdrojový míľnik **0.19.0**, 6. novembra.

- **Ivan.** Over offline trénera, Cestu poznania a odmeny za terénnu výzvu.
- **Peter.** Otestuj spoločnú miestnosť a duel medzi zostavením Windows a webom.
- **Aleksandra.** Prever materiály, animácie a viditeľnosť orientačných objektov na trasách.
- **Alexander.** Prejdi arénu a výsledky na výšku aj na krátkom displeji na šírku.

**Výstup.** Záznam offline a online skúšky s konkrétnymi verziami klientov.

## Týždeň 6 · 14.-20. decembra · Finálne odovzdanie

Zdrojový míľnik **0.21.0**, 7. novembra.

- **Ivan.** Prever denné úlohy, nákup výbavy a zmenu ročníka so starším profilom.
- **Peter.** Porovnaj zostavenia, over spoločný vzhľad hráčov a priprav postup reprodukcie.
- **Aleksandra.** Skontroluj kombinácie šatníka, oblohu, vegetáciu a pohyb zvierat. Označ známe prieniky modelov.
- **Alexander.** Over mobilný editor, mapu, prepínanie ročníka a čitateľnosť celého hráčskeho toku.

**Výstup.** Spoločný build, dokončené dokumenty, snímky a stručný prehľad výsledkov vrátane otvorených bodov.

## Odovzdanie vlastnej práce

1. Klonuj školský repozitár a vytvor vetvu pre svoju úlohu z aktuálnej hlavnej vetvy.
2. Pracuj podľa týždňového zadania. Staršie zdrojové súbory v balíku použi pri porovnávaní a reprodukcii.
3. Zaznamenaj vlastnú zmenu a výsledok overenia. Pridaj snímku alebo názov vykonaného testu, keď pomôžu pri kontrole.
4. Nahraj commit pod svojím účtom a otvor pull request. Tím ho skontroluje pred zlúčením.
