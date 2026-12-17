# Unity PC + Web · spoločné lokálne testovanie

Verejná hra a lokálna učebňa používajú rovnaké pravidlá miestností. Pre školu je pripravený [hostiteľský balík a návod](/lan.html). Po prvom načítaní môže byť učebňa odpojená od internetu.

Na vývojové spustenie potrebuješ Node.js 24 alebo novší. Z priečinka `web` spusti

```powershell
$env:PORT='4174'
node serve.mjs
```

Otvor `http://127.0.0.1:4174/`. Webový klient si zvolí server podľa svojej adresy. Windows klient spusti s `-lumen-online-origin http://127.0.0.1:4174`. Adresa sa dá zmeniť aj v paneli **Hrať spolu**, keď nie si v miestnosti. Vytvor miestnosť a druhý hráč zadá jej šesťznakový kód. Každý má najprv vlastný profil; súkromný párovací kód používaj iba na prenesenie vlastného postupu medzi zariadeniami. Ten istý profil nemá súčasne dve postavy v jednej miestnosti.

Pre spoločnú miestnosť na školskej sieti nainštaluj závislosť hostiteľa a zapni režim LAN

```powershell
pnpm --dir lan install --frozen-lockfile
node serve.mjs --lan
```

Na druhom zariadení otvor `http://ADRESA-POCITACA:4174/` s jeho skutočnou súkromnou IPv4 adresou. Rovnakú adresu zadaj do Windows klienta. Počítač musí povoľovať prichádzajúce spojenia aplikácie Node na súkromnej sieti; tento návod nemení firewall ani nenastavuje prístup z internetu. Predvolené spustenie počúva iba na tomto počítači.

Pre dva samostatné Windows profily na jednom počítači pridaj rozdielne voľby `-lumen-profile-suffix hrac1` a `-lumen-profile-suffix hrac2`. Oddeľuje to uloženú hru aj súkromnú cloudovú identitu. Priečinok servera `.sites-runtime` obsahuje lokálnu databázu vrátane súkromných uložených profilov; nepribaľuj ho do verejných ZIP súborov.

Miestnosť podporuje 16 hráčov. Hostiteľ spracováva pravidlá, odpovede, odmeny a stav všetkých spoločných aktivít. Pohyb hráčov v akadémii, divočine, aréne a pretekoch rozosiela pri zmene cez WebSocket až 60-krát za sekundu. Hra beží na tom istom počítači a porte ako lokálna webová stránka. WebXR vyžaduje zabezpečený kontext.

Priamy režim dvoch aplikácií Windows sa zapína cez **Hrať spolu → Priamy ostrov cez LAN**. Hostiteľ spúšťa sieťový ostrov priamo v hre. Druhý počítač zadá zobrazenú adresu a UDP port, predvolene 7777. Ak má stránku otvoriť aj prehliadač alebo chce trieda hrať preteky a arénu, použije hostiteľský balík s kódom miestnosti.

Pri zakladaní pretekov nová verzia posiela `itemRulesVersion: 1`, rovnako pri prihlásení do pretekov a spustení odpočtu. V tomto režime má každá z troch debničiek na prvých dvoch kontrolných bodoch vlastný čas obnovy 3,5 sekundy. Časy sú spoločné pre všetkých jazdcov a server ich posiela v `race.boxReadyAt`. Staršiu hru vytvorenú bez tohto poľa môžu hrať obe verzie klienta s pôvodnými pravidlami. Nové preteky vyžadujú aktualizovaný klient. Pri použití predmetu klient posiela `racePose.itemUse` aj `racePose.itemSerial`, aby oneskorená požiadavka neminula nový predmet.

Overenie pravidiel a online servera:

```powershell
node tests/unity-online.test.mjs
node tests/unity-battle-conformance.test.mjs
node tests/unity-online-timeouts.test.mjs
node --test tests/unity-race-items.test.mjs
```

Pri bežiacom lokálnom serveri overíš aj skutočný HTTP prenos: `node scripts/unity-online-http-smoke.mjs http://127.0.0.1:4174`. Kontrola vytvorí dva testovacie profily, odohrá celý matematický duel, overí konflikty a opakovanie odmien a nakoniec hráčov odpojí. Nepíše súkromné kódy do výstupu a odmieta vzdialené adresy.
