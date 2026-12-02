using System;
using Lumen.Core;
using Lumen.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lumen.Runtime
{
    /// <summary>A fixed, stage-owned mesh pool. It illustrates confirmed snapshots, never predicts a move.</summary>
    public sealed class LumenBattleEffects : IDisposable
    {
        public const int NodesPerSide = 26, MaximumRenderers = NodesPerSide * 2;
        private const int Projectile = 0, Impact = 5, Ring = 13, Mote = 16, Rune = 22;
        private sealed class Side
        {
            public readonly Transform[] Nodes = new Transform[NodesPerSide];
            public readonly MeshRenderer[] Renderers = new MeshRenderer[NodesPerSide];
            public BattleVisualCue Cue;
            public string Species;
            public Color Tint;
            public MaterialPropertyBlock Color;
            public uint Visible;
        }
        private readonly Side[] sides = { new Side(), new Side() };
        private readonly Mesh[] meshes = new Mesh[3];
        private Transform root;
        private string battleId;
        private int serial = -1;
        public int PresentationCount { get; private set; }
        public int ActiveCount { get; private set; }
        public int PoolSize => root ? MaximumRenderers : 0;
        public int OwnedMeshCount => root ? meshes.Length : 0;
        public int MeshVertexCount { get; private set; }
        public float DisplayClock { get; private set; }
        public Transform Root => root;
        public BattleVisualCue Cue(int side) => sides[Mathf.Clamp(side, 0, 1)].Cue;
        public Color Tint(int side) => sides[Mathf.Clamp(side, 0, 1)].Tint;

        public LumenBattleEffects(Transform stage, int layer)
        {
            root = new GameObject("Battle effects / fixed mesh pool") { layer = layer }.transform;
            root.SetParent(stage, false);
            var crystal = new CampusMeshDraft(); crystal.Rock(Vector3.zero, Vector3.one, 0);
            meshes[0] = crystal.ToMesh("Battle FX crystal");
            var ring = new CampusMeshDraft();
            for (int i = 0; i < 32; i++)
            {
                float a = i * Mathf.PI / 16, b = (i + 1) * Mathf.PI / 16;
                Vector3 x = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)), y = new Vector3(Mathf.Sin(b), 0, Mathf.Cos(b));
                ring.Quad(x * .91f, x, y, y * .91f, true);
            }
            meshes[1] = ring.ToMesh("Battle FX measured ring");
            var rune = new CampusMeshDraft();
            rune.Box(Vector3.zero, new Vector3(.68f, .04f, .13f));
            rune.Box(Vector3.zero, new Vector3(.13f, .04f, .68f));
            meshes[2] = rune.ToMesh("Battle FX restoration rune");
            foreach (Mesh mesh in meshes) MeshVertexCount += mesh.vertexCount;
            Material material = LumenMaterials.Get("battle-fx-mineral-light", new Color(.95f, .91f, .77f), .12f, .48f, 1);
            for (int side = 0; side < 2; side++)
            {
                Side group = sides[side]; group.Color = new MaterialPropertyBlock();
                for (int node = 0; node < NodesPerSide; node++)
                {
                    var item = new GameObject("Battle FX side " + side + " / " + node) { layer = layer };
                    item.transform.SetParent(root, false); group.Nodes[node] = item.transform;
                    item.AddComponent<MeshFilter>().sharedMesh = meshes[node >= Rune ? 2 : node >= Ring && node < Mote ? 1 : 0];
                    var renderer = item.AddComponent<MeshRenderer>(); renderer.sharedMaterial = material;
                    renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
                    renderer.lightProbeUsage = LightProbeUsage.Off; renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
#if !UNITY_WEBGL
                    renderer.rayTracingMode = UnityEngine.Experimental.Rendering.RayTracingMode.Off;
#endif
                    renderer.enabled = false; group.Renderers[node] = renderer;
                }
            }
        }

        public static Color SpeciesTint(string species)
        {
            // Species' actual mathematics affinity controls the mineral hue; all remain readable on charcoal.
            var definition = CompanionRules.Find(species);
            int affinity = definition == null ? 0 : definition.BattleAffinity;
            Color baseColor = affinity == 1 ? new Color(.48f, .82f, .94f)
                : affinity == 2 ? new Color(.73f, .84f, .65f) : new Color(1, .66f, .29f);
            if (species == "zlomko") return new Color(.40f, .85f, .73f);
            if (species == "ratio") return new Color(.95f, .82f, .49f);
            if (species == "percenta") return new Color(.93f, .75f, .34f);
            return baseColor;
        }

        /// <summary>Does not reset time or allocate on duplicate/stale polls. The caller owns the animation clock.</summary>
        public void Refresh(BattlePresentationTracker tracker, int viewerSide, float clock, bool reducedMotion, bool frozen)
        {
            if (!root || tracker == null || !float.IsFinite(clock) || clock < 0) return;
            if (battleId != tracker.BattleId || serial != tracker.EventSerial)
            {
                bool sameBattle = battleId == tracker.BattleId;
                if (sameBattle && tracker.EventSerial > serial) PresentationCount++;
                battleId = tracker.BattleId; serial = tracker.EventSerial;
                for (int side = 0; side < 2; side++) sides[side].Cue = tracker.Cue(side);
            }
            // Loadout baselines and side changes can update the palette without becoming a new event.
            for (int side = 0; side < 2; side++)
            {
                Side group = sides[side]; string species = tracker.Species(side);
                if (group.Species == species) continue;
                group.Species = species; group.Tint = SpeciesTint(species); group.Color.Clear();
                group.Color.SetColor("_BaseColor", group.Tint); group.Color.SetColor("_Color", group.Tint);
                group.Color.SetColor("_EmissiveColor", group.Tint * 1.8f); group.Color.SetColor("_EmissionColor", group.Tint * .65f);
                foreach (MeshRenderer renderer in group.Renderers) renderer.SetPropertyBlock(group.Color);
            }
            if (frozen) return;
            DisplayClock = clock; ActiveCount = 0;
            for (int side = 0; side < 2; side++)
            {
                Side group = sides[side]; group.Visible = 0;
                float sign = side == viewerSide ? 1 : -1;
                Vector3 origin = new Vector3(sign * 1.8f, .82f, .12f);
                Vector3 destination = new Vector3(-sign * 1.8f, .85f, .12f);
                if (reducedMotion) RenderStatic(group, origin);
                else RenderMotion(group, origin, destination, clock, side);
                for (int node = 0; node < NodesPerSide; node++)
                {
                    bool visible = (group.Visible & (1u << node)) != 0;
                    if (group.Renderers[node].enabled != visible) group.Renderers[node].enabled = visible;
                    if (visible) ActiveCount++;
                }
            }
        }
        private static bool Has(Side side, BattleVisualCue cue) => (side.Cue & cue) != 0;
        private static void Place(Side side, int node, Vector3 position, Vector3 scale, Quaternion rotation)
        {
            side.Visible |= 1u << node; var transform = side.Nodes[node];
            transform.localPosition = position; transform.localScale = scale; transform.localRotation = rotation;
        }
        private static void RenderStatic(Side group, Vector3 p)
        {
            // A quiet, fixed symbol conveys the actual confirmed support action without travel, flashes or particles.
            if (Has(group, BattleVisualCue.Guard)) Place(group, Ring, new Vector3(p.x, .035f, 0), new Vector3(.76f, 1, .76f), Quaternion.identity);
            if (Has(group, BattleVisualCue.Heal)) Place(group, Rune, p + Vector3.up * .35f, Vector3.one * .4f, Quaternion.Euler(90, 0, 0));
            else if (Has(group, BattleVisualCue.Focus)) Place(group, Mote, p + Vector3.up * .35f, Vector3.one * .09f, Quaternion.identity);
        }
        private static void RenderMotion(Side group, Vector3 p, Vector3 destination, float time, int side)
        {
            if (Has(group, BattleVisualCue.Strike) && time >= .06f && time < .43f)
            {
                for (int i = 0; i < 5; i++)
                {
                    float progress = (time - .06f - i * .025f) / .37f;
                    if (progress < 0 || progress > 1) continue;
                    Vector3 point = Vector3.Lerp(p, destination, progress) + Vector3.up * (Mathf.Sin(progress * Mathf.PI) * .36f);
                    float scale = .125f * (1 - i * .16f);
                    Place(group, Projectile + i, point, new Vector3(scale * 1.7f, scale, scale), Quaternion.Euler(0, time * 180, time * 90));
                }
            }
            if (Has(group, BattleVisualCue.Hit) && time >= .36f && time < .87f)
            {
                float progress = (time - .36f) / .51f, strength = 1 - progress;
                for (int i = 0; i < 8; i++)
                {
                    float angle = i * Mathf.PI / 4 + side * .3f;
                    Vector3 direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle) * .7f, .20f);
                    Place(group, Impact + i, p + direction * (.08f + progress * .65f),
                        new Vector3(.045f * strength, .13f * strength, .04f * strength), Quaternion.Euler(0, 0, angle * Mathf.Rad2Deg - 90));
                }
            }
            bool guard = Has(group, BattleVisualCue.Guard), healing = Has(group, BattleVisualCue.Heal),
                focus = Has(group, BattleVisualCue.Focus), switching = Has(group, BattleVisualCue.Switch), defeated = Has(group, BattleVisualCue.Defeat);
            if (guard && time < 1.05f)
            {
                float appear = Mathf.Clamp01(time / .12f) * Mathf.Clamp01((1.05f - time) / .22f);
                for (int i = 0; i < 3; i++)
                    Place(group, Ring + i, p + new Vector3(0, -.05f, .08f), new Vector3(.69f, 1, .82f) * appear,
                        Quaternion.Euler(90, (i - 1) * 36, 0));
            }
            else if ((healing || switching || defeated) && time < 1.2f)
            {
                for (int i = 0; i < 3; i++)
                {
                    float progress = Mathf.Clamp01((time - i * .10f) / .85f);
                    if (progress <= 0 || progress >= 1) continue;
                    float radius = switching ? .24f + progress * .65f : .5f + progress * .28f;
                    float y = defeated && !switching ? .04f : .06f + progress * .83f;
                    Place(group, Ring + i, new Vector3(p.x, y, 0), new Vector3(radius, 1, radius) * (1 - progress * .5f), Quaternion.identity);
                }
            }
            if ((focus || switching || defeated) && time < 1.25f)
            {
                float strength = Mathf.Clamp01((1.25f - time) / .35f);
                for (int i = 0; i < 6; i++)
                {
                    float angle = i * Mathf.PI / 3 + time * (focus ? 2.6f : 1.2f);
                    float radius = focus ? .38f - Mathf.Min(time, .8f) * .18f : .26f + time * .18f;
                    float y = defeated && !switching ? Mathf.Max(.05f, .72f - time * .55f) : .3f + i * .075f + time * .3f;
                    Place(group, Mote + i, new Vector3(p.x + Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius),
                        Vector3.one * (.055f * strength), Quaternion.Euler(0, angle * Mathf.Rad2Deg, 0));
                }
            }
            if (healing && time < 1.2f)
            {
                for (int i = 0; i < 4; i++)
                {
                    float progress = (time + i * .16f) / 1.35f;
                    float angle = i * Mathf.PI * .5f;
                    Vector3 point = new Vector3(p.x + Mathf.Cos(angle) * .38f, .24f + progress * .85f, .18f + Mathf.Sin(angle) * .3f);
                    float strength = Mathf.Clamp01((1.2f - time) / .3f);
                    Place(group, Rune + i, point, Vector3.one * (.24f * strength), Quaternion.Euler(90, 0, 0));
                }
            }
        }
        public void Dispose()
        {
            if (root) { root.gameObject.SetActive(false); Destroy(root.gameObject); root = null; }
            for (int i = 0; i < meshes.Length; i++) { if (meshes[i]) Destroy(meshes[i]); meshes[i] = null; }
            ActiveCount = 0;
        }
        private static void Destroy(UnityEngine.Object value)
        { if (Application.isPlaying) UnityEngine.Object.Destroy(value); else UnityEngine.Object.DestroyImmediate(value); }
    }
}
