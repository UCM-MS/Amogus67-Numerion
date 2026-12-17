# Numerion v jednej sieti

Na hostiteľskom počítači nainštaluj Node.js 24 alebo novší. Rozbaľ celý balík do bežného priečinka a vo Windowse otvor **Spustit-LAN.cmd**. V systéme macOS alebo Linux otvor terminál v rozbalenom priečinku a spusti `node lan/start.mjs`.

Pri prvom spustení hostiteľ stiahne herné súbory z verejnej stránky Numerionu a overí ich kontrolné súčty. Po načítaní funguje ďalšie spustenie aj bez internetu. Všetky zariadenia musia vedieť komunikovať cez tú istú miestnu sieť. Na hosťovskej Wi-Fi môže správca túto komunikáciu blokovať.

1. Hostiteľ otvorí vypísanú adresu v prehliadači. Vyberie **Hrať spolu → Vytvoriť miestnosť**.
2. Ostatní otvoria v prehliadači rovnakú adresu, vyberú **Hrať spolu** a zadajú šesťznakový kód. V aplikácii pre Windows najprv nastavia tú istú adresu v paneli **Hrať spolu → Server spoločného sveta**.
3. Spoločne môžu hrať v akadémii, divočine, v pretekoch a v pulznej aréne. Zostavy hry aj pravidlá miestnosti sa načítajú z hostiteľa. Ukončením jeho programu sa spojenie preruší.

Účastníci potrebujú iba prehliadač s WebGL 2 alebo aplikáciu hry. Cloudový účet sa na hranie v tejto sieti nevyžaduje. Profily a postup miestnosti sú uložené u hostiteľa v priečinku `.sites-runtime`. Na stránky hostiteľa pristupuj iba zo súkromnej siete, ktorej dôveruješ. Windows môže požiadať o povolenie prichádzajúcich spojení na súkromnej sieti.

Dva počítače s Windows môžu priamo hostiť aj akademický ostrov cez **Hrať spolu → Priamy ostrov cez LAN**. Tento režim používa UDP, predvolený port 7777 a prenáša stav hráčov priamo z hry hostiteľa. Pre spoločné preteky, divočinu, arénu a prehliadače sa používa program v tomto balíku.

## Hodina s vlastnou učebnicou

1. Na vypísanej sieťovej adrese otvor `/ucitel.html`. Vyber ročník a tému, uprav kapitoly a otázky a stlač **Spustiť hodinu**.
2. Žiakom pošli odkaz z prehľadu hodiny. Môžu tiež na tej istej adrese učiteľa otvoriť **Pre žiaka**, zadať kód hodiny a svoju prezývku. Hra im otvorí učebnicu a test z tvojej hodiny.
3. V učiteľskej karte sleduj, kto sa pripojil, koľko otázok zodpovedal a čo mu robilo ťažkosti. Rozbalením mena uvidíš zadanie, vybranú odpoveď a vysvetlenie. Tlačidlo **Stiahnuť výsledky** uloží zobrazený prehľad do CSV pre Excel. Učiteľskú kartu si nechaj otvorenú aj po ukončení hodiny.

Hodina prijíma odpovede najviac štyri hodiny alebo do stlačenia **Ukončiť hodinu**. Prehľad môžeš v tej istej karte otvoriť do 24 hodín od založenia. Pri zdieľaní odkazu otvor učiteľskú stránku na sieťovej adrese hostiteľa, napríklad `http://192.168.1.25:4174/ucitel.html`, aby ju spolužiaci vedeli navštíviť zo svojich zariadení.


Pre vlastnú distribúciu zostav web a načítaj ho na dostupnom serveri. V priečinku web/lan nainštaluj balíky cez `pnpm install --frozen-lockfile` a spusti `python build-kit.py`. Pri prvom štarte stiahnutého LAN balíka nastav v PowerShelli `$env:NUMERION_ORIGIN = 'https://tvoja-domena.sk/'` na server s rovnakou zostavou. Pri hre priamo z repozitára môže hostiteľ použiť `Start-Lumen.ps1 -Mode Web -LAN`.
