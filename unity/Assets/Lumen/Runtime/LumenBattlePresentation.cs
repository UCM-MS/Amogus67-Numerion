using System;
using System.Collections.Generic;
using Lumen.Core;
using Lumen.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
#if !UNITY_WEBGL
using UnityEngine.Rendering.HighDefinition;
#endif

namespace Lumen.Runtime
{
    /// <summary>Retained off-world rendering of the two actual fighters; battle rules remain completely external.</summary>
    public sealed partial class LumenBattlePresentation : MonoBehaviour
    {
        public const int PreviewLayer = 30;
        public const int MaximumTargetWidth = BattleArenaLayout.DesktopTargetWidth, MaximumTargetHeight = BattleArenaLayout.DesktopTargetHeight;
        public const float RestGroundY = .025f;
        private const float ArenaVerticalFrame = 1.10f, ArenaHorizontalFrame = 3.24f;
        private const float ArenaRoomWidth = 34f;
        private static readonly Vector3 CameraHome = new Vector3(0, 2.4f, 7.5f);
        private sealed class Actor
        {
            public Transform Root;
            public CompanionModelMotion Motion;
            public ChronicleBossRig ChronicleRig;
            public string Species;
            public bool Defeated;
            public MeshRenderer[] Renderers;
            public Color[] Colors;
            // Native Unity objects must be allocated after the component has been constructed.
            public MaterialPropertyBlock Flash;
            public float LastFlash = -1;
            public float RestHeight;
            public bool Positioned;
        }
        private readonly Actor[] actors = { new Actor(), new Actor() };
        private readonly Dictionary<Light, int> sceneLights = new Dictionary<Light, int>();
        private readonly List<Mesh> ownedMeshes = new List<Mesh>(7);
        private readonly BattlePresentationTracker tracker = new BattlePresentationTracker();
        private GameObject stage;
        private Camera arenaCamera;
        private RenderTexture target;
        private RawImage surface;
        private Text leftNumber, rightNumber;
        private int viewerSide, seenSerial = -1;
        private bool reducedMotion, playbackPending;
        private float effectClock = 10;
        private float frameSize = ArenaVerticalFrame;
        private readonly Image[] healthBars = new Image[2];
        private readonly BattleVisualCue[] pendingSound = new BattleVisualCue[2], sentSound = new BattleVisualCue[2];
        private readonly string[] impactText = new string[2];
        private LumenBattleEffects effects;
#if !UNITY_WEBGL
        private VolumeProfile exposureProfile;
#endif
        public BattlePresentationTracker Tracker => tracker;
        public bool HasStage => stage;
        public bool HasTarget => target;
        public Camera PreviewCamera => arenaCamera;
        public GameObject Stage => stage;
        public int ViewerSide => viewerSide;
        public float EffectClock => effectClock;
        public LumenBattleEffects Effects => effects;
        public bool IsRoundPlaybackBusy => playbackPending && !reducedMotion && effectClock < BattleVisualTiming.Recovery;
        public float RoundPlaybackRemaining => IsRoundPlaybackBusy ? Mathf.Max(0, BattleVisualTiming.Recovery - effectClock) : 0;
        public bool IsPlaybackBusyFor(string battleId) => IsRoundPlaybackBusy && string.Equals(battleId, tracker.BattleId, StringComparison.Ordinal);
        /// <summary>Fires once when the confirmed result has reached recovery; modal rebuilding cannot restart it.</summary>
        public event Action RoundPlaybackCompleted;
        public void BindHealthBar(Image fill, int canonicalSide)
        {
            if (canonicalSide < 0 || canonicalSide > 1) return;
            healthBars[canonicalSide] = fill; UpdateHealthBar(canonicalSide);
        }
        public float PresentedHP(int canonicalSide)
        {
            int current = tracker.CurrentHP(canonicalSide);
            if (reducedMotion || tracker.BattleId == null) return current;
            float progress = Mathf.Clamp01((effectClock - BattleVisualTiming.Impact) / (BattleVisualTiming.Recovery - BattleVisualTiming.Impact));
            return Mathf.Lerp(tracker.HPBeforeRound(canonicalSide), current, Mathf.SmoothStep(0, 1, progress));
        }
        private void UpdateHealthBar(int side)
        {
            if (!healthBars[side]) return;
            healthBars[side].fillAmount = Mathf.Clamp01(PresentedHP(side) / Mathf.Max(1, tracker.MaximumHP(side)));
        }
        /// <summary>Confirmed, deduplicated canonical side/cue at its presentation phase. Audio owners apply their volume/mute bus.</summary>
        public event Action<BattleVisualCue, int> BattleCuePresented;

        public void Observe(PetBattleState state)
        {
            string previous = tracker.BattleId;
            tracker.Observe(state);
            if (tracker.BattleId != previous)
            {
                effectClock = 10; playbackPending = false; seenSerial = tracker.EventSerial;
                Array.Clear(impactText, 0, impactText.Length);
                ReleaseStage();
            }
            if (tracker.EventSerial != seenSerial)
            {
                seenSerial = tracker.EventSerial; effectClock = 0;
                playbackPending = tracker.Cue(0) != BattleVisualCue.None || tracker.Cue(1) != BattleVisualCue.None;
                for (int side = 0; side < 2; side++)
                {
                    pendingSound[side] = tracker.Cue(side); sentSound[side] = BattleVisualCue.None;
                    int delta = tracker.HPDelta(side);
                    if ((pendingSound[side] & BattleVisualCue.Switch) != 0) impactText[side] = null;
                    else if ((pendingSound[side] & BattleVisualCue.ShieldBlock) != 0) impactText[side] = "BLOK";
                    else impactText[side] = delta != 0 ? (delta > 0 ? "+" : "") + delta + " HP" : null;
                }
            }
        }
        /// <summary>Also configures non-3D/mobile battle views, whose confirmed audio still follows the same retained clock.</summary>
        public void Observe(PetBattleState state, int side, bool reduceMotion)
        {
            viewerSide = Mathf.Clamp(side, 0, 1); reducedMotion = reduceMotion; Observe(state);
        }
        public void Bind(RawImage view, Text left, Text right, PetBattleState state, int side, bool reduceMotion,
            WildBattleBiome biome = WildBattleBiome.None, int storyChapter = -1)
        {
            if (stage && (fieldBiome != biome || chronicleChapter != storyChapter)) ReleaseStage();
            fieldBiome = biome;
            chronicleChapter = storyChapter;
            Observe(state, side, reduceMotion);
            if (surface && surface != view) surface.texture = null;
            surface = view; leftNumber = left; rightNumber = right;
            if (!surface || !PetBattleRules.IsValidState(state)) { HidePreview(); return; }
            surface.raycastTarget = false; EnsureStage();
            SetChronicleBossSnapshot(state);
            for (int slot = 0; slot < 2; slot++)
            {
                EnsureActor(slot, tracker.Species(slot)); actors[slot].Defeated = tracker.CurrentHP(slot) <= 0;
            }
            UpdateTarget(); Advance(0);
        }
        public void HidePreview()
        {
            if (surface) surface.texture = null;
            surface = null; leftNumber = rightNumber = null;
            if (arenaCamera) arenaCamera.enabled = false;
        }

        private void EnsureStage()
        {
            if (stage) return;
            stage = new GameObject("Numerion temporary battle presentation") { layer = PreviewLayer, hideFlags = HideFlags.DontSave };
            stage.transform.position = new Vector3(0, -14000, 0);
            foreach (Light light in FindObjectsByType<Light>())
                if (light && light.gameObject.scene.IsValid()) { sceneLights[light] = light.cullingMask; light.cullingMask &= ~(1 << PreviewLayer); }
            var cameraObject = new GameObject("Battle presentation camera") { layer = PreviewLayer };
            cameraObject.transform.SetParent(stage.transform, false); cameraObject.transform.localPosition = CameraHome;
            cameraObject.transform.LookAt(stage.transform.position + new Vector3(0, .74f, 0));
            arenaCamera = cameraObject.AddComponent<Camera>(); arenaCamera.enabled=false; arenaCamera.orthographic = true; arenaCamera.orthographicSize = ArenaVerticalFrame;
            arenaCamera.cullingMask = 1 << PreviewLayer; arenaCamera.nearClipPlane = .1f; arenaCamera.farClipPlane = 18;
            bool prologue = AcademyPrologue.IsBattle(tracker.BattleId);
            bool wilderness = fieldBiome != WildBattleBiome.None;
            arenaCamera.clearFlags = CameraClearFlags.SolidColor;
            arenaCamera.backgroundColor = HasChronicleBossScenery ? ChronicleBossSky()
                : chronicleChapter >= 0 ? ChronicleSky()
                : wilderness ? FieldSky(fieldBiome)
                : prologue ? new Color(.17f, .085f, .24f) : new Color(.30f, .57f, .63f);
            arenaCamera.allowHDR = true; arenaCamera.allowMSAA = false; arenaCamera.depth = -11;
#if !UNITY_WEBGL
            var data = cameraObject.AddComponent<HDAdditionalCameraData>(); data.clearColorMode = HDAdditionalCameraData.ClearColorMode.Color;
            data.backgroundColorHDR = arenaCamera.backgroundColor; data.volumeLayerMask = 1 << PreviewLayer;
            data.antialiasing = HDAdditionalCameraData.AntialiasingMode.FastApproximateAntialiasing; data.customRenderingSettings = true;
            data.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)FrameSettingsField.RayTracing] = true;
            data.renderingPathCustomFrameSettings.SetEnabled(FrameSettingsField.RayTracing, false);
            exposureProfile = ScriptableObject.CreateInstance<VolumeProfile>(); exposureProfile.name = "Temporary battle exposure";
            var volume = stage.AddComponent<Volume>(); volume.isGlobal = true; volume.priority = 1001; volume.sharedProfile = exposureProfile;
            var exposure = exposureProfile.Add<Exposure>(true); exposure.mode.Override(ExposureMode.Fixed); exposure.fixedExposure.Override(7.3f);
#endif
            AddLight("Arena key", new Vector3(-2.8f, 4.2f, 4), prologue ? new Color(.98f, .76f, .91f) : new Color(1, .92f, .78f), true);
            Color rim = HasChronicleBossScenery ? Color.Lerp(ChronicleBossAccent(), Color.white, .45f)
                : prologue ? new Color(.63f, .69f, 1) : new Color(.50f, .88f, 1);
            AddLight("Arena rim", new Vector3(2.8f, 2.6f, -2.8f), rim, false);
            if (HasChronicleBossScenery) BuildChronicleBossCourt();
            else if (chronicleChapter >= 0) BuildChronicleCourt();
            else if (wilderness) BuildWildClearing();
            else BuildCourtyard(prologue);
            if (prologue) BuildPrologueGate();
            effects = new LumenBattleEffects(stage.transform, PreviewLayer);
        }

        private void BuildCourtyard(bool prologue)
        {
            var stone = new CampusMeshDraft();
            var brass = new CampusMeshDraft();
            var slate = new CampusMeshDraft();
            var ridge = new CampusMeshDraft();
            var glass = new CampusMeshDraft();
            stone.Box(new Vector3(0, -.16f, 2.3f), new Vector3(ArenaRoomWidth, .25f, 9.7f));
            stone.Box(new Vector3(0, .01f, -2.42f), new Vector3(ArenaRoomWidth, .12f, .28f));
            brass.Box(new Vector3(0, .077f, -2.41f), new Vector3(ArenaRoomWidth, .014f, .048f));
            // Two nested altitude silhouettes leave the center of the overlook open.
            Horizon(ridge, -6.2f, .59f, .05f);
            Horizon(slate, -4.8f, .28f, .85f);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int column = 0; column < 4; column++)
                {
                    float x = side * (3.36f + column * 2.75f);
                    stone.Box(new Vector3(x, .52f, -1.96f), new Vector3(.19f, 1.10f, .27f));
                    stone.Box(new Vector3(x, .06f, -1.96f), new Vector3(.38f, .19f, .48f));
                    stone.Box(new Vector3(x, 1.12f, -1.96f), new Vector3(.34f, .15f, .39f));
                    slate.Box(new Vector3(x, .55f, -1.816f), new Vector3(.115f, .73f, .023f));
                    glass.Rock(new Vector3(x, 1.22f, -1.96f), new Vector3(.105f, .17f, .105f), .20f);
                    brass.Box(new Vector3(x, .25f, -1.802f), new Vector3(.072f, .34f, .018f));
                    brass.Box(new Vector3(x, .86f, -1.802f), new Vector3(.072f, .085f, .018f));
                }
                float xHome = side * 1.8f;
                slate.Fan(new Vector3(xHome, -.014f, 0), 1.26f, .83f, 0);
                slate.Fan(new Vector3(xHome, .012f, .025f), .64f, .59f, 1);
                PlanarBand(brass, new Vector3(xHome, .003f, 0), 1.10f, 1.16f, .83f, 24);
                PlanarBand(glass, new Vector3(xHome, .006f, 0), .94f, .97f, .83f, 24, true);
                for (int mark = 0; mark < 8; mark++)
                {
                    float angle = mark * Mathf.PI / 4;
                    brass.Rock(new Vector3(xHome + Mathf.Sin(angle) * 1.25f, .005f, Mathf.Cos(angle) * 1.01f),
                        new Vector3(.035f, .014f, .061f), angle);
                }
                // Low lamps behind the outer shoulders give the stage a recognizable edge at phone aspect ratios.
                stone.Box(new Vector3(side * 2.82f, .135f, -.97f), new Vector3(.27f, .34f, .27f));
                glass.Rock(new Vector3(side * 2.82f, .33f, -.97f), new Vector3(.083f, .14f, .082f), .35f);
            }
            PlanarBand(brass, new Vector3(0, .006f, 0), .58f, .63f, .82f, 24);
            for (int mark = 0; mark < 8; mark++)
            {
                float angle = mark * Mathf.PI / 4;
                Vector3 center = new Vector3(0, .007f, 0);
                Vector3 tip = center + new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle)) * (mark % 2 == 0 ? .50f : .33f);
                Vector3 edge = new Vector3(Mathf.Cos(angle), 0, -Mathf.Sin(angle)) * .068f;
                brass.Triangle(center - edge, tip, center + edge, true);
            }
            if (!prologue)
            {
                Vector3 center = new Vector3(0, .54f, -1.96f);
                UprightBand(brass, center, .51f, .55f);
                UprightBand(glass, center + Vector3.forward * .012f, .44f, .455f, true);
                glass.Rock(center + Vector3.forward * .05f, new Vector3(.10f, .19f, .041f), .48f);
            }
            MeshObject("Arena limestone and plinths", stone, prologue
                ? LumenMaterials.Get("prologue-stage-stone", new Color(.33f, .26f, .42f), .08f, .32f)
                : LumenMaterials.Get("battle-stage-stone", new Color(.36f, .52f, .54f), .06f, .44f));
            MeshObject("Arena bronze measuring inlay", brass, prologue
                ? LumenMaterials.Get("prologue-stage-inlay", new Color(.92f, .51f, .34f), .26f, .45f, .14f)
                : LumenMaterials.Get("battle-stage-inlay", new Color(.93f, .72f, .40f), .28f, .5f, .18f));
            MeshObject("Arena slate and contact grounding", slate, prologue
                ? LumenMaterials.Get("prologue-stage-contact", new Color(.19f, .11f, .29f), 0, .27f)
                : LumenMaterials.Get("battle-stage-contact", new Color(.12f, .29f, .34f), 0, .26f));
            MeshObject("Arena distant island silhouette", ridge, prologue
                ? LumenMaterials.Get("prologue-stage-ridge", new Color(.34f, .20f, .46f), 0, .1f, .38f)
                : LumenMaterials.Get("battle-stage-ridge", new Color(.34f, .62f, .67f), 0, .1f, .47f));
            MeshObject("Arena compass crystal", glass, prologue
                ? LumenMaterials.Get("prologue-stage-crystal", new Color(.9f, .39f, .59f), .14f, .5f, .5f)
                : LumenMaterials.Get("battle-stage-crystal", new Color(.37f, .89f, .86f), .14f, .5f, .63f));
        }

        private static void Horizon(CampusMeshDraft draft, float z, float height, float seed)
        {
            for (int i = 0; i < 26; i++)
            {
                float x = -16 + i * 1.25f;
                float a = height * (.56f + .25f * Mathf.Sin(i * .83f + seed) + .15f * Mathf.Cos(i * 1.73f + seed));
                float b = height * (.56f + .25f * Mathf.Sin((i + 1) * .83f + seed) + .15f * Mathf.Cos((i + 1) * 1.73f + seed));
                draft.Quad(new Vector3(x, -1.8f, z), new Vector3(x + 1.25f, -1.8f, z),
                    new Vector3(x + 1.25f, b, z), new Vector3(x, a, z));
            }
        }

        private static void PlanarBand(CampusMeshDraft draft, Vector3 center, float inner, float outer, float depth, int segments, bool separated = false)
        {
            for (int segment = 0; segment < segments; segment++)
            {
                float a = segment * Mathf.PI * 2 / segments;
                float b = (segment + (separated ? .64f : 1f)) * Mathf.PI * 2 / segments;
                var from = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a) * depth);
                var to = new Vector3(Mathf.Sin(b), 0, Mathf.Cos(b) * depth);
                draft.Quad(center + from * inner, center + from * outer, center + to * outer, center + to * inner);
            }
        }

        private static void UprightBand(CampusMeshDraft draft, Vector3 center, float inner, float outer, bool separated = false)
        {
            const int segments = 32;
            for (int segment = 0; segment < segments; segment++)
            {
                float a = segment * Mathf.PI * 2 / segments;
                float b = (segment + (separated ? .68f : 1f)) * Mathf.PI * 2 / segments;
                var from = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                var to = new Vector3(Mathf.Cos(b), Mathf.Sin(b), 0);
                draft.Quad(center + from * inner, center + from * outer, center + to * outer, center + to * inner);
            }
        }

        private Transform MeshObject(string title, CampusMeshDraft geometry, Material material)
        {
            var item = new GameObject(title) { layer = PreviewLayer }; item.transform.SetParent(stage.transform, false);
            Mesh mesh = geometry.ToMesh(title); ownedMeshes.Add(mesh);
            item.AddComponent<MeshFilter>().sharedMesh = mesh; item.AddComponent<MeshRenderer>().sharedMaterial = material;
            SetLayer(item.transform);
            return item.transform;
        }
        private void AddLight(string title, Vector3 position, Color tint, bool key)
        {
            var holder = new GameObject(title) { layer = PreviewLayer }; holder.transform.SetParent(stage.transform, false); holder.transform.localPosition = position;
            var light = holder.AddComponent<Light>(); light.type = LightType.Point; light.range = 15; light.cullingMask = 1 << PreviewLayer;
            light.color = tint; light.shadows = LightShadows.None;
#if UNITY_WEBGL
            light.intensity = key ? 2.6f : 1.55f;
#else
            light.lightUnit = LightUnit.Candela; light.intensity = key ? 2600 : 1450; holder.AddComponent<HDAdditionalLightData>();
#endif
        }
        private void EnsureActor(int side, string species)
        {
            Actor actor = actors[side]; if (actor.Root && actor.Species == species) return;
            if (actor.Root) { actor.Root.gameObject.SetActive(false); DestroyOwned(actor.Root.gameObject); }
            var definition = CompanionRules.Find(species);
            actor.ChronicleRig = side != viewerSide ? ChronicleBossRig.Build(stage.transform, chronicleChapter, species, ownedMeshes) : null;
            actor.Root = actor.ChronicleRig?.Root ?? CompanionModels.Build(stage.transform, definition.Visual,
                side == viewerSide ? new Color(.91f, .67f, .30f) : new Color(.43f, .72f, .79f));
            float size = side != viewerSide && AcademyPrologue.IsBattle(tracker.BattleId) ? 1.44f : 1f;
            if (side != viewerSide && chronicleChapter == 2 && actor.ChronicleRig == null) size = 1.23f;
            actor.Root.localScale *= size;
            actor.Species = species;
            actor.Motion = actor.Root.GetComponent<CompanionModelMotion>();
            if (actor.Motion) actor.Motion.ExternalDriver = true;
            actor.LastFlash = -1; actor.Positioned = false;
            actor.Flash ??= new MaterialPropertyBlock();
            actor.Renderers = actor.Root.GetComponentsInChildren<MeshRenderer>(); actor.Colors = new Color[actor.Renderers.Length];
            actor.RestHeight = RestGroundY + (actor.ChronicleRig == null && definition.Visual == 8 ? .16f : 0)
                - size * MinimumRestY(actor.Root, actor.Renderers);
            for (int i = 0; i < actor.Renderers.Length; i++)
            {
                var material = actor.Renderers[i].sharedMaterial;
                actor.Colors[i] = material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor") : material.color;
            }
            SetLayer(actor.Root);
        }
        private static float MinimumRestY(Transform root, MeshRenderer[] renderers)
        {
            float minimum = float.PositiveInfinity;
            foreach (var renderer in renderers)
            {
                // Measure the actual resting meshes in actor-local space, avoiding precision loss14km below the world.
                Matrix4x4 matrix = Matrix4x4.identity; Transform node = renderer.transform;
                while (node && node != root)
                {
                    matrix = Matrix4x4.TRS(node.localPosition, node.localRotation, node.localScale) * matrix;
                    node = node.parent;
                }
                Bounds bounds = renderer.localBounds;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 point = bounds.center + Vector3.Scale(bounds.extents,
                        new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1));
                    minimum = Mathf.Min(minimum, matrix.MultiplyPoint3x4(point).y);
                }
            }
            return float.IsFinite(minimum) ? minimum : -.555f;
        }
        private void LateUpdate()
        {
            if (chronicleCutaway) { AdvanceChronicleShot(Time.unscaledDeltaTime); return; }
            if (!stage || !surface || !surface.gameObject.activeInHierarchy)
            { if (arenaCamera) arenaCamera.enabled = false; Advance(Time.unscaledDeltaTime); return; }
            UpdateTarget(); Advance(Time.unscaledDeltaTime);
        }
        private void DispatchPresentedAudio()
        {
            if (WorldAnimation.Frozen) return;
            for (int side = 0; side < 2; side++)
            {
                BattleVisualCue unsent = pendingSound[side] & ~sentSound[side];
                const BattleVisualCue contactCues = BattleVisualCue.Hit | BattleVisualCue.ShieldBlock | BattleVisualCue.ShieldBreak | BattleVisualCue.Defeat;
                BattleVisualCue ready = unsent & ~(BattleVisualCue.Strike | contactCues | BattleVisualCue.Finish);
                if (reducedMotion || effectClock >= BattleVisualTiming.Release) ready |= unsent & BattleVisualCue.Strike;
                if (reducedMotion || effectClock >= BattleVisualTiming.Impact) ready |= unsent & contactCues;
                if (reducedMotion || effectClock >= BattleVisualTiming.Recovery) ready |= unsent & BattleVisualCue.Finish;
                if (ready == BattleVisualCue.None) continue;
                // Mark before invoking an owner callback so re-entrant/duplicate binds cannot replay it.
                sentSound[side] |= ready;
                // The result belongs to the whole duel even though the visual cue is on both sides.
                if (side != viewerSide) ready &= ~BattleVisualCue.Finish;
                if (ready != BattleVisualCue.None) BattleCuePresented?.Invoke(ready, side);
            }
        }
        public void Advance(float deltaTime)
        {
            if (!float.IsFinite(deltaTime) || deltaTime < 0) return;
            bool still = reducedMotion || WorldAnimation.Frozen;
            if (!still) effectClock += Mathf.Min(deltaTime, .05f);
            DispatchPresentedAudio();
            UpdateHealthBar(0); UpdateHealthBar(1);
            if (playbackPending && !WorldAnimation.Frozen && (reducedMotion || effectClock >= BattleVisualTiming.Recovery))
            { playbackPending = false; RoundPlaybackCompleted?.Invoke(); }
            if (!stage) return;
            AnimatePrologueGate(deltaTime, still);
            AnimateChronicleCourt(deltaTime, still);
            AnimateChronicleBossScene(deltaTime, still);
            UpdateCameraPose();
            for (int side = 0; side < 2; side++)
            {
                Actor actor = actors[side]; if (!actor.Root || WorldAnimation.Frozen && actor.Positioned) continue;
                // The camera looks from +Z: its screen-left is world +X.
                bool left = side == viewerSide; Vector3 position = new Vector3(left ? 1.8f : -1.8f, actor.RestHeight, 0);
                BattleVisualCue cue = tracker.Cue(side); CompanionPose pose = CompanionPose.Idle;
                float tilt = 0;
                bool striking = (cue & (BattleVisualCue.Strike | BattleVisualCue.Switch)) == BattleVisualCue.Strike;
                bool contact = effectClock >= BattleVisualTiming.Impact;
                if (!still)
                {
                    float swing = striking ? effectClock < BattleVisualTiming.Release ? 0 : !contact
                        ? Mathf.SmoothStep(0, 1, (effectClock - BattleVisualTiming.Release) / (BattleVisualTiming.Impact - BattleVisualTiming.Release))
                        : 1 - Mathf.SmoothStep(0, 1, (effectClock - BattleVisualTiming.Impact) / (BattleVisualTiming.Recovery - BattleVisualTiming.Impact)) : 0;
                    bool hitCurrentPet = (cue & (BattleVisualCue.Hit | BattleVisualCue.Switch)) == BattleVisualCue.Hit;
                    float recoil = hitCurrentPet && contact && effectClock < .74f
                        ? Mathf.Sin(Mathf.PI * Mathf.Clamp01((effectClock - BattleVisualTiming.Impact) / .32f)) : 0;
                    float brace = (cue & (BattleVisualCue.Guard | BattleVisualCue.Switch)) == BattleVisualCue.Guard ? 1 - Mathf.SmoothStep(0, 1, (effectClock - .72f) / .18f)
                        : striking && effectClock < BattleVisualTiming.Release ? Mathf.Sin(Mathf.PI * effectClock / BattleVisualTiming.Release) : 0;
                    if ((cue & BattleVisualCue.ShieldBreak) != 0 && contact) brace *= 1 - Mathf.Clamp01((effectClock - BattleVisualTiming.Impact) / .30f);
                    if (actor.Motion) actor.Motion.SetBattleIntent(swing, recoil, brace);
                    // The feet plant before a release; HP reactions wait for visual contact.
                    // Rule resolution is already final: this is only a readable illustration of that result.
                    if (actor.Defeated && contact) pose = CompanionPose.Defeat;
                    else if (striking && effectClock < BattleVisualTiming.Impact) pose = effectClock < BattleVisualTiming.Release ? CompanionPose.Guard : CompanionPose.Strike;
                    else if (effectClock < .9f && (cue & BattleVisualCue.Switch) != 0) pose = CompanionPose.Jump;
                    else if (contact && effectClock < .9f && (cue & BattleVisualCue.Hit) != 0) pose = CompanionPose.Hit;
                    else if (effectClock < .9f && (cue & BattleVisualCue.Heal) != 0) pose = CompanionPose.Heal;
                    else if (effectClock < .9f && (cue & BattleVisualCue.Guard) != 0) pose = CompanionPose.Guard;
                    else if (effectClock < .9f && (cue & BattleVisualCue.Focus) != 0) pose = CompanionPose.Curious;
                    if (striking && effectClock < BattleVisualTiming.Recovery)
                    {
                        var style = LumenBattleEffects.AttackStyleFor(tracker.ActingSpecies(side));
                        float anticipation = effectClock < BattleVisualTiming.Release
                            ? Mathf.Sin(Mathf.PI * effectClock / BattleVisualTiming.Release) : 0;
                        float drive = style == BattleAttackStyle.Cinders ? .64f : style == BattleAttackStyle.Pulse ? .42f : .51f;
                        float lift = style == BattleAttackStyle.Cinders ? .23f : style == BattleAttackStyle.Pulse ? .04f : .17f;
                        position.x += (left ? -1 : 1) * (drive * swing - .11f * anticipation);
                        position.y += lift * Mathf.Sin(swing * Mathf.PI * .68f) - .042f * anticipation;
                        tilt = (left ? -1 : 1) * (7f * swing - 4f * anticipation);
                    }
                    if (contact && !actor.Defeated && (cue & (BattleVisualCue.Hit | BattleVisualCue.Switch)) == BattleVisualCue.Hit && effectClock < .74f)
                    {
                        float weight = Mathf.Lerp(.12f, .29f, Mathf.Clamp01(Mathf.Abs(tracker.HPDelta(side)) / 35f));
                        position.x += (left ? 1 : -1) * recoil * weight;
                        tilt += (left ? -1 : 1) * recoil * 10f;
                    }
                    if (!left && !actor.Defeated) AnimateChronicleBossActor(ref position, ref tilt, swing);
                    if (actor.ChronicleRig != null)
                        actor.ChronicleRig.Pose(chronicleClock, swing, recoil, brace, actor.Defeated && contact, false);
                    else actor.Motion.ApplyPose(deltaTime, pose, 1);
                }
                else if (actor.ChronicleRig != null) actor.ChronicleRig.Pose(0, 0, 0, 0, actor.Defeated, true);
                else actor.Motion.ResetPose();
                if (prologueArch) ApplyPrologueActorPath(ref position, ref tilt, left, still);
                actor.Root.localPosition = position; actor.Root.localRotation = Quaternion.Euler(0, left ? -55 : 55, tilt); actor.Positioned = true;
                float flash = !still && contact && effectClock < .64f && (cue & (BattleVisualCue.Hit | BattleVisualCue.Switch)) == BattleVisualCue.Hit
                    ? Mathf.Sin(Mathf.PI * Mathf.Clamp01((effectClock - BattleVisualTiming.Impact) / .22f)) * .38f : 0;
                if (Mathf.Abs(actor.LastFlash - flash) > .001f)
                {
                    actor.LastFlash = flash;
                    for (int r = 0; r < actor.Renderers.Length; r++)
                    {
                        if (!actor.Renderers[r]) continue;
                        actor.Flash.Clear();
                        if (flash > .001f) { Color color = Color.Lerp(actor.Colors[r], Color.white, flash); actor.Flash.SetColor("_BaseColor", color); actor.Flash.SetColor("_Color", color); }
                        actor.Renderers[r].SetPropertyBlock(actor.Flash);
                    }
                }
            }
            effects?.Refresh(tracker, viewerSide, effectClock, reducedMotion, WorldAnimation.Frozen);
            if (!WorldAnimation.Frozen) { UpdateNumber(leftNumber, viewerSide, still); UpdateNumber(rightNumber, 1 - viewerSide, still); }
        }
        private void UpdateCameraPose()
        {
            float push = 0;
            float focus = 0;
            if (!reducedMotion && effectClock > BattleVisualTiming.Release && effectClock < BattleVisualTiming.Recovery)
            {
                int leftDamage = Mathf.Max(0, -tracker.HPDelta(viewerSide));
                int rightDamage = Mathf.Max(0, -tracker.HPDelta(1 - viewerSide));
                int impact = Mathf.Max(leftDamage, rightDamage);
                float strength = Mathf.Clamp01(impact / 30f);
                float pulse = effectClock < BattleVisualTiming.Impact
                    ? Mathf.SmoothStep(0, 1, (effectClock - BattleVisualTiming.Release) / (BattleVisualTiming.Impact - BattleVisualTiming.Release))
                    : 1 - Mathf.SmoothStep(0, 1, (effectClock - BattleVisualTiming.Impact) / (BattleVisualTiming.Recovery - BattleVisualTiming.Impact));
                push = pulse * strength;
                focus = Math.Sign(leftDamage - rightDamage) * push * .08f;
            }
            // The lens changes only across a confirmed impact and follows the existing presentation clock.
            float size = frameSize * (1 - .058f * push);
            Vector3 position = CameraHome + new Vector3(focus, -.03f * push, 0);
            ShapeChronicleBattleShot(ref position, ref size);
            if (prologueArch)
            {
                Vector3 point = new Vector3(0, .74f, 0);
                ApplyPrologueCamera(ref position, ref size, ref point);
                arenaCamera.transform.localRotation = Quaternion.LookRotation(point - position);
            }
            if (arenaCamera.orthographicSize != size) arenaCamera.orthographicSize = size;
            if (arenaCamera.transform.localPosition != position) arenaCamera.transform.localPosition = position;
        }
        private void UpdateNumber(Text label, int side, bool still)
        {
            if (!label) return;
            string message = impactText[side];
            bool visible = message != null && (still || effectClock >= BattleVisualTiming.Impact && effectClock < BattleVisualTiming.NumberEnd);
            label.text = visible ? message : "";
            if (!visible) return;
            int delta = tracker.HPDelta(side);
            Color tint = delta < 0 ? LumenBattleEffects.DamageTint : delta > 0 ? LumenBattleEffects.RestoreTint : LumenBattleEffects.GuardTint;
            tint.a = still ? 1 : Mathf.Clamp01((BattleVisualTiming.NumberEnd - effectClock) / .35f); label.color = tint;
            if (arenaCamera && actors[side].Root)
            {
                Vector3 point = arenaCamera.WorldToViewportPoint(actors[side].Root.position + Vector3.up * .85f);
                var rect = label.rectTransform; rect.anchorMin = rect.anchorMax = new Vector2(Mathf.Clamp01(point.x), Mathf.Clamp(point.y, .2f, .85f));
                rect.anchoredPosition = Vector2.up * (still ? 0 : Mathf.Clamp01((effectClock - BattleVisualTiming.Impact) / .8f) * 14);
            }
        }
        public void RefreshTarget()
        {
            UpdateTarget();
            if (arenaCamera) UpdateCameraPose();
        }
        private void UpdateTarget()
        {
            if (!arenaCamera || !surface) return;
            Rect rect = surface.rectTransform.rect;
            if (!float.IsFinite(rect.width) || !float.IsFinite(rect.height) || rect.width < 10 || rect.height < 10)
            { arenaCamera.enabled = false; return; }
            // Camera geometry also stays correct during headless layout/whole-model visibility checks.
            arenaCamera.aspect = rect.width / rect.height;
            float minimumFrame = chronicleChapter >= 2 ? 1.30f : ArenaVerticalFrame;
            frameSize = Mathf.Max(minimumFrame, ArenaHorizontalFrame / arenaCamera.aspect);
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) { arenaCamera.enabled = false; return; }
            Canvas canvas = surface.canvas;
            bool touch = Application.isMobilePlatform;
#if UNITY_WEBGL && !UNITY_EDITOR
            touch = LumenWebPlatform.TouchViewport;
#endif
            var (width, height) = BattleArenaLayout.TargetPixels(rect.width, rect.height, canvas ? canvas.rootCanvas.scaleFactor : 1, touch);
            if (!target || target.width != width || target.height != height || !target.IsCreated())
            {
                ReleaseTarget();
                var descriptor = new RenderTextureDescriptor(width, height, RenderTextureFormat.ARGB32, 24);
                // HDRP smooths the resolved image with FXAA. The built-in renderer uses a hardware resolve when supported.
                if (GraphicsSettings.currentRenderPipeline == null)
                {
                    descriptor.msaaSamples = 2;
                    descriptor.msaaSamples = Mathf.Max(1, SystemInfo.GetRenderTextureSupportedMSAASampleCount(descriptor));
                }
                target = new RenderTexture(descriptor) { name = "Numerion retained battle target", hideFlags = HideFlags.DontSave, filterMode = FilterMode.Bilinear };
                if (!target.Create() && descriptor.msaaSamples > 1)
                {
                    DestroyOwned(target);
                    descriptor.msaaSamples = 1;
                    target = new RenderTexture(descriptor) { name = "Numerion retained battle target", hideFlags = HideFlags.DontSave, filterMode = FilterMode.Bilinear };
                    target.Create();
                }
                if (!target.IsCreated()) { arenaCamera.enabled = false; return; }
                arenaCamera.allowMSAA = target.antiAliasing > 1;
                arenaCamera.targetTexture = target;
            }
            surface.texture = target; arenaCamera.enabled = true;
        }
        private void ReleaseTarget()
        {
            if (surface) surface.texture = null;
            if (arenaCamera) arenaCamera.targetTexture = null;
            if (target) { target.Release(); DestroyOwned(target); target = null; }
        }
        public void ReleaseStage()
        {
            chronicleCutaway = false;
            Array.Clear(pendingSound, 0, pendingSound.Length); Array.Clear(sentSound, 0, sentSound.Length);
            healthBars[0] = healthBars[1] = null;
            HidePreview(); ReleaseTarget();
            effects?.Dispose(); effects = null;
            ResetPrologueGate();
            chronicleOrrery = null;
            chronicleBossScene = null;
            foreach (var pair in sceneLights) if (pair.Key) pair.Key.cullingMask = pair.Value;
            sceneLights.Clear();
            if (stage) { stage.SetActive(false); DestroyOwned(stage); stage = null; }
            arenaCamera = null;
            foreach (Actor actor in actors) { actor.Root = null; actor.Motion = null; actor.ChronicleRig = null; actor.Species = null; actor.Renderers = null; actor.Colors = null; }
            foreach (Mesh mesh in ownedMeshes) if (mesh) DestroyOwned(mesh); ownedMeshes.Clear();
#if !UNITY_WEBGL
            if (exposureProfile)
            {
                foreach (var component in exposureProfile.components) if (component) DestroyOwned(component);
                DestroyOwned(exposureProfile); exposureProfile = null;
            }
#endif
        }
        private static void SetLayer(Transform node)
        {
            node.gameObject.layer = PreviewLayer;
            var renderer = node.GetComponent<Renderer>();
            if (renderer)
            {
                renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
#if !UNITY_WEBGL
                renderer.rayTracingMode = UnityEngine.Experimental.Rendering.RayTracingMode.Off;
#endif
            }
            foreach (Transform child in node) SetLayer(child);
        }
        private static void DestroyOwned(UnityEngine.Object value) { if (Application.isPlaying) Destroy(value); else DestroyImmediate(value); }
        private void OnDisable() => ReleaseStage();
        private void OnDestroy() => ReleaseStage();
    }
}
