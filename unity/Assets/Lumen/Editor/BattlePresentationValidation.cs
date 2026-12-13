#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Lumen.Core;
using Lumen.Runtime;
using Lumen.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Lumen.Editor
{
    /// <summary>Real core rounds, actual stage resources and real uGUI builders; headless checks do not claim GPU appearance.</summary>
    public static class BattlePresentationValidation
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private static int checks, layouts;

        [MenuItem("Numerion/Validate Prologue Cinematic")]
        public static void RunPrologue()
        {
            checks = 0;
            bool frozen = WorldAnimation.Frozen;
            WorldAnimation.Frozen = false;
            try
            {
                CheckPrologueStage();
                Debug.Log($"NUMERION_PROLOGUE_CINEMATIC_PASSED: {checks} state and real 3D stage checks.");
            }
            finally { WorldAnimation.Frozen = frozen; }
        }

        [MenuItem("Numerion/Validate Battle Presentation")]
        public static void Run()
        {
            checks = layouts = 0; bool frozen = WorldAnimation.Frozen; WorldAnimation.Frozen = false;
            try
            {
                CheckSnapshots(); CheckTargetDensity(); CheckStage(); CheckWildStage(); CheckPrologueStage(); CheckPlaybackAndHealth(); CheckLayouts(); CheckViewportLifecycle();
                Debug.Log("NUMERION_BATTLE_PRESENTATION_PASSED: " + checks + " checks / " + layouts
                    + " actual UI layouts; real core strike/guard/heal/focus/switch/KO/forfeit snapshots, exact net HP deltas, duplicate and stale poll suppression, loadout baselines, explicit skipped-round behavior, opening gate phases, layer/light/camera/mesh release, reduced motion, compact questions/actions and44CSS controls. GPU appearance and physical devices require separate playtests.");
            }
            finally { WorldAnimation.Frozen = frozen; }
        }

        /// <summary>GPU proof from the actual built-in Web projection. Run without -nographics after validation.</summary>
        [MenuItem("Numerion/Capture Actual Built-in Battle Proof")]
        public static void CaptureBattleProof()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                throw new InvalidOperationException("Battle proof requires a real graphics device; omit -nographics.");
            if (GraphicsSettings.currentRenderPipeline != null)
                throw new InvalidOperationException("Capture this proof in the built-in Unity Web projection, not the native HDRP project.");
            GameObject root = null; Texture2D idle = null, action = null, impact = null, support = null;
            bool frozen = WorldAnimation.Frozen; var oldActive = RenderTexture.active;
            var ambientMode = RenderSettings.ambientMode; Color oldSky = RenderSettings.ambientSkyColor,
                oldEquator = RenderSettings.ambientEquatorColor, oldGround = RenderSettings.ambientGroundColor;
            float oldIntensity = RenderSettings.ambientIntensity;
            try
            {
                WorldAnimation.Frozen = false;
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(.45f, .55f, .62f);
                RenderSettings.ambientEquatorColor = new Color(.30f, .35f, .38f);
                RenderSettings.ambientGroundColor = new Color(.14f, .17f, .18f); RenderSettings.ambientIntensity = 1;
                root = new GameObject("Actual rendered battle proof", typeof(RectTransform), typeof(Canvas));
                root.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
                var view = new GameObject("Actual battle render surface", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                view.transform.SetParent(root.transform, false); view.rectTransform.sizeDelta = new Vector2(768, 256);
                var presentation = root.AddComponent<LumenBattlePresentation>(); var state = Battle("actual-gpu-proof");
                presentation.Bind(view, null, null, state, 0, false); presentation.RefreshTarget();
                var camera = presentation.PreviewCamera; var target = view.texture as RenderTexture;
                Require(camera && target && target.IsCreated(), "GPU proof must use the real retained stage target.");
                idle = ReadActualBattle(camera, target);
                var left = PetRegion(presentation.Stage, camera, CompanionRules.Find("ember").Visual, target.width, target.height);
                var right = PetRegion(presentation.Stage, camera, CompanionRules.Find("astra").Visual, target.width, target.height);
                Require(left.center.x < target.width * .5f && right.center.x > target.width * .5f,
                    "The owner's actual colored model region must match the left TYcard; opponent region must be right.");
                int orange = ColoredPetPixels(idle, left, true), plum = ColoredPetPixels(idle, right, false);
                Require(orange > 32 && plum > 32, "Both projected model regions need real colored pet pixels above the floor; got " + orange + "/" + plum);
                Round(state, PetBattleActionKind.Strike, PetBattleActionKind.Guard);
                presentation.Bind(view, null, null, state, 0, false);
                for (int i = 0; i < 4; i++) presentation.Advance(.05f);
                action = ReadActualBattle(camera, target);
                int actionFX = RenderedFXPixels(camera, target, action, presentation.Effects);
                Require(actionFX > 24, "Actual strike trail/guard mesh FX must contribute visible GPU pixels independently of pet poses: " + actionFX);
                for (int i = 0; i < 5; i++) presentation.Advance(.05f);
                impact = ReadActualBattle(camera, target);
                int impactFX = RenderedFXPixels(camera, target, impact, presentation.Effects);
                Require(impactFX > 24, "Actual impact/shield FX must contribute visible GPU pixels: " + impactFX);
                Round(state, PetBattleActionKind.Guard, PetBattleActionKind.Heal);
                presentation.Bind(view, null, null, state, 0, false);
                for (int i = 0; i < 6; i++) presentation.Advance(.05f);
                support = ReadActualBattle(camera, target);
                int supportFX = RenderedFXPixels(camera, target, support, presentation.Effects);
                Require(supportFX > 24 && (presentation.Tracker.Cue(1) & BattleVisualCue.Heal) != 0,
                    "A legal heal plus confirmed guard must render actual support FX pixels: " + supportFX);
                Require(PetRegion(presentation.Stage, camera, CompanionRules.Find("ember").Visual, target.width, target.height).center.x < target.width * .5f
                    && PetRegion(presentation.Stage, camera, CompanionRules.Find("astra").Visual, target.width, target.height).center.x > target.width * .5f,
                    "Support choreography preserves owner-left and opponent-right actual model projection.");
                var before = idle.GetPixels32(); var after = action.GetPixels32(); int changed = 0;
                var distinct = new HashSet<int>();
                for (int i = 0; i < before.Length; i++)
                {
                    Color32 p = before[i]; distinct.Add(p.r << 16 | p.g << 8 | p.b);
                    if (Math.Abs(p.r - after[i].r) + Math.Abs(p.g - after[i].g) + Math.Abs(p.b - after[i].b) > 35) changed++;
                }
                Require(distinct.Count > 100 && changed > 150, "Actual GPU frames must be shaded/nonuniform and differ after a real resolved action.");
                string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../Artifacts/numerion-battle-qa"));
                string[] args = Environment.GetCommandLineArgs(); int output = Array.IndexOf(args, "-numerionBattleProofDir");
                if (output >= 0 && output + 1 < args.Length) directory = Path.GetFullPath(args[output + 1]);
                Directory.CreateDirectory(directory); string version = Application.version.Replace("-web", "");
                File.WriteAllBytes(Path.Combine(directory, "battle-built-in-idle-" + version + ".png"), idle.EncodeToPNG());
                File.WriteAllBytes(Path.Combine(directory, "battle-built-in-strike-" + version + ".png"), action.EncodeToPNG());
                File.WriteAllBytes(Path.Combine(directory, "battle-built-in-impact-" + version + ".png"), impact.EncodeToPNG());
                File.WriteAllBytes(Path.Combine(directory, "battle-built-in-guard-heal-" + version + ".png"), support.EncodeToPNG());
                string report = "{\"status\":\"PASS\",\"actual_gpu_render\":true,\"engine\":\"" + Application.unityVersion
                    + "\",\"graphics\":\"" + SystemInfo.graphicsDeviceType + "\",\"width\":" + target.width + ",\"height\":" + target.height
                    + ",\"left_pet_color_pixels\":" + orange + ",\"right_pet_color_pixels\":" + plum + ",\"distinct_colors\":" + distinct.Count
                    + ",\"pixels_changed_after_real_round\":" + changed + ",\"strike_fx_visible_pixels\":" + actionFX + ",\"impact_fx_visible_pixels\":" + impactFX
                    + ",\"guard_heal_fx_visible_pixels\":" + supportFX + ",\"frames\":4,\"resolved_rounds\":" + state.RoundsResolved + ",\"rules_or_rewards_modified_by_presentation\":false}";
                File.WriteAllText(Path.Combine(directory, "battle-built-in-render-" + version + ".json"), report);
                Debug.Log("NUMERION_BATTLE_GPU_PROOF_PASSED: " + report + " / " + directory);
            }
            finally
            {
                RenderTexture.active = oldActive; WorldAnimation.Frozen = frozen;
                RenderSettings.ambientMode = ambientMode; RenderSettings.ambientSkyColor = oldSky; RenderSettings.ambientEquatorColor = oldEquator;
                RenderSettings.ambientGroundColor = oldGround; RenderSettings.ambientIntensity = oldIntensity;
                if (idle) Object.DestroyImmediate(idle); if (action) Object.DestroyImmediate(action);
                if (impact) Object.DestroyImmediate(impact); if (support) Object.DestroyImmediate(support); if (root) Object.DestroyImmediate(root);
            }
        }

        private static Texture2D ReadActualBattle(Camera camera, RenderTexture target)
        {
            RenderTexture previous = RenderTexture.active;
            RenderTexture readback = null;
            try
            {
                camera.Render();
                if (target.antiAliasing > 1)
                {
                    readback = RenderTexture.GetTemporary(target.width, target.height, 0, target.format);
                    UnityEngine.Graphics.Blit(target, readback);
                }
                RenderTexture.active = readback ? readback : target;
                var frame = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
                frame.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false);
                frame.Apply(false);
                return frame;
            }
            finally
            {
                RenderTexture.active = previous;
                if (readback) RenderTexture.ReleaseTemporary(readback);
            }
        }

        private static void CheckPrologueStage()
        {
            var root = new GameObject("Prologue validation", typeof(RectTransform), typeof(Canvas));
            try
            {
                var view = new GameObject("Prologue scene", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                view.transform.SetParent(root.transform, false);
                view.rectTransform.sizeDelta = new Vector2(640,256);
                var presentation = root.AddComponent<LumenBattlePresentation>();
                var scene = new AcademyPrologue();
                Require(scene.Shot == AcademyPrologueShot.Awakening && !scene.Battle.Complete, "A fresh profile starts with the Guardian reveal.");
                presentation.Bind(view, null, null, scene.Battle, 0, false);
                var stage = presentation.Stage.transform;
                var west = stage.Find("Left seal shutter");
                var passage = stage.Find("Jade passage");
                var seam = stage.Find("Cracked seal");
                Require(west && passage && seam && !passage.gameObject.activeSelf && seam.gameObject.activeSelf,
                    "First view contains a closed seal and distinct fracture.");
                Vector3 shut = west.localPosition;
                float revealedLens = presentation.PreviewCamera.orthographicSize;
                for (int frame = 0; frame < 20; frame++) presentation.Advance(.05f);
                Require(presentation.PreviewCamera.orthographicSize < revealedLens,
                    "The optional reveal pulls in from a wider framing.");
                var feed = typeof(LumenBattlePresentation).GetMethod("SetPrologueCinematicFeed", Private);
                feed.Invoke(presentation, new object[] { (int)scene.Shot, 0f });
                presentation.Advance(0);
                Vector3 firstCamera = presentation.PreviewCamera.transform.localPosition;
                feed.Invoke(presentation, new object[] { (int)scene.Shot, 1f });
                presentation.Advance(0);
                Require(Vector3.Distance(firstCamera, presentation.PreviewCamera.transform.localPosition) > .05f,
                    "The first authored shot visibly changes the 3D framing.");
                Require(scene.ContinueOpening() && !scene.ContinueOpening() && scene.Shot == AcademyPrologueShot.None,
                    "Continuing the cutscene returns control without taking a turn.");
                feed.Invoke(presentation, new object[] { (int)scene.Shot, 0f });
                Require(scene.Choose(PetBattleActionKind.Guard), "Guard is a legal opening move.");
                presentation.Bind(view, null, null, scene.Battle, 0, false);
                Require(!passage.gameObject.activeSelf && west.localPosition == shut, "The first exchange cannot open the gate.");
                Require(scene.Answer(0), "Incorrect compass answer still leaves the escape possible.");
                presentation.Bind(view, null, null, scene.Battle, 0, false);
                Require(!passage.gameObject.activeSelf, "The gate waits for its visual reveal after a confirmed answer.");
                for (int frame = 0; frame < 20; frame++) presentation.Advance(.05f);
                Require(passage.gameObject.activeSelf && !seam.gameObject.activeSelf && west.localPosition.x < shut.x - .2f,
                    "The shutters part and the jade corridor replaces the fracture.");
                Require(scene.Retreat() && scene.Shot == AcademyPrologueShot.Escape && !scene.Retreat(),
                    "Every completed passage plays the escape exactly once.");
                presentation.Bind(view, null, null, scene.Battle, 0, false);
                feed.Invoke(presentation, new object[] { (int)scene.Shot, 0f });
                presentation.Advance(0);
                Vector3 escapeCamera = presentation.PreviewCamera.transform.localPosition;
                feed.Invoke(presentation, new object[] { (int)scene.Shot, 1f });
                presentation.Advance(0);
                Require(Vector3.Distance(escapeCamera, presentation.PreviewCamera.transform.localPosition) > .05f,
                    "Escape plays a distinct 3D camera move through the open gate.");

                var replay = new AcademyPrologue();
                Require(replay.Choose(PetBattleActionKind.QuickStrike) && replay.Answer(replay.CompassQuestion.CorrectOption),
                    "Alternative prologue moves reach the same gateway.");
                presentation.Bind(view, null, null, replay.Battle, 0, true);
                var replayStage = presentation.Stage.transform;
                var runes = replayStage.Find("Turning gate runes");
                Quaternion staticPose = runes.localRotation;
                presentation.Advance(.05f);
                Require(replayStage.Find("Jade passage").gameObject.activeSelf && runes.localRotation == staticPose,
                    "Reduced motion opens the gate instantly and keeps the runes still.");
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void CheckTargetDensity()
        {
            Require(BattleArenaLayout.TargetPixels(640, 256, 1, false) == (640, 256),
                "A standard-density arena renders at its physical dimensions.");
            Require(BattleArenaLayout.TargetPixels(640, 256, 2, false) == (1280, 512),
                "A high-density arena provides twice the samples in each dimension.");
            Require(BattleArenaLayout.TargetPixels(480, 240, .75f, false) == (368, 192),
                "A downscaled canvas uses a proportionally smaller GPU target.");
            Require(BattleArenaLayout.TargetPixels(1920, 960, 2, false) == (1536, 768),
                "A dense desktop surface preserves its aspect within the desktop texture budget.");
            Require(BattleArenaLayout.TargetPixels(1600, 800, 2, true) == (960, 480),
                "A dense touchscreen uses the separate mobile texture budget.");
        }
        private static int RenderedFXPixels(Camera camera, RenderTexture target, Texture2D withFX, LumenBattleEffects effects)
        {
            Require(effects != null && effects.ActiveCount > 0, "Real pooled FX must be active for the GPU comparison.");
            var visible = effects.Root.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.enabled).ToArray();
            Texture2D withoutFX = null;
            try
            {
                foreach (var renderer in visible) renderer.enabled = false;
                withoutFX = ReadActualBattle(camera, target);
                var a = withFX.GetPixels32(); var b = withoutFX.GetPixels32(); int count = 0;
                for (int i = 0; i < a.Length; i++)
                    if (Math.Abs(a[i].r - b[i].r) + Math.Abs(a[i].g - b[i].g) + Math.Abs(a[i].b - b[i].b) > 18) count++;
                return count;
            }
            finally
            {
                foreach (var renderer in visible) if (renderer) renderer.enabled = true;
                if (withoutFX) Object.DestroyImmediate(withoutFX);
            }
        }
        private static RectInt PetRegion(GameObject stage, Camera camera, int style, int width, int height)
        {
            var model = stage.GetComponentsInChildren<CompanionModelMotion>().Single(m => m.Style == style);
            var renderers = model.GetComponentsInChildren<MeshRenderer>(); Bounds bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            Vector2 min = Vector2.one, max = Vector2.zero;
            for (int corner = 0; corner < 8; corner++)
            {
                Vector3 p = bounds.center + Vector3.Scale(bounds.extents, new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1));
                Vector3 v = camera.WorldToViewportPoint(p); min = Vector2.Min(min, v); max = Vector2.Max(max, v);
            }
            // Exclude ground/plinths: inspect the central upper part of each actual model's bounds.
            int x0 = Mathf.Clamp(Mathf.FloorToInt((min.x + (max.x - min.x) * .12f) * width), 0, width - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt((max.x - (max.x - min.x) * .12f) * width), x0 + 1, width);
            int y0 = Mathf.Clamp(Mathf.FloorToInt((min.y + (max.y - min.y) * .38f) * height), 0, height - 1);
            int y1 = Mathf.Clamp(Mathf.CeilToInt((max.y - (max.y - min.y) * .10f) * height), y0 + 1, height);
            return new RectInt(x0, y0, x1 - x0, y1 - y0);
        }
        private static int ColoredPetPixels(Texture2D frame, RectInt region, bool warm)
        {
            Color32[] pixels = frame.GetPixels32(); int count = 0;
            for (int y = region.yMin; y < region.yMax; y++) for (int x = region.xMin; x < region.xMax; x++)
            {
                Color32 p = pixels[y * frame.width + x];
                if (warm ? p.r > 40 && p.r > p.g * 1.1f && p.r > p.b * 1.3f : p.b > 35 && p.b > p.g * 1.08f && p.r > p.g * 1.04f) count++;
            }
            return count;
        }

        private static PetBattleState Battle(string id) => PetBattleRules.Create(id, new[] { "ember", "bolt" }, new[] { "astra", "zlomko" }, 17);
        private static PetBattleCommand Command(PetBattleState state, int side, PetBattleActionKind kind, bool correct = true, int slot = 0)
            => new PetBattleCommand { Kind = kind, Correct = correct, TargetSlot = slot, Topic = -1, ActionId = PetBattleRules.ActionId(state, side) };
        private static void Round(PetBattleState state, PetBattleActionKind left, PetBattleActionKind right, bool leftCorrect = true, bool rightCorrect = true, int leftSlot = 0)
        {
            int round = state.Round;
            var first = PetBattleRules.Submit(state, 0, round, Command(state, 0, left, leftCorrect, leftSlot));
            Require(first.Accepted, "Actual first command accepted: " + first.Error);
            var result = PetBattleRules.Submit(state, 1, round, Command(state, 1, right, rightCorrect));
            Require(result.Accepted && result.RoundResolved, "Actual second command resolves the authoritative rules: " + result.Error);
        }
        // Unity may materialize inline-null pending commands during serialization itself.
        // Use the production normalization boundary, so inspecting a test fixture cannot lock its next move.
        private static string Snapshot(PetBattleState state)
        { try { return JsonUtility.ToJson(state); } finally { SaveNormalization.NormalizeBattleState(state); } }
        private static PetBattleState Restore(string json) => SaveNormalization.NormalizeBattleState(JsonUtility.FromJson<PetBattleState>(json));
        private static bool Has(BattlePresentationTracker tracker, int side, BattleVisualCue cue) => (tracker.Cue(side) & cue) != 0;

        private static void CheckSnapshots()
        {
            var state = Battle("presentation-diff"); var tracker = new BattlePresentationTracker();
            string initial = Snapshot(state);
            Require(!tracker.Observe(state) && tracker.EventSerial == 0 && tracker.Species(0) == "ember", "Initial state displays the actual fighter without inventing a past attack.");
            Require(Snapshot(state) == initial && state.PendingActions.All(c => c == null), "Initial inspection never changes core state or leaves serializer-created placeholder moves.");
            int before = state.Teams[1].Fighter.HP, round = state.Round;
            Require(PetBattleRules.Submit(state, 0, round, Command(state, 0, PetBattleActionKind.Strike)).Accepted, "One actual submitted move accepted.");
            Require(!tracker.Observe(state) && tracker.EventSerial == 0 && tracker.Cue(0) == BattleVisualCue.None, "A pending move must not animate as though the opponent has resolved it.");
            Require(PetBattleRules.Submit(state, 1, round, Command(state, 1, PetBattleActionKind.Guard)).RoundResolved, "Actual guarded strike resolves.");
            string resolved = Snapshot(state), oldResolved = resolved;
            Require(tracker.Observe(state) && Has(tracker, 0, BattleVisualCue.Strike) && Has(tracker, 1, BattleVisualCue.Guard), "Spent strike PP and unambiguous real guard log produce their cues.");
            Require(tracker.HPDelta(1) == state.Teams[1].Fighter.HP - before && tracker.HPDelta(1) < 0, "Displayed damage equals the actual net HP change including shield/type rules.");
            Require(Has(tracker, 1, BattleVisualCue.ShieldBreak) && !Has(tracker, 1, BattleVisualCue.ShieldBlock)
                && tracker.HPBeforeRound(1) == before, "A contiguous actual guarded hit captures the true pre-round HP and pierced-shield cue.");
            Require(Snapshot(state) == resolved, "Presentation comparison does not mutate fighters, log, pending moves or rewards.");
            int serial = tracker.EventSerial, observations = tracker.ObservedSnapshots;
            for (int i = 0; i < 40; i++) Require(!tracker.Observe(Restore(resolved)), "Equivalent deserialized polling snapshots cannot replay an animation.");
            Require(serial == tracker.EventSerial && observations == tracker.ObservedSnapshots, "Identical polls are not captured as new transitions.");
            before = state.Teams[1].Fighter.HP;
            Round(state, PetBattleActionKind.Guard, PetBattleActionKind.Heal);
            Require(tracker.Observe(state) && Has(tracker, 1, BattleVisualCue.Heal) && tracker.HPDelta(1) == state.Teams[1].Fighter.HP - before, "Actual restoration uses spent heal PP and measured HP.");
            Round(state, PetBattleActionKind.Focus, PetBattleActionKind.Guard);
            Require(tracker.Observe(state) && Has(tracker, 0, BattleVisualCue.Focus), "Actual focus PP produces a focus cue.");
            Round(state, PetBattleActionKind.Strike, PetBattleActionKind.QuickStrike);
            Require(tracker.Observe(state) && Has(tracker, 0, BattleVisualCue.Strike) && Has(tracker, 1, BattleVisualCue.Strike), "Signature and actual quick-strike logs produce attack cues.");
            Round(state, PetBattleActionKind.Switch, PetBattleActionKind.Guard, true, true, 1);
            Require(tracker.Observe(state) && Has(tracker, 0, BattleVisualCue.Switch) && tracker.Species(0) == "bolt", "A resolved switch selects the actual new active species.");
            Require(tracker.HPDelta(0) == 0 && !Has(tracker, 0, BattleVisualCue.Heal) && tracker.HPBeforeRound(0) == tracker.CurrentHP(0),
                "Switching to a fresh pet must not invent healing or interpolate from a different HP pool.");
            state.Teams[1].Fighter.HP = 8; tracker.Observe(state);
            Round(state, PetBattleActionKind.QuickStrike, PetBattleActionKind.Guard, true, false);
            Require(tracker.Observe(state) && Has(tracker, 1, BattleVisualCue.Defeat) && Has(tracker, 1, BattleVisualCue.Switch) && tracker.Species(1) == "zlomko",
                "Actual knockout and automatic replacement are distinct truthful events.");
            state.Teams[1].Fighter.HP = 8; tracker.Observe(state);
            Round(state, PetBattleActionKind.QuickStrike, PetBattleActionKind.Guard, true, false);
            Require(tracker.Observe(state) && state.Complete && tracker.CurrentHP(1) == 0 && Has(tracker, 1, BattleVisualCue.Defeat), "Final defeat follows actual zero HP.");
            serial = tracker.EventSerial;
            Require(!tracker.Observe(Restore(oldResolved)) && tracker.EventSerial == serial && tracker.CurrentHP(1) == 0,
                "An older HTTP response cannot rewind the observed knockout.");

            var forfeit = Battle("presentation-forfeit"); tracker.Observe(forfeit);
            Require(PetBattleRules.Forfeit(forfeit, 1, forfeit.Round) && tracker.Observe(forfeit), "Actual forfeit can finish the presentation.");
            Require(Has(tracker, 1, BattleVisualCue.Finish) && !Has(tracker, 1, BattleVisualCue.Defeat) && tracker.CurrentHP(1) > 0,
                "A healthy forfeit is not shown as fabricated damage or knockout.");
            var bonus = Battle("presentation-loadout"); tracker.Observe(bonus);
            Require(PetBattleRules.SetLoadoutBonus(bonus, 0, 0, 20, 3) && !tracker.Observe(bonus), "Pre-action loadout changes update the baseline without a fake heal.");
            before = bonus.Teams[0].Fighter.HP; Round(bonus, PetBattleActionKind.Guard, PetBattleActionKind.Strike);
            Require(tracker.Observe(bonus) && tracker.HPDelta(0) == bonus.Teams[0].Fighter.HP - before, "First real damage compares against the actual120HP loadout baseline.");
            var skipped = Battle("presentation-skipped"); tracker.Observe(skipped);
            Round(skipped, PetBattleActionKind.QuickStrike, PetBattleActionKind.QuickStrike); Round(skipped, PetBattleActionKind.QuickStrike, PetBattleActionKind.QuickStrike);
            Require(tracker.Observe(skipped) && tracker.HPDelta(0) == -16 && !Has(tracker, 0, BattleVisualCue.Strike), "Missed rounds show their real net change without fabricating a sequence of unseen moves.");
            var failedGuard = Battle("presentation-failed-guard"); tracker.Observe(failedGuard);
            Round(failedGuard, PetBattleActionKind.QuickStrike, PetBattleActionKind.Guard, true, false); tracker.Observe(failedGuard);
            Require(!Has(tracker, 1, BattleVisualCue.ShieldBlock) && !Has(tracker, 1, BattleVisualCue.ShieldBreak)
                && !Has(tracker, 1, BattleVisualCue.Guard), "An incorrect guard answer cannot fabricate a shield contact or break.");
            var quietGuard = Battle("presentation-no-incoming-attack"); tracker.Observe(quietGuard);
            Round(quietGuard, PetBattleActionKind.Focus, PetBattleActionKind.Guard); tracker.Observe(quietGuard);
            Require(Has(tracker, 1, BattleVisualCue.Guard) && !Has(tracker, 1, BattleVisualCue.ShieldBlock) && !Has(tracker, 1, BattleVisualCue.ShieldBreak),
                "An actual guard without an incoming attack is an intact support pose, never a fabricated blocked hit.");
            var ambiguous = Battle("presentation-ambiguous"); ambiguous.Teams[0].Fighter.Nickname = ambiguous.Teams[1].Fighter.Nickname = "Dvojča"; tracker.Observe(ambiguous);
            Round(ambiguous, PetBattleActionKind.Guard, PetBattleActionKind.QuickStrike);
            Require(tracker.Observe(ambiguous) && !Has(tracker, 1, BattleVisualCue.Guard), "Identical nicknames cannot attribute another pet's guard to the wrong actor.");
            Require(!tracker.Observe(null), "An absent state produces no presentation event.");
        }

        private static void CheckWildStage()
        {
            var root = new GameObject("Wild battle art validation", typeof(RectTransform), typeof(Canvas));
            try
            {
                var view = new GameObject("Wild battle view", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                view.transform.SetParent(root.transform, false);
                view.rectTransform.sizeDelta = new Vector2(700, 240);
                var presenter = root.AddComponent<LumenBattlePresentation>();
                var battle = Battle("wild-stage-validation");
                var forest = LumenBattlePresentation.BiomeAt(new Vector3(-122, 0, -14));
                var basin = LumenBattlePresentation.BiomeAt(new Vector3(-117, 0, 27));
                Require(forest == WildBattleBiome.Forest && basin == WildBattleBiome.Basin,
                    "New Wilderness regions select their own arena scenery.");
                presenter.Bind(view, null, null, battle, 0, true, forest);
                var forestStage = presenter.Stage;
                var forestSky = presenter.PreviewCamera.backgroundColor;
                Require(forestStage.transform.Find("Wild clearing floor")
                    && forestStage.transform.Find("Native biome landmarks")
                    && forestStage.GetComponentsInChildren<Collider>(true).Length == 0,
                    "Wild battles allocate an isolated clearing without physical obstacles.");
                presenter.Bind(view, null, null, battle, 0, true, basin);
                Require(!forestStage && presenter.PreviewCamera.backgroundColor != forestSky,
                    "Reusing a presentation releases its old stage when the biome changes.");
                presenter.Bind(view, null, null, battle, 0, true);
                Require(presenter.Stage.transform.Find("Arena limestone and plinths")
                    && !presenter.Stage.transform.Find("Native biome landmarks"),
                    "Normal pet duels still render their courtyard after a wild encounter.");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        private static void CheckStage()
        {
            GameObject root = null; bool frozen = WorldAnimation.Frozen;
            try
            {
                root = new GameObject("Battle renderer resource validation", typeof(RectTransform), typeof(Canvas)); root.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
                var worldLight = new GameObject("Existing world light").AddComponent<Light>(); worldLight.transform.SetParent(root.transform, false); worldLight.cullingMask = 0x7FFFFFFF;
                int originalMask = worldLight.cullingMask;
                var renderer = root.AddComponent<LumenBattlePresentation>(); var state = Battle("actual-battle-stage");
                RawImage View(string title)
                {
                    var image = new GameObject(title, typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>(); image.transform.SetParent(root.transform, false);
                    image.rectTransform.sizeDelta = new Vector2(900, 164); return image;
                }
                var first = View("First battle view");
                var leftNumber = new GameObject("Actual left HP delta", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
                var rightNumber = new GameObject("Actual right HP delta", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
                leftNumber.transform.SetParent(root.transform, false); rightNumber.transform.SetParent(root.transform, false);
                renderer.Bind(first, leftNumber, rightNumber, state, 0, false);
                var stage = renderer.Stage; var camera = renderer.PreviewCamera;
                Require(stage && camera && stage.transform.position.y < -10000 && camera.cullingMask == 1 << LumenBattlePresentation.PreviewLayer, "Actual stage is off-world and camera renders only its reserved layer.");
                Require(stage.GetComponentsInChildren<Collider>(true).Length == 0, "Battle models cannot collide with players or alter world physics.");
                foreach (Transform item in stage.GetComponentsInChildren<Transform>(true)) Require(item.gameObject.layer == LumenBattlePresentation.PreviewLayer, "Every preview part is isolated.");
                var lights = stage.GetComponentsInChildren<Light>();
                Require(lights.Length == 2 && lights.All(l => l.cullingMask == 1 << LumenBattlePresentation.PreviewLayer && l.shadows == LightShadows.None), "Only two local, shadow-free stage lights are created.");
                Require((worldLight.cullingMask & 1 << LumenBattlePresentation.PreviewLayer) == 0, "Existing world lighting is excluded from the stage layer.");
                var motions = stage.GetComponentsInChildren<CompanionModelMotion>();
                Require(motions.Length == 2 && motions.All(m => m.ExternalDriver), "The real companion models use the externally driven pose API, without autonomous walking.");
                var ownerModel = motions.Single(m => m.Style == CompanionRules.Find("ember").Visual);
                var opponentModel = motions.Single(m => m.Style == CompanionRules.Find("astra").Visual);
                Require(camera.WorldToViewportPoint(ownerModel.transform.position).x < .5f && camera.WorldToViewportPoint(opponentModel.transform.position).x > .5f,
                    "Actual camera projection places side0 owner left and its opponent right.");
                renderer.Bind(first, null, null, state, 1, false);
                Require(camera.WorldToViewportPoint(opponentModel.transform.position).x < .5f && camera.WorldToViewportPoint(ownerModel.transform.position).x > .5f,
                    "Actual camera projection also puts side1 owner left when viewing from the opponent's account.");
                renderer.Bind(first, null, null, state, 0, false);
                float ownerIdleX = camera.WorldToViewportPoint(ownerModel.transform.position).x;
                float idleFrameSize = camera.orthographicSize;
                Vector3 idleCameraPosition = camera.transform.localPosition;
                Require(Vector3.Dot(ownerModel.transform.forward, opponentModel.transform.position - ownerModel.transform.position) > 0
                    && Vector3.Dot(opponentModel.transform.forward, ownerModel.transform.position - opponentModel.transform.position) > 0,
                    "Both actual model fronts face inward toward the opposing pet.");
                var owned = stage.GetComponentsInChildren<MeshFilter>().Select(m => m.sharedMesh).Where(m => m.name.StartsWith("Numerion campus / Arena", StringComparison.Ordinal)).Distinct().ToArray();
                Require(owned.Length == 5 && owned.Sum(m => m.vertexCount) < 6000
                    && owned.Any(m => m.name.Contains("island silhouette")) && owned.Any(m => m.name.Contains("compass crystal")),
                    "Five bounded arena meshes provide the courtyard, horizon, compass inlay, crystal accents and contact grounding.");
                var architecture = owned.Single(m => m.name.Contains("limestone"));
                Require(architecture.bounds.max.y >= 1.15f && architecture.bounds.size.x >= 10,
                    "The actual architecture contains raised rear arcades and retaining steps, with an open central fighting area.");
                if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Require(!renderer.HasTarget && !camera.enabled, "Headless checks must not allocate a fake GPU target.");
                else
                {
                    var target = first.texture as RenderTexture;
                    var expected = BattleArenaLayout.TargetPixels(900, 164, 1, false);
                    Require(target && target.width == expected.width && target.height == expected.height,
                        "Real GPU target uses its bounded physical layout dimensions.");
                    Require(camera.allowMSAA == (target.antiAliasing > 1),
                        "The camera's multisample setting follows the actual supported target.");
                }
                Round(state, PetBattleActionKind.Strike, PetBattleActionKind.Guard); renderer.Bind(first, leftNumber, rightNumber, state, 0, false); renderer.Advance(.05f);
                var guarded = motions.Single(m => m.Style == CompanionRules.Find("astra").Visual);
                Require(guarded.Pose == CompanionPose.Guard, "The real guarded model shows its confirmed shield pose before a later hit reaction.");
                Require(ownerModel.Pose == CompanionPose.Guard && camera.WorldToViewportPoint(ownerModel.transform.position).x < ownerIdleX,
                    "The actual attacking model first plants/loads backward, making anticipation distinct from its forward release.");
                Require(leftNumber.text == "" && rightNumber.text == "", "Confirmed damage numbers wait for visual contact rather than appearing before the projectile.");
                for (int i = 0; i < 3; i++) renderer.Advance(.05f);
                Require(ownerModel.Pose == CompanionPose.Strike && camera.WorldToViewportPoint(ownerModel.transform.position).x > ownerIdleX
                    && camera.WorldToViewportPoint(ownerModel.transform.position).x < .5f,
                    "After anticipation, the real owner strike lunges toward center while remaining in its own half.");
                Require(guarded.Pose == CompanionPose.Guard && rightNumber.text == "", "The opponent keeps the shield pose and no HP number during projectile travel.");
                for (int i = 0; i < 5; i++) renderer.Advance(.05f);
                Require(guarded.Pose == CompanionPose.Hit && rightNumber.text == renderer.Tracker.HPDelta(1) + " HP",
                    "At contact, the real guarded model reacts and its label shows the exact authoritative net HP loss.");
                Require(camera.orthographicSize < idleFrameSize && camera.orthographicSize > idleFrameSize * .94f,
                    "A confirmed hit briefly accentuates the arena framing within the allowed movement range.");
                string exactNumber = rightNumber.text;
                renderer.Bind(first, leftNumber, rightNumber, state, 1, false);
                Require(leftNumber.text == exactNumber && rightNumber.text == "", "Viewer-side changes remap exact HP labels to the correct screen side without altering the event.");
                renderer.Bind(first, leftNumber, rightNumber, state, 0, false);
                float clock = renderer.EffectClock; int serial = renderer.Tracker.EventSerial;
                var next = View("Rebuilt polling battle view"); renderer.Bind(next, null, null, Restore(Snapshot(state)), 0, false);
                Require(renderer.Stage == stage && renderer.PreviewCamera == camera, "Rebuilding the battle page retains the same actual stage and camera.");
                Require(renderer.EffectClock == clock && renderer.Tracker.EventSerial == serial && !first.texture, "A duplicate poll rebinds the surface without restarting effects or retaining the old target link.");
                renderer.Bind(next, null, null, state, 0, true); clock = renderer.EffectClock; renderer.Advance(.05f);
                Require(renderer.EffectClock == clock && Mathf.Approximately(camera.orthographicSize, idleFrameSize)
                    && camera.transform.localPosition == idleCameraPosition, "Reduced motion freezes the phase and keeps the camera steady.");
                WorldAnimation.Frozen = true; renderer.Bind(next, null, null, state, 0, false); renderer.Advance(.05f);
                Require(renderer.EffectClock == clock, "Global photo/reduced motion also freezes presentation time.");
                WorldAnimation.Frozen = false; renderer.Bind(next, leftNumber, rightNumber, state, 0, false);
                for (int i = 0; i < 25; i++) renderer.Advance(.05f);
                Require(Mathf.Abs(camera.WorldToViewportPoint(ownerModel.transform.position).x - ownerIdleX) < .0001f
                    && leftNumber.text == "" && rightNumber.text == "" && renderer.Effects.ActiveCount == 0
                    && Mathf.Approximately(camera.orthographicSize, idleFrameSize) && camera.transform.localPosition == idleCameraPosition,
                    "Recovery restores the resting frame and fighter position and retires damage numbers and effects.");
                renderer.HidePreview();
                Require(!camera.enabled && !next.texture && renderer.HasStage, "A question can hide rendering while retaining the bounded stage for the next resolved round.");
                renderer.ReleaseStage();
                Require(!renderer.HasStage && !renderer.HasTarget && !renderer.PreviewCamera && !next.texture, "Leaving the battle releases all rendering links.");
                Require(worldLight.cullingMask == originalMask && owned.All(m => !m), "Release restores exact world light masks and destroys all owned arena meshes.");
                renderer.ReleaseStage(); Require(worldLight.cullingMask == originalMask, "Repeated cleanup remains harmless.");
            }
            finally { WorldAnimation.Frozen = frozen; if (root) Object.DestroyImmediate(root); }
        }

        private static void CheckPlaybackAndHealth()
        {
            GameObject root = null; bool frozen = WorldAnimation.Frozen;
            try
            {
                WorldAnimation.Frozen = false;
                root = new GameObject("Actual playback and HP validation", typeof(RectTransform));
                var stage = root.AddComponent<LumenBattlePresentation>(); int completed = 0;
                stage.RoundPlaybackCompleted += () => completed++;
                var fill = new GameObject("Actual retained HP fill", typeof(RectTransform), typeof(Image)).GetComponent<Image>(); fill.transform.SetParent(root.transform, false);
                fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal;
                var state = Battle("actual-playback-health"); stage.Observe(state, 0, false); stage.BindHealthBar(fill, 1);
                Require(!stage.IsRoundPlaybackBusy && completed == 0 && fill.fillAmount == 1, "Initial snapshots cannot create a historical playback gate or HP drain.");
                Round(state, PetBattleActionKind.Strike, PetBattleActionKind.Guard); stage.Observe(state, 0, false);
                Require(stage.IsPlaybackBusyFor(state.Id) && !stage.IsPlaybackBusyFor("another-battle") && stage.RoundPlaybackRemaining > .8f,
                    "Only the actual newly confirmed battle result gates new input through its recovery window.");
                for (int i = 0; i < 30; i++) stage.Observe(Restore(Snapshot(state)), 0, false);
                Require(stage.IsRoundPlaybackBusy && stage.EffectClock == 0 && completed == 0, "Repeated snapshot/UI polls cannot skip or complete playback.");
                for (int i = 0; i < 8; i++) stage.Advance(.05f);
                Require(fill.fillAmount == 1 && stage.IsRoundPlaybackBusy, "The real bound HP bar keeps pre-round HP through anticipation and travel.");
                for (int i = 0; i < 3; i++) stage.Advance(.05f);
                float actual = state.Teams[1].Fighter.HP / (float)state.Teams[1].Fighter.MaxHP;
                Require(fill.fillAmount > actual && fill.fillAmount < 1, "Between contact and recovery the real HP fill visibly drains toward the exact authoritative value.");
                float amount = fill.fillAmount, clock = stage.EffectClock;
                WorldAnimation.Frozen = true; for (int i = 0; i < 8; i++) stage.Advance(.05f);
                Require(fill.fillAmount == amount && stage.EffectClock == clock && stage.IsRoundPlaybackBusy && completed == 0,
                    "Global freeze holds the actual HP interpolation and input gate without prematurely unlocking a move.");
                WorldAnimation.Frozen = false; for (int i = 0; i < 8; i++) stage.Advance(.05f);
                Require(!stage.IsRoundPlaybackBusy && stage.RoundPlaybackRemaining == 0 && completed == 1 && Mathf.Abs(fill.fillAmount - actual) < .0001f,
                    "At confirmed recovery the real HP bar reaches exact HP and the no-argument completion callback unlocks input once.");
                for (int i = 0; i < 12; i++) { stage.Observe(state, 0, false); stage.Advance(.05f); }
                Require(completed == 1, "Post-recovery polls cannot fire another completion callback.");
                Round(state, PetBattleActionKind.Guard, PetBattleActionKind.Heal); stage.Observe(state, 0, true); stage.Advance(0);
                Require(!stage.IsRoundPlaybackBusy && completed == 2 && fill.fillAmount == 1,
                    "Reduced motion snaps the actual HP restoration and unlocks immediately instead of trapping input on a frozen visual clock.");
                Round(state, PetBattleActionKind.Switch, PetBattleActionKind.Guard, true, true, 1); stage.Observe(state, 0, false);
                Require(stage.PresentedHP(0) == state.Teams[0].Fighter.HP, "A real switch presents the incoming fighter's own HP without a false heal animation.");
                var leave = Battle("actual-playback-leave"); stage.Observe(leave, 1, false);
                Round(leave, PetBattleActionKind.Strike, PetBattleActionKind.Guard); stage.Observe(leave, 1, false); stage.ReleaseStage(); stage.Observe(leave, 1, false);
                Require(stage.IsPlaybackBusyFor(leave.Id), "Closing/rebinding a modal cannot bypass a still-running confirmed recovery window.");
                for (int i = 0; i < 18; i++) stage.Advance(.05f);
                Require(!stage.HasStage && !stage.IsRoundPlaybackBusy && completed == 3,
                    "A portrait/no-3D battle still advances and completes the input gate without requiring a render texture.");
            }
            finally { WorldAnimation.Frozen = frozen; if (root) Object.DestroyImmediate(root); }
        }

        private static void CheckLayouts()
        {
            GameObject root = null; LumenGame game = null;
            try
            {
                root = new GameObject("Battle presentation actual layout validation", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler)); root.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
                var hud = root.AddComponent<LumenHud>(); Set(hud, "canvas", root.GetComponent<Canvas>());
                var owner = new GameObject("Inactive battle UI owner"); owner.SetActive(false); owner.transform.SetParent(root.transform, false);
                game = owner.AddComponent<LumenGame>(); Set(hud, "game", game);
                var save = new GameSave { HasCreatedProfile = true }; typeof(LumenGame).GetProperty("Save").SetValue(game, save);
                var hudRoot = new GameObject("HUD root", typeof(RectTransform)).GetComponent<RectTransform>(); hudRoot.SetParent(root.transform, false); Set(hud, "hudRoot", hudRoot);
                var font = Resources.Load<Font>("Fonts/BarlowSemiCondensed-Regular") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                Set(hud, "font", font); Set(hud, "strongFont", font); Set(hud, "headingFont", font);
                var state = Battle("battle-layout"); var question = ContentCatalog.CreateDefault().Questions.OrderByDescending(q => q.Prompt.Length + q.Options.Sum(o => o.Length)).First();
                foreach (Vector2 window in new[] { new Vector2(320, 568), new Vector2(390, 844), new Vector2(844, 390), new Vector2(1024, 768), new Vector2(1280, 900), new Vector2(768, 1024) })
                    foreach (float scale in new[] { .85f, 1f, 1.2f })
                        foreach (bool answering in new[] { false, true })
                        {
                            layouts++; Vector2 viewport = window - new Vector2(0, 48);
                            var previous = (GameObject)Get(hud, "modal"); if (previous) Object.DestroyImmediate(previous); Set(hud, "modal", null);
                            Set(hud, "layoutPreviewSize", viewport); Set(hud, "interfaceScale", scale); root.GetComponent<RectTransform>().sizeDelta = viewport / scale;
                            Call(hud, "Open", "Kolo2 · Tréningový duel", "ARÉNA / MATEMATIKA"); var body = (RectTransform)Get(hud, "body");
                            Call(hud, "BuildBattleFrame", body, state, 0, answering ? "VYRIEŠ ÚLOHU" : "VYBER ŤAH", false);
                            if (answering) Call(hud, "BuildBattleQuestionContent", body, question, "Matematický výpad", (Action<int>)(_ => { }));
                            else Call(hud, "BuildBattleActions", body, state, 0, (Action<PetBattleActionKind, int>)((_, __) => { }));
                            Call(hud, "CompactButton", body, "Ťahy a priebeh", (Action)(() => { }), Color.gray, 17);
                            var panel = (RectTransform)Get(hud, "modalPanel");
                            for (int pass = 0; pass < 4; pass++) { Canvas.ForceUpdateCanvases(); LayoutRebuilder.ForceRebuildLayoutImmediate(panel); LayoutRebuilder.ForceRebuildLayoutImmediate(body); }
                            var scroll = body.GetComponentInParent<LumenScrollRect>(); scroll.Rebuild(CanvasUpdate.PostLayout);
                            string context = window + "@" + scale + "/question=" + answering;
                            bool expected = BattleArenaLayout.PreviewCssHeight(viewport.x, viewport.y, answering) > 0;
                            Require(body.GetComponentsInChildren<RawImage>().Any(v => v.name == "Live battle arena") == expected, context + " preview follows the actual compact-height policy.");
                            var faceoff = body.GetComponentsInChildren<RectTransform>().Single(t => t.name == "Battle faceoff");
                            Require(faceoff.childCount == 3, context + " both fighters and VS remain side-by-side.");
                            foreach (var button in body.GetComponentsInChildren<Button>())
                            {
                                var rect = (RectTransform)button.transform; var caption = button.GetComponentInChildren<Text>();
                                Require(rect.rect.height * scale >= 43.5f && rect.rect.width * scale >= 43.5f, context + "44CSS button target: " + caption.text);
                                Bounds b = RectTransformUtility.CalculateRelativeRectTransformBounds(body, rect);
                                Require(b.min.x >= body.rect.xMin - 1 && b.max.x <= body.rect.xMax + 1, context + " button stays inside horizontal page bounds.");
                                float hidden = Mathf.Max(0, body.rect.height - scroll.viewport.rect.height);
                                scroll.verticalNormalizedPosition = hidden > .001f ? 1 - Mathf.Clamp(body.rect.yMax - b.center.y - scroll.viewport.rect.height * .5f, 0, hidden) / hidden : 1;
                                Canvas.ForceUpdateCanvases(); Bounds visible = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport, rect);
                                Require(visible.min.y >= scroll.viewport.rect.yMin - 1 && visible.max.y <= scroll.viewport.rect.yMax + 1, context + " full action remains scroll-reachable: " + caption.text);
                            }
                        }
                Require(save.Profile.Progress.Coins == 0 && save.Purchases.Count == 0, "Layout inspection never grants a reward or submits an action.");
            }
            finally { if (game) typeof(LumenGame).GetProperty("Save").SetValue(game, null); if (root) Object.DestroyImmediate(root); }
        }
        private static void CheckViewportLifecycle()
        {
            Type type=typeof(SimpleUiValidation).GetNestedType("Fixture",BindingFlags.NonPublic);
            foreach(float scale in new[]{.85f,1f,1.2f})
            {
                object fixture=Activator.CreateInstance(type,true);
                try
                {
                    var hud=(LumenHud)type.GetField("Hud").GetValue(fixture);var game=(LumenGame)type.GetField("Game").GetValue(fixture);
                    var save=(GameSave)type.GetField("Save").GetValue(fixture);save.PracticeBattle=Battle("resize-lifecycle-"+scale);
                    void Layout(){type.GetMethod("Layout").Invoke(fixture,null);}
                    void View(Vector2 viewport){type.GetMethod("Viewport").Invoke(fixture,new object[]{viewport,scale,viewport.x<1000});type.GetMethod("RefreshHud").Invoke(fixture,null);}
                    void Show()
                    {
                        // The production Open owns deferred destruction in play mode; release the old test surface explicitly in EditMode.
                        var old=(GameObject)Get(hud,"modal");Set(hud,"modal",null);if(old)old.SetActive(false);
                        try{hud.ShowBattle();Layout();}finally{if(old)Object.DestroyImmediate(old);}
                    }
                    View(new Vector2(1005,716));Show();
                    CheckVisibleActions(hud, "Desktop battle fits all initial actions without scrolling at " + scale);
                    var stage=(LumenBattlePresentation)Get(hud,"battlePresentation");GameObject retained=stage.Stage;
                    var view=((RectTransform)Get(hud,"body")).GetComponentsInChildren<RawImage>().Single(v=>v.name=="Live battle arena");
                    var battlePanel = (RectTransform)Get(hud, "modalPanel");
                    Require(battlePanel.anchorMin == Vector2.zero && battlePanel.anchorMax == Vector2.one
                        && battlePanel.offsetMin == Vector2.zero && battlePanel.offsetMax == Vector2.zero,
                        "The active battle fills the safe viewport instead of opening in a centered card.");
                    var actions=((RectTransform)Get(hud,"body")).GetComponentsInChildren<Button>();int serial=stage.Tracker.EventSerial;float clock=stage.EffectClock;
                    View(new Vector2(390,796));
                    Require(view.gameObject.activeInHierarchy && view.rectTransform.rect.height * scale >= 160,
                        "A desktop-to-portrait resize keeps a useful live arena on a tall phone: " + scale);
                    CheckVisibleActions(hud, "Portrait battle fits all initial actions without scrolling at " + scale);
                    Require(((RectTransform)Get(hud,"body")).GetComponentsInChildren<Button>().SequenceEqual(actions)
                        &&stage.Stage==retained&&stage.Tracker.EventSerial==serial&&stage.EffectClock==clock,
                        "Resize retains every real move/callback object and the same stage/event clock, rather than replacing a page under a pointer.");
                    CheckResizeActions(hud,scale);
                    var strike=actions.Single(b=>b.GetComponentInChildren<Text>().text.StartsWith(PetBattleRules.MoveLabel(PetBattleActionKind.Strike,"ember"),StringComparison.Ordinal));
                    type.GetMethod("InvokeNavigation").Invoke(fixture,new object[]{strike});Layout();
                    Require(game.BattleQuestionOpen&&game.PendingBattleMove==PetBattleActionKind.Strike&&game.BattleQuestion!=null,
                        "The retained actual signature button still opens its Strike question after resize, never a displaced Heal callback.");
                    var question=game.BattleQuestion;var questionButtons=((RectTransform)Get(hud,"body")).GetComponentsInChildren<Button>();
                    Require(!((RectTransform)Get(hud,"body")).GetComponentsInChildren<RawImage>().Any(v=>v.name=="Live battle arena")&&stage.HasStage,
                        "The phone question hides its decorative preview while retaining the real stage for the confirmed result.");
                    View(new Vector2(844,342));
                    Require(game.BattleQuestion==question&&game.PendingBattleMove==PetBattleActionKind.Strike
                        &&((RectTransform)Get(hud,"body")).GetComponentsInChildren<Button>().SequenceEqual(questionButtons),
                        "Question rotation keeps the exact pending question/answer callbacks and never submits or replaces an action.");
                    Require(!((RectTransform)Get(hud, "battleTeams")).gameObject.activeSelf,
                        "Short landscape keeps the question in focus by folding the fighter cards away.");
                    CheckVisibleActions(hud, "Short landscape keeps all answers visible at " + scale, answersOnly: true);
                    // Use the actual shared rules to provide a confirmed result without invoking rewards or profile-file writes.
                    Round(save.PracticeBattle,PetBattleActionKind.Strike,PetBattleActionKind.Guard);
                    typeof(LumenGame).GetProperty("BattleQuestionOpen").SetValue(game,false);typeof(LumenGame).GetProperty("BattleQuestion").SetValue(game,null);
                    View(new Vector2(390,796));Show();
                    var resumed=((RectTransform)Get(hud,"body")).GetComponentsInChildren<RawImage>().Single(v=>v.name=="Live battle arena");
                    Require(stage.Stage==retained&&resumed.gameObject.activeInHierarchy&&stage.Tracker.EventSerial==serial+1,
                        "Returning from the question restores the same live3Dstage on a tall phone and observes its one actual resolved round.");
                    stage.Advance(.05f);clock=stage.EffectClock;serial=stage.Tracker.EventSerial;
                    View(new Vector2(320,520));Require(!resumed.gameObject.activeInHierarchy&&stage.HasStage,"A short phone hides3D immediately without destroying the retained stage.");
                    View(new Vector2(1005,716));
                    float restoredHeight = resumed.rectTransform.rect.height * scale;
                    Require(resumed.gameObject.activeInHierarchy && restoredHeight >= 96,
                        "Returning to desktop restores a visible preview at " + scale + " scale: " + restoredHeight + " CSS pixels.");
                    Require(stage.Stage == retained && stage.Tracker.EventSerial == serial && stage.EffectClock == clock,
                        "Restoring the preview keeps the same stage, event and animation clock.");
                    CheckVisibleActions(hud, "Desktop battle keeps its actions visible after returning at " + scale);
                    Require(save.Profile.Progress.XP==0&&save.Profile.Progress.Coins==0&&save.Purchases.Count==0,
                        "The resize/question lifecycle regression never grants learning rewards, submits an answer or writes a user profile.");
                }
                finally{((IDisposable)fixture).Dispose();}
            }
        }
        private static void CheckVisibleActions(LumenHud hud, string context, bool answersOnly = false)
        {
            var body = (RectTransform)Get(hud, "body");
            var scroll = body.GetComponentInParent<LumenScrollRect>();
            scroll.Rebuild(CanvasUpdate.PostLayout);
            scroll.verticalNormalizedPosition = 1;
            foreach (var button in body.GetComponentsInChildren<Button>())
            {
                if (answersOnly && !button.name.StartsWith("Answer ", StringComparison.Ordinal)) continue;
                Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport, button.transform);
                Require(bounds.min.y >= scroll.viewport.rect.yMin - 1 && bounds.max.y <= scroll.viewport.rect.yMax + 1,
                    context + ": " + button.GetComponentInChildren<Text>().text);
            }
        }
        private static void CheckResizeActions(LumenHud hud,float scale)
        {
            var body=(RectTransform)Get(hud,"body");var scroll=body.GetComponentInParent<LumenScrollRect>();scroll.Rebuild(CanvasUpdate.PostLayout);
            foreach(var button in body.GetComponentsInChildren<Button>())
            {
                var rect=(RectTransform)button.transform;
                Require(rect.rect.width*scale>=43.5f&&rect.rect.height*scale>=43.5f,"Tall-phone battle keeps44CSS real action targets after resize.");
                Bounds b=RectTransformUtility.CalculateRelativeRectTransformBounds(body,rect);float hidden=Mathf.Max(0,body.rect.height-scroll.viewport.rect.height);
                scroll.verticalNormalizedPosition=hidden>.001f?1-Mathf.Clamp(body.rect.yMax-b.center.y-scroll.viewport.rect.height*.5f,0,hidden)/hidden:1;
                Canvas.ForceUpdateCanvases();Bounds visible=RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport,rect);
                Require(visible.min.y>=scroll.viewport.rect.yMin-1&&visible.max.y<=scroll.viewport.rect.yMax+1,"Every retained move/switch/details action remains fully scroll-reachable with the larger phone arena.");
            }
            scroll.verticalNormalizedPosition=1;
        }

        private static object Get(object target, string field) => target.GetType().GetField(field, Private).GetValue(target);
        private static void Set(object target, string field, object value) => target.GetType().GetField(field, Private).SetValue(target, value);
        private static object Call(object target, string method, params object[] args) => target.GetType().GetMethod(method, Private).Invoke(target, args);
        private static void Require(bool value, string message)
        { checks++; if (!value) throw new InvalidOperationException("Battle presentation validation: " + message); }
    }
}
#endif
