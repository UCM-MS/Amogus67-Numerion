# Hrateľné vydania Numerionu

Na stránke vydania otvor **Assets** a vyber balík pre svoj systém. Číslo verzie v tabuľkách vedie priamo na jej vydanie. [Všetky vydania na GitHube](https://github.com/UCM-MS/Amogus67-Numerion/releases)

**Najnovšia hra na stiahnutie** · [0.66.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.66.0) · Windows x64, Linux x86_64 a WebGL 2

**Zdrojový projekt v Unity** · [0.54.0 v hlavnej vetve](../README.md#spustenie-zo-zdrojov) · [Pravidlá a učivo pre 0.66.0](https://github.com/UCM-MS/Amogus67-Numerion/tree/ivan/v0.66.0)

## Ako hrať

| Balík | Spustenie |
| --- | --- |
| Windows x64 | Rozbaľ celý ZIP. Ak obsahuje `Spustit.cmd`, použi ho pre oddelené uloženie postupu. V starších balíkoch spusti `LumenAcademy.exe`. Súbor `UnityPlayer.dll` a priečinok `LumenAcademy_Data` nechaj vedľa neho. |
| Web | Rozbaľ ZIP. S Pythonom 3.8 alebo novším spusti `Spustit.cmd` na Windows, `sh Spustit.sh` na Linuxe alebo `sh Spustit.command` na Macu. Spúšťač otvorí hru cez miestny server v prehliadači s WebGL 2. Webové archívy sú určené na sólo hranie. |
| Linux x86_64 | Rozbaľ archív `.tar.gz`, otvor rozbalený adresár a spusti `./Spustit.sh` v 0.66.0 alebo `./Numerion.x86_64` v starších vydaniach. Pre grafické hranie potrebuješ Vulkan. |
| macOS Universal | Rozbaľ ZIP a otvor `Numerion.app` na macOS 12 alebo novšom s podporou Metal. Aplikácia podporuje Intel aj Apple Silicon. Má podpis ad hoc bez notarizácie Apple, takže jej spustenie môže zablokovať Gatekeeper. Na fyzickom Macu sme ju zatiaľ neskúšali. |

### Kde zostane uložený postup

- **Windows** · `Spustit.cmd` v 0.58.0, 0.59.0, 0.60.0 a 0.66.0 ukladá každú verziu samostatne do `%LOCALAPPDATA%\Numerion\Archive\profiles`. Priečinok pre 0.66.0 sa volá `v0-66-0`.
- **Linux** · `./Spustit.sh` v 0.66.0 ukladá postup do `$XDG_DATA_HOME/Numerion/profiles/v0-66-0`. Ak nemáš nastavený `XDG_DATA_HOME`, platí `~/.local/share/Numerion/profiles/v0-66-0`.
- **Web** · Postup sa viaže na prehliadač a miestnu adresu. Pri návrate použi rovnaký prehliadač a port. Spúšťače od 0.55.0 po 0.66.0 používajú rôzne porty.

### Natívne verzie

- **Windows** má dva októbrové prototypy uvedené nižšie a vydania [0.7.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.7.0) · [0.11.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.11.0) · [0.13.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.13.0) · [0.15.1](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.15.1) · [0.19.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.19.0) · [0.22.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.22.0) · [0.35.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.35.0) · [0.54.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.54.0) · [0.58.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.58.0) · [0.59.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.59.0) · [0.60.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.60.0) · [0.66.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.66.0).
- **Linux** má natívne zostavy [0.19.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.19.0) a [0.54.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.54.0). V oboch sme na Ubuntu 24.04 vo WSL2 spustili hostiteľa a klienta a overili pohyb, kvíz aj odmeny. Vo verzii [0.66.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.66.0) sme navyše vo WSL2 overili štart Akadémie, uloženie postupu a vykresľovanie cez softvérový Vulkan. Na vzdialených tabuliach môžu byť grafické chyby. Skúška s hardvérovou akceleráciou na Linuxe a vo VR zatiaľ chýba. Webová 0.54.0 na Ubuntu vykreslila hlavnú obrazovku akadémie v prehliadači Chromium.
- **macOS** má natívnu zostavu [0.19.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.19.0). Na ďalšie verzie môžeš na Macu použiť webový archív.

## LUMEN a prvá akadémia

| Vydanie | Platforma | Čo si vyskúšať |
| --- | --- | --- |
| [Pôvodná akadémia (LUMEN web 2.0.0)](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/lumen-og) | Web | Kúp lúčne vajce, odnes ho do liahne a získaj prvého spoločníka. |
| [LUMEN 3.0.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/lumen-web-3.0.0) | Web | Aréna, výpravy a kryštály. |
| [LUMEN 4.0.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/lumen-web-4.0.0) | Web | Akadémia z obdobia prvého spoločného sveta pre hráčov. |
| [LUMEN 4.1.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/lumen-web-4.1.0) | Web | Prototyp ovládania akadémie cez WebXR. |
| [Unity, 18. október 2026](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/lumen-unity-2026-10-18) | Windows | Ostrovy akadémie, spoločníci a ukladanie postupu. |
| [Unity, 19. október 2026](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/lumen-unity-2026-10-19) | Windows | Upravené námestie, štartovacie menu a tutoriál. |
| [0.1.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.1.0) | Web | Prvý port akadémie z Unity do prehliadača. |

Obe októbrové zostavy pre Windows v hre uvádzajú `5.0.0`. Rozlíšiš ich podľa dátumu archívu. Pri školskom míľniku 0.7.0 uvádza pôvodný Windows hráč `6.0.0`.

## Numerion podľa verzie

Všetky verzie v tejto tabuľke majú webový balík. V pravom stĺpci sú vybrané zmeny z príslušnej etapy.

| Vydania | Čo pribúdalo |
| --- | --- |
| [0.7.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.7.0) · [0.8.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.8.0) · [0.8.1](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.8.1) · [0.9.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.9.0) · [0.10.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.10.0) · [0.11.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.11.0) | Výber ročníka, tri portálové výpravy, mapa a 3D náhľad postavy. |
| [0.12.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.12.0) · [0.13.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.13.0) · [0.14.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.14.0) · [0.15.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.15.0) · [0.15.1](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.15.1) | Mentori vedú hráča po akadémii. Počas súboja vidno stav spoločníka aj výsledok jeho ťahu. |
| [0.16.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.16.0) · [0.17.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.17.0) · [0.18.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.18.0) · [0.19.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.19.0) | Tobi, Klára a Ema trénujú s hráčom aj bez spoluhráča. V Ceste poznania záleží na víťazstve aj na správnych odpovediach. |
| [0.20.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.20.0) · [0.21.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.21.0) · [0.22.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.22.0) · [0.24.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.24.0) · [0.25.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.25.0) · [0.26.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.26.0) · [0.28.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.28.0) | V šatníku sa nakupuje za mince. Do knižnice sa dá vojsť z námestia a denník ukáže cestu k úlohe. |
| [0.29.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.29.0) · [0.30.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.30.0) · [0.31.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.31.0) · [0.32.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.32.0) · [0.33.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.33.0) · [0.34.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.34.0) · [0.35.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.35.0) | Od jazdy na čas na Oblačnom okruhu po výber motokáry, medaily, druhú trať a súperov z akadémie. |
| [0.36.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.36.0) · [0.37.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.37.0) · [0.38.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.38.0) · [0.39.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.39.0) · [0.40.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.40.0) · [0.41.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.41.0) · [0.42.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.42.0) · [0.43.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.43.0) | Pribudla Pulzná aréna a v Divočine sedem biotopov. Učebnice dostali listovanie, riešené príklady a cvičenia. |
| [0.44.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.44.0) · [0.45.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.45.0) · [0.45.1](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.45.1) · [0.46.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.46.0) · [0.46.1](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.46.1) · [0.46.2](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.46.2) | Profil spája meno a ročník. Tutoriál vedie od fontány k aktivitám. Učivo chémie má vlastné otázky aj výsledok pre učiteľa. |
| [0.47.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.47.0) · [0.48.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.48.0) · [0.49.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.49.0) · [0.50.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.50.0) · [0.50.1](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.50.1) | Pretekári vidia jazdu cez rampu. V Hmlistom lese a Kryštálovej kotline sa dajú vystopovať a chytiť divokí spoločníci. |
| [0.51.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.51.0) · [0.52.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.52.0) · [0.53.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.53.0) · [0.53.1](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.53.1) · [0.54.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.54.0) | Prológ pri Prasknutej bráne a šesť príbehových kapitol. V súbojoch môžu ďalšie úlohy precvičiť učivo, v ktorom hráč zaváhal. |
| [0.55.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.55.0) · [0.56.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.56.0) · [0.57.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.57.0) · [0.58.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.58.0) | Dielňa artefaktov, prebudenie Strážcu a prvá cesta s Mirou. V knižnici sa dá vyhľadávať v šiestich predmetoch. |
| [0.59.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.59.0) · [0.60.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.60.0) · [0.60.1](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.60.1) · [0.61.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.61.0) | Otvorenie truhlice po krokoch. Porovnaj pohľad od fontány k mostu pred presunutím šatníka a po ňom. |
| [0.62.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.62.0) · [0.63.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.63.0) · [0.63.1](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.63.1) | V tomto období pribudli učiteľský editor v prehliadači, kód hodiny a návrat z testu k učebnici. Odkazy vedú na sólo hru. Triedna služba vyžaduje samostatný server. |
| [0.63.2](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.63.2) · [0.64.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.64.0) · [0.65.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.65.0) · [0.66.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.66.0) | Vyskúšaj si vyfarbovanie šestín v knihe, získaj jazdeckú licenciu a vypočuj si Miru pri Prasknutej bráne. |

Pri **0.23.0** zostal záber a záznam zo spustenia na Windows. Pri **0.27.0** sa zachoval iba protokol z neúspešného pokusu zachytiť súboj. Pre tieto dve čísla nemáme kompletnú hrateľnú zostavu.

Webové zostavy 0.55.0 až 0.66.0 pochádzajú zo zachovaných vydaní. Zostavy 0.66.0 pre Windows a Linux sme zostavili dodatočne z projektu tej istej verzie. Pri týchto vydaniach obsahujú automatické prílohy **Source code** iba archívny záznam s kontrolnými súčtami.

[História zmien a obrázky z vývoja](../CHANGELOG.md)
