using System;
using System.Collections.Generic;
using System.Linq;

namespace Lumen.Core
{
    public sealed class WildEncounter
    {
        internal WildEncounter(string speciesId, Subject subject, string habitat, string clue)
        { SpeciesId = speciesId; Subject = subject; Habitat = habitat; Clue = clue; }

        public string SpeciesId { get; }
        public Subject Subject { get; }
        public string Habitat { get; }
        public string Clue { get; }
        public CompanionSpecies Species => CompanionRules.Find(SpeciesId);
        public string StationId => "wild-world-" + SpeciesId;
    }

    public sealed class WildTrailStage
    {
        internal WildTrailStage(WildEncounter encounter, string title, string observation, int xp, int coins, int petXp)
        { Encounter = encounter; Title = title; Observation = observation; XP = xp; Coins = coins; PetXP = petXp; }

        public WildEncounter Encounter { get; }
        public string Title { get; }
        public string Observation { get; }
        public int XP { get; }
        public int Coins { get; }
        public int PetXP { get; }
        public string Receipt => "wild-trail:" + Encounter.SpeciesId;
    }

    public static class WildWorldRules
    {
        public static readonly IReadOnlyList<WildEncounter> Encounters =
            Array.AsReadOnly(new[] {
                new WildEncounter("zlomko", Subject.Mathematics, "Jazierko", "Pri vode naľavo od príchodu hľadaj kruhy na hladine."),
                new WildEncounter("geora", Subject.History, "Krištáľový hrebeň", "Sleduj modré kryštály napravo od hlavného chodníka."),
                new WildEncounter("ratio", Subject.Science, "Severná lúka", "Sleduj jantárové kamene na sever od križovatky."),
                new WildEncounter("rovnik", Subject.Nature, "Dvojité oblúky", "Prejdi západným mostom a odboč vpravo k dvom kamenným oblúkom."),
                new WildEncounter("datax", Subject.Languages, "Záhrada grafov", "Prejdi západným mostom a vydaj sa vľavo k zeleným stĺpcom."),
                new WildEncounter("percenta", Subject.Science, "Jantárová lagúna", "Prejdi severnou lávkou a pri rozcestí sleduj zlaté trstiny doľava."),
                new WildEncounter("prizma", Subject.History, "Hranolová jaskyňa", "Za severnou lávkou hľadaj napravo žiarivé kamenné rebrá."),
                new WildEncounter("machor", Subject.Nature, "Machová čistina", "V Hmlistom lese odboč z hlavnej cesty na juh k machovej čistine."),
                new WildEncounter("kvapka", Subject.Mathematics, "Trstinová zátoka", "Vo Vstupnom háji sleduj mokré stopy k Zlomkovmu jazierku. Tam odboč na úzky chodník smerom na juh k trstine."),
                new WildEncounter("iskrovec", Subject.Science, "Jantárová hrana", "Na Medených terasách hľadaj jantárové kamene na severovýchodnom okraji."),
                new WildEncounter("krysolit", Subject.History, "Krištáľové úlomky", "V Krištáľovej kotline zíď od kompasu na juh ku skupine nízkych fialových kryštálov.")
            });

        public static readonly IReadOnlyList<WildTrailStage> Trail = Array.AsReadOnly(new[] {
            new WildTrailStage(Encounters[0], "Kruhy na hladine", "V jazierku sa objavil úlomok mapy. Zlomko ti ho ukáže, keď vyriešiš jeho úlohu.", 35, 55, 15),
            new WildTrailStage(Encounters[3], "Znaky medzi oblúkmi", "Na západných terasách stráži Rovnik kamennú tabulu. Rovnica odhalí cestu k severnej jaskyni.", 50, 85, 20),
            new WildTrailStage(Encounters[6], "Svetlo v jaskyni", "V Hranolovej jaskyni sa objavila vzácna Prizma. Vyrieš geometrickú úlohu a ukonči výpravu.", 70, 120, 35)
        });

        public static int CompletedTrailStages(IReadOnlyCollection<string> purchases)
        {
            if (purchases == null) return 0;
            int completed = 0;
            while (completed < Trail.Count && purchases.Contains(Trail[completed].Receipt)) completed++;
            return completed;
        }

        public static int TrailStageIndex(WildEncounter encounter)
        {
            for (int i = 0; i < Trail.Count; i++)
                if (Trail[i].Encounter == encounter) return i;
            return -1;
        }

        public static bool IsTrailEncounterLocked(IReadOnlyCollection<string> purchases, WildEncounter encounter) =>
            TrailStageIndex(encounter) > CompletedTrailStages(purchases);

        public static WildTrailStage MatchTrailAnswer(IReadOnlyCollection<string> purchases, WildEncounter encounter, Question question, int grade, int answer)
        {
            int index = TrailStageIndex(encounter);
            if (purchases == null || index < 0 || index != CompletedTrailStages(purchases) || purchases.Contains(Trail[index].Receipt)
                || question == null || question.Grade != grade || grade < 7 || grade > 9 || question.Subject != encounter.Subject
                || question.Options == null || answer < 0 || answer >= question.Options.Length || answer != question.CorrectOption)
                return null;
            return Trail[index];
        }

        public static bool Owns(CompanionCollection collection, WildEncounter encounter) =>
            encounter != null && collection?.Owned?.Any(p => p?.SpeciesId == encounter.SpeciesId) == true;

        public static bool CanRecruit(CompanionCollection collection) => collection?.StarterClaimed == true
            && collection.Owned?.Any(p => p != null && CompanionRules.Find(p.SpeciesId) != null) == true;

        public static Question SelectQuestion(ContentCatalog catalog, WildEncounter encounter, int grade, int attempt, int trailStage = 0)
        {
            if (catalog == null || encounter == null || !Encounters.Contains(encounter)) return null;
            grade = Math.Clamp(grade, 7, 9);
            var candidates = catalog.Questions.Where(q => q.Grade == grade && q.Subject == encounter.Subject)
                .OrderBy(q => q.Difficulty).ThenBy(q => q.Id, StringComparer.Ordinal).ToArray();
            if (candidates.Length == 0) return null;
            int count = Math.Min(3, candidates.Length);
            int start = (candidates.Length - count) * Math.Clamp(trailStage, 0, Trail.Count - 1) / (Trail.Count - 1);
            return candidates[start + Math.Max(0, attempt) % count];
        }

        public static CompanionProgress TryRecruit(CompanionCollection collection, WildEncounter encounter, Question question, int answer)
        {
            if (!CanRecruit(collection) || encounter == null || !Encounters.Contains(encounter) || Owns(collection, encounter)
                || question == null || question.Subject != encounter.Subject || question.Grade < 7 || question.Grade > 9
                || question.Options == null || answer < 0 || answer >= question.Options.Length || answer != question.CorrectOption)
                return null;

            // Ownership is the persistent receipt; hatching and gear progress are untouched.
            var pet = new CompanionProgress { SpeciesId = encounter.SpeciesId, Nickname = encounter.Species.Name };
            collection.Owned.Add(pet);
            return pet;
        }
    }
}
