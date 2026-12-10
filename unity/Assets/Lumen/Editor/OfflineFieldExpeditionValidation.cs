#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Lumen.Core;
using Lumen.Runtime;
using Lumen.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Lumen.Editor
{
    /// <summary>Real field-node identity, controller movement, location guards, JsonUtility and production UI.
    /// Never clicks a reward or writes the user's profile; isolated progress adapters are production methods.</summary>
    public static class OfflineFieldExpeditionValidation
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private static int checks, moves, screens;
        [MenuItem("Numerion/Validate Offline Field Expeditions")]
        public static void Run()
        {
            checks = moves = screens = 0; WorldLayout world = null; var errors = new List<string>();
            Application.LogCallback capture = (message, stack, type) => { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors.Add(message); };
            Application.logMessageReceived += capture;
            try {
                world = AcademyWorld.Build(true); Physics.SyncTransforms(); CheckPhysicalProgress(world); CheckLayouts(world);
                Require(errors.Count == 0, "No actual Unity field exceptions: " + string.Join(" | ", errors));
                Debug.Log("NUMERION_OFFLINE_FIELD_EXPEDITIONS_PASSED: " + checks + " checks / " + moves + " actual CharacterController movement steps / " + screens
                    + " production UI layouts; twelve physical nodes with route clues, all six regions × grades 7–9, ordered inspections, mastery records that survive JsonUtility save/load, hints and worked solutions, 44 CSS pixel targets and reachable scroll.");
            }
            finally { Application.logMessageReceived -= capture; if (world?.Root) Object.DestroyImmediate(world.Root); }
        }

        private static void CheckPhysicalProgress(WorldLayout world)
        {
            var fixtureType = typeof(SimpleUiValidation).GetNestedType("Fixture", BindingFlags.NonPublic); var fixture = Activator.CreateInstance(fixtureType, true);
            try
            {
                var game = (LumenGame)fixtureType.GetField("Game").GetValue(fixture); var save = (GameSave)fixtureType.GetField("Save").GetValue(fixture);
                var root = (GameObject)fixtureType.GetField("Root").GetValue(fixture); Set(game, "world", world);
                var actor = new GameObject("Actual isolated field player controller"); actor.transform.SetParent(root.transform, false);
                var controller = actor.AddComponent<CharacterController>(); controller.height = 1.72f; controller.radius = .29f; controller.center = new Vector3(0, .88f, 0);
                controller.skinWidth = .025f; controller.stepOffset = .24f; controller.minMoveDistance = 0; Set(game, "offline", actor);
                foreach (var mission in OfflineFieldExpeditionRules.Missions)
                for (int grade = 7; grade <= 9; grade++)
                {
                    save.Profile.Grade = grade; save.Purchases.Clear();
                    var a = world.Stations.Single(s => s && s.Id == mission.Points[0].StationId);
                    var b = world.Stations.Single(s => s && s.Id == mission.Points[1].StationId);
                    Require(a.Mode == "expedition" && b.Mode == "expedition" && a.InteractionRadius == OfflineFieldExpeditionRules.InteractionRadius
                        && b.InteractionRadius == OfflineFieldExpeditionRules.InteractionRadius, "Real mission nodes share the canonical interaction contract.");
                    foreach (var point in mission.Points)
                    {
                        var station = point.Step == 0 ? a : b; var expected = game.FieldMissionCenter(mission.Island) + new Vector3(point.LocalX, 0, point.LocalZ);
                        Require(Vector3.Distance(station.transform.position, expected) < .001f, "Actual physical node matches the canonical mathematical exhibit location.");
                    }
                    Teleport(Vector3.zero); Property(game, "Target", a);
                    Require(!Record(0, a), "A menu-selected remote target cannot record a physical island inspection from the hub.");
                    Teleport(Ground(a.transform.position)); Property(game, "Target", b);
                    Require(!Record(0, a), "Standing at A with a different selected station cannot inspect it.");
                    Property(game, "Target", a); var groundA = actor.transform.position;
                    Teleport(groundA + Vector3.up * 3); Require(!Record(0, a), "Flying above the model is not a valid interaction.");
                    Teleport(groundA + Vector3.right * 2); Require(!Record(0, a), "Outside the interaction hitbox is rejected.");
                    Teleport(Ground(b.transform.position)); Property(game, "Target", b); Require(!Record(1, b), "Walking directly to B cannot skip the first observation.");
                    Teleport(groundA); Property(game, "Target", a); Require(Record(0, a), "Actual A position and selected node record the first observation.");
                    Require(!Record(0, a), "Repeated E/touch inspection cannot duplicate a receipt.");
                    if (mission.Island == 2) Walk(AcademyWorld.ExpeditionCenters[2] + new Vector3(0, 0, -1.9f));
                    if (mission.AcademySection >= 0) {
                        Walk(game.FieldMissionCenter(mission.Island) + new Vector3(mission.Points[0].LocalX, 0, 6));
                        Walk(game.FieldMissionCenter(mission.Island) + new Vector3(mission.Points[1].LocalX, 0, 6));
                    }
                    Walk(b.transform.position); Property(game, "Target", b);
                    Require(Vector2.Distance(new Vector2(actor.transform.position.x, actor.transform.position.z), new Vector2(b.transform.position.x, b.transform.position.z)) < .22f,
                        "Actual controller reaches B along a clear physical route.");
                    Require(Record(1, b) && OfflineFieldExpeditionRules.Steps(save.Purchases, grade, mission.Island) == 2, "Walking to and interacting with the second node records only two observations, no math/reward.");
                    var question = OfflineFieldExpeditionRules.Question(grade, mission.Island); int count = save.Purchases.Count;
                    Require(!Answer(question, (question.CorrectOption + 1) % 4, b) && save.Purchases.Count == count, "Wrong mathematical answer cannot solve the field mission.");
                    var wrongGrade = OfflineFieldExpeditionRules.Question(grade == 9 ? 7 : grade + 1, mission.Island);
                    Require(!Answer(wrongGrade, wrongGrade.CorrectOption, b), "Stale question from another grade cannot solve the mission.");
                    Teleport(groundA); Property(game, "Target", a);
                    Require(!Answer(question, question.CorrectOption, b), "A correct answer away from B cannot complete the route.");
                    Teleport(Ground(b.transform.position)); Property(game, "Target", b);
                    Require(Answer(question, question.CorrectOption, b) && OfflineFieldExpeditionRules.CanClaim(save.Purchases, grade, mission.Island), "Actual B interaction plus correct field question unlocks the one-time claim.");
                    Require(!Answer(question, question.CorrectOption, b), "Duplicate correct answer has no further effect.");
                    var restored = SaveNormalization.NormalizeSaveJson(SaveNormalization.ToJson(save));
                    Require(OfflineFieldExpeditionRules.Steps(restored.Purchases, grade, mission.Island) == 3 && OfflineFieldExpeditionRules.CanClaim(restored.Purchases, grade, mission.Island), "Existing JsonUtility save resumes all three physical/math steps.");
                    save.Purchases.Add(OfflineFieldExpeditionRules.RewardKey(grade, mission.Island));
                    restored = SaveNormalization.NormalizeSaveJson(SaveNormalization.ToJson(save));
                    Require(!OfflineFieldExpeditionRules.CanClaim(restored.Purchases, grade, mission.Island) && OfflineFieldExpeditionRules.Claimed(restored.Purchases, grade, mission.Island), "Reload cannot reopen the first-clear reward.");
                    Require(!ExpeditionFieldGuide.OpenedTextbook(save.Purchases, grade, mission.Island) && !ExpeditionFieldGuide.PassedTest(save.Profile, mission.Island), "Field observations never invent a completed textbook/test objective.");
                    Require(save.Profile.Progress.XP == 0 && save.Profile.Progress.Coins == 0, "Guard and persistence checks never write rewards.");

                    bool Record(int step, InteractiveStation station) => (bool)Call(game, "RecordFieldObservationProgress", mission.Island, step, station, Vector3.Distance(actor.transform.position, station.transform.position));
                    bool Answer(Question q, int option, InteractiveStation station) => (bool)Call(game, "RecordFieldAnswerProgress", mission.Island, q, option, station, Vector3.Distance(actor.transform.position, station.transform.position));
                    void Teleport(Vector3 position) { controller.enabled = false; actor.transform.position = position; controller.enabled = true; Physics.SyncTransforms(); }
                    void Walk(Vector3 destination)
                    {
                        Vector3 target = Ground(destination); int ticks = 0;
                        while (Vector2.Distance(new Vector2(actor.transform.position.x, actor.transform.position.z), new Vector2(target.x, target.z)) > .08f && ticks++ < 220)
                        {
                            Vector3 offset = target - actor.transform.position; offset.y = 0; var before = actor.transform.position;
                            controller.Move(Vector3.ClampMagnitude(offset, .07f) + Vector3.down * .03f); Physics.SyncTransforms(); moves++;
                            Require((actor.transform.position - before).magnitude <= .105f, "Actual field movement remains a bounded controller step.");
                        }
                        Require(ticks < 220, "Inspection route is not blocked by invisible or visible solid props.");
                    }
                }
            }
            finally { ((IDisposable)fixture).Dispose(); }
        }

        private static Vector3 Ground(Vector3 at)
        {
            var hit = Physics.RaycastAll(at + Vector3.up * 3, Vector3.down, 6, ~0, QueryTriggerInteraction.Ignore)
                .Where(h => h.normal.y > .6f && (h.collider.name.Contains("Expedition walkable limestone island") || h.collider.name == "Learning plaza" || h.collider.name == "Meadow")).OrderBy(h => h.distance).FirstOrDefault();
            Require(hit.collider, "The field station has actual walkable island collision beneath it.");
            return new Vector3(at.x, hit.point.y + .06f, at.z);
        }

        private static void CheckLayouts(WorldLayout world)
        {
            var type = typeof(SimpleUiValidation).GetNestedType("Fixture", BindingFlags.NonPublic); var fixture = Activator.CreateInstance(type, true);
            try
            {
                var hud = (LumenHud)type.GetField("Hud").GetValue(fixture); var game = (LumenGame)type.GetField("Game").GetValue(fixture);
                var save = (GameSave)type.GetField("Save").GetValue(fixture); var actor = (GameObject)Get(game, "offline"); Set(game, "world", world);
                foreach (var view in new[] { new Vector2(1280, 720), new Vector2(320, 520), new Vector2(390, 796), new Vector2(844, 342) })
                foreach (float scale in new[] { .85f, 1f, 1.2f })
                {
                    type.GetMethod("Viewport").Invoke(fixture, new object[] { view, scale, view.x < 1000 });
                    save.Profile.Grade = 7; save.Purchases.Clear(); actor.transform.position = Vector3.zero; Property(game, "Target", null);
                    Clear(); hud.ShowExpeditions(); Layout();
                    Require(Buttons().Count(bu => Caption(bu) == "Terénne výpravy") == 1, "Existing expedition menu has one field-picker entry, without another HUD action.");
                    Invoke(Buttons().Single(bu => Caption(bu) == "Terénne výpravy")); Layout();
                    Require(hud.FeaturePanel == "FIELD-PICKER" && Buttons().Length == 7
                        && Body().GetComponentsInChildren<Text>().Any(t => t.text == "Ostrovy za portálmi")
                        && Body().GetComponentsInChildren<Text>().Any(t => t.text == "Pešo po akadémii"), "The compact six-mission picker separates the three portal islands from three walking academy missions.");
                    foreach (var academy in OfflineFieldExpeditionRules.Missions.Where(m => m.AcademySection >= 0))
                    {
                        Vector3 before = actor.transform.position;
                        Invoke(Buttons().Single(bu => Caption(bu).StartsWith(academy.Title + " · ", StringComparison.Ordinal))); Layout();
                        Require(hud.FeaturePanel == "FIELD-EXPEDITION" && !Buttons().Any(bu => Caption(bu) == "Vstúpiť na ostrov")
                            && Buttons().Any(bu => Caption(bu) == "Naviesť k bodu A") && actor.transform.position == before && save.Purchases.Count == 0,
                            "New mission detail selects a walking objective without teleporting or recording a visit.");
                        Invoke(Buttons().Single(bu => Caption(bu) == "Terénne výpravy")); Layout();
                    }
                    foreach (var mission in OfflineFieldExpeditionRules.Missions)
                    for (int state = 0; state <= 4; state++)
                    {
                        int island = mission.Island, grade = 7 + island % 3; save.Profile.Grade = grade; save.Purchases.Clear();
                        var a = world.Stations.Single(s => s && s.Id == mission.Points[0].StationId); var b = world.Stations.Single(s => s && s.Id == mission.Points[1].StationId);
                        if (state > 0) OfflineFieldExpeditionRules.RecordObservation(save.Purchases, grade, island, 0, a.Id, island, 0);
                        if (state > 1) OfflineFieldExpeditionRules.RecordObservation(save.Purchases, grade, island, 1, b.Id, island, 0);
                        var q = OfflineFieldExpeditionRules.Question(grade, island);
                        if (state > 2) OfflineFieldExpeditionRules.RecordAnswer(save.Purchases, grade, island, q.Id, q.CorrectOption, b.Id, island, 0);
                        if (state > 3) save.Purchases.Add(OfflineFieldExpeditionRules.RewardKey(grade, island));
                        actor.transform.position = state == 0 ? Vector3.zero : (state == 1 ? a : b).transform.position + Vector3.up * .1f;
                        Property(game, "Target", state == 0 ? null : state == 1 ? a : b);
                        int count = save.Purchases.Count; Clear(); hud.ShowFieldExpedition(island); Layout();
                        Require(save.Purchases.Count == count, "Opening the mission dossier never records physical evidence or rewards.");
                        Require(Buttons().Length <= 6 && Body().GetComponentsInChildren<Text>().Any(t => t.text == mission.Title), "One compact physical mission appears, without unrelated dossiers.");
                        if (state == 0) Require(Buttons().Any(bu => Caption(bu) == (mission.AcademySection < 0 ? "Vstúpiť na ostrov" : "Naviesť k bodu A"))
                            && !Buttons().Any(bu => Caption(bu) == "Prevziať odmenu"), "Fresh hub view cannot claim a field reward; academy missions guide walking instead of creating a new teleport route.");
                        if (state < 2) Require(Body().GetComponentsInChildren<Text>().Any(t => t.text.EndsWith(OfflineFieldExpeditionRules.RouteClue(island, state), StringComparison.Ordinal)),
                            "The dossier describes the next physical landmark even before the player uses the arrow.");
                        if (state == 3) Require(Buttons().Any(bu => Caption(bu) == "Prevziať odmenu"), "A completed actual B context exposes the explicit claim.");
                        if (state == 4) Require(!Buttons().Any(bu => Caption(bu) == "Prevziať odmenu")
                            && Buttons().Any(bu => Caption(bu) == "Majstrovská výzva"), "Claimed receipt replaces the reward action with a practice challenge at B.");
                        else Require(!Buttons().Any(bu => Caption(bu) == "Majstrovská výzva"), "Practice is unavailable before the first reward claim.");
                        if (state == 4 && island == 0)
                        {
                            Invoke(Buttons().Single(bu => Caption(bu) == "Majstrovská výzva")); Layout();
                            var practice = game.FieldQuestion;
                            Require(game.FieldQuestionOpen && game.FieldQuestionMastery && practice.Id != q.Id && practice.Grade == grade,
                                "The production practice button opens a separate grade-specific question.");
                            int wrong = (practice.CorrectOption + 1) % 4;
                            Invoke(Buttons().Single(bu => bu.name == "Answer " + (char)('A' + wrong))); Layout();
                            Require(Body().GetComponentsInChildren<Text>().Any(t => t.text == OfflineFieldExpeditionRules.Hint(grade, island, true))
                                && !Body().GetComponentsInChildren<Text>().Any(t => t.text == practice.Explanation), "Wrong practice answer offers a hint without the worked answer.");
                            Invoke(Buttons().Single(bu => Caption(bu) == "Zápisník pozorovaní")); Layout();
                            Invoke(Buttons().Single(bu => Caption(bu) == "Späť k otázke")); Layout();
                            Require(game.FieldQuestionOpen && game.FieldQuestionMastery, "Notebook reopens the same practice problem.");
                            Invoke(Buttons().Single(bu => bu.name == "Answer " + (char)('A' + practice.CorrectOption))); Layout();
                            Require(Body().GetComponentsInChildren<Text>().Any(t => t.text == practice.Explanation)
                                && !Buttons().Any(bu => Caption(bu) == "Prevziať odmenu") && save.Purchases.Count == count + 1
                                && OfflineFieldExpeditionRules.Mastered(save.Purchases, grade, island),
                                "The first correct practice displays the worked solution and records mastery exactly once.");
                            count++;
                            var restored = SaveNormalization.NormalizeSaveJson(SaveNormalization.ToJson(save));
                            Require(OfflineFieldExpeditionRules.Mastered(restored.Purchases, grade, island),
                                "The mastery mark survives saving and normalization.");
                            Clear(); hud.ShowFieldExpeditionPicker(); Layout();
                            Require(Buttons().Any(bu => Caption(bu) == mission.Title + " · zvládnutá výzva")
                                && Body().GetComponentsInChildren<Text>().Any(t => t.text.EndsWith("zvládnuté výzvy 1/6", StringComparison.Ordinal)),
                                "The picker shows which mission was mastered and updates the grade total.");
                            Clear(); hud.ShowFieldExpedition(island); Layout();
                            Invoke(Buttons().Single(bu => Caption(bu) == "Zopakovať výzvu")); Layout();
                            Invoke(Buttons().Single(bu => bu.name == "Answer " + (char)('A' + practice.CorrectOption))); Layout();
                            Require(save.Purchases.Count == count && Body().GetComponentsInChildren<Text>().Any(t => t.text == practice.Explanation),
                                "A replay displays the same worked solution without duplicating progress.");
                            Clear(); hud.ShowFieldExpedition(island); Layout();
                            Invoke(Buttons().Single(bu => Caption(bu) == "Zopakovať výzvu")); Layout();
                            actor.transform.position = a.transform.position; Property(game, "Target", a);
                            Clear(); game.SubmitFieldAnswer(practice.CorrectOption); Layout();
                            Require(!game.FieldQuestionOpen && hud.FeaturePanel == "FIELD-EXPEDITION" && save.Purchases.Count == count,
                                "A practice question cannot be completed after walking away from B.");
                        }
                        if (state > 0) { Invoke(Buttons().Single(bu => Caption(bu) == "Zápisník pozorovaní")); Layout(); Require(save.Purchases.Count == count, "Reading the saved notebook never adds another observation."); }
                    }
                    foreach (var mission in OfflineFieldExpeditionRules.Missions)
                    for (int grade = 7; grade <= 9; grade++)
                    {
                        int island = mission.Island; save.Profile.Grade = grade; save.Purchases.Clear(); var a = world.Stations.Single(s => s && s.Id == mission.Points[0].StationId); var b = world.Stations.Single(s => s && s.Id == mission.Points[1].StationId);
                        OfflineFieldExpeditionRules.RecordObservation(save.Purchases, grade, island, 0, a.Id, island, 0); OfflineFieldExpeditionRules.RecordObservation(save.Purchases, grade, island, 1, b.Id, island, 0);
                        actor.transform.position = b.transform.position + Vector3.up * .1f; Property(game, "Target", b); Clear(); game.BeginFieldQuestion(island); Layout();
                        var q = game.FieldQuestion; Require(game.FieldQuestionOpen && q.Grade == grade && q.Subject == mission.Topic && Buttons().Count(bu => bu.name.StartsWith("Answer ", StringComparison.Ordinal)) == 4,
                            "All eighteen production field questions have four reachable actual answer actions.");
                        int wrong = (q.CorrectOption + 1) % 4;
                        Invoke(Buttons().Single(bu => bu.name == "Answer " + (char)('A' + wrong))); Layout();
                        Require(!game.FieldQuestionOpen && !OfflineFieldExpeditionRules.Solved(save.Purchases, grade, island)
                            && Body().GetComponentsInChildren<Text>().Any(t => t.text == OfflineFieldExpeditionRules.Hint(grade, island, false))
                            && !Body().GetComponentsInChildren<Text>().Any(t => t.text == q.Explanation), "Actual wrong-answer callback shows a hint without the solution or reward.");
                        Invoke(Buttons().Single(bu => Caption(bu) == "Skúsiť znova")); Layout();
                        Require(game.FieldQuestionOpen && save.Purchases.Count == 2, "Retry opens the physical math question without duplicating observations.");
                    }
                    Require(save.Profile.Progress.XP == 0 && save.Profile.Progress.Coins == 0, "UI/question/wrong-retry inspection never awards progress or writes profile files.");
                    RectTransform Body() => (RectTransform)type.GetProperty("Body").GetValue(fixture);
                    Button[] Buttons() => Body().GetComponentsInChildren<Button>();
                    void Invoke(Button button) => type.GetMethod("InvokeNavigation").Invoke(fixture, new object[] { button });
                    void Clear() => type.GetMethod("Clear").Invoke(fixture, null);
                    void Layout()
                    {
                        type.GetMethod("Layout").Invoke(fixture, null); screens++;
                        var body = Body(); var scroll = body.GetComponentInParent<ScrollRect>();
                        Require(scroll && scroll.viewport.rect.height * scale >= 44, "Field pages retain a useful independent scroll.");
                        foreach (var button in Buttons())
                        {
                            var rect = button.GetComponent<RectTransform>(); var text = button.GetComponentInChildren<Text>();
                            Require(rect.rect.height * scale >= 43.5f && rect.rect.width * scale >= 43.5f && text.preferredHeight <= text.rectTransform.rect.height + 1, "Readable44CSS action: " + Caption(button));
                            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(body, rect);
                            Require(bounds.min.x >= body.rect.xMin - 1 && bounds.max.x <= body.rect.xMax + 1, "No horizontal field-action overflow.");
                            float hidden = Mathf.Max(0, body.rect.height - scroll.viewport.rect.height), desired = Mathf.Clamp(body.rect.yMax - bounds.center.y - scroll.viewport.rect.height * .5f, 0, hidden);
                            scroll.verticalNormalizedPosition = hidden > .001f ? 1 - desired / hidden : 1; Canvas.ForceUpdateCanvases();
                            var visible = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport, rect);
                            Require(visible.min.y >= scroll.viewport.rect.yMin - 1 && visible.max.y <= scroll.viewport.rect.yMax + 1, "Real scroll reaches the complete field action.");
                        }
                    }
                }
            }
            finally { ((IDisposable)fixture).Dispose(); }
        }
        private static string Caption(Button button) => button.GetComponentInChildren<Text>().text;
        private static object Get(object o, string n) => o.GetType().GetField(n, Private).GetValue(o);
        private static void Set(object o, string n, object v) => o.GetType().GetField(n, Private).SetValue(o, v);
        private static void Property(object o, string n, object v) => o.GetType().GetProperty(n).SetValue(o, v);
        private static object Call(object o, string n, params object[] values) => o.GetType().GetMethod(n, Private).Invoke(o, values);
        private static void Require(bool value, string message) { checks++; if (!value) throw new InvalidOperationException("Offline field expedition: " + message); }
    }
}
#endif
