#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Lumen.Core;
using Lumen.Runtime;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Lumen.Editor
{
    /// <summary>Runs real offline rules, learning submissions, JsonUtility persistence and production trainer UI.</summary>
    public static class OfflineTrainerValidation
    {
        private static int checks, battles, rounds, layouts;
        [MenuItem("Numerion/Validate Offline Trainers")]
        public static void Run()
        {
            checks = battles = rounds = layouts = 0;
            CheckDefinitions(); CheckPolicies(); CheckBattles(); CheckLayouts();
            Debug.Log("NUMERION_OFFLINE_TRAINERS_PASSED: " + checks + " checks / " + battles + " complete local battles / " + rounds
                + " real resolved rounds / " + layouts + " production UI layouts; 3 trainers, grades7–9, all6topics, party sizes1–3, legal distinct AI, no committed-move peeking, save/resume context, old saves, 44CSS controls and reward dedup. No server or network transport used; GPU/browser/device evidence is separate.");
        }

        private static CompanionCollection Party(int count) => new CompanionCollection {
            Owned = new[] { "ember", "bolt", "astra" }.Take(count).Select(id => new CompanionProgress { SpeciesId = id, Nickname = "Test " + id }).ToList(), EquippedId = "ember"
        };

        private static void CheckDefinitions()
        {
            Require(OfflineTrainerRules.Trainers.Count == 3 && OfflineTrainerRules.Trainers.Select(t => t.Id).Distinct().Count() == 3, "Three unique existing campus trainers.");
            Require(OfflineTrainerRules.Create(Party(1), "missing", 7, Subject.Mathematics, "invalid", 0) == null, "Unknown trainer rejected.");
            Require(OfflineTrainerRules.Create(Party(1), "tobi", 6, Subject.Mathematics, "invalid", 0) == null, "Out-of-range grade rejected.");
            Require(OfflineTrainerRules.Create(Party(1), "tobi", 7, (Subject)6, "invalid", 0) == null, "Out-of-range topic rejected.");
            Require(OfflineTrainerRules.Create(Party(1), "tobi", 7, Subject.Mathematics, "bad:nonce", 0) == null, "ID delimiter injection rejected.");
            Require(OfflineTrainerRules.Create(new CompanionCollection(), "tobi", 7, Subject.Mathematics, "empty", 0) == null, "Cannot battle without an owned pet.");
            var old = PetBattleRules.CreatePractice(Party(1), "practice-legacy", 1);
            Require(!OfflineTrainerRules.TryRead(old, out _, out _, out _) && PetBattleRules.ChooseAi(old, 1) != null, "Old practice saves retain their original fallback AI.");
            foreach (var trainer in OfflineTrainerRules.Trainers)
            {
                var state = OfflineTrainerRules.Create(Party(3), trainer.Id, 8, trainer.Topic, "reward-validation", 0);
                PetBattleRules.Forfeit(state, 1, state.Round);
                Require(!PetBattleRules.ClaimVictory(state, 0).Claimed, "No reward without a mathematical contribution: " + trainer.Id);
                state.CorrectAnswers[0] = 1;
                var reward = PetBattleRules.ClaimVictory(state, 0);
                Require(reward.Claimed && reward.XP == 60 && reward.Coins == 100 && reward.PetXP == 40, "Existing capped victory reward retained.");
                Require(!PetBattleRules.ClaimVictory(state, 0).Claimed, "Victory receipt remains single-use.");
            }
        }

        private static void CheckPolicies()
        {
            var tobi = OfflineTrainerRules.Create(Party(3), "tobi", 7, Subject.Mathematics, "policy", 9); tobi.Round = 2;
            Require(OfflineTrainerRules.Choose(tobi).Kind == PetBattleActionKind.Guard, "Tobi uses his deliberate defensive cadence.");
            var klara = OfflineTrainerRules.Create(Party(3), "klara", 7, Subject.Nature, "policy", 9);
            Require(OfflineTrainerRules.Choose(klara).Kind == PetBattleActionKind.Focus, "Klára prepares a focused opening.");
            var ema = OfflineTrainerRules.Create(Party(3), "ema", 7, Subject.History, "policy", 9); ema.Round = 3;
            var move = OfflineTrainerRules.Choose(ema);
            Require(move.Kind == PetBattleActionKind.Switch && move.TargetSlot == 1, "Ema switches to an actual type advantage.");
            Require(tobi.Teams[1].Pets.All(p => p.HP == 100 && p.AttackBonus == 0), "Trainer style never inflates base damage/HP.");
        }

        private static void CheckBattles()
        {
            var catalog = ContentCatalog.CreateDefault(); var service = new LearningService(catalog);
            foreach (var trainer in OfflineTrainerRules.Trainers)
            for (int grade = 7; grade <= 9; grade++)
            foreach (Subject topic in Enum.GetValues(typeof(Subject)))
            for (int count = 1; count <= 3; count++)
            {
                int seed = grade * 31 + (int)topic * 7 + count;
                var state = OfflineTrainerRules.Create(Party(count), trainer.Id, grade, topic, "simulation-" + battles, seed);
                var profile = new PlayerProfile { Grade = grade }; ProfileRules.Normalize(profile);
                Require(PetBattleRules.IsValidState(state) && state.IsPractice, "A real normalized practice state is created.");
                Require(state.Teams[0].Pets.Length == count && state.Teams[1].Pets.Length == count, "Trainer party matches the actual player party.");
                Require(state.Teams[0].Pets[0].Nickname == "Test ember", "Player pet nickname is retained.");
                while (!state.Complete)
                {
                    int round = state.Round;
                    var aiBefore = OfflineTrainerRules.Choose(state);
                    Require(aiBefore != null && PetBattleRules.CanUse(state, 1, aiBefore.Kind, aiBefore.TargetSlot), "Trainer produces a legal move.");
                    var player = PetBattleRules.ChooseAi(state, 0);
                    if (PetBattleRules.RequiresAnswer(player.Kind))
                    {
                        var question = service.BeginQuestion(profile, topic, DateTime.UtcNow, true);
                        Require(question != null && question.Grade == grade && question.Subject == topic, "Battle uses selected grade and topic.");
                        int answer = round % 4 == 0 ? (question.CorrectOption + 1) % 4 : question.CorrectOption;
                        var result = service.SubmitAnswer(profile, question.Id, answer, DateTime.UtcNow);
                        Require(result.Accepted, "A real math answer is authoritatively accepted locally.");
                        player.Correct = result.Correct; player.Topic = (int)question.Subject;
                    }
                    Require(PetBattleRules.Submit(state, 0, round, player).Accepted, "Player command accepted.");
                    var aiAfter = OfflineTrainerRules.Choose(state);
                    Require(aiAfter != null && aiAfter.Kind == aiBefore.Kind && aiAfter.TargetSlot == aiBefore.TargetSlot && aiAfter.Correct == aiBefore.Correct,
                        "Trainer cannot peek at or counter the player's committed action.");
                    Require(PetBattleRules.Submit(state, 1, round, aiAfter).RoundResolved, "Trainer resolves the real local round.");
                    Require(!PetBattleRules.Submit(state, 0, round, player).Accepted, "Stale/duplicate move cannot resolve twice.");
                    rounds++;
                    var restored = SaveNormalization.NormalizeSaveJson(SaveNormalization.ToJson(new GameSave { Profile = profile, PracticeBattle = state }));
                    state = restored.PracticeBattle;
                    Require(OfflineTrainerRules.TryRead(state, out var resumed, out int resumedGrade, out var resumedTopic)
                        && resumed.Id == trainer.Id && resumedGrade == grade && resumedTopic == topic && state.RoundsResolved == round,
                        "Existing JsonUtility save roundtrip retains trainer, grade, topic and exact progress.");
                }
                Require(state.RoundsResolved <= PetBattleRules.MaxRounds, "Every legal simulation terminates.");
                var claim = PetBattleRules.ClaimVictory(state, 0);
                Require(claim.Claimed == (state.Winner == 0 && state.CorrectAnswers[0] > 0), "Only a mathematically participating winner earns the battle reward.");
                Require(!PetBattleRules.ClaimVictory(state, 0).Claimed, "Reward cannot be claimed twice after a full fight.");
                battles++;
            }
        }

        private static void CheckLayouts()
        {
            // Reuse the UI test harness; all screens and callbacks exercised here are production code.
            var type = typeof(SimpleUiValidation).GetNestedType("Fixture", BindingFlags.NonPublic);
            var fixture = Activator.CreateInstance(type, true);
            try
            {
                var hud = (LumenHud)type.GetField("Hud").GetValue(fixture);
                var save = (GameSave)type.GetField("Save").GetValue(fixture);
                save.Companions = Party(3);
                foreach (var view in new[] { new Vector2(1280, 720), new Vector2(320, 520), new Vector2(390, 796), new Vector2(844, 342) })
                foreach (float scale in new[] { .85f, 1f, 1.2f })
                {
                    type.GetMethod("Viewport").Invoke(fixture, new object[] { view, scale, view.x < 1000 });
                    type.GetMethod("Clear").Invoke(fixture, null); hud.ShowArena(); Layout();
                    Require(hud.FeaturePanel == "ARENA" && Body().GetComponentsInChildren<Button>().Count(b => OfflineTrainerRules.Trainers.Any(t => Caption(b).StartsWith(t.Name + " · ", StringComparison.Ordinal))) == 3,
                        "All three offline trainers are reachable from the concise arena.");
                    foreach (var trainer in OfflineTrainerRules.Trainers)
                    {
                        type.GetMethod("Clear").Invoke(fixture, null); hud.ShowOfflineTrainer(trainer.Id); Layout();
                        Require(Body().GetComponentsInChildren<Button>().Any(b => Caption(b) == "Vyzvať trénera"), "Trainer has a real start action.");
                        Invoke(Body().GetComponentsInChildren<Button>().Single(b => Caption(b) == "9. ročník")); Layout();
                        Require(save.Profile.Grade == 7 && save.PracticeBattle == null, "Previewing a grade never starts a battle or mutates the profile.");
                        Invoke(Body().GetComponentsInChildren<Button>().Single(b => Caption(b) == "Zmeniť učivo")); Layout();
                        Require(Body().GetComponentsInChildren<Button>().Count() == 7, "Topic page offers all six math topics and one back action.");
                        Invoke(Body().GetComponentsInChildren<Button>().Single(b => Caption(b) == CurriculumLabels.SubjectName(Subject.Science))); Layout();
                        Require(Body().GetComponentsInChildren<Text>().Any(t => t.text == CurriculumLabels.SubjectName(Subject.Science)), "Real topic callback returns to selected trainer setup.");
                    }
                    type.GetMethod("Clear").Invoke(fixture, null); hud.ShowBattlePartySetup(); Layout();
                    Require(save.Profile.Progress.Coins == 0 && save.Profile.Progress.XP == 0, "UI browsing never earns progression.");
                    void Layout()
                    {
                        type.GetMethod("Layout").Invoke(fixture, null); layouts++;
                        var body = Body(); var scroll = hud.GetComponentInChildren<ScrollRect>();
                        Require(scroll && scroll.viewport.rect.height * scale >= 44, "Trainer pages retain a usable scroll viewport.");
                        foreach (var button in body.GetComponentsInChildren<Button>())
                        {
                            var rect = button.GetComponent<RectTransform>(); var text = button.GetComponentInChildren<Text>();
                            Require(rect.rect.height * scale >= 43.5f && rect.rect.width * scale >= 43.5f, "44CSS action: " + Caption(button));
                            Require(text.preferredHeight <= text.rectTransform.rect.height + 1, "Caption fits: " + Caption(button));
                            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(body, rect);
                            Require(bounds.min.x >= body.rect.xMin - 1 && bounds.max.x <= body.rect.xMax + 1, "No horizontal button overflow.");
                        }
                    }
                    RectTransform Body() => (RectTransform)type.GetProperty("Body").GetValue(fixture);
                    void Invoke(Button button) => type.GetMethod("InvokeNavigation").Invoke(fixture, new object[] { button });
                }
            }
            finally { ((IDisposable)fixture).Dispose(); }
        }
        private static string Caption(Button button) => button.GetComponentInChildren<Text>().text;
        private static void Require(bool value, string message) { checks++; if (!value) throw new InvalidOperationException("Offline trainers: " + message); }
    }
}
#endif
