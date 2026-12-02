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

        [MenuItem("Numerion/Validate Battle Presentation")]
        public static void Run()
        {
            checks = layouts = 0; bool frozen = WorldAnimation.Frozen; WorldAnimation.Frozen = false;
            try
            {
                CheckSnapshots(); CheckStage(); CheckLayouts();
                Debug.Log("NUMERION_BATTLE_PRESENTATION_PASSED: " + checks + " checks / " + layouts
                    + " actual UI layouts; real core strike/guard/heal/focus/switch/KO/forfeit snapshots, exact net HP deltas, duplicate and stale poll suppression, loadout baselines, explicit skipped-round behavior, layer/light/camera/mesh release, reduced motion, compact questions/actions and44CSS controls. GPU appearance and physical devices require separate playtests.");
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
                string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../Artifacts/numerion-social-qa")); Directory.CreateDirectory(directory);
                File.WriteAllBytes(Path.Combine(directory, "battle-built-in-idle-0.15.0.png"), idle.EncodeToPNG());
                File.WriteAllBytes(Path.Combine(directory, "battle-built-in-strike-0.15.0.png"), action.EncodeToPNG());
                File.WriteAllBytes(Path.Combine(directory, "battle-built-in-impact-0.15.0.png"), impact.EncodeToPNG());
                File.WriteAllBytes(Path.Combine(directory, "battle-built-in-guard-heal-0.15.0.png"), support.EncodeToPNG());
                string report = "{\"status\":\"PASS\",\"actual_gpu_render\":true,\"engine\":\"" + Application.unityVersion
                    + "\",\"graphics\":\"" + SystemInfo.graphicsDeviceType + "\",\"width\":" + target.width + ",\"height\":" + target.height
                    + ",\"left_pet_color_pixels\":" + orange + ",\"right_pet_color_pixels\":" + plum + ",\"distinct_colors\":" + distinct.Count
                    + ",\"pixels_changed_after_real_round\":" + changed + ",\"strike_fx_visible_pixels\":" + actionFX + ",\"impact_fx_visible_pixels\":" + impactFX
                    + ",\"guard_heal_fx_visible_pixels\":" + supportFX + ",\"frames\":4,\"resolved_rounds\":" + state.RoundsResolved + ",\"rules_or_rewards_modified_by_presentation\":false}";
                File.WriteAllText(Path.Combine(directory, "battle-built-in-render-0.15.0.json"), report);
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
            camera.Render(); RenderTexture.active = target;
            var frame = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            frame.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false); frame.Apply(false); return frame;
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
            Require(tracker.HPDelta(0) == 0 && !Has(tracker, 0, BattleVisualCue.Heal), "Switching to a fresh pet must not invent healing from a different HP pool.");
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
            var ambiguous = Battle("presentation-ambiguous"); ambiguous.Teams[0].Fighter.Nickname = ambiguous.Teams[1].Fighter.Nickname = "Dvojča"; tracker.Observe(ambiguous);
            Round(ambiguous, PetBattleActionKind.Guard, PetBattleActionKind.QuickStrike);
            Require(tracker.Observe(ambiguous) && !Has(tracker, 1, BattleVisualCue.Guard), "Identical nicknames cannot attribute another pet's guard to the wrong actor.");
            Require(!tracker.Observe(null), "An absent state produces no presentation event.");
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
                var first = View("First battle view"); renderer.Bind(first, null, null, state, 0, false);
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
                Require(Vector3.Dot(ownerModel.transform.forward, opponentModel.transform.position - ownerModel.transform.position) > 0
                    && Vector3.Dot(opponentModel.transform.forward, ownerModel.transform.position - opponentModel.transform.position) > 0,
                    "Both actual model fronts face inward toward the opposing pet.");
                var owned = stage.GetComponentsInChildren<MeshFilter>().Select(m => m.sharedMesh).Where(m => m.name.StartsWith("Numerion campus / Arena", StringComparison.Ordinal)).Distinct().ToArray();
                Require(owned.Length == 3 && owned.Sum(m => m.vertexCount) < 6000,
                    "Three bounded original arena meshes provide architecture, brass inlay and contact grounding.");
                if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Require(!renderer.HasTarget && !camera.enabled, "Headless checks must not allocate a fake GPU target.");
                else
                {
                    var target = first.texture as RenderTexture;
                    Require(target && target.width <= LumenBattlePresentation.MaximumTargetWidth && target.height <= LumenBattlePresentation.MaximumTargetHeight,
                        "Real GPU target remains bounded independently of4K displays.");
                }
                Round(state, PetBattleActionKind.Strike, PetBattleActionKind.Guard); renderer.Bind(first, null, null, state, 0, false); renderer.Advance(.05f);
                var guarded = motions.Single(m => m.Style == CompanionRules.Find("astra").Visual);
                Require(guarded.Pose == CompanionPose.Guard, "The real guarded model shows its confirmed shield pose before a later hit reaction.");
                Require(camera.WorldToViewportPoint(ownerModel.transform.position).x > ownerIdleX && camera.WorldToViewportPoint(ownerModel.transform.position).x < .5f,
                    "Confirmed owner strike lunges toward the center while staying on the owner's screen half.");
                for (int i = 0; i < 6; i++) renderer.Advance(.05f);
                Require(guarded.Pose == CompanionPose.Hit, "The same real guarded model then reacts to actual remaining damage.");
                float clock = renderer.EffectClock; int serial = renderer.Tracker.EventSerial;
                var next = View("Rebuilt polling battle view"); renderer.Bind(next, null, null, Restore(Snapshot(state)), 0, false);
                Require(renderer.Stage == stage && renderer.PreviewCamera == camera, "Rebuilding the battle page retains the same actual stage and camera.");
                Require(renderer.EffectClock == clock && renderer.Tracker.EventSerial == serial && !first.texture, "A duplicate poll rebinds the surface without restarting effects or retaining the old target link.");
                renderer.Bind(next, null, null, state, 0, true); clock = renderer.EffectClock; renderer.Advance(.05f);
                Require(renderer.EffectClock == clock, "Reduced motion freezes the presentation phase.");
                WorldAnimation.Frozen = true; renderer.Bind(next, null, null, state, 0, false); renderer.Advance(.05f);
                Require(renderer.EffectClock == clock, "Global photo/reduced motion also freezes presentation time.");
                WorldAnimation.Frozen = false; renderer.HidePreview();
                Require(!camera.enabled && !next.texture && renderer.HasStage, "A question can hide rendering while retaining the bounded stage for the next resolved round.");
                renderer.ReleaseStage();
                Require(!renderer.HasStage && !renderer.HasTarget && !renderer.PreviewCamera && !next.texture, "Leaving the battle releases all rendering links.");
                Require(worldLight.cullingMask == originalMask && owned.All(m => !m), "Release restores exact world light masks and destroys all owned arena meshes.");
                renderer.ReleaseStage(); Require(worldLight.cullingMask == originalMask, "Repeated cleanup remains harmless.");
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
                foreach (Vector2 window in new[] { new Vector2(320, 568), new Vector2(844, 390), new Vector2(1024, 768), new Vector2(1280, 900), new Vector2(768, 1024) })
                    foreach (float scale in new[] { .85f, 1f, 1.2f })
                        foreach (bool answering in new[] { false, true })
                        {
                            layouts++; Vector2 viewport = window - new Vector2(0, 48);
                            var previous = (GameObject)Get(hud, "modal"); if (previous) Object.DestroyImmediate(previous); Set(hud, "modal", null);
                            Set(hud, "layoutPreviewSize", viewport); Set(hud, "interfaceScale", scale); root.GetComponent<RectTransform>().sizeDelta = viewport / scale;
                            Call(hud, "Open", "Kolo2 · Tréningový duel", "ARÉNA / MATEMATIKA"); var body = (RectTransform)Get(hud, "body");
                            Call(hud, "BuildBattleFrame", body, state, 0, answering ? "VYRIEŠ ÚLOHU" : "VYBER ŤAH");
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
        private static object Get(object target, string field) => target.GetType().GetField(field, Private).GetValue(target);
        private static void Set(object target, string field, object value) => target.GetType().GetField(field, Private).SetValue(target, value);
        private static object Call(object target, string method, params object[] args) => target.GetType().GetMethod(method, Private).Invoke(target, args);
        private static void Require(bool value, string message)
        { checks++; if (!value) throw new InvalidOperationException("Battle presentation validation: " + message); }
    }
}
#endif
