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
    public sealed class LumenBattlePresentation : MonoBehaviour
    {
        public const int PreviewLayer = 30;
        public const int MaximumTargetWidth = 768, MaximumTargetHeight = 384;
        public const float RestGroundY = .025f;
        private sealed class Actor
        {
            public Transform Root;
            public CompanionModelMotion Motion;
            public string Species;
            public bool Defeated;
            public MeshRenderer[] Renderers;
            public Color[] Colors;
            // Native Unity objects must be allocated after the component has been constructed.
            public MaterialPropertyBlock Flash;
            public float LastFlash = -1;
            public float RestHeight;
        }
        private readonly Actor[] actors = { new Actor(), new Actor() };
        private readonly Dictionary<Light, int> sceneLights = new Dictionary<Light, int>();
        private readonly List<Mesh> ownedMeshes = new List<Mesh>(3);
        private readonly BattlePresentationTracker tracker = new BattlePresentationTracker();
        private GameObject stage;
        private Camera arenaCamera;
        private RenderTexture target;
        private RawImage surface;
        private Text leftNumber, rightNumber;
        private int viewerSide, seenSerial = -1;
        private bool reducedMotion;
        private float effectClock = 10;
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
        /// <summary>Confirmed, deduplicated canonical side/cue. Audio owners apply their own volume/mute bus.</summary>
        public event Action<BattleVisualCue, int> BattleCuePresented;

        public void Observe(PetBattleState state)
        {
            string previous = tracker.BattleId;
            tracker.Observe(state);
            if (tracker.BattleId != previous) { effectClock = 10; seenSerial = tracker.EventSerial; ReleaseStage(); }
            if (tracker.EventSerial != seenSerial)
            {
                seenSerial = tracker.EventSerial; effectClock = 0;
                for (int side = 0; side < 2; side++)
                {
                    BattleVisualCue cue = tracker.Cue(side);
                    if (cue != BattleVisualCue.None) BattleCuePresented?.Invoke(cue, side);
                }
            }
        }
        public void Bind(RawImage view, Text left, Text right, PetBattleState state, int side, bool reduceMotion)
        {
            Observe(state); viewerSide = Mathf.Clamp(side, 0, 1); reducedMotion = reduceMotion;
            if (surface && surface != view) surface.texture = null;
            surface = view; leftNumber = left; rightNumber = right;
            if (!surface || !PetBattleRules.IsValidState(state)) { HidePreview(); return; }
            surface.raycastTarget = false; EnsureStage();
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
            foreach (Light light in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (light && light.gameObject.scene.IsValid()) { sceneLights[light] = light.cullingMask; light.cullingMask &= ~(1 << PreviewLayer); }
            var cameraObject = new GameObject("Battle presentation camera") { layer = PreviewLayer };
            cameraObject.transform.SetParent(stage.transform, false); cameraObject.transform.localPosition = new Vector3(0, 2.5f, 7);
            cameraObject.transform.LookAt(stage.transform.position + new Vector3(0, .60f, 0));
            arenaCamera = cameraObject.AddComponent<Camera>(); arenaCamera.enabled=false; arenaCamera.orthographic = true; arenaCamera.orthographicSize = 1.45f;
            arenaCamera.cullingMask = 1 << PreviewLayer; arenaCamera.nearClipPlane = .1f; arenaCamera.farClipPlane = 18;
            arenaCamera.clearFlags = CameraClearFlags.SolidColor; arenaCamera.backgroundColor = new Color(.035f, .055f, .07f);
            arenaCamera.allowHDR = true; arenaCamera.allowMSAA = false; arenaCamera.depth = -11;
#if !UNITY_WEBGL
            var data = cameraObject.AddComponent<HDAdditionalCameraData>(); data.clearColorMode = HDAdditionalCameraData.ClearColorMode.Color;
            data.backgroundColorHDR = arenaCamera.backgroundColor; data.volumeLayerMask = 1 << PreviewLayer;
            data.antialiasing = HDAdditionalCameraData.AntialiasingMode.None; data.customRenderingSettings = true;
            data.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)FrameSettingsField.RayTracing] = true;
            data.renderingPathCustomFrameSettings.SetEnabled(FrameSettingsField.RayTracing, false);
            exposureProfile = ScriptableObject.CreateInstance<VolumeProfile>(); exposureProfile.name = "Temporary battle exposure";
            var volume = stage.AddComponent<Volume>(); volume.isGlobal = true; volume.priority = 1001; volume.sharedProfile = exposureProfile;
            var exposure = exposureProfile.Add<Exposure>(true); exposure.mode.Override(ExposureMode.Fixed); exposure.fixedExposure.Override(7.3f);
#endif
            AddLight("Arena key", new Vector3(-3, 4, 4), new Color(1, .90f, .73f), true);
            AddLight("Arena fill", new Vector3(3, 3, 2), new Color(.61f, .78f, .91f), false);
            var stone = new CampusMeshDraft(); var inlay = new CampusMeshDraft(); var contact = new CampusMeshDraft();
            stone.Box(new Vector3(0, -.16f, 0), new Vector3(11, .25f, 6));
            // Quiet architectural framing and measured seams, kept behind the actors' readable silhouettes.
            stone.Box(new Vector3(0, .10f, -2.3f), new Vector3(10, .24f, .30f));
            stone.Box(new Vector3(0, .26f, -2.6f), new Vector3(10, .22f, .32f));
            inlay.Box(new Vector3(0, .225f, -2.3f), new Vector3(9.6f, .025f, .055f));
            for (int seam = -4; seam <= 4; seam++)
                inlay.Box(new Vector3(seam * 1.05f, -.026f, -1.6f), new Vector3(.012f, .012f, 2.5f));
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -1.8f : 1.8f;
                stone.Fan(new Vector3(x, -.015f, 0), 1.2f, 1, i * 3);
                contact.Fan(new Vector3(x, .012f, .02f), .56f, .65f, 0);
                for (int tick = 0; tick < 16; tick++)
                {
                    float a = tick * Mathf.PI / 8;
                    inlay.Rock(new Vector3(x + Mathf.Sin(a) * 1.1f, .005f, Mathf.Cos(a) * 1.1f), new Vector3(.035f, .012f, .07f), a);
                }
            }
            MeshObject("Arena limestone and plinths", stone, LumenMaterials.Get("battle-stage-stone", new Color(.32f, .38f, .37f), .05f, .36f));
            MeshObject("Arena bronze measuring inlay", inlay, LumenMaterials.Get("battle-stage-inlay", new Color(.71f, .57f, .34f), .45f, .5f));
            MeshObject("Arena contact grounding", contact, LumenMaterials.Get("battle-stage-contact", new Color(.105f, .14f, .145f), 0, .15f));
            effects = new LumenBattleEffects(stage.transform, PreviewLayer);
        }
        private void MeshObject(string title, CampusMeshDraft geometry, Material material)
        {
            var item = new GameObject(title) { layer = PreviewLayer }; item.transform.SetParent(stage.transform, false);
            Mesh mesh = geometry.ToMesh(title); ownedMeshes.Add(mesh);
            item.AddComponent<MeshFilter>().sharedMesh = mesh; item.AddComponent<MeshRenderer>().sharedMaterial = material;
            SetLayer(item.transform);
        }
        private void AddLight(string title, Vector3 position, Color tint, bool key)
        {
            var holder = new GameObject(title) { layer = PreviewLayer }; holder.transform.SetParent(stage.transform, false); holder.transform.localPosition = position;
            var light = holder.AddComponent<Light>(); light.type = LightType.Point; light.range = 15; light.cullingMask = 1 << PreviewLayer;
            light.color = tint; light.shadows = LightShadows.None;
#if UNITY_WEBGL
            light.intensity = key ? 2.4f : 1.25f;
#else
            light.lightUnit = LightUnit.Candela; light.intensity = key ? 2400 : 1100; holder.AddComponent<HDAdditionalLightData>();
#endif
        }
        private void EnsureActor(int side, string species)
        {
            Actor actor = actors[side]; if (actor.Root && actor.Species == species) return;
            if (actor.Root) { actor.Root.gameObject.SetActive(false); DestroyOwned(actor.Root.gameObject); }
            var definition = CompanionRules.Find(species);
            actor.Root = CompanionModels.Build(stage.transform, definition.Visual, side == viewerSide ? new Color(.91f, .67f, .30f) : new Color(.43f, .72f, .79f));
            actor.Species = species; actor.Motion = actor.Root.GetComponent<CompanionModelMotion>(); actor.Motion.ExternalDriver = true;
            actor.LastFlash = -1;
            actor.Flash ??= new MaterialPropertyBlock();
            actor.Renderers = actor.Root.GetComponentsInChildren<MeshRenderer>(); actor.Colors = new Color[actor.Renderers.Length];
            actor.RestHeight = RestGroundY + (definition.Visual == 8 ? .16f : 0) - MinimumRestY(actor.Root, actor.Renderers);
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
            if (!stage || !surface || !surface.gameObject.activeInHierarchy) { if (arenaCamera) arenaCamera.enabled = false; return; }
            UpdateTarget(); Advance(Time.unscaledDeltaTime);
        }
        public void Advance(float deltaTime)
        {
            if (!stage || !float.IsFinite(deltaTime) || deltaTime < 0) return;
            bool still = reducedMotion || WorldAnimation.Frozen;
            if (!still) effectClock += Mathf.Min(deltaTime, .05f);
            float pulse = still || effectClock > 1 ? 0 : Mathf.Sin(Mathf.Clamp01(effectClock / .8f) * Mathf.PI);
            for (int side = 0; side < 2; side++)
            {
                Actor actor = actors[side]; if (!actor.Root) continue;
                // The camera looks from +Z: its screen-left is world +X.
                bool left = side == viewerSide; Vector3 position = new Vector3(left ? 1.8f : -1.8f, actor.RestHeight, 0);
                BattleVisualCue cue = tracker.Cue(side); CompanionPose pose = CompanionPose.Idle;
                if (!still)
                {
                    if (actor.Defeated) pose = CompanionPose.Defeat;
                    else if (effectClock < .28f && (cue & BattleVisualCue.Strike) != 0) { pose = CompanionPose.Strike; position.x += (left ? -1 : 1) * pulse * .42f; }
                    else if (effectClock < .9f && (cue & BattleVisualCue.Switch) != 0) pose = CompanionPose.Jump;
                    else if (effectClock < .28f && (cue & BattleVisualCue.Guard) != 0) pose = CompanionPose.Guard;
                    else if (effectClock < .28f && (cue & BattleVisualCue.Heal) != 0) pose = CompanionPose.Heal;
                    else if (effectClock < .28f && (cue & BattleVisualCue.Focus) != 0) pose = CompanionPose.Curious;
                    else if (effectClock < .9f && (cue & BattleVisualCue.Hit) != 0) pose = CompanionPose.Hit;
                    else if (effectClock < .9f && (cue & BattleVisualCue.Heal) != 0) pose = CompanionPose.Heal;
                    else if (effectClock < .9f && (cue & BattleVisualCue.Guard) != 0) pose = CompanionPose.Guard;
                    else if (effectClock < .9f && (cue & BattleVisualCue.Focus) != 0) pose = CompanionPose.Curious;
                    actor.Motion.ApplyPose(deltaTime, pose, 1);
                }
                else actor.Motion.ResetPose();
                actor.Root.localPosition = position; actor.Root.localRotation = Quaternion.Euler(0, left ? -55 : 55, 0);
                float flash = !still && effectClock > .36f && effectClock < .72f && (cue & BattleVisualCue.Hit) != 0 ? pulse * .5f : 0;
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
            UpdateNumber(leftNumber, viewerSide, still); UpdateNumber(rightNumber, 1 - viewerSide, still);
        }
        private void UpdateNumber(Text label, int side, bool still)
        {
            if (!label) return;
            int delta = tracker.HPDelta(side); bool visible = delta != 0 && (still || effectClock < 1.25f);
            label.text = visible ? (delta > 0 ? "+" : "") + delta + " HP" : "";
            Color tint = delta < 0 ? new Color(1, .55f, .42f) : new Color(.60f, .88f, .62f);
            tint.a = !still && visible ? Mathf.Clamp01((1.25f - effectClock) / .35f) : 1; label.color = tint;
            if (arenaCamera && actors[side].Root)
            {
                Vector3 point = arenaCamera.WorldToViewportPoint(actors[side].Root.position + Vector3.up * .85f);
                var rect = label.rectTransform; rect.anchorMin = rect.anchorMax = new Vector2(Mathf.Clamp01(point.x), Mathf.Clamp(point.y, .2f, .85f));
                rect.anchoredPosition = Vector2.up * (still ? 0 : Mathf.Min(effectClock, 1) * 8);
            }
        }
        public void RefreshTarget() => UpdateTarget();
        private void UpdateTarget()
        {
            if (!arenaCamera || !surface) return;
            Rect rect = surface.rectTransform.rect; if (rect.width < 10 || rect.height < 10) return;
            // Camera geometry also stays correct during headless layout/whole-model visibility checks.
            arenaCamera.aspect = rect.width / rect.height; arenaCamera.orthographicSize = Mathf.Max(1.35f, 3.4f / arenaCamera.aspect);
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) { arenaCamera.enabled = false; return; }
            float scale = Mathf.Min(1f, Mathf.Min(MaximumTargetWidth / rect.width, MaximumTargetHeight / rect.height));
            int width = Mathf.Clamp(Mathf.CeilToInt(rect.width * scale / 16) * 16, 64, MaximumTargetWidth);
            int height = Mathf.Clamp(Mathf.CeilToInt(rect.height * scale / 16) * 16, 64, MaximumTargetHeight);
            if (!target || target.width != width || target.height != height)
            {
                ReleaseTarget(); target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { name = "Numerion retained battle target", hideFlags = HideFlags.DontSave, filterMode = FilterMode.Bilinear, antiAliasing = 1 };
                target.Create(); arenaCamera.targetTexture = target;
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
            HidePreview(); ReleaseTarget();
            effects?.Dispose(); effects = null;
            foreach (var pair in sceneLights) if (pair.Key) pair.Key.cullingMask = pair.Value;
            sceneLights.Clear();
            if (stage) { stage.SetActive(false); DestroyOwned(stage); stage = null; }
            arenaCamera = null;
            foreach (Actor actor in actors) { actor.Root = null; actor.Motion = null; actor.Species = null; actor.Renderers = null; actor.Colors = null; }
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
