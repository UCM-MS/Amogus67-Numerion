# Numerion · matematika 7.–9. ročníka · 0.15.0

Po lokálnom zostavení otvorí úvodná stránka Unity Web player. Pôvodná hra je dostupná cez `/classic`.

Spoločné zdroje Unity obsahujú akadémiu, matematické učebnice a tematické testy, výpravy, desať druhov petov, výbavu za učenie, ťahové súboje, profil, spoločné miestnosti a chat. PC a web majú spoločné pravidlá a obsah; grafické režimy HDRP/DXR a PC OpenXR majú samostatnú platformovú implementáciu.

Vo verzii 0.15 sa akadémia rozširuje na šesť pohyblivých NPC s vlastným účelom a rozhovormi. Nela pomáha s petmi, Klára s učebnicami a Viktor s výpravami; všetci sú aj na mape. Desať druhov petov má výraznejšie siluety, druhové triky, sekundárne pohyby a gait podľa skutočnej rýchlosti. Súboj pridáva strely, zásahy, ochranné kruhy a obnovu zo skutočne prijatých výsledkov; pevné zásobníky nemenia pravidlá ani odmeny. Mäkké oblaky, previsnuté rastliny, listy a tečúce vodopády dopĺňa pôvodný priestorový zvuk vetra, fontány a vtákov. Mobil má šesť hlavných ciest menu, ovládanie pre ľavákov, voliteľný prepínateľný beh a samostatnú hlasitosť prostredia.

Dotykové ovládanie je spoločné pre PC a web: samostatný pohyb, kamera, skok, interakcia a podržaný beh. Webový prepínač dotyku je v hornom paneli. Rozloženia rešpektujú logickú veľkosť displeja, bezpečné okraje a otvorené okná. Výsledky automatizovaných kontrol nepredstavujú test na fyzickom telefóne.

## Lokálne spustenie

Vyžaduje Node.js 24+. Spusti `node serve.mjs`; predvolená adresa je `http://127.0.0.1:4173/`. Unity player je v `public/unity`; ak nie je zostavený, spusti export a Web zostavenie z Unity projektu. Pôvodná hra je na `/classic`. Podrobnosti spoločného servera sú v [UNITY-ONLINE-LOCAL.md](UNITY-ONLINE-LOCAL.md).

Webová distribúcia generuje dátový manifest, tri alebo viac častí podľa skutočnej veľkosti zostavy a `numerion-release.json`. `node scripts/verify-unity-release.mjs` porovná zdrojové a zostavené dáta vrátane každej časti aj runtime súborov; pri chýbajúcej alebo starej zostave odmietne publikovanie.

Aktuálne kontroly, obmedzenia a odovzdávanie pre tím sú v dokumentácii Unity projektu. Historický popis pôvodnej hry je v [docs/OG_README_ARCHIVE.md](docs/OG_README_ARCHIVE.md).
