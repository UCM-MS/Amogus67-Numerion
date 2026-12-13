# Úprava učiva Numerionu

Učebnice a otázky sú samostatné súbory v tomto priečinku. Windows a WebGL načítajú pri spustení rovnaký obsah. Po úprave súborov v Unity stačí nové zostavenie hry.

| Súbor | Čo upravíš |
| --- | --- |
| `lessons.json` | Kapitoly učebníc. Každá má ročník, tému, názov, vysvetlenie, vyriešený príklad a zhrnutie. |
| `curriculum.json` | Tematické sekcie a banka otázok pre precvičovanie, testy a matematické ťahy. |
| `StudyTests/` | Uložený výber otázok pre konkrétny ročník a tému. Priečinok vznikne pri prvom uložení. |
| `school-lessons.json`, `school-curriculum.json`, `SchoolStudyTests/` | Kapitoly, otázky a zostavy pre chémiu, fyziku, biológiu, geografiu a dejepis. |
| `pets.json` | Referenčný export spoločníkov pre sieťové pravidlá. Učivo ho nepotrebuje meniť. |

## Terénne kapitoly v 0.66.0

Knižnica obsahuje 91 kapitol a 349 otázok. V matematike je 42 kapitol a 228 otázok. Zvyšných päť predmetov má spolu 49 kapitol a 121 otázok.

V siedmom ročníku otvor **Čísla a zlomky** a kapitolu **Koľko vody ostane pri bráne?** V prvej úlohe odtečie časť objemu celej nádrže (3/4 − 1/6 = 7/12). V druhej strážca odoberie štvrtinu prítomnej vody, takže v nádrži zostanú tri štvrtiny z 2/3, teda 1/2 objemu. Po úprave kapitoly over, že obe úlohy zostali pri rovnakom ročníku a téme.

Predlohy pre triedu sú v [predlohy.json](../../../../../web/public/classroom/predlohy.json). Každá z 33 predlôh spája tému, kapitoly, banku otázok a výber do testu. V koreňovom priečinku spusti `dotnet run --project unity/Tests/MathHarness/MathHarness.csproj`. Kontrola načíta dáta z tohto priečinka a porovná riešenia terénnych úloh s očakávanými výsledkami.

## Príprava hodiny

1. V Unity otvor **Numerion → Editor učebníc**. Vyber **Matematika** alebo **Školské predmety**, potom ročník a tému. Uprav existujúcu kapitolu alebo pridaj novú. Vyplň názov, vysvetlenie, vyriešený príklad, zhrnutie a zdroj.
2. Ak v banke chýba úloha, pridaj ju cez **Numerion → Editor otázok**.
3. Otvor **Numerion → Editor testov**. Vyber ten istý ročník a tému, zvoľ šesť rôznych otázok a nastav ich poradie. Ak chceš vrátiť náhodný výber, ulož automatický režim.
4. V Unity stlač **Play**. Otvor **Učivo** klávesom **K**, vyber daný ročník a tému a spusti nový test. Rozpracovaný test si pamätá svoj pôvodný výber.
5. Zostav hru pre Windows alebo WebGL a sprístupni žiakom novú zostavu. Žiaci si kapitolu aj test otvoria v hre v sekcii **Učivo**. Pri zdieľaní učiva s tímom pridaj do commitu aj príslušné `.meta` súbory.

Vo Windows žiakom pošli celý priečinok zostavy. Na hranie v prehliadači na rovnakej školskej sieti spusti webový server s `$env:HOST = '0.0.0.0'` a žiakom daj miestnu IP adresu počítača s portom servera. Postup zostavenia je v hlavnom README projektu.

## Hodnotenie

1. Žiak na konci testu stlačí **Výsledok pre učiteľa**. Webová hra ponúkne JSON súbor. Windows skopíruje výsledok, ktorý žiak môže vložiť do správy alebo uložiť ako JSON.
2. V Unity otvor **Numerion → Hodnotenie žiakov**. Zadaj dohodnutý kód bez mena, vlož skopírovaný výsledok alebo vyber súbor. Ak si v editore určil pevnú zostavu, okno ukáže, či súhlasí poradie otázok.
3. Skontroluj odpovede a vyber známku od 1 do 5. Tu uvedené percentá vychádzajú z učiva otvoreného v Unity pri importe. Pri opravách kľúča použi tú verziu učiva, s ktorou sa test zadal.
4. Stlač **Exportovať známky do CSV** a ulož súbor do svojho priečinka na hodnotenie. Žiak odovzdáva upraviteľnú lokálnu kópiu testu. O známke rozhoduje učiteľ.

## Editor otázok v Unity

1. V Unity otvor **Numerion → Editor otázok**. Vyber ročník a tému. Otázku vyber zo zoznamu alebo založ novú.
2. Vyplň zadanie, štyri rôzne odpovede, správnu možnosť, vysvetlenie, náročnosť a odkaz na zdroj.
3. Ulož otázku. Editor skontroluje formát banky a zapíše zmenu do `curriculum.json`. Výpočet a správnu odpoveď skontroluj pri príprave otázky. Do spoločného repozitára odošli zmenený súbor.

Pri zmene správnej odpovede alebo poradia možností založ otázku s novým ID. Rozpracovaný test si pamätá ID aj pozíciu už zvolenej odpovede. Pri oprave preklepu môžeš existujúce ID ponechať.

## Učebnice

Otvor `lessons.json` a uprav objekt v poli `Lessons`. Môžeš pridať aj ďalšiu kapitolu pre rovnakú tému. `Grade` je 7, 8 alebo 9. `Subject` označuje tému 0–5 podľa zoznamu `Sections` v `curriculum.json`. Pre každú kombináciu ročníka a témy ponechaj aspoň jednu kapitolu. Poradie v súbore určuje poradie v knižnici. Prvá kapitola slúži aj ako výchozia pomoc spoločníka.

```json
{
  "Id": "lesson-g7-s0-scitanie",
  "Grade": 7,
  "Subject": 0,
  "Title": "Sčítanie zlomkov",
  "Explanation": "Najprv zapíš oba zlomky s rovnakým menovateľom.",
  "WorkedExample": "1/4 + 1/2 = 1/4 + 2/4 = 3/4",
  "Takeaway": "Sčítavajú sa čitatele. Spoločný menovateľ zostáva.",
  "SourceUrl": "https://www.statpedu.sk/files/articles/dokumenty/inovovany-statny-vzdelavaci-program/matematika_nsv_2014.pdf"
}
```

## Otázky a testy

Tematický test použije šesť otázok z aktuálneho ročníka a témy. Poradie uložené v editore testov je pevné. Pri automatickom výbere sa otázky náhodne vyberajú z banky. Pre každý ročník a tému ponechaj v banke aspoň šesť otázok. Zmena zadania alebo odpovedí v banke sa prejaví aj v precvičovaní a matematických ťahoch.

```json
{
  "Id": "math-g7-s0-trasa-01",
  "Grade": 7,
  "Subject": 0,
  "AgeBand": 2,
  "Difficulty": 1,
  "SectionId": "section-0",
  "Prompt": "Iskra prešla 1/4 trasy a potom ďalšiu 1/2. Koľko prešla spolu?",
  "Options": ["1/8", "2/6", "3/4", "1"],
  "CorrectOption": 2,
  "Explanation": "1/2 zapíšeme ako 2/4. Potom 1/4 + 2/4 = 3/4.",
  "SourceUrl": "https://www.statpedu.sk/files/articles/dokumenty/inovovany-statny-vzdelavaci-program/matematika_nsv_2014.pdf"
}
```

Použi štyri rôzne možnosti a index správnej odpovede 0–3. Náročnosť je 1–4. `AgeBand: 2` je pôvodná hodnota kompatibility. Výber učiva určuje `Grade`. Identifikátory môžu obsahovať písmená bez diakritiky, čísla, bodky, pomlčky a podčiarkovníky. `SectionId` musí zodpovedať téme.

Pri oprave preklepu ponechaj ID. Pri zmene zadania, poradia odpovedí, správnej odpovede, témy alebo ročníka pridaj otázku s novým ID. Rozpracovaný test sa dá obnoviť, pokiaľ má hra všetky pôvodné ID s rovnakou témou a ročníkom. Keď niektoré zmizne, neplatný rozpracovaný test sa vyradí. Ostatný postup hráča zostane uložený.

## Overenie a spoločná hra

1. Pri ručnej úprave ulož oba súbory v UTF-8 a ponechaj hodnoty `SchemaVersion`. Kapitoly pre hru patria do `lessons.json`.
2. V Editore spusti **Numerion → Validate Academy**. Validácia skontroluje učivo pred zostavením. V hre vyber ročník 7, 8 a 9 a otvor kapitolu aj test. Knižnicu nájdeš na centrálnom ostrove.
3. Z priečinka webového projektu spusti `node scripts/sync-unity-curriculum.mjs`. Skript overí oba súbory a obnoví serverovú banku z rovnakých otázok. Voľba `--check` overí zhodu bez zápisu. Na spoločné hranie vydaj klientov aj server s rovnakou bankou.

`Tests/MathHarness/generate_content.py` slúži na kontrolu pôvodnej banky. Bežné spustenie nemení učivo. Voľba `--write-original` je určená na výslovné obnovenie pôvodných podkladov.
