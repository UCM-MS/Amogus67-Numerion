# Hrateľné vydania Numerionu

V tabuľke od 0.66.0 klikni na veľkosť balíka pre svoj počítač. Číslo verzie otvorí poznámky k vydaniu a prílohy **Assets**. [Všetky vydania na GitHube](https://github.com/UCM-MS/Amogus67-Numerion/releases)

**Najnovšia hra na stiahnutie** · [0.78.1 · Dielňa](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.78.1) · Windows x64 a WebGL 2

[Od 0.66.0 po 0.78.1](#od-mirinho-hlasu-po-dielňu) · [Natívne verzie](#natívne-verzie) · [Pôvodný LUMEN](#lumen-a-prvá-akadémia) · [Staršie verzie Numerionu](#numerion-podľa-verzie)

**Zostavenie zo zdrojov** · [Projekt Unity 0.54.0](../README.md#zdrojový-projekt-0540) · [Pravidlá a učivo pre 0.66.0](https://github.com/UCM-MS/Amogus67-Numerion/tree/ivan/v0.66.0)

## Ako hrať

| Balík | Spustenie |
| --- | --- |
| Windows x64 | Rozbaľ celý ZIP. Ak obsahuje `Spustit.cmd`, použi ho pre oddelené uloženie postupu. V starších balíkoch spusti `LumenAcademy.exe`. Súbor `UnityPlayer.dll` a priečinok `LumenAcademy_Data` nechaj vedľa neho. |
| Web | Rozbaľ ZIP. S Pythonom 3.8 alebo novším spusti `Spustit.cmd` na Windows, `sh Spustit.sh` na Linuxe alebo `sh Spustit.command` na Macu. Spúšťač otvorí hru cez miestny server v prehliadači s WebGL 2. Webové archívy sú určené na sólo hranie. |
| Linux x86_64 | Rozbaľ archív `.tar.gz`, otvor rozbalený adresár a spusti `./Spustit.sh` v 0.66.0 alebo `./Numerion.x86_64` v starších vydaniach. Pre grafické hranie potrebuješ Vulkan. |
| macOS Universal | Rozbaľ ZIP a otvor `Numerion.app` na macOS 12 alebo novšom s podporou Metal. Aplikácia podporuje Intel aj Apple Silicon. Má podpis ad hoc bez notarizácie Apple, takže jej spustenie môže zablokovať Gatekeeper. Na fyzickom Macu sme ju zatiaľ neskúšali. |

### Kde zostane uložený postup

- **Windows 0.78.1** nadväzuje na pôvodný profil zo zostáv 0.77.1, 0.77.2 a 0.78.0. Pred spustením zavri staršiu verziu.
- **Windows v archíve od 0.68.0 po 0.78.0** používa pre každú verziu samostatný priečinok v `%LOCALAPPDATA%\Numerion\Archiv`. Spusť `Spustit.cmd` alebo `Spustit-DX11.cmd`. Priame otvorenie EXE môže načítať inú pozíciu.
- **Windows** · `Spustit.cmd` v 0.58.0, 0.59.0, 0.60.0 a 0.66.0 ukladá každú verziu samostatne do `%LOCALAPPDATA%\Numerion\Archive\profiles`. Priečinok pre 0.66.0 sa volá `v0-66-0`.
- **Linux** · `./Spustit.sh` v 0.66.0 ukladá postup do `$XDG_DATA_HOME/Numerion/profiles/v0-66-0`. Ak nemáš nastavený `XDG_DATA_HOME`, platí `~/.local/share/Numerion/profiles/v0-66-0`.
- **Web** · Postup sa viaže na prehliadač a miestnu adresu. Pri návrate použi rovnaký prehliadač a port. Spúšťače od 0.55.0 po 0.78.1 používajú pre jednotlivé verzie rôzne porty. Vydanie 0.78.1 má adresu `http://127.0.0.1:26781/`.

### Natívne verzie

- **Windows** má dva októbrové prototypy uvedené nižšie a vydania [0.7.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.7.0) · [0.11.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.11.0) · [0.13.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.13.0) · [0.15.1](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.15.1) · [0.19.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.19.0) · [0.22.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.22.0) · [0.35.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.35.0) · [0.54.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.54.0) · [0.58.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.58.0) · [0.59.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.59.0) · [0.60.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.60.0) · [0.66.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.66.0). Novšie balíky sú v [tabuľke od 0.66.0](#od-mirinho-hlasu-po-dielňu).
- **Linux** má natívne zostavy [0.19.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.19.0) a [0.54.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.54.0). V oboch sme na Ubuntu 24.04 vo WSL2 spustili hostiteľa a klienta a overili pohyb, kvíz aj odmeny. Vo verzii [0.66.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.66.0) sme navyše vo WSL2 overili štart Akadémie, uloženie postupu a vykresľovanie cez softvérový Vulkan. Na vzdialených tabuliach môžu byť grafické chyby. Skúška s hardvérovou akceleráciou na Linuxe a vo VR zatiaľ chýba. Webová 0.54.0 na Ubuntu vykreslila hlavnú obrazovku akadémie v prehliadači Chromium.
- **macOS** má natívnu zostavu [0.19.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.19.0). Na ďalšie verzie môžeš na Macu použiť webový archív.

## Od Mirinho hlasu po Dielňu

**Najnovšie vydanie je 0.78.1.** Medziverzie sa na GitHub dostali dodatočne, preto môžeš v zozname vydaní vidieť staršie číslo s novším dátumom. Tabuľka je zoradená podľa verzie.

Na hranie stačí jeden ZIP. Pomlčka znamená, že pre danú verziu sa zachoval iba webový hráč. Na Linuxe môžeš použiť aj [natívny balík 0.66.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/v0.66.0/Numerion-0.66.0-Linux-x64.tar.gz).

| Vydanie | Windows x64 | WebGL 2 |
| --- | --- | --- |
| **[0.78.1](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.78.1)** · Dielňa na výšku aj na šírku | [349 MiB](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/v0.78.1/Numerion-0.78.1-Windows-x64.zip) | [128 MiB](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/v0.78.1/Numerion-0.78.1-Web.zip) |
| **[0.78.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.78.0)** · Prvá zákazka v Dielni | [358 MiB](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/v0.78.0/Numerion-0.78.0-Windows-x64.zip) | [129 MiB](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/v0.78.0/Numerion-0.78.0-Web.zip) |
| **[0.77.2](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.77.2)** · Opravené mosty a námestia v Unity 6.7.1 | [358 MiB](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/v0.77.2/Numerion-0.77.2-Windows-x64.zip) | [129 MiB](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/v0.77.2/Numerion-0.77.2-Web.zip) |
| **[0.77.1](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.77.1)** · Podmienky príbehových súbojov a Divočina | [338 MiB](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/v0.77.1/Numerion-0.77.1-Windows-x64.zip) | [126 MiB](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/v0.77.1/Numerion-0.77.1-Web.zip) |
| **[0.77.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.77.0)** · Osobný rekord na Oblačnom okruhu | [353 MiB](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/v0.77.0/Numerion-0.77.0-Windows-x64.zip) | [140 MiB](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/v0.77.0/Numerion-0.77.0-Web.zip) |
| **[0.76.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.76.0)** · Kalendár Akadémie v sezónnej ukážke | [353 MiB](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/v0.76.0/Numerion-0.76.0-Windows-x64.zip) | [140 MiB](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/v0.76.0/Numerion-0.76.0-Web.zip) |
| **[0.75.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.75.0)** · Pohyblivé terče a skúška Zimnej Akadémie | [347 MiB](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/v0.75.0/Numerion-0.75.0-Windows-x64.zip) | [134 MiB](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/v0.75.0/Numerion-0.75.0-Web.zip) |
| **[0.74.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.74.0)** · Výprava Keď stíchne Akadémia | [345 MiB](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/v0.74.0/Numerion-0.74.0-Windows-x64.zip) | [132 MiB](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/v0.74.0/Numerion-0.74.0-Web.zip) |
| **[0.73.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.73.0)** · Prúdy na deviatich mapách | [340 MiB](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/v0.73.0/Numerion-0.73.0-Windows-x64.zip) | [127 MiB](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/v0.73.0/Numerion-0.73.0-Web.zip) |
| **[0.72.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.72.0)** · Akadémia z obdobia vzniku Atlasu | [339 MiB](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/v0.72.0/Numerion-0.72.0-Windows-x64.zip) | [127 MiB](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/v0.72.0/Numerion-0.72.0-Web.zip) |
| **[0.71.2](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.71.2)** · Oprava odpovede a šípky na trati | [338 MiB](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/v0.71.2/Numerion-0.71.2-Windows-x64.zip) | [126 MiB](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/v0.71.2/Numerion-0.71.2-Web.zip) |
| **[0.71.1](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.71.1)** · Kratšia cesta k Mire a kamera na trhu | [338 MiB](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/v0.71.1/Numerion-0.71.1-Windows-x64.zip) | [126 MiB](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/v0.71.1/Numerion-0.71.1-Web.zip) |
| **[0.71.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.71.0)** · Hodiny prílivu a modely v knihe | [338 MiB](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/v0.71.0/Numerion-0.71.0-Windows-x64.zip) | [126 MiB](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/v0.71.0/Numerion-0.71.0-Web.zip) |
| **[0.70.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.70.0)** · Zrkadlá v Majákoch svetlušiek | - | [105 MiB](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/v0.70.0/Numerion-0.70.0-Web.zip) |
| **[0.69.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.69.0)** · Štít zo štvrtín proti Prílivníkovi | - | [105 MiB](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/v0.69.0/Numerion-0.69.0-Web.zip) |
| **[0.68.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.68.0)** · Skracovanie lana v Lodenici zlomkov | [307 MiB](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/v0.68.0/Numerion-0.68.0-Windows-x64.zip) | [105 MiB](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/v0.68.0/Numerion-0.68.0-Web.zip) |
| **[0.67.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.67.0)** · Skleník a náhľad motokáry | - | [105 MiB](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/v0.67.0/Numerion-0.67.0-Web.zip) |
| **[0.66.4](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.66.4)** · Návrat z geometrie k Mire | - | [105 MiB](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/v0.66.4/Numerion-0.66.4-Web.zip) |
| **[0.66.3](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.66.3)** · Rovnice medzi kruhmi na ostrove | - | [105 MiB](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/v0.66.3/Numerion-0.66.3-Web.zip) |
| **[0.66.2](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.66.2)** · Voľba hlasu postáv | - | [105 MiB](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/v0.66.2/Numerion-0.66.2-Web.zip) |
| **[0.66.1](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.66.1)** · Prvý ťah Iskry pri bráne | - | [88 MiB](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/v0.66.1/Numerion-0.66.1-Web.zip) |
| **[0.66.0](https://github.com/UCM-MS/Amogus67-Numerion/releases/tag/v0.66.0)** · Mira, strážcovia a posledné kolo | [233 MiB](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/v0.66.0/Numerion-0.66.0-Windows-x64.zip) | [88 MiB](https://github.com/UCM-MS/Amogus67-Numerion/releases/download/v0.66.0/Numerion-0.66.0-Web.zip) |

Atlas a sezónne výpravy boli v starších skúšobných zostavách skryté. Od 0.77.1 sú oddelené od základnej hry. Tabuľka odkazuje na základné balíky, bez samostatných doplnkov a bez triedneho servera.

Pri značkách od 0.66.1 po 0.78.1 obsahujú automatické prílohy **Source code** iba dokumentáciu vydania a snímky. Kontrolný súčet SHA-256 nájdeš po otvorení čísla verzie. [Pozrieť zábery](../README.md#hlasy-a-ostrovy) · [Čo sa zmenilo](../CHANGELOG.md#od-prasknutej-brány-po-dielňu)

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
