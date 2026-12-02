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
    /// <summary>Actual battle/save and production UI checks. This is layout/core evidence, not a GPU or device claim.</summary>
    public static class OfflineJourneyValidation
    {
        private static int checks, rounds, layouts;
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        [MenuItem("Numerion/Validate Offline Journey")]
        public static void Run()
        {
            checks = rounds = layouts = 0; var errors = new List<string>();
            Application.LogCallback capture = (message, stack, type) => { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors.Add(message); };
            Application.logMessageReceived += capture;
            try {
                CheckRulesAndSaves(); CheckLayouts();
                Require(errors.Count == 0, "No actual Unity exceptions: " + string.Join(" | ", errors));
                Debug.Log("NUMERION_OFFLINE_JOURNEY_PASSED: " + checks + " checks / " + rounds + " real core rounds / " + layouts
                    + " production journey layouts; all6topics/grades7–9/party1–3, strict trainer-topic-stage identity, existing JsonUtility saves/receipt progression, no quick-only or repeat bonus, locked/resume/replace/result routes, 44CSS actions and reachable scroll. Full solo/party victory viability is covered by the portable BattleHarness; browser/GPU/devices need separate evidence.");
            }
            finally { Application.logMessageReceived -= capture; }
        }

        private static CompanionCollection Party(int count) => new CompanionCollection { EquippedId = "ember", Owned = new[] { "ember", "bolt", "astra" }.Take(count)
            .Select(id => new CompanionProgress { SpeciesId = id, Nickname = "Test " + id }).ToList() };

        private static void CheckRulesAndSaves()
        {
            Require(OfflineJourneyRules.Stages.Count == 6 && OfflineJourneyRules.Stages.Select(s => s.Topic).Distinct().Count() == 6, "Six unique math topics.");
            var catalog = ContentCatalog.CreateDefault(); var learning = new LearningService(catalog);
            for (int grade = 7; grade <= 9; grade++)
            for (int count = 1; count <= 3; count++)
            {
                var receipts = new List<string>();
                foreach (var stage in OfflineJourneyRules.Stages)
                {
                    Require(OfflineJourneyRules.IsUnlocked(receipts, grade, stage.Index), "Sequential next stage is unlocked.");
                    if (stage.Index < 5) Require(!OfflineJourneyRules.IsUnlocked(receipts, grade, stage.Index + 1), "Later stage is locked.");
                    var state = OfflineJourneyRules.Create(Party(count), stage.Index, grade, receipts, Guid.NewGuid().ToString("N"), count + grade);
                    Require(state != null && state.Teams.All(t => t.Pets.Length == count && t.Pets.All(p => p.HP == 100 && p.AttackBonus == 0)), "Matching one-to-three pet parties need no paid gear or inflated stats.");
                    var profile = new PlayerProfile { Grade = grade };
                    for (int step = 0; step < 2; step++)
                    {
                        int round = state.Round; var question = learning.BeginQuestion(profile, stage.Topic, DateTime.UtcNow, true);
                        Require(question != null && question.Grade == grade && question.Subject == stage.Topic, "Real mathematics question matches stage and grade.");
                        var answer = learning.SubmitAnswer(profile, question.Id, question.CorrectOption, DateTime.UtcNow);
                        Require(answer.Accepted && answer.Correct, "Actual local math submission accepted.");
                        Require(PetBattleRules.Submit(state, 0, round, new PetBattleCommand { Kind = PetBattleActionKind.Guard, Correct = answer.Correct,
                            Topic = (int)question.Subject, ActionId = PetBattleRules.ActionId(state, 0) }).Accepted, "Legal player command accepted.");
                        var ai = OfflineJourneyRules.Choose(state);
                        Require(ai != null && ai.Topic == -1 && PetBattleRules.Submit(state, 1, round, ai).RoundResolved, "Guided AI resolves a legal round without topic damage bonus.");
                        rounds++;
                        var saved = SaveNormalization.NormalizeSaveJson(SaveNormalization.ToJson(new GameSave { Profile = profile, Companions = Party(count), PracticeBattle = state, Purchases = receipts }));
                        state = saved.PracticeBattle;
                        Require(OfflineJourneyRules.TryRead(state, out var restoredStage, out int restoredGrade) && restoredStage.Index == stage.Index && restoredGrade == grade
                            && state.RoundsResolved == round && state.CorrectAnswers[0] == step + 1, "Existing JsonUtility battle storage resumes exact stage/grade/math/round progress.");
                        Require(!OfflineJourneyRules.EvaluateCompletion(state, receipts).Eligible, "Two correct answers alone do not clear an unfinished battle.");
                    }
                    Require(PetBattleRules.Forfeit(state, 1, state.Round), "Create an actual valid completed-win state for reward-policy isolation.");
                    int correct = state.CorrectAnswers[0];
                    state.CorrectAnswers[0] = 0; Require(!OfflineJourneyRules.EvaluateCompletion(state, receipts).Eligible, "Quick-only victory cannot clear a stage.");
                    state.CorrectAnswers[0] = 1; Require(!OfflineJourneyRules.EvaluateCompletion(state, receipts).Eligible, "One answer is insufficient for a journey clear.");
                    state.CorrectAnswers[0] = correct;
                    string realId = state.Id;
                    state.Id = realId.Replace(":" + stage.TrainerId + ":", ":unknown:");
                    Require(!OfflineJourneyRules.EvaluateCompletion(state, receipts).Eligible, "Wrong trainer identity cannot clear a stage."); state.Id = realId;
                    string wrongTopic = ((int)stage.Topic + 1) % 6 + "";
                    state.Id = realId.Replace(":" + grade + ":" + (int)stage.Topic + ":", ":" + grade + ":" + wrongTopic + ":");
                    Require(!OfflineJourneyRules.EvaluateCompletion(state, receipts).Eligible, "Wrong topic cannot clear a stage."); state.Id = realId;
                    var clear = OfflineJourneyRules.EvaluateCompletion(state, receipts);
                    Require(clear.Eligible && clear.Grade == grade && clear.Stage.Index == stage.Index && clear.XP == 25 && clear.Coins == 40 && clear.PetXP == 15,
                        "Only the exact qualified challenge returns the small first-clear reward.");
                    receipts.Add(clear.Receipt);
                    var withReceipt = SaveNormalization.NormalizeSaveJson(SaveNormalization.ToJson(new GameSave { Profile = profile, PracticeBattle = state, Purchases = receipts }));
                    Require(OfflineJourneyRules.Progress(withReceipt.Purchases, grade) == stage.Index + 1, "Receipt progression survives the existing save format.");
                    var duplicate = OfflineJourneyRules.EvaluateCompletion(withReceipt.PracticeBattle, withReceipt.Purchases);
                    Require(duplicate.AlreadyCleared && !duplicate.Eligible && duplicate.XP == 0 && duplicate.Coins == 0 && duplicate.PetXP == 0, "Reload and repeat evaluation cannot repeat the bonus.");
                    Require(OfflineJourneyRules.Progress(receipts, grade == 9 ? 7 : grade + 1) == 0, "Other grades retain independent journeys.");
                }
            }
            var legacy = PetBattleRules.CreatePractice(Party(1), "practice-legacy", 1);
            Require(!OfflineJourneyRules.TryRead(legacy, out _, out _) && !OfflineJourneyRules.EvaluateCompletion(legacy, new List<string>()).Eligible, "Legacy practice has no journey rewards.");
            var free = OfflineTrainerRules.Create(Party(1), "tobi", 7, Subject.Mathematics, Guid.NewGuid().ToString("N"), 1);
            Require(!OfflineJourneyRules.TryRead(free, out _, out _) && OfflineJourneyRules.Choose(free) == null && OfflineTrainerRules.Choose(free).Topic >= 0,
                "Free-practice trainer tactics/accuracy/topic rules remain distinct and unchanged.");
            Require(OfflineJourneyRules.Progress(new[] { OfflineJourneyRules.Receipt(7, 4), "journey:v1:g7:s0-wrong" }, 7) == 0, "Out-of-order and lookalike receipts cannot skip prerequisites.");
            Require(OfflineJourneyRules.Create(Party(1), 0, 6, new List<string>(), new string('a', 32), 1) == null, "Invalid grade rejected.");
            Require(OfflineJourneyRules.Create(Party(1), 1, 7, new List<string>(), new string('a', 32), 1) == null, "Locked direct start rejected.");
        }

        private static void CheckLayouts()
        {
            var type = typeof(SimpleUiValidation).GetNestedType("Fixture", BindingFlags.NonPublic); var fixture = Activator.CreateInstance(type, true);
            try
            {
                var hud = (LumenHud)type.GetField("Hud").GetValue(fixture); var save = (GameSave)type.GetField("Save").GetValue(fixture); save.Companions = Party(1);
                foreach (var view in new[] { new Vector2(1280, 720), new Vector2(320, 520), new Vector2(390, 796), new Vector2(844, 342) })
                foreach (float scale in new[] { .85f, 1f, 1.2f })
                {
                    type.GetMethod("Viewport").Invoke(fixture, new object[] { view, scale, view.x < 1000 });
                    Clear(); save.Purchases.Clear(); save.PracticeBattle = null; hud.ShowArena(); Layout();
                    var entry = Buttons().Single(b => Caption(b) == "Cesta poznania · 0/6"); Invoke(entry); Layout();
                    Require(hud.FeaturePanel == "OFFLINE-JOURNEY" && Buttons().Any(b => Caption(b) == "Začať výzvu"), "Real arena entry opens one ready challenge without starting a battle.");
                    Invoke(Buttons().Single(b => Caption(b) == "Ďalšia výzva")); Layout();
                    Require(Body().GetComponentsInChildren<Text>().Any(t => t.text.StartsWith("Zamknuté · ", StringComparison.Ordinal)) && !Buttons().Any(b => Caption(b) == "Začať výzvu"), "Future stage shows a precise prerequisite instead of a start action.");
                    foreach (var stage in OfflineJourneyRules.Stages)
                    for (int grade = 7; grade <= 9; grade++)
                    {
                        save.Purchases = Enumerable.Range(0, stage.Index).Select(i => OfflineJourneyRules.Receipt(grade, i)).ToList();
                        Clear(); hud.ShowOfflineJourney(grade, stage.Index); Layout();
                        Require(Buttons().Count() <= 7 && Body().GetComponentsInChildren<Text>().Count(t => OfflineJourneyRules.Stages.Any(s => t.text == s.Title)) == 1,
                            "Only one challenge and at most seven concise controls appear.");
                        Require(Buttons().Any(b => Caption(b) == "Začať výzvu") && save.PracticeBattle == null, "All six themes/grades have explicit start; browsing never creates a battle.");
                    }
                    save.Purchases.Clear(); save.PracticeBattle = OfflineJourneyRules.Create(save.Companions, 0, 7, save.Purchases, Guid.NewGuid().ToString("N"), 1);
                    Clear(); hud.ShowOfflineJourney(7); Layout();
                    Require(Buttons().Any(b => Caption(b) == "Pokračovať · kolo 1"), "Saved active challenge has an explicit resume action.");
                    var retained = save.PracticeBattle;
                    Clear();
                    typeof(LumenHud).GetMethod("ConfirmJourneyStart", Private).Invoke(hud, new object[] { 7, 0 }); Layout();
                    Require(ReferenceEquals(save.PracticeBattle, retained) && Buttons().Any(b => Caption(b) == "Pokračovať v rozpracovanom")
                        && Buttons().Any(b => Caption(b) == "Ukončiť a začať výzvu"), "Replacing a live battle requires the existing concrete confirmation and keeps its state intact while viewing.");
                    retained.CorrectAnswers[0] = 2; retained.RoundsResolved = 2; retained.Round = 3; PetBattleRules.Forfeit(retained, 1, 3); save.Purchases.Add(OfflineJourneyRules.Receipt(7, 0));
                    Clear(); typeof(LumenHud).GetMethod("Open", Private).Invoke(hud, new object[] { "Výsledok", "" });
                    typeof(LumenHud).GetMethod("BuildJourneyResult", Private).Invoke(hud, new object[] { retained, OfflineJourneyRules.Find(0), 7 }); Layout();
                    Require(Buttons().Any(b => Caption(b) == "Zopakovať výzvu") && Buttons().Any(b => Caption(b) == "Prehľad cesty"), "Completed challenge offers an explicit replay and progress route.");
                    Invoke(Buttons().Single(b => Caption(b) == "Ďalšia výzva")); Layout();
                    Require(ReferenceEquals(save.PracticeBattle, retained) && retained.Complete && Buttons().Any(b => Caption(b) == "Začať výzvu"), "Next challenge opens its detail without forcing a new battle.");
                    Require(save.Profile.Progress.XP == 0 && save.Profile.Progress.Coins == 0, "Browsing production journey pages never awards learning progress.");
                    save.PracticeBattle = null; save.Purchases.Clear();

                    RectTransform Body() => (RectTransform)type.GetProperty("Body").GetValue(fixture);
                    Button[] Buttons() => Body().GetComponentsInChildren<Button>();
                    void Invoke(Button button) => type.GetMethod("InvokeNavigation").Invoke(fixture, new object[] { button });
                    void Clear() => type.GetMethod("Clear").Invoke(fixture, null);
                    void Layout()
                    {
                        type.GetMethod("Layout").Invoke(fixture, null); layouts++;
                        var body = Body(); var scroll = body.GetComponentInParent<ScrollRect>();
                        Require(scroll && scroll.viewport.rect.height * scale >= 44, "Journey has a useful independent scroll viewport.");
                        foreach (var button in Buttons())
                        {
                            var rect = button.GetComponent<RectTransform>(); var text = button.GetComponentInChildren<Text>();
                            Require(rect.rect.height * scale >= 43.5f && rect.rect.width * scale >= 43.5f, "44CSS target: " + Caption(button));
                            Require(text.preferredHeight <= text.rectTransform.rect.height + 1, "Caption fits: " + Caption(button));
                            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(body, rect);
                            Require(bounds.min.x >= body.rect.xMin - 1 && bounds.max.x <= body.rect.xMax + 1, "No horizontal overflow.");
                            float hidden = Mathf.Max(0, body.rect.height - scroll.viewport.rect.height);
                            float desired = Mathf.Clamp(body.rect.yMax - bounds.center.y - scroll.viewport.rect.height * .5f, 0, hidden);
                            scroll.verticalNormalizedPosition = hidden > .001f ? 1 - desired / hidden : 1; Canvas.ForceUpdateCanvases();
                            var visible = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport, rect);
                            Require(visible.min.y >= scroll.viewport.rect.yMin - 1 && visible.max.y <= scroll.viewport.rect.yMax + 1, "Actual scroll reaches the whole action.");
                        }
                    }
                }
            }
            finally { ((IDisposable)fixture).Dispose(); }
        }
        private static string Caption(Button button) => button.GetComponentInChildren<Text>().text;
        private static void Require(bool value, string message) { checks++; if (!value) throw new InvalidOperationException("Offline journey: " + message); }
    }
}
#endif
