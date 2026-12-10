# 1. týždeň - výber ročníka

Ivan Beneda, tím Amogus - 8. novembra 2026

## Čo sa testuje

Hráč vyrieši otázku v 7. ročníku a otvorí ďalšiu. Kým je otvorená, prepne na 9. ročník. Odpoveď zo starej otázky sa musí odmietnuť bez zmeny mincí, XP a histórie. Ďalšia otázka má patriť do 9. ročníka. Po jej vyriešení má história obsahovať jeden pokus zo 7. a jeden z 9. ročníka. [Test v CoreHarness](../../unity/Tests/CoreHarness/Program.cs)

## Otázky podľa ročníka

V 0.7.0 bolo 36 otázok na ročník, teraz je ich 48. Tu je po jednom príklade z aktuálnej banky. [Míľnik 0.7.0](https://github.com/UCM-MS/Amogus67-Numerion/tree/milnik-01)

| Ročník | Ukážka z banky 0.22.0 | Výsledok |
| --- | --- | --- |
| 7 | Zapíš 0,375 ako zlomok v základnom tvare. | 3/8 |
| 8 | Vypočítaj hodnotu výrazu 2(x + 3) pre x = 4. | 14 |
| 9 | Aká je pravdepodobnosť, že pri dvoch hodoch padne aspoň jedna šestka? | 11/36 |

## Výsledok

Prešlo 1 838 kontrol herného jadra. Serverová banka má rovnakých 144 otázok ako hra. Oba príkazy sa spúšťajú z koreňa repozitára.

```powershell
dotnet run --project unity/Tests/CoreHarness/CoreHarness.csproj
node web/scripts/sync-unity-curriculum.mjs --check
```

Prvé pravidlá učenia sú v revízii `df7bba8` z 8. októbra. [História prototypu](https://github.com/UCM-MS/Amogus67-Numerion/tree/historia-prototypu)
