using System;
using System.Collections.Generic;
using System.Linq;
using Lumen.Core;

internal static class Program
{
    private static int assertions;
    private static void Check(bool value, string label) { assertions++; if (!value) throw new Exception(label); }
    public static void Main()
    {
        var c = new CompanionCollection();
        Check(CompanionRules.ClaimStarter(c, "unknown") == null, "invalid starter rejected");
        var fox = CompanionRules.ClaimStarter(c, "ember");
        Check(fox != null && c.Owned.Count == 1, "starter owned");
        Check(CompanionRules.ClaimStarter(c, "astra") == null, "second free starter rejected");
        Check(!CompanionRules.Equip(c, "astra") && CompanionRules.Equip(c, "ember"), "equip ownership enforced");
        Check(!CompanionRules.RewardCorrectAnswer(c, 12), "first correct towards egg");
        Check(!CompanionRules.RewardCorrectAnswer(c, 12), "second correct towards egg");
        Check(CompanionRules.RewardCorrectAnswer(c, 12) && c.Eggs == 1 && c.CorrectTowardsEgg == 0, "third correct earns egg");
        Check(fox.XP == 36 && fox.Bond == 3, "equipped companion gains XP and bond");
        var robot = CompanionRules.Hatch(c, out bool duplicate);
        Check(!duplicate && robot.SpeciesId == "bolt" && c.Eggs == 0, "first missing species hatched");
        Check(CompanionRules.Hatch(c, out duplicate) == null, "empty hatch rejected");
        c.Eggs = 9; var owl = CompanionRules.Hatch(c, out duplicate);
        Check(!duplicate && owl.SpeciesId == "astra" && c.Owned.Count == 3, "collection guaranteed before duplicates");
        int hatcheryCount = CompanionRules.Species.Count(species => CompanionRules.IsHatcherySpecies(species.Id));
        for (int i = 0; i < hatcheryCount - 3; i++)
        {
            var missing = CompanionRules.Hatch(c, out duplicate);
            Check(missing != null && !duplicate && CompanionRules.IsHatcherySpecies(missing.SpeciesId),
                "every hatchery companion is guaranteed before repeats");
        }
        var repeat = CompanionRules.Hatch(c, out duplicate);
        Check(duplicate && repeat.XP >= 120 && c.Owned.Count == 10, "duplicate converts to XP after full ten-pet collection");
        fox.XP = -50; fox.Gear = 2; c.Eggs = -9; c.EquippedId = "invalid"; c.Owned.Add(new CompanionProgress { SpeciesId = "bad" });
        CompanionRules.Normalize(c);
        Check(fox.XP == 0 && fox.Gear == 0 && c.Eggs == 0 && c.Equipped == null && c.Owned.Count == 10, "save values normalized");
        fox.XP = 200; fox.Gear = 2; CompanionRules.Normalize(c); Check(fox.Gear == 1, "gear level gate");
        var guide = new AcademyTutorial(); Check(guide.Step == 0 && !guide.Complete, "tutorial initial step");
        guide.Walked = guide.Jumped = guide.OpenedQuiz = guide.AnsweredCorrectly = guide.ClaimedPet = guide.EquippedPet = true;
        guide.Normalize();
        Check(guide.Step == AcademyTutorial.TotalSteps && guide.Complete && !guide.RewardClaimed, "completed legacy tutorial migrates without duplicating reward state");
        Check(guide.TryClaimCompletionReward() && !guide.TryClaimCompletionReward(), "tutorial reward is claimable exactly once");
        var first = new AcademyTutorial { Active = true }; first.Normalize();
        Check(!first.TryClaimCompletionReward(), "unfinished tutorial cannot claim reward");
        first.RecordWalkDistance(float.NaN); first.RecordWalkDistance(40); first.RecordWalkDistance(-4);
        Check(first.Distance == 0 && first.Step == 0, "teleports and invalid movement do not count");
        for (int i = 0; i < 16; i++) first.RecordWalkDistance(.5f);
        Check(first.Step == 1, "real walking advances to Mira");
        first.TalkedToMira = true; Check(first.Step == 2, "actual conversation advances to starter");
        first.ClaimedPet = true; first.EquippedPet = true; Check(first.Step == 4, "ownership and equipment precede map");
        first.OpenedMap = true; first.VisitedPavilion = true; Check(first.Step == 6, "map and world arrival precede exercise");
        first.OpenedQuiz = true; first.AnsweredCorrectly = true;
        Check(first.Step == AcademyTutorial.LibraryStep && !first.TryClaimCompletionReward(), "first answer directs the player to the library");
        first.VisitedLibrary = true;
        Check(first.Step == AcademyTutorial.TextbookStep && !first.TryClaimCompletionReward(), "library arrival directs the player to the first chapter");
        first.OpenedTextbook = true;
        Check(first.Complete && first.TryClaimCompletionReward() && !first.TryClaimCompletionReward(), "ten action-driven steps finish with one reward");
        ValidateWildTrail(c);
        ValidateWildRoster(c);
        ValidateCartography();
        CheckArtifacts();
        CheckBattleRound();
        Console.WriteLine("Companions, tutorial, wilderness, cartography, artifacts and battle: " + assertions + " assertions passed.");
    }

    private static void ValidateCartography()
    {
        string[] sites = { "wind-leaves", "copper-meridian", "tide-crown" };
        string[,] answers = { { "75 %", "6 m", "5/12 m" }, { "5 m/s", "12,56 m", "30 min" }, { "4 m", "27π m²", "0,6 l" } };
        var existing = new List<string> { "unrelated-purchase" };
        var player = new PlayerProfile();
        for (int grade = 7; grade <= 9; grade++)
        {
            player.Grade = grade;
            Check(WildCartography.Recorded(existing, grade) == 0, "each grade starts with its own empty chart");
            for (int i = 0; i < sites.Length; i++)
            {
                string site = sites[i], discovery = WildCartography.DiscoveryReceipt(site);
                var question = WildCartography.Find(site, grade);
                int option = Array.IndexOf(question.Options, answers[grade - 7, i]);
                Check(option >= 0 && question.CorrectOption == option, "independent result for " + question.Id);
                if (!existing.Contains(discovery))
                {
                    Check(WildCartography.Submit(player, existing, site, question.Id, option) == FieldAnswer.Unavailable,
                        "an undiscovered landmark cannot be solved from the journal");
                    existing.Add(discovery);
                }
                int xp = player.Progress.XP, coins = player.Progress.Coins;
                Check(WildCartography.Submit(player, existing, site, WildCartography.Find(site, grade == 7 ? 8 : 7).Id, option) == FieldAnswer.Unavailable,
                    "a stale question after switching grade cannot grant a stamp");
                Check(WildCartography.Submit(player, existing, site, question.Id, (option + 1) % 3) == FieldAnswer.Incorrect
                    && !existing.Contains(question.Id), "a mistake keeps the survey open");
                Check(WildCartography.Submit(player, existing, site, question.Id, option) == FieldAnswer.Recorded
                    && WildCartography.Recorded(existing, grade) == i + 1, "the saved survey advances the chart");
                existing = new List<string>(existing);
                Check(WildCartography.Submit(player, existing, site, question.Id, option) == FieldAnswer.AlreadyRecorded
                    && xp + WildCartography.XP == player.Progress.XP && coins + WildCartography.Coins == player.Progress.Coins,
                    "replaying a recorded survey gives no duplicate rewards");
                Check(WardrobeCatalog.IsOwned(existing, WildCartography.Satchel) == (grade > 7 || i == 2),
                    "the full chart unlocks the wearable satchel");
            }
        }
        string satchel = WardrobeCatalog.Find(WildCartography.Satchel).Receipt;
        Check(existing.Contains("unrelated-purchase") && existing.Count(value => value == satchel) == 1,
            "old purchases survive and later charts keep one satchel entitlement");
    }

    private static void ValidateWildRoster(CompanionCollection legacyCollection)
    {
        var frontier = new[] { "machor", "kvapka", "iskrovec", "krysolit" };
        Check(WildExpeditionRules.CaptureTarget(Array.Empty<string>(), legacyCollection) == -1,
            "a complete legacy collection retains its expedition start");
        var player = new CompanionCollection();
        var receipts = new List<string>();
        foreach (string species in frontier)
        {
            var encounter = WildWorldRules.Encounters.Single(candidate => candidate.SpeciesId == species);
            Check(encounter.Species != null && !CompanionRules.IsHatcherySpecies(species),
                species + " is a real field encounter outside the hatchery pool");
            Check(CompanionRules.ClaimStarter(new CompanionCollection(), species) == null,
                species + " is not a free academy starter");
            Check(WildCaptureRules.TryCatch(player, receipts, species)?.SpeciesId == species
                && WildCaptureRules.HasCaught(receipts, species) && CompanionRules.Equip(player, species),
                species + " can be caught and equipped through the ordinary collection");
        }
        CompanionRules.Normalize(player);
        Check(player.Owned.Count == frontier.Length && player.EquippedId == "krysolit",
            "new field ownership and equipment survive save normalization");
    }

    private static void ValidateWildTrail(CompanionCollection collection)
    {
        var catalog = ContentCatalog.CreateDefault();
        var stages = WildWorldRules.Trail;
        var receipts = new List<string> { "existing-save-item" };
        Check(WildWorldRules.CompletedTrailStages(receipts) == 0, "older saves begin the Wild trail with their existing items");
        Check(WildWorldRules.IsTrailEncounterLocked(receipts, stages[2].Encounter), "the rare encounter is locked before two findings");
        var lastQuestion = WildWorldRules.SelectQuestion(catalog, stages[2].Encounter, 9, 0, 2);
        Check(WildWorldRules.MatchTrailAnswer(receipts, stages[2].Encounter, lastQuestion, 9, lastQuestion.CorrectOption) == null,
            "the last encounter cannot skip prerequisite stages");
        for (int i = 0; i < stages.Count; i++)
        {
            var stage = stages[i];
            var question = WildWorldRules.SelectQuestion(catalog, stage.Encounter, 9, 0, i);
            Check(WildWorldRules.Owns(collection, stage.Encounter), "preowned companions keep their collection spots");
            Check(!WildWorldRules.IsTrailEncounterLocked(receipts, stage.Encounter), "each finding opens its next encounter");
            Check(WildWorldRules.MatchTrailAnswer(receipts, stage.Encounter, question, 8, question.CorrectOption) == null,
                "a question from another grade cannot finish the current stage");
            Check(WildWorldRules.MatchTrailAnswer(receipts, stage.Encounter, question, 9, (question.CorrectOption + 1) % 4) == null,
                "wrong answers do not advance the Wild trail");
            var proof = WildWorldRules.MatchTrailAnswer(receipts, stage.Encounter, question, 9, question.CorrectOption);
            Check(proof == stage, "a correct habitat answer advances the trail even with preowned companions");
            receipts.Add(proof.Receipt);
            Check(WildWorldRules.CompletedTrailStages(receipts) == i + 1, "the next stage comes from permanent reward receipts");
            Check(WildWorldRules.MatchTrailAnswer(receipts, stage.Encounter, question, 9, question.CorrectOption) == null,
                "a saved Wild reward cannot be issued again");
        }
        Check(AcademyUnlocks.GrantEmote(receipts, AcademyUnlocks.WildQuestEmote)
            && !AcademyUnlocks.GrantEmote(receipts, AcademyUnlocks.WildQuestEmote), "the Wild completion gesture grants once");
    }

    private static void CheckArtifacts()
    {
        var inventory = new ArtifactInventory();
        var first = ArtifactRules.RewardCorrect(inventory, "first-correct-answer", Subject.Mathematics, 7);
        Check(first.Awarded && first.Item != null && inventory.Items.Count == 1, "a new answer can award one artifact");
        var replay = ArtifactRules.RewardCorrect(inventory, "first-correct-answer", Subject.Mathematics, 7);
        Check(!replay.Awarded && inventory.Items.Count == 1 && inventory.Dust == first.Dust, "answer replay does not award gear or dust");
    }

    private static void CheckBattleRound()
    {
        var battle = PetBattleRules.Create("week-one-round", new[] { "ember" }, new[] { "zlomko" });
        int round = battle.Round;
        var quick = new PetBattleCommand { Kind = PetBattleActionKind.QuickStrike, ActionId = PetBattleRules.ActionId(battle, 0) };
        var wrong = new PetBattleCommand { Kind = PetBattleActionKind.Strike, ActionId = PetBattleRules.ActionId(battle, 1) };
        var first = PetBattleRules.Submit(battle, 0, round, quick);
        Check(first.Accepted && !first.RoundResolved, "the round waits for both moves");
        Check(!PetBattleRules.Submit(battle, 0, round, quick).Accepted, "the same side cannot submit twice");
        Check(PetBattleRules.Submit(battle, 1, round, wrong).RoundResolved && battle.Round == round + 1, "both moves resolve exactly one round");
        var player = battle.Teams[0].Fighter;
        var opponent = battle.Teams[1].Fighter;
        Check(player.HP == player.MaxHP && opponent.HP == opponent.MaxHP - PetBattleRules.QuickStrikePower,
            "a wrong answer cannot trigger a strike, while the small no-question move still works");
        Check(battle.CorrectAnswers[0] == 0 && battle.CorrectAnswers[1] == 0, "a no-question move does not grant learning credit");
    }
}
