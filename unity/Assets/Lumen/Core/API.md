# Pravidlá Numerionu

Jadro je čisté C#. Unity a server nad ním riešia zobrazenie, uloženie a komunikáciu.

- `LearningService` vyberá otázky podľa ročníka a témy, hodnotí odpovede a vedie postup. Pri precvičovaní po vyčerpaní otázok sa odmeny nepripisujú.
- `StudyTestService` pripraví tematický test. Výsledok a vysvetlenia nesprávnych odpovedí sú dostupné po dokončení.
- `CompanionRules` rieši výber spoločníka, tréning a zbierku. `ArtifactRules` spravuje výbavu získanú za správne odpovede.
- `PetBattleRules` prijíma potvrdené ťahy, vyhodnocuje kolá a výsledok súboja. Pri online hre správnosť odpovede overuje server pred odovzdaním ťahu jadru.

## Pravidlá W06

- `LessonBook.Create` poskladá kapitolu z výkladu, riešeného príkladu, dostupných cvičení a zhrnutia. Cvičenie vyberá podľa ročníka a témy kapitoly. `StudyTestService` dokáže použiť aj pevný výber otázok od učiteľa. V profile sa ukladajú identifikátory otázok a poradie odpovedí.
- `AcademyPrologue` vedie úvod pri bráne. `AcademyStoryRules` určuje, ktorú kapitolu môže hráč začať, vyberá tému a vyhodnocuje podmienky víťazstva. Reakcie jednotlivých protivníkov sú v `AcademyStoryRules.Mechanics.cs`.
- `WildAtlasRules` odlišuje pozorovaný a získaný druh. `WildCaptureRules` riadi súboj s divokým spoločníkom aj pokus o odchyt. Pri zdraví súpera na úrovni 60 % alebo menej sa rozšíri okno, v ktorom sa dá odchyt správne načasovať. Opakované potvrdenie rovnakého odchytu nepridá druhý exemplár.
- `AcademyUnlocks` kontroluje úroveň, cenu a predchádzajúce nákupy pred odomknutím gesta alebo doplnku. `RaceMementos` zaznamenáva získaný motív pečate podľa trate.

## Kontroly z koreňa repozitára

~~~powershell
dotnet run --project unity/Tests/MathHarness/MathHarness.csproj
dotnet run --project unity/Tests/CompanionHarness/CompanionHarness.csproj
dotnet run --project unity/Tests/CoreHarness/CoreHarness.csproj
dotnet build unity/Tests/CoreHarness/Compatibility/Compatibility.csproj
~~~

[Dáta a ich generovanie](../Resources/Content/README.md)
