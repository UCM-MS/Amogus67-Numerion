# Kontroly Numerionu

[Posledné behy](https://github.com/UCM-MS/Amogus67-Numerion/actions/workflows/numerion.yml)

Pri odoslaní vetvy a pri návrhu zmien do `main` bežia na Linuxe dve samostatné kontroly. V záložke Actions otvor konkrétny beh. Chybnú úlohu rozbaľ kliknutím na jej názov. Kontroly nič nezverejňujú.

## Pravidlá hry

Na počítači s .NET 10 SDK spusti z koreňa repozitára

```sh
dotnet build -c Release unity/Tests/CoreHarness/Compatibility/Compatibility.csproj
dotnet run -c Release --project unity/Tests/CoreHarness
dotnet run -c Release --project unity/Tests/MathHarness
dotnet run -c Release --project unity/Tests/CompanionHarness
dotnet run -c Release --project unity/Tools/BattleHarness
dotnet run -c Release --project unity/Tools/FieldExpeditionHarness
dotnet run -c Release --project unity/Tools/ArtifactHarness
```

Prvá kontrola kompiluje jadro pre .NET Standard 2.1. Zvyšné spúšťajú pravidlá vrátane výberu učiva, príbehových súbojov, výprav a odmien pri opakovaní.

## Web a trieda

S Node.js 24.4 alebo novším z radu 24 spusti

```sh
node --test prototypy/og/tests/academy-engine.test.mjs
node .github/check-web.mjs
```

Druhý príkaz očakáva kompletnú vetvu. Pre rozdelené odovzdanie triedy v 0.66.0 používa CI príkaz `node .github/check-web.mjs --integration`. Ak vetva ešte nemá [formát balíka](https://github.com/UCM-MS/Amogus67-Numerion/blob/9b2fcab01a8316cbffdaa5e4dbaa01b4c907b7f3/web/public/classroom/pack.js) alebo [učebné predlohy](https://github.com/UCM-MS/Amogus67-Numerion/blob/6daca7fe71e548cfd8c382130887f45cc07ceda6/web/public/classroom/predlohy.json), v súhrne behu sa objaví upozornenie a presný pôvod súborov. Testy sa spustia na dočasnej kópii so súbormi z týchto dvoch commitov. Ich obsah sa kontroluje cez SHA-256. Existujúci súbor má vždy prednosť. Zmenená triedna služba musí mať obe súčasti priamo vo vetve.

Po spojení odovzdávok už kontrola použije miestne súbory a v súhrne zobrazí **Web zo samotnej vetvy**. Pri ďalšej aktualizácii možno odstrániť prepínač `--integration` aj dočasné dopĺňanie.

## Čo ešte treba vyskúšať pred vydaním

Úspešný beh potvrdzuje uvedené pravidlá a testy servera. Zostavenie v Unity, fyziku, ovládanie, zvuk a zobrazenie na cieľových zariadeniach kontrolujeme osobitne. Pred vydaním vyskúšaj aj nový a uložený profil, pripojenie dvoch klientov a návrat do hlavnej hry po dokončení výpravy.
