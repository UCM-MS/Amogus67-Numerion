using System;
using System.Collections.Generic;
using System.Linq;

namespace Lumen.Core
{
    [Serializable]
    public sealed class CompanionProgress
    {
        public string SpeciesId;
        public string Nickname;
        public int XP;
        public int Bond;
        public int Gear;
        public int Level => 1 + Math.Max(0, XP) / 100;
    }

    [Serializable]
    public sealed class CompanionCollection
    {
        public List<CompanionProgress> Owned = new List<CompanionProgress>();
        public string EquippedId;
        public int Eggs;
        public int CorrectTowardsEgg;
        public int HatchSequence;
        public bool StarterClaimed;
        public CompanionProgress Equipped => Owned?.FirstOrDefault(p => p.SpeciesId == EquippedId);
    }

    public sealed class CompanionSpecies
    {
        public string Id { get; }
        public string Name { get; }
        public string Description { get; }
        public string Specialty { get; }
        public int Visual { get; }
        public int BattleAffinity { get; }
        public CompanionSpecies(string id, string name, string description, string specialty, int visual, int battleAffinity = 0)
        { Id = id; Name = name; Description = description; Specialty = specialty; Visual = visual; BattleAffinity = battleAffinity; }
    }

    /// <summary>Deterministic collection rules: a first collection completes before duplicate eggs award training XP.</summary>
    public static class CompanionRules
    {
        public const int EggCost = 200;
        public const int TrainingCost = 75;
        private const int LastHatcheryVisual = 10;
        public static readonly CompanionSpecies[] Species = {
            new CompanionSpecies("ember", "Iskra", "Zvedavá líška s huňatým chvostom. Každý nový chodník je pre ňu dobrodružstvo.", "Slovné úlohy a matematika v praxi", 1, 0),
            new CompanionSpecies("bolt", "Volt", "Malý výskumný robot so svietiacou anténou. Miluje techniku a logické výzvy.", "Výrazy a rovnice", 2, 1),
            new CompanionSpecies("astra", "Astra", "Nočná sova s mäkkými krídlami. Do denníka si zapisuje každú novú vedomosť.", "Geometria a priestor", 3, 2),
            new CompanionSpecies("zlomko", "Zlomko", "Veselý slizový spoločník s deleným kryštálom. Z častí vždy zloží celok.", "Zlomky a racionálne čísla", 4, 0),
            new CompanionSpecies("percenta", "Percenta", "Malá dračica s mincovými šupinami. Každú výpravu si prepočíta na sto dielikov.", "Percentá a finančné úlohy", 5, 1),
            new CompanionSpecies("rovnik", "Rovnik", "Rohatý strážca rovnováhy. Na oboch stranách svojej váhy udržuje rovnakú silu.", "Lineárne rovnice a nerovnice", 6, 1),
            new CompanionSpecies("geora", "Geora", "Krištáľová korytnačka s trojuholníkovým pancierom. Pozná najkratšie chodníky akadémie.", "Uhly a Pytagorova veta", 7, 2),
            new CompanionSpecies("prizma", "Prizma", "Lietajúci kryštálový mantik s hranatými krídlami. V každom telese objaví nový priestor.", "Telesá, objem a povrch", 8, 2),
            new CompanionSpecies("datax", "Datax", "Zvedavý mechanický chrobák. Zbiera čísla, kreslí grafy a hľadá medzi nimi súvislosti.", "Štatistika a pravdepodobnosť", 9, 0),
            new CompanionSpecies("ratio", "Ratio", "Rýchly zajačí kartograf s kompasom. Každú trasu zmenší do dokonalej mierky.", "Pomer, mierka a úmernosť", 10, 0),
            new CompanionSpecies("machor", "Machor", "Na chrbte nosí mäkký mach. Keď zbystrí pozornosť, roztiahne rozkonárené parohy.", "Výrazy a rovnice", 11, 1),
            new CompanionSpecies("kvapka", "Kvapka", "Modrý axolotl s koralovými žiabrami. Širokým chvostom kreslí kruhy na hladine.", "Zlomky a racionálne čísla", 12, 0),
            new CompanionSpecies("iskrovec", "Iskrovec", "Jantárová jašterica, ktorej sa medzi chrbtovými platničkami zbiera elektrický náboj.", "Percentá a pomer", 13, 1),
            new CompanionSpecies("krysolit", "Krysolit", "Tichý gekón s krištáľovými platničkami. Na slnku nimi rozkladá svetlo na úzke pruhy.", "Geometria a priestor", 14, 2)
        };
        private static readonly CompanionSpecies[] Hatchery = Species.Where(pet => pet.Visual <= LastHatcheryVisual).ToArray();

        public static CompanionSpecies Find(string id) => Species.FirstOrDefault(p => p.Id == id);
        public static bool IsHatcherySpecies(string id) => Hatchery.Any(pet => pet.Id == id);
        public static void Normalize(CompanionCollection collection)
        {
            collection.Owned ??= new List<CompanionProgress>();
            collection.Owned = collection.Owned.Where(p => p != null && Find(p.SpeciesId) != null)
                .GroupBy(p => p.SpeciesId).Select(g => g.First()).ToList();
            foreach (var pet in collection.Owned)
            {
                pet.XP = Math.Clamp(pet.XP, 0, 1000000); pet.Bond = Math.Clamp(pet.Bond, 0, 10000);
                pet.Nickname = string.IsNullOrWhiteSpace(pet.Nickname) ? Find(pet.SpeciesId).Name : ProfileRules.CleanName(pet.Nickname);
                pet.Gear = Math.Clamp(pet.Gear, 0, pet.Level >= 5 ? 2 : pet.Level >= 3 ? 1 : 0);
            }
            collection.Eggs = Math.Clamp(collection.Eggs, 0, 999); collection.CorrectTowardsEgg = Math.Clamp(collection.CorrectTowardsEgg, 0, 2);
            collection.HatchSequence = Math.Clamp(collection.HatchSequence, 0, 1000000);
            if (collection.Owned.Count > 0) collection.StarterClaimed = true;
            if (collection.Equipped == null) collection.EquippedId = null;
        }
        public static CompanionProgress ClaimStarter(CompanionCollection collection, string speciesId)
        {
            Normalize(collection);
            if (collection.StarterClaimed || !IsHatcherySpecies(speciesId)) return null;
            var pet = NewPet(speciesId); collection.Owned.Add(pet); collection.StarterClaimed = true; return pet;
        }
        public static bool Equip(CompanionCollection collection, string speciesId)
        {
            if (!collection.Owned.Any(p => p.SpeciesId == speciesId)) return false;
            collection.EquippedId = speciesId; return true;
        }
        public static CompanionProgress Hatch(CompanionCollection collection, out bool duplicate)
        {
            Normalize(collection); duplicate = false;
            if (collection.Eggs <= 0 || !collection.StarterClaimed) return null;
            var species = Hatchery.FirstOrDefault(s => !collection.Owned.Any(p => p.SpeciesId == s.Id))
                ?? Hatchery[collection.HatchSequence % Hatchery.Length];
            collection.Eggs--; collection.HatchSequence++;
            var pet = collection.Owned.FirstOrDefault(p => p.SpeciesId == species.Id);
            duplicate = pet != null;
            if (pet == null) { pet = NewPet(species.Id); collection.Owned.Add(pet); }
            else pet.XP = Math.Min(1000000, pet.XP + 120);
            return pet;
        }
        public static bool RewardCorrectAnswer(CompanionCollection collection, int petXP)
        {
            if (collection.Equipped != null) { collection.Equipped.XP = Math.Min(1000000, collection.Equipped.XP + Math.Max(0, petXP)); collection.Equipped.Bond = Math.Min(10000, collection.Equipped.Bond + 1); }
            collection.CorrectTowardsEgg++;
            if (collection.CorrectTowardsEgg < 3) return false;
            collection.CorrectTowardsEgg = 0; collection.Eggs = Math.Min(999, collection.Eggs + 1); return true;
        }
        private static CompanionProgress NewPet(string id) => new CompanionProgress { SpeciesId = id, Nickname = Find(id).Name };
    }

    [Serializable]
    public sealed class AcademyTutorial
    {
        public const int CurrentGuideVersion = 3;
        public const int PavilionStep = 5;
        public const int QuizStep = 6;
        public const int AnswerStep = 7;
        public const int LibraryStep = 8;
        public const int TextbookStep = 9;
        public const int TotalSteps = 10;
        // A missing version is deliberately zero so an old JSON save can be migrated.
        public int GuideVersion;
        public bool Active;
        public bool Walked;
        // Retained for compatibility and for the optional jump control tip.
        public bool Jumped;
        public bool OpenedQuiz;
        public bool AnsweredCorrectly;
        public bool ClaimedPet;
        public bool EquippedPet;
        public bool TalkedToMira;
        public bool OpenedMap;
        public bool VisitedPavilion;
        public bool VisitedLibrary;
        public bool OpenedTextbook;
        public bool RewardClaimed;
        public float Distance;
        public int Step => !Walked ? 0 : !TalkedToMira ? 1 : !ClaimedPet ? 2 : !EquippedPet ? 3
            : !OpenedMap ? 4 : !VisitedPavilion ? PavilionStep : !OpenedQuiz ? QuizStep : !AnsweredCorrectly ? AnswerStep
            : !VisitedLibrary ? LibraryStep : !OpenedTextbook ? TextbookStep : TotalSteps;
        public bool Complete => Step == TotalSteps;
        public static readonly string[] Titles = { "Urob prvé kroky", "Zoznám sa s Mirou", "Vyber si pomocníka", "Vezmi ho so sebou",
            "Zorientuj sa na mape", "Prejdi k prvému pavilónu", "Otvor matematickú výzvu", "Vyrieš prvý príklad",
            "Nájdi knižnicu", "Otvor prvú kapitolu", "Akadémia je tvoja" };
        public static readonly string[] Instructions = {
            "Prejdi 8 metrov po námestí. Pohyb: WASD alebo šípky. Kameru otáčaš pravým tlačidlom myši. Medzerník je skok; Shift je beh.",
            "Mira ťa čaká na námestí. Sleduj navigačnú šípku, priblíž sa a použi E. Rozhovor ti vysvetlí akadémiu; pri vzdialenej postave sa rozhovor nespustí.",
            "Otvor Spoločníkov a vyber si prvého parťáka zadarmo. Vyber podľa vzhľadu alebo matematickej špecializácie. Za prvého pomocníka neplatíš.",
            "Pri svojom spoločníkovi stlač Vziať na výpravu. Objaví sa pri tebe. Pri otázkach si od neho môžeš vypýtať pomôcku k postupu.",
            "Otvor skutočnú mapu klávesom M alebo tlačidlom Mapa. Tvoja šípka ukazuje polohu a smer. Kliknutím označíš vlastný cieľ; M mapu znovu zatvorí.",
            "Prejdi cez most k pavilónu Čísla a zlomky. Navigácia ukazuje ďalší bod cesty. Drž sa chodníka a obíď zábradlia či vybavenie.",
            "Pri kiosku Čísla a zlomky použi interakciu. Dostaneš matematickú úlohu pre svoj ročník.",
            "Premysli si postup a odpovedz. Po chybe uvidíš vysvetlenie a môžeš skúsiť ďalší príklad.",
            "Vráť sa po moste na námestie. Sleduj značku k Matematickej knižnici a pri vstupe použi interakciu.",
            "V knižnici otvor kapitolu Čísla a zlomky pre svoj ročník. Listuj príkladmi a potom môžeš skúsiť tematický test.",
            "Vieš sa pohybovať, orientovať na mape, používať pomocníka a riešiť úlohy. Ďalej si vyber učebnicu, tematický test, výpravu alebo tréningový duel." };

        public static readonly string[] BriefInstructions = {
            "Pohyb: WASD / šípky. Kamera: pravé tlačidlo myši.",
            "Nájdi Miru na námestí. Pri nej stlač E a porozprávaj sa.",
            "Prvého spoločníka si vyberieš zadarmo.",
            "V zbierke stlač Vziať na výpravu. Bude tvoj pomocník.",
            "M otvorí mapu. Kliknutím na ňu si vyberieš cieľ.",
            "Choď cez most k Číslam a zlomkom. Sleduj šípku.",
            "Pri kiosku Čísla a zlomky použi interakciu.",
            "Odpovedz správne raz. Chyba má vysvetlenie; skús znova.",
            "Sleduj značku ku knižnici a otvor ju interakciou.",
            "Otvor kapitolu pre svoj ročník a skús listovať.",
            "Vyber si učebnicu, test, výpravu alebo duel." };

        /// <summary>Preserves completed legacy guides and reconstructs collection steps from real ownership.</summary>
        public void Normalize(CompanionCollection companions = null)
        {
            if (GuideVersion < 2)
            {
                bool finishedLegacy = Walked && Jumped && OpenedQuiz && AnsweredCorrectly && ClaimedPet && EquippedPet;
                if (finishedLegacy) TalkedToMira = OpenedMap = VisitedPavilion = true;
            }
            if (float.IsNaN(Distance) || float.IsInfinity(Distance)) Distance = 0;
            Distance = Math.Clamp(Distance, 0, 8);
            Walked |= Distance >= 8;
            if (Walked) Distance = 8;
            if (companions != null)
            {
                ClaimedPet |= companions.StarterClaimed || (companions.Owned != null && companions.Owned.Count > 0);
                EquippedPet |= companions.Equipped != null;
            }
            if (GuideVersion < CurrentGuideVersion)
            {
                bool completedBeforeLibrary = Walked && TalkedToMira && ClaimedPet && EquippedPet && OpenedMap
                    && VisitedPavilion && OpenedQuiz && AnsweredCorrectly;
                if (completedBeforeLibrary) VisitedLibrary = OpenedTextbook = true;
                GuideVersion = CurrentGuideVersion;
            }
        }

        /// <summary>World movement only: teleport-sized deltas and non-finite input are ignored.</summary>
        public void RecordWalkDistance(float metres)
        {
            if (!Active || float.IsNaN(metres) || float.IsInfinity(metres) || metres <= 0 || metres >= 2) return;
            Distance = Math.Clamp(Distance + metres, 0, 8); Walked |= Distance >= 8;
        }

        public bool TryClaimCompletionReward()
        {
            if (!Complete || RewardClaimed) return false;
            RewardClaimed = true; return true;
        }

        public static string Hint(int step, bool touch)
        {
            step = Math.Clamp(step, 0, TotalSteps);
            if (!touch) return BriefInstructions[step];
            switch (step)
            {
                case 0: return "Pohyb: ľavý joystick. Kameru otáčaš potiahnutím vpravo.";
                case 1: return "Nájdi Miru na námestí. Pri nej klepni na interakciu.";
                case 4: return "Ponuka → Mapa. Klepnutím na mapu si vyberieš cieľ.";
                case QuizStep: return "Pri kiosku Čísla a zlomky klepni na interakciu.";
                case LibraryStep: return "Pri knižnici klepni na interakciu.";
                default: return BriefInstructions[step];
            }
        }
    }
}
