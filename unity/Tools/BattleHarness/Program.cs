using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Encodings.Web;
using Lumen.Core;

internal static class Program
{
    private static int assertions;
    private static readonly JsonSerializerOptions Wire = new JsonSerializerOptions {
        IncludeFields = true, IgnoreReadOnlyProperties = true, WriteIndented = true
    };
    private static void Check(bool value, string message)
    { assertions++; if (!value) throw new InvalidOperationException(message); }
    private static void Throws(Action action, string message)
    { bool threw = false; try { action(); } catch (ArgumentException) { threw = true; } Check(threw, message); }
    private static PetBattleCommand Command(PetBattleState state, int side, PetBattleActionKind kind, bool correct = true, int slot = 0)
        => new PetBattleCommand { ActionId = PetBattleRules.ActionId(state, side), Kind = kind, Correct = correct, TargetSlot = slot };
    private static PetBattleState Match(string left = "ember", string right = "ember", int seed = 1)
        => PetBattleRules.Create("harness-match", new[] { left }, new[] { right }, seed);
    private static PetBattleResult Round(PetBattleState state, PetBattleActionKind left, PetBattleActionKind right, bool leftCorrect = true, bool rightCorrect = true, int leftSlot = 0, int rightSlot = 0)
    {
        int round = state.Round;
        var a = PetBattleRules.Submit(state, 0, round, Command(state, 0, left, leftCorrect, leftSlot));
        Check(a.Accepted && !a.RoundResolved, "first side commits without resolving");
        var b = PetBattleRules.Submit(state, 1, round, Command(state, 1, right, rightCorrect, rightSlot));
        Check(b.Accepted && b.RoundResolved, "second side resolves exactly one round");
        return b;
    }

    private static void CollectionAndMoves()
    {
        var species = CompanionRules.Species;
        var hatchery = species.Where(p => CompanionRules.IsHatcherySpecies(p.Id)).ToArray();
        Check(species.Select(p => p.Id).Distinct().Count() == species.Length, "all companions have unique IDs");
        Check(species.Select(p => p.Visual).Distinct().Count() == species.Length, "all companions have distinct visuals");
        Check(species.All(p => !string.IsNullOrWhiteSpace(p.Specialty)), "every species has a math specialty");
        Check(hatchery.Length == 10, "the original ten species remain available from eggs");
        var owned = new CompanionCollection();
        CompanionRules.ClaimStarter(owned, "ember"); owned.Eggs = hatchery.Length;
        for (int i = 1; i < hatchery.Length; i++)
        {
            var hatch = CompanionRules.Hatch(owned, out bool duplicate);
            Check(hatch != null && !duplicate && CompanionRules.IsHatcherySpecies(hatch.SpeciesId), "hatchery species collected before duplicates");
        }
        Check(owned.Owned.Count == hatchery.Length, "full hatchery collection");
        Check(CompanionRules.Hatch(owned, out bool repeat) != null && repeat && owned.Owned.Count == hatchery.Length, "duplicate after full hatchery collection grants XP");
        owned.EquippedId = "prizma"; owned.Owned.First(p => p.SpeciesId == "prizma").Nickname = "Priestor";
        var practice = PetBattleRules.CreatePractice(owned, "practice", 9);
        // Equipped pets must be considered before the three-pet party cap.
        Check(practice != null && practice.Teams[0].Pets.Length == 3 && practice.Teams[0].Fighter.SpeciesId == "prizma", "equipped species leads capped party");
        Check(practice.Teams[0].Fighter.Nickname == "Priestor", "battle nickname preserved");
        Check(practice.Teams.All(t => t.Pets.All(p => p.HP == 100 && p.MaxHP == 100 && p.AttackBonus == 0)), "equalized defaults regardless of collection XP");
        Check(PetBattleRules.CreatePractice(new CompanionCollection(), "empty") == null, "empty collection cannot enter practice");
        Throws(() => PetBattleRules.Create("bad", new[] { "unknown" }, new[] { "ember" }), "invalid species rejected");
        Throws(() => PetBattleRules.Create("bad", new[] { "ember", "ember" }, new[] { "ember" }), "duplicate party species rejected");
        Throws(() => PetBattleRules.Create("", new[] { "ember" }, new[] { "ember" }), "empty battle identifier rejected");
        Check(species.Select(p => PetBattleRules.MoveLabel(PetBattleActionKind.Strike, p.Id)).Distinct().Count() == species.Length,
            "all companions have their own signature move");
        foreach (PetBattleActionKind kind in Enum.GetValues(typeof(PetBattleActionKind)))
            Check(!string.IsNullOrWhiteSpace(PetBattleRules.GetMove(kind).Description), "move has UI description " + kind);
        Check(!PetBattleRules.RequiresAnswer(PetBattleActionKind.QuickStrike) && PetBattleRules.RequiresAnswer(PetBattleActionKind.Strike), "only weak strike bypasses question");
    }

    private static void AttacksAndResources()
    {
        var guarded = Match(); Round(guarded, PetBattleActionKind.Strike, PetBattleActionKind.Guard);
        Check(guarded.Teams[1].Fighter.HP == 88, "guard absorbs fourteen before strike");
        Check(guarded.Teams[0].Fighter.Energy == 3 && guarded.Teams[0].Fighter.StrikePP == 11, "strike consumes energy and PP then regenerates one");
        Check(guarded.Teams[1].Fighter.Energy == 6 && guarded.Teams[1].Fighter.Shield == 0, "guard energy capped and shield expires");
        var advantage = Match("ember", "astra"); Round(advantage, PetBattleActionKind.Strike, PetBattleActionKind.Strike, true, false);
        Check(advantage.Teams[1].Fighter.HP == 69 && advantage.Teams[0].Fighter.HP == 100, "advantage integer floor gives31 and incorrect attack misses");
        var disadvantage = Match("astra", "ember"); Round(disadvantage, PetBattleActionKind.Strike, PetBattleActionKind.Guard, true, false);
        Check(disadvantage.Teams[1].Fighter.HP == 80, "disadvantage integer floor gives20");
        Check(PetBattleRules.Effectiveness("zlomko", "geora") == 120 && PetBattleRules.Effectiveness("percenta", "ratio") == 120 && PetBattleRules.Effectiveness("prizma", "rovnik") == 120, "all ten pets use documented affinity cycle");
        Check(PetBattleRules.Effectiveness("ratio", "datax") == 100, "same affinity is neutral");
        var topic = Match("rovnik", "rovnik");
        var topicCommand = Command(topic, 0, PetBattleActionKind.Strike); topicCommand.Topic = (int)Subject.Nature;
        Check(PetBattleRules.Submit(topic, 0, 1, topicCommand).Accepted, "math topic strike commits");
        Check(PetBattleRules.Submit(topic, 1, 1, Command(topic, 1, PetBattleActionKind.Guard, false)).RoundResolved && topic.Teams[1].Fighter.HP == 69, "matching topic grants integer31damage");
        Check(CompanionRules.Species.Select(p => (int)PetBattleRules.GetTopicAffinity(p.Id)).Distinct().Count() == 6, "pet specialties cover all six math topics");
        var wrong = Match(); Round(wrong, PetBattleActionKind.Strike, PetBattleActionKind.Guard, false, true);
        Check(wrong.Teams[1].Fighter.HP == 100 && wrong.Teams[0].Fighter.Energy == 6 && wrong.Teams[0].Fighter.StrikePP == 12, "incorrect answer cannot deal damage or consume PP");
        Check(wrong.CorrectAnswers[0] == 0, "incorrect answer does not earn learning participation");
        var focus = Match(); Round(focus, PetBattleActionKind.Focus, PetBattleActionKind.Guard);
        Check(focus.Teams[0].Fighter.Focused && focus.Teams[0].Fighter.FocusPP == 3, "focus persists and spends one PP");
        Check(!PetBattleRules.CanUse(focus, 0, PetBattleActionKind.Focus), "focus cannot stack");
        Round(focus, PetBattleActionKind.Strike, PetBattleActionKind.Strike, true, false);
        Check(focus.Teams[1].Fighter.HP == 61 && !focus.Teams[0].Fighter.Focused, "focused strike deals39 and consumes focus");
        var quick = Match(); quick.Teams[0].Fighter.Focused = true;
        Round(quick, PetBattleActionKind.QuickStrike, PetBattleActionKind.QuickStrike, false, false);
        Check(quick.Teams.All(t => t.Fighter.HP == 92 && t.Fighter.StrikePP == 12), "both weak attacks hit without questions and preserve PP");
        Check(quick.CorrectAnswers.All(a => a == 0) && quick.Teams[0].Fighter.Focused, "weak attack earns no learning counter and preserves focus");
        var recovery = Match(); recovery.Teams[0].Fighter.HP = 40;
        Round(recovery, PetBattleActionKind.Heal, PetBattleActionKind.Guard);
        Check(recovery.Teams[0].Fighter.HP == 70 && recovery.Teams[0].Fighter.HealPP == 1 && recovery.Teams[0].Fighter.HealCooldown == 2, "heal restores30 and leaves two blocked rounds");
        Check(!PetBattleRules.CanUse(recovery, 0, PetBattleActionKind.Heal), "heal blocked during cooldown");
        Round(recovery, PetBattleActionKind.Guard, PetBattleActionKind.Guard);
        Check(recovery.Teams[0].Fighter.HealCooldown == 1, "first cooldown round");
        Round(recovery, PetBattleActionKind.Guard, PetBattleActionKind.Guard);
        Check(PetBattleRules.CanUse(recovery, 0, PetBattleActionKind.Heal), "heal returns after two full rounds");
        Round(recovery, PetBattleActionKind.Heal, PetBattleActionKind.Guard);
        Check(recovery.Teams[0].Fighter.HP == 100 && recovery.Teams[0].Fighter.HealPP == 0, "heal capped and PP finite");
    }

    private static void ReplaySwitchAndKnockout()
    {
        var state = Match(); int round = state.Round;
        var command = Command(state, 0, PetBattleActionKind.Strike);
        Check(PetBattleRules.Submit(state, 0, round, command).Accepted, "first submission accepted");
        command.Kind = PetBattleActionKind.Heal; command.Correct = false;
        Check(state.PendingActions[0].Kind == PetBattleActionKind.Strike && state.PendingActions[0].Correct, "committed command is isolated from caller mutation");
        var duplicate = PetBattleRules.Submit(state, 0, round, Command(state, 0, PetBattleActionKind.Strike));
        Check(!duplicate.Accepted && duplicate.Duplicate && state.Round == round && state.Teams[0].Fighter.StrikePP == 12, "pending duplicate cannot consume or resolve twice");
        Check(PetBattleRules.Submit(state, 1, round, Command(state, 1, PetBattleActionKind.Guard)).RoundResolved, "second player resolves committed round");
        Check(!PetBattleRules.Submit(state, 0, round, new PetBattleCommand { ActionId = state.Id + ":1:0" }).Accepted, "stale round replay rejected");
        Check(!PetBattleRules.Submit(state, 0, state.Round, new PetBattleCommand { ActionId = PetBattleRules.ActionId(state, 1) }).Accepted, "other side turn token rejected");
        Check(!PetBattleRules.Submit(state, -1, state.Round, command).Accepted, "invalid side rejected");
        Check(!PetBattleRules.Submit(state, 0, state.Round, null).Accepted, "null command rejected");
        Check(!PetBattleRules.Submit(state, 0, state.Round, Command(state, 0, (PetBattleActionKind)99)).Accepted, "invalid move rejected");
        state.Teams[0].Fighter.Energy = 0;
        Check(!PetBattleRules.CanUse(state, 0, PetBattleActionKind.Strike) && PetBattleRules.CanUse(state, 0, PetBattleActionKind.QuickStrike), "weak fallback prevents energy deadlock");
        var swap = PetBattleRules.Create("swap", new[] { "ember", "bolt" }, new[] { "astra" });
        Round(swap, PetBattleActionKind.Switch, PetBattleActionKind.Strike, true, true, 1);
        Check(swap.Teams[0].Active == 1 && swap.Teams[0].Pets[0].HP == 100 && swap.Teams[0].Pets[1].HP == 69, "switch priority redirects attack to incoming pet");
        Check(!PetBattleRules.CanUse(swap, 0, PetBattleActionKind.Switch, 1) && !PetBattleRules.CanUse(swap, 0, PetBattleActionKind.Switch, 5), "invalid switches rejected");
        var knockout = PetBattleRules.Create("ko", new[] { "ember" }, new[] { "astra", "bolt" }, 1);
        knockout.Teams[1].Pets[0].HP = 10;
        Round(knockout, PetBattleActionKind.Strike, PetBattleActionKind.Strike);
        Check(knockout.Teams[1].Pets[0].HP == 0 && knockout.Teams[1].Active == 1 && knockout.Teams[0].Fighter.HP == 100, "KO cancels outgoing move and promotes living reserve");
        knockout.Teams[1].Fighter.HP = 1;
        Round(knockout, PetBattleActionKind.Strike, PetBattleActionKind.Guard, true, false);
        Check(knockout.Complete && knockout.Winner == 0, "last KO ends battle");
        var reward = PetBattleRules.ClaimVictory(knockout, 0);
        Check(reward.Claimed && reward.XP == 60 && reward.Coins == 100 && reward.PetXP == 40, "victory reward has explicit values");
        Check(!PetBattleRules.ClaimVictory(knockout, 0).Claimed && !PetBattleRules.ClaimVictory(knockout, 1).Claimed, "duplicate and losing reward claims rejected");
        Check(!PetBattleRules.Submit(knockout, 0, knockout.Round, Command(knockout, 0, PetBattleActionKind.QuickStrike)).Accepted, "finished duel rejects moves");
        var quickOnly = Match(); quickOnly.Teams[1].Fighter.HP = 1;
        Round(quickOnly, PetBattleActionKind.QuickStrike, PetBattleActionKind.Guard, false, false);
        Check(quickOnly.Winner == 0 && !PetBattleRules.ClaimVictory(quickOnly, 0).Claimed, "quick-only victory cannot generate learning rewards");
        var forfeited = Match();
        Check(PetBattleRules.Forfeit(forfeited, 1, forfeited.Round) && forfeited.Winner == 0, "forfeit gives opposite side victory");
        Check(!PetBattleRules.ClaimVictory(forfeited, 0).Claimed && !PetBattleRules.Forfeit(forfeited, 0, forfeited.Round), "zero-answer forfeit cannot farm reward or re-forfeit");
    }

    private static void LoadoutsSerializationAndAi()
    {
        var gear = Match();
        Check(PetBattleRules.SetLoadoutBonus(gear, 0, 0, 999, 999), "validated bonus applied before play");
        Check(gear.Teams[0].Fighter.MaxHP == 120 && gear.Teams[0].Fighter.HP == 120 && gear.Teams[0].Fighter.AttackBonus == 3, "bonus cap enforces120HP29attack");
        Check(PetBattleRules.SetLoadoutBonus(gear, 0, 0, 999, 999) && gear.Teams[0].Fighter.MaxHP == 120, "loadout bonus idempotent");
        Round(gear, PetBattleActionKind.Strike, PetBattleActionKind.Guard, true, false);
        Check(gear.Teams[1].Fighter.HP == 71 && !PetBattleRules.SetLoadoutBonus(gear, 0, 0, 1, 1), "math attack uses capped bonus and loadout cannot change mid-battle");
        var restored = JsonSerializer.Deserialize<PetBattleState>(JsonSerializer.Serialize(gear, Wire), Wire);
        Check(restored != null && restored.Round == gear.Round && restored.Teams[0].Fighter.MaxHP == 120, "field-only battle state survives serialization");
        Round(restored, PetBattleActionKind.QuickStrike, PetBattleActionKind.Guard, false, false);
        Check(restored.Teams[1].Fighter.HP == 63, "weak attack ignores loadout attack bonus after restore");
        var draw = Match();
        while (!draw.Complete) Round(draw, PetBattleActionKind.Guard, PetBattleActionKind.Guard);
        Check(draw.Winner == -1 && draw.RoundsResolved == 100 && !PetBattleRules.ClaimVictory(draw, 0).Claimed, "stalemate ends at100 rounds without reward");
        for (int seed = 0; seed < 40; seed++)
        {
            var match = PetBattleRules.Create("ai-" + seed, new[] { "ember", "prizma", "percenta" }, new[] { "astra", "datax", "rovnik" }, seed);
            while (!match.Complete)
            {
                int round = match.Round;
                var left = PetBattleRules.ChooseAi(match, 0); var right = PetBattleRules.ChooseAi(match, 1);
                Check(left != null && right != null && PetBattleRules.Submit(match, 0, round, left).Accepted, "AI supplies valid left action seed" + seed);
                Check(PetBattleRules.Submit(match, 1, round, right).RoundResolved, "AI supplies valid right action seed" + seed);
                Check(match.Teams.All(t => t.Pets.All(p => p.HP >= 0 && p.HP <= p.MaxHP && p.Energy >= 0 && p.Energy <= 6 && p.StrikePP >= 0 && p.HealPP >= 0 && p.FocusPP >= 0)), "resources stay bounded during complete AI battles");
            }
            Check(match.RoundsResolved <= 100, "AI battle terminates seed" + seed);
        }
    }

    private static void Export(string path)
    {
        var json = new {
            schemaVersion = 1,
            scope = "Matematika pre 7.–9. ročník ZŠ; engine-independent companion and duel data",
            species = CompanionRules.Species.Select(p => new {
                id = p.Id, name = p.Name, description = p.Description, mathTopic = p.Specialty,
                visualId = p.Visual, battleAffinity = p.BattleAffinity,
                mathTopicId = (int)PetBattleRules.GetTopicAffinity(p.Id),
                signatureMove = PetBattleRules.MoveLabel(PetBattleActionKind.Strike, p.Id)
            }).ToArray(),
            affinities = new[] { new { id = 0, name = "Početný", strongAgainst = 2 }, new { id = 1, name = "Algebraický", strongAgainst = 0 }, new { id = 2, name = "Priestorový", strongAgainst = 1 } },
            rules = new {
                partyLimit = 3, baseMaxHP = 100, startingEnergy = 4, maxEnergy = 6, maxRounds = 100,
                strikePower = 26, quickStrikePower = 8, guardShield = 14, guardEnergy = 2,
                healPower = 30, healCooldownOnUse = 3, endRoundCooldownReduction = 1,
                endRoundEnergy = 1, shieldsExpireAtRoundEnd = true, focusedAttackPercent = 150,
                advantagePercent = 120, disadvantagePercent = 80, matchingMathTopicPercent = 120, loadoutHPBonusCap = 20, loadoutAttackBonusCap = 3,
                priorityTieFirstSide = "(unsigned(seed) + unsigned(round)) & 1",
                damageRounding = "floor((26 + attackBonus) * effectivenessPercent / 100); then floor(damage * 120 / 100) if math topic matches pet; then floor(damage * 150 / 100) if focused; then max(0, damage - shield)",
                actionToken = "battleId:round:side", rewardNeedsCorrectMath = true,
                victoryReward = new { xp = 60, coins = 100, petXP = 40 },
                moves = Enum.GetValues(typeof(PetBattleActionKind)).Cast<PetBattleActionKind>().Select(kind => {
                    var move = PetBattleRules.GetMove(kind);
                    return new { id = (int)kind, key = kind.ToString(), name = move.Name, description = move.Description,
                        energyCost = move.EnergyCost, maxPP = move.MaxPP, power = move.Power, priority = move.Priority,
                        requiresMathAnswer = PetBattleRules.RequiresAnswer(kind) };
                }).ToArray()
            }
        };
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
        File.WriteAllText(path, JsonSerializer.Serialize(json, new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
        Console.WriteLine("Exported engine-independent pet/rule catalog: " + Path.GetFullPath(path));
    }

    private static void ExportFixtures(string path)
    {
        var vectors = new List<object>();
        Action<string, PetBattleState, PetBattleCommand, PetBattleCommand> add = (label, state, left, right) => {
            var initial = JsonSerializer.SerializeToElement(state, Wire);
            var leftCopy = JsonSerializer.SerializeToElement(left, Wire);
            var rightCopy = JsonSerializer.SerializeToElement(right, Wire);
            int round = state.Round;
            if (!PetBattleRules.Submit(state, 0, round, left).Accepted || !PetBattleRules.Submit(state, 1, round, right).RoundResolved)
                throw new InvalidOperationException("Fixture action was not valid: " + label);
            vectors.Add(new { label, initial, left = leftCopy, right = rightCopy, expected = JsonSerializer.SerializeToElement(state, Wire) });
        };
        for (int seed = 1; seed <= 3; seed++)
        {
            var state = PetBattleRules.Create("conformance-ai-" + seed, new[] { "ember", "prizma", "percenta" }, new[] { "astra", "datax", "rovnik" }, seed);
            if (seed == 3) PetBattleRules.SetLoadoutBonus(state, 0, 0, 20, 3);
            while (!state.Complete)
            {
                var left = PetBattleRules.ChooseAi(state, 0); var right = PetBattleRules.ChooseAi(state, 1);
                left.Topic = (int)PetBattleRules.GetTopicAffinity(state.Teams[0].Fighter.SpeciesId);
                right.Topic = state.Round % 3 == 0 ? (int)PetBattleRules.GetTopicAffinity(state.Teams[1].Fighter.SpeciesId) : -1;
                if (state.Round % 7 == 0) left.Correct = false;
                add("ai-" + seed + "-round-" + state.Round, state, left, right);
            }
        }
        var swap = PetBattleRules.Create("conformance-swap", new[] { "ember", "bolt", "ratio" }, new[] { "astra", "rovnik", "geora" }, 1);
        add("switch-before-attack", swap, Command(swap, 0, PetBattleActionKind.Switch, true, 1), Command(swap, 1, PetBattleActionKind.Strike));
        add("incorrect-switch-stays", swap, Command(swap, 0, PetBattleActionKind.Switch, false, 2), Command(swap, 1, PetBattleActionKind.Guard));
        add("quick-vs-guard", swap, Command(swap, 0, PetBattleActionKind.QuickStrike, false), Command(swap, 1, PetBattleActionKind.Guard));
        add("focus-vs-quick", swap, Command(swap, 0, PetBattleActionKind.Focus), Command(swap, 1, PetBattleActionKind.QuickStrike, false));
        add("focus-preserved-by-quick", swap, Command(swap, 0, PetBattleActionKind.QuickStrike, false), Command(swap, 1, PetBattleActionKind.Guard, false));
        var focused = Command(swap, 0, PetBattleActionKind.Strike); focused.Topic = (int)PetBattleRules.GetTopicAffinity("bolt");
        add("type-topic-focus-integer-floors", swap, focused, Command(swap, 1, PetBattleActionKind.Guard));
        var frontierMatchups = new[]
        {
            (Species: "machor", Opponent: "ember"), (Species: "kvapka", Opponent: "astra"),
            (Species: "iskrovec", Opponent: "ember"), (Species: "krysolit", Opponent: "bolt")
        };
        foreach (var matchup in frontierMatchups)
        {
            var state = PetBattleRules.Create("conformance-" + matchup.Species, new[] { matchup.Species }, new[] { matchup.Opponent }, 1);
            var strike = Command(state, 0, PetBattleActionKind.Strike);
            strike.Topic = (int)PetBattleRules.GetTopicAffinity(matchup.Species);
            add("frontier-affinity-" + matchup.Species, state, strike, Command(state, 1, PetBattleActionKind.Guard));
        }
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
        File.WriteAllText(path, JsonSerializer.Serialize(new { schemaVersion = 1, vectors }, new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
        Console.WriteLine("Exported " + vectors.Count + " server conformance vectors: " + Path.GetFullPath(path));
    }

    private static void OfflineTrainers()
    {
        var owned = new CompanionCollection { Owned = new[] { "ember", "bolt", "astra" }
            .Select(id => new CompanionProgress { SpeciesId = id, Nickname = "Test " + id }).ToList(), EquippedId = "ember" };
        var catalog = ContentCatalog.CreateDefault(); var learning = new LearningService(catalog); int matches = 0, localRounds = 0;
        foreach (var trainer in OfflineTrainerRules.Trainers)
        for (int grade = 7; grade <= 9; grade++)
        foreach (Subject topic in CurriculumLabels.MathTopics)
        {
            var state = OfflineTrainerRules.Create(owned, trainer.Id, grade, topic, "harness-" + matches, grade + (int)topic);
            var profile = new PlayerProfile { Grade = grade };
            Check(state != null && state.IsPractice && state.Teams[1].Name == trainer.Name, "named offline trainer created without a server");
            while (!state.Complete)
            {
                int round = state.Round; var before = OfflineTrainerRules.Choose(state); var left = PetBattleRules.ChooseAi(state, 0);
                Check(before != null && PetBattleRules.CanUse(state, 1, before.Kind, before.TargetSlot), "offline trainer always chooses a legal move");
                if (PetBattleRules.RequiresAnswer(left.Kind))
                {
                    var question = learning.BeginQuestion(profile, topic, DateTime.UtcNow, true);
                    Check(question != null && question.Grade == grade && question.Subject == topic, "offline selected grade/topic produces a real math question");
                    var answer = learning.SubmitAnswer(profile, question.Id, round % 4 == 0 ? (question.CorrectOption + 1) % 4 : question.CorrectOption, DateTime.UtcNow);
                    Check(answer.Accepted, "local learning service accepts the actual answer"); left.Correct = answer.Correct; left.Topic = (int)topic;
                }
                Check(PetBattleRules.Submit(state, 0, round, left).Accepted, "offline player action committed");
                var right = OfflineTrainerRules.Choose(state);
                Check(before.Kind == right.Kind && before.TargetSlot == right.TargetSlot && before.Correct == right.Correct, "trainer policy never reads the committed player action");
                Check(PetBattleRules.Submit(state, 1, round, right).RoundResolved, "offline round resolves through unchanged core rules");
                state = JsonSerializer.Deserialize<PetBattleState>(JsonSerializer.Serialize(state, Wire), Wire);
                Check(OfflineTrainerRules.TryRead(state, out var read, out int savedGrade, out var savedTopic)
                    && read.Id == trainer.Id && savedGrade == grade && savedTopic == topic, "trainer context survives existing battle serialization");
                localRounds++;
            }
            Check(state.RoundsResolved <= PetBattleRules.MaxRounds, "offline match terminates");
            var reward = PetBattleRules.ClaimVictory(state, 0);
            Check(reward.Claimed == (state.Winner == 0 && state.CorrectAnswers[0] > 0), "offline rewards require correct math and victory");
            Check(!PetBattleRules.ClaimVictory(state, 0).Claimed, "offline victory reward cannot be claimed twice");
            matches++;
        }
        Console.WriteLine("Offline trainers: " + matches + " complete 3-pet matches / " + localRounds + " local rounds across grades7–9 and all6topics.");
    }

    private static void OfflineJourney()
    {
        Check(OfflineJourneyRules.Stages.Count == 6 && OfflineJourneyRules.Stages.Select(s => s.Topic).Distinct().Count() == 6,
            "journey covers each of the six actual math topics exactly once");
        var catalog = ContentCatalog.CreateDefault(); var learning = new LearningService(catalog); int completed = 0, resolved = 0;
        foreach (string starter in new[] { "ember", "bolt", "astra" })
        for (int grade = 7; grade <= 9; grade++)
        for (int partySize = 1; partySize <= 3; partySize++)
        {
            var receipts = new List<string>();
            var owned = new CompanionCollection { Owned = new[] { starter, "ember", "bolt", "astra" }.Distinct().Take(partySize)
                .Select(id => new CompanionProgress { SpeciesId = id, Nickname = "Starter" }).ToList(), EquippedId = starter };
            var profile = new PlayerProfile { Grade = grade };
            for (int index = 0; index < 6; index++)
            {
                Check(OfflineJourneyRules.IsUnlocked(receipts, grade, index), "next sequential stage is unlocked");
                if (index < 5) Check(!OfflineJourneyRules.IsUnlocked(receipts, grade, index + 1), "future stage stays locked");
                PetBattleState winning = null;
                for (int seed = 0; seed < 32 && winning == null; seed++)
                {
                    var state = OfflineJourneyRules.Create(owned, index, grade, receipts, Guid.NewGuid().ToString("N"), seed);
                    Check(state != null && state.Teams.All(t => t.Pets.Length == partySize), "every challenge matches the actual owned party size");
                    Check(!OfflineJourneyRules.EvaluateCompletion(state, receipts).Eligible, "unfinished battle cannot clear a challenge");
                    while (!state.Complete)
                    {
                        int round = state.Round; var left = PetBattleRules.ChooseAi(state, 0);
                        if (PetBattleRules.RequiresAnswer(left.Kind))
                        {
                            var stage = OfflineJourneyRules.Find(index); var question = learning.BeginQuestion(profile, stage.Topic, DateTime.UtcNow, true);
                            Check(question != null && question.Grade == grade && question.Subject == stage.Topic, "journey uses the selected grade and stage topic");
                            var answer = learning.SubmitAnswer(profile, question.Id, question.CorrectOption, DateTime.UtcNow);
                            Check(answer.Accepted && answer.Correct, "real local math answer accepted"); left.Correct = answer.Correct; left.Topic = (int)question.Subject;
                        }
                        Check(PetBattleRules.Submit(state, 0, round, left).Accepted, "journey player submits one legal turn");
                        var right = OfflineJourneyRules.Choose(state);
                        Check(right != null && PetBattleRules.Submit(state, 1, round, right).RoundResolved, "journey trainer resolves the real local turn");
                        state = JsonSerializer.Deserialize<PetBattleState>(JsonSerializer.Serialize(state, Wire), Wire); resolved++;
                        Check(OfflineJourneyRules.TryRead(state, out var restoredStage, out int restoredGrade) && restoredStage.Index == index && restoredGrade == grade,
                            "journey context survives existing battle JSON storage");
                    }
                    if (state.Winner == 0 && state.CorrectAnswers[0] >= 2) winning = state;
                    else Check(!OfflineJourneyRules.EvaluateCompletion(state, receipts).Eligible, "loss or insufficient math never clears a stage");
                }
                Check(winning != null, "an unupgraded " + starter + " party of " + partySize + " can complete stage " + index + " with legal math-driven play");
                var clear = OfflineJourneyRules.EvaluateCompletion(winning, receipts);
                Check(clear.Eligible && clear.XP == 25 && clear.Coins == 40 && clear.PetXP == 15 && clear.Grade == grade && clear.Stage.Index == index,
                    "first qualifying clear returns the exact bounded bonus");
                receipts.Add(clear.Receipt);
                Check(OfflineJourneyRules.Progress(receipts, grade) == index + 1, "one clear advances exactly one stage");
                var repeated = OfflineJourneyRules.EvaluateCompletion(winning, receipts);
                Check(!repeated.Eligible && repeated.AlreadyCleared && repeated.XP == 0 && repeated.Coins == 0 && repeated.PetXP == 0, "duplicate clear never repeats the bonus");
                completed++;
            }
            Check(OfflineJourneyRules.Progress(receipts, grade == 9 ? 7 : grade + 1) == 0, "grade progress is independent");
            Check(OfflineJourneyRules.Progress(receipts.Concat(receipts), grade) == 6, "duplicated receipts cannot increase progress beyond six");
        }
        var own = new CompanionCollection { Owned = new List<CompanionProgress> { new CompanionProgress { SpeciesId = "ember" } } };
        Check(OfflineJourneyRules.Create(own, 1, 7, new List<string>(), new string('a', 32), 1) == null, "locked stage cannot be created directly");
        Check(OfflineJourneyRules.Create(own, 0, 7, new List<string>(), "bad-nonce", 1) == null, "noncanonical journey nonce rejected");
        var tampered = OfflineJourneyRules.Create(own, 0, 7, new List<string>(), new string('a', 32), 1);
        tampered.Id = tampered.Id.Replace(":tobi:7:0:", ":klara:7:0:");
        Check(!OfflineJourneyRules.TryRead(tampered, out _, out _) && !OfflineJourneyRules.EvaluateCompletion(tampered, new List<string>()).Eligible, "wrong trainer context cannot clear the stage");
        Console.WriteLine("Offline journey: " + completed + " sequential first clears across3starterpets×grades7–9×parties1–3, " + resolved + " real local rounds; first-clear receipts deduplicated.");
    }

    private static void OpeningPrologue()
    {
        int shieldedHP = 0;
        int unsafeHP = 0;
        foreach (var opening in new[] { PetBattleActionKind.Guard, PetBattleActionKind.QuickStrike })
        for (int option = 0; option < 4; option++)
        {
            var scene = new AcademyPrologue();
            var state = scene.Battle;
            Check(AcademyPrologue.IsBattle(state.Id) && PetBattleRules.IsValidState(state), "prologue starts with a valid isolated battle");
            Check(!scene.Answer(option) && !scene.Retreat() && !scene.Choose(PetBattleActionKind.Heal) && scene.OpeningTactic == null,
                "prologue rejects skipping phases and unrelated moves");
            Check(scene.Choose(opening) && state.Round == 2 && !scene.Choose(opening), "the opening move affects exactly one combat round");
            Check(scene.OpeningTactic == opening, "opening tactic is retained for the instructional follow-up");
            if (opening == PetBattleActionKind.Guard) shieldedHP = state.Teams[0].Fighter.HP;
            else unsafeHP = state.Teams[0].Fighter.HP;
            int enemyHP = state.Teams[1].Fighter.HP;
            Check(!scene.Answer(-1) && !scene.Answer(4) && scene.Answer(option) && state.Round == 3,
                "both correct and incorrect compass answers continue the story");
            bool correct = option == scene.CompassQuestion.CorrectOption;
            Check(scene.AnswerIndex == option && (state.Teams[1].Fighter.HP < enemyHP) == correct,
                "correct arithmetic activates Iskra's attack and an incorrect answer preserves the explanation");
            Check(!scene.Answer(option) && scene.Retreat() && !scene.Retreat(), "the final surge is applied exactly once");
            Check(PetBattleRules.IsValidState(state) && state.Complete && state.Winner == 1 && state.Teams[0].Fighter.KnockedOut,
                "the narrative loss is independent of the player's accuracy");
            Check(!PetBattleRules.ClaimVictory(state, 0).Claimed && !PetBattleRules.ClaimVictory(state, 1).Claimed,
                "the replayable introduction awards no battle progress or currency");
        }
        Check(shieldedHP > unsafeHP, "guard meaningfully mitigates the boss's first strike");
        Check(new AcademyPrologue().Battle.Id != new AcademyPrologue().Battle.Id, "replays start with a fresh presentation id");
    }

    private static void AcademyStory()
    {
        var chapters = AcademyStoryRules.Chapters;
        var catalog = ContentCatalog.CreateDefault();
        var gradeProfile = new PlayerProfile { Grade = 8 };
        var records = gradeProfile.Progress.Mastery;
        records.Add(new MasteryRecord { Grade = 7, Subject = Subject.Mathematics, TotalAnswers = 20 });
        records.Add(new MasteryRecord { Grade = 8, Subject = Subject.Languages, TotalAnswers = 1 });
        Check(AcademyStoryRules.ChooseTopic(chapters[0], gradeProfile, catalog) == chapters[0].FallbackTopic,
            "one answer or another grade cannot set the story topic");
        records.Add(new MasteryRecord { Grade = 8, Subject = Subject.Languages, TotalAnswers = 5, CorrectAnswers = 1 });
        records.Add(new MasteryRecord { Grade = 8, Subject = Subject.Science, TotalAnswers = 5, CorrectAnswers = 4 });
        Check(AcademyStoryRules.ChooseTopic(chapters[0], gradeProfile, catalog) == Subject.Languages,
            "the weakest available grade-eight math topic drives story questions");
        Check(AcademyStoryRules.ChooseTopic(chapters[0], gradeProfile, new ContentCatalog()) == null,
            "an empty grade cannot leak another grade's questions into a story fight");
        Check(!AcademyStoryRules.IsUnlocked(chapters[2], new[] { chapters[1].Receipt }),
            "a later receipt cannot unlock the final fight without the first chapter");
        var firstActReceipts = new[] { "academy-story:v1:fountain", "academy-story:v1:dome", "academy-story:v1:threshold" };
        Check(AcademyStoryRules.NextChapter(firstActReceipts) == chapters[3]
            && AcademyStoryRules.IsUnlocked(chapters[3], firstActReceipts)
            && !AcademyStoryRules.IsUnlocked(chapters[4], firstActReceipts),
            "existing three-chapter saves continue immediately into the tidal conduit");
        Check(AcademyStoryRules.ChooseTopic(chapters[3], gradeProfile, catalog) == Subject.Science
            && AcademyStoryRules.ChooseTopic(chapters[4], gradeProfile, catalog) == Subject.History
            && AcademyStoryRules.ChooseTopic(chapters[5], gradeProfile, catalog) == Subject.Languages,
            "adapts when weakness fits the boss while keeping geometry and probability thematic");

        string nonce = Guid.Empty.ToString("N");
        var unprepared = AcademyStoryRules.CreateBattle(chapters[0], null, 7, Subject.Mathematics, nonce, 0);
        Check(unprepared.Teams[0].Fighter.SpeciesId == "ember", "a new player can start with a borrowed Iskra");
        Round(unprepared, PetBattleActionKind.Strike, PetBattleActionKind.QuickStrike, false);
        Check(unprepared.CorrectAnswers[0] == 0 && unprepared.Teams[1].Fighter.HP == PetBattleRules.MaxHP,
            "an incorrect math answer fails to activate the attack");
        while (!unprepared.Complete)
            Round(unprepared, PetBattleActionKind.QuickStrike, PetBattleActionKind.Guard, false, false);
        Check(unprepared.Winner == 0 && !AcademyStoryRules.CanClear(unprepared, null),
            "winning with question-free moves alone does not advance the story");

        var roster = CompanionRules.Species;
        var learning = new LearningService(catalog);
        var now = new DateTime(2026, 11, 15, 12, 0, 0, DateTimeKind.Utc);
        int wins = 0;
        foreach (var lead in roster)
        for (int seed = 0; seed < 16; seed++)
        {
            var receipts = new List<string>();
            var profile = new PlayerProfile { Grade = 7 + seed % 3 };
            var party = new CompanionCollection();
            party.Owned.Add(new CompanionProgress { SpeciesId = lead.Id });
            foreach (var chapter in chapters)
            {
                Check(AcademyStoryRules.NextChapter(receipts) == chapter, "campaign follows chapter order");
                var topic = AcademyStoryRules.ChooseTopic(chapter, profile, catalog).Value;
                var battle = AcademyStoryRules.CreateBattle(chapter, party, profile.Grade, topic, nonce, seed);
                Check(AcademyStoryRules.TryRead(battle, out var chapterRead, out int gradeRead, out var topicRead)
                    && chapterRead == chapter && gradeRead == profile.Grade && topicRead == topic, "fight preserves chapter, grade and topic");
                if (chapter == chapters[2] || chapter.Mechanic != AcademyStoryMechanic.None)
                    Check(battle.Teams[0].Pets.Length == 2 && battle.Teams[1].Pets.Length == chapter.EnemySpecies.Length
                        && party.Owned.Count == 1, "bosses loan a second companion to a solo player without modifying the collection");
                Check(!AcademyStoryRules.CanClear(battle, receipts), "unplayed encounters cannot unlock the next chapter");
                while (!battle.Complete)
                {
                    var fighter = battle.Teams[0].Fighter;
                    var cue = AcademyStoryRules.RoundCue(battle);
                    var move = fighter.HP <= 52 && PetBattleRules.CanUse(battle, 0, PetBattleActionKind.Heal)
                        ? PetBattleActionKind.Heal
                        : chapter.Mechanic == AcademyStoryMechanic.Tide && cue.Threat ? PetBattleActionKind.Guard
                        : chapter.Mechanic == AcademyStoryMechanic.Mirrors && cue.Threat && PetBattleRules.CanUse(battle, 0, PetBattleActionKind.Focus)
                        ? PetBattleActionKind.Focus
                        : PetBattleRules.CanUse(battle, 0, PetBattleActionKind.Strike) ? PetBattleActionKind.Strike
                        : PetBattleRules.CanUse(battle, 0, PetBattleActionKind.Guard) ? PetBattleActionKind.Guard
                        : PetBattleActionKind.QuickStrike;
                    var question = learning.BeginQuestion(profile, topic, now, true);
                    Check(question != null && question.Grade == profile.Grade && question.Subject == topic,
                        "story selects a real question in the chosen grade, including when practising again");
                    bool correct = learning.SubmitAnswer(profile, question.Id, question.CorrectOption, now).Correct;
                    var action = Command(battle, 0, move, correct);
                    action.Topic = (int)topic;
                    var result = AcademyStoryRules.ResolveTurn(battle, action);
                    Check(result.Accepted && result.RoundResolved && PetBattleRules.IsValidState(battle),
                        "story resolves both commands through the shared rules and keeps the state valid");
                }
                Check(AcademyStoryRules.CanClear(battle, receipts), "solo " + lead.Id + ", seed " + seed
                    + " can clear " + chapter.Id + " through correct answers and basic tactics");
                receipts.Add(chapter.Receipt);
                Check(AcademyStoryRules.IsComplete(chapter, receipts) && AcademyStoryRules.CanClear(battle, receipts),
                    "a successful replay remains a completed chapter");
                wins++;
            }
            Check(AcademyStoryRules.NextChapter(receipts) == null, "all six chapter receipts finish story");
        }
        AcademyStoryMechanics(chapters, nonce);
        Console.WriteLine("Academy story: " + wins + " wins across grades, companions and deterministic opponents.");
    }

    private static void AcademyStoryMechanics(IReadOnlyList<AcademyStoryChapter> chapters, string nonce)
    {
        PetBattleState Setup(int chapterIndex, int round, int seed = 0)
        {
            var chapter = chapters[chapterIndex];
            var battle = AcademyStoryRules.CreateBattle(chapter, null, 7, chapter.FallbackTopic, nonce, seed);
            battle.Round = round;
            battle.RoundsResolved = round - 1;
            return battle;
        }

        void Resolve(PetBattleState battle, PetBattleActionKind move, bool correct = true)
        {
            var result = AcademyStoryRules.ResolveTurn(battle, Command(battle, 0, move, correct));
            Check(result.Accepted && result.RoundResolved, "accepted story round resolves both actions");
        }

        var low = Setup(3, 1);
        Check(AcademyStoryRules.RoundCue(low).Title == "Príliv 1/4", "low tide opens the one-quarter cycle");
        Resolve(low, PetBattleActionKind.Strike);
        int normalStrike = PetBattleRules.StrikePower * PetBattleRules.Effectiveness("ember", "kvapka") / 100;
        Check(low.Teams[1].Fighter.HP == PetBattleRules.MaxHP - normalStrike - 8 && AcademyStoryRules.RoundCue(low).Step == 1,
            "the low-tide strike gets its eight damage advantage and the gauge advances");
        var surge = Setup(3, 4);
        var guarded = Setup(3, 4);
        Check(AcademyStoryRules.RoundCue(surge).Threat && AcademyStoryRules.RoundCue(surge).Title == "Príliv 4/4",
            "nearby tidal danger is visible before choosing an action");
        Resolve(surge, PetBattleActionKind.Guard, false);
        Resolve(guarded, PetBattleActionKind.Guard);
        Check(AcademyStoryRules.ResolvedCue(surge).Burst && !AcademyStoryRules.ResolvedCue(guarded).Burst
            && guarded.Teams[0].Fighter.HP - surge.Teams[0].Fighter.HP == 9 + PetBattleRules.GuardShield,
            "wrong guard leaves the surge intact and a correct guard removes the extra surge plus normal shielding");

        var mirrored = Setup(4, 1);
        Check(AcademyStoryRules.RoundCue(mirrored).Threat, "Cartesian reflection is telegraphed");
        Resolve(mirrored, PetBattleActionKind.QuickStrike);
        Check(AcademyStoryRules.ResolvedCue(mirrored).Deflected
            && mirrored.Teams[1].Fighter.HP == 100 - PetBattleRules.QuickStrikePower * 40 / 100,
            "mirror actually transmits two fifths of the attack");
        var focused = Setup(4, 1);
        Resolve(focused, PetBattleActionKind.Focus);
        Resolve(focused, PetBattleActionKind.Strike);
        Check(!AcademyStoryRules.ResolvedCue(focused).Deflected && focused.Teams[1].Fighter.HP < 70
            && focused.Log.Contains("Sústredený výpad prelomil zrkadlový odraz."),
            "one correct focus powers a strike through the perpendicular reflection");
        var open = Setup(4, 3);
        Check(!AcademyStoryRules.RoundCue(open).Threat, "third mirror phase announces an opening");
        Resolve(open, PetBattleActionKind.Strike);
        Check(!AcademyStoryRules.ResolvedCue(open).Deflected && open.Teams[1].Fighter.HP == 100
            - (PetBattleRules.StrikePower * PetBattleRules.Effectiveness("ember", "geora") / 100 + 8),
            "opening really adds eight damage to a regular strike");

        int lowSignals = 0, highSignals = 0, triggeringSeed = -1;
        for (int seed = 0; seed < 256; seed++)
        {
            var quiet = Setup(5, 2, seed);
            var danger = Setup(5, 4, seed);
            Check(AcademyStoryRules.RoundCue(quiet).Title == "Riziko výboja 1/4"
                && AcademyStoryRules.RoundCue(danger).Title == "Riziko výboja 3/4"
                && !AcademyStoryRules.RoundCue(danger).Burst, "forecast communicates likelihood without revealing the seeded outcome");
            Resolve(quiet, PetBattleActionKind.QuickStrike);
            Resolve(danger, PetBattleActionKind.QuickStrike);
            if (AcademyStoryRules.ResolvedCue(quiet).Burst) lowSignals++;
            if (AcademyStoryRules.ResolvedCue(danger).Burst) { highSignals++; triggeringSeed = seed; }
        }
        Check(lowSignals >= 38 && lowSignals <= 90 && highSignals >= 166 && highSignals <= 218,
            "seeded forecast outcomes match the one-quarter and three-quarter displays across many sessions");
        var triggered = Setup(5, 4, triggeringSeed);
        var prevented = Setup(5, 4, triggeringSeed);
        Resolve(triggered, PetBattleActionKind.Focus, false);
        Resolve(prevented, PetBattleActionKind.Focus);
        Check(AcademyStoryRules.ResolvedCue(triggered).Burst && !AcademyStoryRules.ResolvedCue(prevented).Burst
            && prevented.Teams[0].Fighter.HP - triggered.Teams[0].Fighter.HP == 11,
            "correct focus cancels the very same seeded burst and a wrong answer does not");

        var rejected = Setup(5, 1);
        var stale = Command(rejected, 0, PetBattleActionKind.Strike);
        Resolve(rejected, PetBattleActionKind.Strike);
        Check(!AcademyStoryRules.ResolveTurn(rejected, stale).Accepted && rejected.Round == 2
            && rejected.PendingActions.All(command => command == null), "stale selection cannot advance a new round or leave a half-committed move");
    }

    public static void Main(string[] args)
    {
        if (args.Length == 1 && args[0] == "--prologue")
        {
            OpeningPrologue();
            Console.WriteLine("Academy prologue: " + assertions + " assertions passed.");
            return;
        }
        if (args.Length == 1 && args[0] == "--story")
        {
            AcademyStory();
            Console.WriteLine("Academy story: " + assertions + " assertions passed.");
            return;
        }
        CollectionAndMoves(); AttacksAndResources(); ReplaySwitchAndKnockout(); LoadoutsSerializationAndAi(); OfflineTrainers(); OfflineJourney(); OpeningPrologue(); AcademyStory();
        Console.WriteLine("Pet battle harness: " + assertions + " assertions passed.");
        if (args.Length == 2 && args[0] == "--export") Export(args[1]);
        if (args.Length == 2 && args[0] == "--fixtures") ExportFixtures(args[1]);
    }
}
