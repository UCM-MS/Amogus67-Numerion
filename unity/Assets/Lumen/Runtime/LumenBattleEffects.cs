using System;
using Lumen.Core;
using Lumen.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lumen.Runtime
{
    public enum BattleAttackStyle { Cinders, Pulse, Orbit }

    /// <summary>A fixed, stage-owned mesh pool. It illustrates confirmed snapshots, never predicts a move.</summary>
    public sealed class LumenBattleEffects : IDisposable
    {
        public const int NodesPerSide = 26, MaximumRenderers = NodesPerSide * 2;
        private const int Projectile = 0, Impact = 5, Ring = 13, Mote = 16, Rune = 22;
        internal static readonly Color DamageTint = new Color(1, .55f, .42f);
        internal static readonly Color GuardTint = new Color(.48f, .81f, 1);
        internal static readonly Color RestoreTint = new Color(.60f, .88f, .62f);
        private sealed class Side
        {
            public readonly Transform[] Nodes = new Transform[NodesPerSide];
            public readonly MeshRenderer[] Renderers = new MeshRenderer[NodesPerSide];
            public readonly MeshFilter[] Filters = new MeshFilter[NodesPerSide];
            public BattleVisualCue Cue;
            public string Species, AttackSpecies;
            public Color Tint;
            public BattleAttackStyle Style;
            public MaterialPropertyBlock Color, AttackColor, AttackHighlight;
            public uint Visible;
            public float ImpactScale = 1;
        }
        private readonly Side[] sides = { new Side(), new Side() };
        private readonly Mesh[] meshes = new Mesh[3];
        private readonly MaterialPropertyBlock damageColor, guardColor, restoreColor;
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
        public BattleAttackStyle AttackStyle(int side) => sides[Mathf.Clamp(side, 0, 1)].Style;
        public static BattleAttackStyle AttackStyleFor(string species) => (BattleAttackStyle)Mathf.Clamp(CompanionRules.Find(species)?.BattleAffinity ?? 0, 0, 2);

        public LumenBattleEffects(Transform stage, int layer)
        {
            damageColor = new MaterialPropertyBlock();
            guardColor = new MaterialPropertyBlock();
            restoreColor = new MaterialPropertyBlock();
            SetTint(damageColor, DamageTint);
            SetTint(guardColor, GuardTint);
            SetTint(restoreColor, RestoreTint);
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
                Side group = sides[side]; group.Color = new MaterialPropertyBlock(); group.AttackColor = new MaterialPropertyBlock();
                group.AttackHighlight = new MaterialPropertyBlock();
                for (int node = 0; node < NodesPerSide; node++)
                {
                    var item = new GameObject("Battle FX side " + side + " / " + node) { layer = layer };
                    item.transform.SetParent(root, false); group.Nodes[node] = item.transform;
                    group.Filters[node] = item.AddComponent<MeshFilter>();
                    group.Filters[node].sharedMesh = meshes[node >= Rune ? 2 : node >= Ring && node < Mote ? 1 : 0];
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
            bool newEvent = battleId != tracker.BattleId || serial != tracker.EventSerial;
            if (newEvent)
            {
                bool sameBattle = battleId == tracker.BattleId;
                if (sameBattle && tracker.EventSerial > serial) PresentationCount++;
                battleId = tracker.BattleId; serial = tracker.EventSerial;
                for (int side = 0; side < 2; side++)
                {
                    sides[side].Cue = tracker.Cue(side);
                    // Magnitude comes from confirmed net HP, never an estimated damage formula.
                    sides[side].ImpactScale = Mathf.Lerp(.72f, 1.18f, Mathf.Clamp01(Mathf.Abs(tracker.HPDelta(side)) / 35f));
                }
            }
            // Loadout baselines and side changes can update the palette without becoming a new event.
            for (int side = 0; side < 2; side++)
            {
                Side group = sides[side]; string species = tracker.Species(side);
                string attackSpecies = Has(group, BattleVisualCue.Strike) ? tracker.ActingSpecies(side) : species;
                bool speciesChanged = group.Species != species || group.AttackSpecies != attackSpecies;
                if (speciesChanged)
                {
                    group.Species = species; group.AttackSpecies = attackSpecies; group.Tint = SpeciesTint(species);
                    group.Style = AttackStyleFor(attackSpecies);
                    Color attackTint = SpeciesTint(attackSpecies);
                    SetTint(group.Color, group.Tint); SetTint(group.AttackColor, attackTint);
                    SetTint(group.AttackHighlight, Color.Lerp(attackTint, new Color(1f, .97f, .82f), .41f));
                    for (int node = Projectile; node < Impact; node++)
                        group.Filters[node].sharedMesh = meshes[group.Style == BattleAttackStyle.Orbit ? 1 : 0];
                }
                if (newEvent || speciesChanged) ApplyCueColors(group);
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
        private void ApplyCueColors(Side group)
        {
            // Projectiles keep the math affinity palette; contact and support use the same colors as the result labels.
            MaterialPropertyBlock ringColor = group.Color;
            if (Has(group, BattleVisualCue.Guard)) ringColor = guardColor;
            else if (Has(group, BattleVisualCue.Heal)) ringColor = restoreColor;
            else if (Has(group, BattleVisualCue.Hit) && !Has(group, BattleVisualCue.Strike | BattleVisualCue.Switch)) ringColor = damageColor;
            MaterialPropertyBlock moteColor = Has(group, BattleVisualCue.ShieldBlock) ? guardColor : group.Color;

            group.Renderers[Projectile].SetPropertyBlock(group.AttackHighlight);
            for (int node = Projectile + 1; node < Impact; node++) group.Renderers[node].SetPropertyBlock(group.AttackColor);
            for (int node = Impact; node < Ring; node++) group.Renderers[node].SetPropertyBlock(damageColor);
            for (int node = Ring; node < Mote; node++) group.Renderers[node].SetPropertyBlock(ringColor);
            for (int node = Mote; node < Rune; node++) group.Renderers[node].SetPropertyBlock(moteColor);
            for (int node = Rune; node < NodesPerSide; node++) group.Renderers[node].SetPropertyBlock(restoreColor);
        }
        private static void SetTint(MaterialPropertyBlock block, Color tint)
        {
            block.Clear(); block.SetColor("_BaseColor", tint); block.SetColor("_Color", tint);
            block.SetColor("_EmissiveColor", tint * 1.8f); block.SetColor("_EmissionColor", tint * .65f);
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
            if (Has(group, BattleVisualCue.Strike) && time < BattleVisualTiming.Release)
            {
                float charge = Mathf.Clamp01(time / BattleVisualTiming.Release);
                Place(group, Ring, new Vector3(p.x, .035f, 0), new Vector3(.20f + charge * .26f, 1, .20f + charge * .26f), Quaternion.identity);
                for (int i = 0; i < 3; i++)
                {
                    float angle = i * Mathf.PI * 2 / 3 + time * 3;
                    float radius = .32f * (1 - charge * .6f);
                    Place(group, Mote + i, p + new Vector3(Mathf.Cos(angle) * radius, .06f + i * .08f, Mathf.Sin(angle) * radius),
                        Vector3.one * (.035f + charge * .025f), Quaternion.identity);
                }
            }
            if (Has(group, BattleVisualCue.Strike) && time >= BattleVisualTiming.Release && time < BattleVisualTiming.Impact)
            {
                for (int i = 0; i < 5; i++)
                {
                    float progress = (time - BattleVisualTiming.Release) / (BattleVisualTiming.Impact - BattleVisualTiming.Release) - i * .09f;
                    if (progress < 0 || progress > 1) continue;
                    Vector3 point = Vector3.Lerp(p, destination, progress);
                    float scale = .165f * (1 - i * .15f);
                    Quaternion rotation; Vector3 size;
                    if (group.Style == BattleAttackStyle.Pulse)
                    {
                        // Algebraic pulses travel on a measured zig-zag, instead of an animal's lobbed cinders.
                        float zigzag = (Mathf.PingPong(progress * 6, 1) * 2 - 1) * Mathf.Sin(progress * Mathf.PI);
                        point.y += zigzag * .13f;
                        if (group.AttackSpecies == "rovnik") point.z += (i % 2 == 0 ? 1 : -1) * .09f;
                        size = new Vector3(scale * 2.55f, scale * .54f, scale * .54f); rotation = Quaternion.Euler(0, 0, zigzag * 24);
                    }
                    else if (group.Style == BattleAttackStyle.Orbit)
                    {
                        // Spatial companions send face-on measured rings; the same preallocated mesh supplies their outline.
                        point.y += Mathf.Sin(progress * Mathf.PI) * .12f;
                        if (group.AttackSpecies == "astra") point.y += Mathf.Sin(progress * Mathf.PI) * .12f;
                        size = new Vector3(scale * 1.52f, 1, scale * 1.52f); rotation = Quaternion.Euler(90, 0, time * 150 + i * 23);
                    }
                    else
                    {
                        float arc = group.AttackSpecies == "ratio" ? .12f : group.AttackSpecies == "zlomko" ? .25f : .36f;
                        point.y += Mathf.Sin(progress * Mathf.PI) * arc;
                        if (group.AttackSpecies == "zlomko") point.z += Mathf.Sin(progress * Mathf.PI * 2) * .10f;
                        size = new Vector3(scale * 1.7f, scale, scale); rotation = Quaternion.Euler(0, time * 180, time * 90);
                    }
                    Place(group, Projectile + i, point, size, rotation);
                }
            }
            if (Has(group, BattleVisualCue.Hit) && !Has(group, BattleVisualCue.Switch) && time >= BattleVisualTiming.Impact && time < .94f)
            {
                float progress = (time - BattleVisualTiming.Impact) / (.94f - BattleVisualTiming.Impact), strength = (1 - progress) * group.ImpactScale;
                for (int i = 0; i < 8; i++)
                {
                    float angle = i * Mathf.PI / 4 + side * .3f;
                    // Contact fans away from the actual incoming direction; the model's rearward reaction shares that weight.
                    Vector3 direction = new Vector3(Mathf.Cos(angle) + Mathf.Sign(p.x) * .36f, Mathf.Sin(angle) * .72f, .23f);
                    float spread = Mathf.Sqrt(progress);
                    Place(group, Impact + i, p + direction * (.08f + spread * .72f),
                        new Vector3(.049f * strength, .20f * strength, .047f * strength), Quaternion.Euler(0, 0, angle * Mathf.Rad2Deg - 90));
                }
            }
            if(Has(group,BattleVisualCue.Hit)&&!Has(group,BattleVisualCue.Switch)&&!Has(group,BattleVisualCue.Guard)&&!Has(group,BattleVisualCue.Heal)
                &&time>=BattleVisualTiming.Impact&&time<.69f)
            {
                float contact=(time-BattleVisualTiming.Impact)/.27f;
                // One thin contact outline supplies a readable point of impact without an added light or screen shake.
                float expansion = .18f + Mathf.Sqrt(contact) * .51f;
                Place(group,Ring,p+new Vector3(0,0,.08f),new Vector3(expansion,1,expansion)*(1-contact*.59f),Quaternion.Euler(90,0,0));
            }
            if(Has(group,BattleVisualCue.ShieldBlock)&&time>=BattleVisualTiming.Impact&&time<.76f)
            {
                float contact=(time-BattleVisualTiming.Impact)/.34f;
                for(int i=0;i<3;i++)
                {
                    float direction=(i-1)*.6f;
                    Vector3 spark=p+new Vector3(-Mathf.Sign(p.x)*(.15f+contact*.34f),direction*.20f+Mathf.Sin(contact*Mathf.PI)*.12f,.13f);
                    Place(group,Mote+i,spark,Vector3.one*(.055f*(1-contact)),Quaternion.Euler(0,0,i*60));
                }
            }
            bool guard = Has(group, BattleVisualCue.Guard), healing = Has(group, BattleVisualCue.Heal),
                focus = Has(group, BattleVisualCue.Focus), switching = Has(group, BattleVisualCue.Switch), defeated = Has(group, BattleVisualCue.Defeat);
            if (guard && time < 1.05f)
            {
                float appear = Mathf.Clamp01(time / .12f) * Mathf.Clamp01((1.05f - time) / .22f);
                float contact = Mathf.Clamp01((time - BattleVisualTiming.Impact) / .30f);
                bool pierced = Has(group, BattleVisualCue.ShieldBreak) && time >= BattleVisualTiming.Impact;
                bool blocked = Has(group, BattleVisualCue.ShieldBlock) && time >= BattleVisualTiming.Impact;
                for (int i = 0; i < 3; i++)
                {
                    // A full block compresses and settles. A shield that actually lost HP opens outward and retires.
                    float bounce = blocked ? Mathf.Sin(contact * Mathf.PI) * .11f : 0;
                    float expansion = pierced ? contact * .26f : -bounce;
                    float strength = appear * (pierced ? 1 - contact : 1);
                    if (strength <= .001f) continue;
                    Place(group, Ring + i, p + new Vector3((i - 1) * (pierced ? contact * .14f : 0), -.05f, .08f),
                        new Vector3(.69f + expansion, 1, .82f + expansion) * strength,
                        Quaternion.Euler(90 + (pierced ? (i - 1) * contact * 40 : 0), (i - 1) * 36, 0));
                }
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
