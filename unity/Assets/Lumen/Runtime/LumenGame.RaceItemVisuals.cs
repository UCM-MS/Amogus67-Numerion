using Lumen.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lumen.Runtime
{
    public sealed partial class LumenGame
    {
        private sealed class RaceTrapMarker
        {
            public Transform Root;
            public RaceItemPresentation Effect;
            public bool Seen;

            public void SetArmed(bool value) => Effect.SetTrapArmed(value);
        }

        private static Mesh raceTrapRing, raceTrapCore, raceTrapGlyph;
        private static Mesh raceShieldShell, raceShieldTrace, raceShieldFlare, raceItemShards, raceImpactRing;
        private static Mesh racePulseRibbons, raceMagnetRibbons, racePulseFront, raceMagnetFront;
        private static Mesh racePulseImpact, raceTrapImpact;
        private static Material armedTrapMaterial, pendingTrapMaterial, shieldMaterial, shieldTraceMaterial;
        private static Material shieldBlockMaterial, trapDeckMaterial, pulseMaterialFx, magnetMaterialFx;
        private static Material ArmedTrapMaterial => armedTrapMaterial ? armedTrapMaterial :
            armedTrapMaterial = LumenMaterials.Get("race trap armed", new Color(1f, .35f, .52f), .16f, .48f, 1.48f);
        private static Material PendingTrapMaterial => pendingTrapMaterial ? pendingTrapMaterial :
            pendingTrapMaterial = LumenMaterials.Get("race trap warming", new Color(1f, .69f, .24f), .16f, .48f, .68f);
        private static Material ShieldTraceMaterial => shieldTraceMaterial ? shieldTraceMaterial :
            shieldTraceMaterial = LumenMaterials.Get("race shield tracer", new Color(.55f, 1f, .92f), .08f, .53f, 1.22f);
        private static Material PulseMaterialFx => pulseMaterialFx ? pulseMaterialFx :
            pulseMaterialFx = LumenMaterials.Get("race pulse ion blue", new Color(.35f, .61f, 1f), .10f, .60f, 1.5f);
        private static Material MagnetMaterialFx => magnetMaterialFx ? magnetMaterialFx :
            magnetMaterialFx = LumenMaterials.Get("race magnet copper", new Color(1f, .57f, .20f), .10f, .60f, 1.4f);

        private static RaceTrapMarker CreateRaceTrapMarker(Transform parent, Vector3 position) =>
            CreateRaceTrapMarker(parent, position, false);

        private static RaceTrapMarker CreateRaceTrapMarker(Transform parent, Vector3 position, bool reducedMotion)
        {
            var root = new GameObject("Sticky trap").transform;
            root.SetParent(parent, false);
            root.position = position;
            if (!raceTrapRing) raceTrapRing = BuildRaceItemRing("Trap danger ring", TrapRadius, .13f, .15f);
            if (!raceTrapCore) raceTrapCore = BuildTrapCore();
            if (!raceTrapGlyph) raceTrapGlyph = BuildTrapGlyph();
            if (!trapDeckMaterial) trapDeckMaterial = LumenMaterials.Get("race trap graphite", new Color(.23f, .13f, .30f), .38f, .53f);
            var deck = AddRaceItemMesh(root, "Pressure plate", raceTrapCore, trapDeckMaterial);
            var ring = AddRaceItemMesh(root, "Trap boundary", raceTrapRing, PendingTrapMaterial);
            ring.transform.localPosition = Vector3.up * .02f;
            var glyph = AddRaceItemMesh(root, "Suspended warning sigil", raceTrapGlyph, PendingTrapMaterial);
            var effect = root.gameObject.AddComponent<RaceItemPresentation>();
            effect.ConfigureTrap(ring, deck.transform, glyph, PendingTrapMaterial, ArmedTrapMaterial, reducedMotion);
            return new RaceTrapMarker { Root = root, Effect = effect };
        }

        private void DestroyRaceTrapMarker(RaceTrapMarker marker)
        {
            if (!marker.Root) return;
            marker.Root.gameObject.SetActive(false);
            if (Application.isPlaying) Destroy(marker.Root.gameObject);
            else DestroyImmediate(marker.Root.gameObject);
        }

        private static Transform GetRaceShieldVisual(Transform kart)
        {
            var root = kart.Find("Race shield");
            if (root) return root;
            root = new GameObject("Race shield").transform;
            root.SetParent(kart, false);
            if (!raceShieldShell) raceShieldShell = BuildShieldShell();
            if (!raceShieldTrace) raceShieldTrace = BuildShieldTrace();
            if (!raceShieldFlare) raceShieldFlare = BuildRaceItemRing("Shield contact wave", 1.27f, .10f, .32f);
            if (!shieldMaterial) shieldMaterial = LumenMaterials.Get("race shield frame", new Color(.19f, .73f, .97f), .19f, .51f, .85f);
            if (!shieldBlockMaterial) shieldBlockMaterial = LumenMaterials.Get("race shield impact", new Color(1f, .81f, .39f), .11f, .56f, 1.35f);
            var shell = AddRaceItemMesh(root, "Deflector shell", raceShieldShell, shieldMaterial);
            var tracer = AddRaceItemMesh(root, "Orbiting shield tracers", raceShieldTrace, ShieldTraceMaterial);
            var reserve = AddRaceItemMesh(root, "Reserve shield tracers", raceShieldTrace, ShieldTraceMaterial);
            var shards = AddRaceItemMesh(root, "Dispersing shield sparks", RaceItemShards(), ShieldTraceMaterial);
            var flare = AddRaceItemMesh(root, "Shield contact wave", raceShieldFlare, shieldBlockMaterial);
            root.gameObject.AddComponent<RaceItemPresentation>().ConfigureShield(shell.transform, tracer.transform, reserve.transform, shards,
                flare.transform, ShieldTraceMaterial, shieldBlockMaterial);
            root.gameObject.SetActive(false);
            return root;
        }

        private static void SetRaceShieldVisible(Transform shield, bool visible, bool reducedMotion = false, int charges = 1)
        {
            if (shield && shield.TryGetComponent<RaceItemPresentation>(out var effect)) effect.SetShield(visible, reducedMotion, charges);
        }

        private static void ResetRaceShieldVisual(Transform shield)
        {
            if (shield && shield.TryGetComponent<RaceItemPresentation>(out var effect)) effect.ResetShield();
        }

        private static void ShowRaceShieldBlock(Transform shield, bool reducedMotion = false)
        {
            if (Application.isPlaying && shield && shield.TryGetComponent<RaceItemPresentation>(out var effect))
                effect.BlockShield(reducedMotion);
        }

        private static void ShowRaceItemCast(Transform stage, Vector3 origin, Vector3 direction, float length, bool magnet,
            bool reducedMotion = false)
        {
            if (!Application.isPlaying || !stage || !float.IsFinite(origin.sqrMagnitude)
                || !float.IsFinite(direction.sqrMagnitude) || !float.IsFinite(length) || direction.sqrMagnitude < .01f) return;
            var root = new GameObject(magnet ? "Kart magnet field" : "Kart pulse wave").transform;
            root.SetParent(stage, false);
            root.SetPositionAndRotation(origin + Vector3.up * .59f, Quaternion.LookRotation(direction));
            var color = magnet ? MagnetMaterialFx : PulseMaterialFx;
            if (magnet)
            {
                if (!raceMagnetRibbons) raceMagnetRibbons = BuildCastRibbons(true);
                if (!raceMagnetFront) raceMagnetFront = BuildMagnetFront();
            }
            else
            {
                if (!racePulseRibbons) racePulseRibbons = BuildCastRibbons(false);
                if (!racePulseFront) racePulseFront = BuildPulseFront();
            }
            var ribbons = AddRaceItemMesh(root, "Swept energy ribbons", magnet ? raceMagnetRibbons : racePulseRibbons, color);
            var head = AddRaceItemMesh(root, magnet ? "Horseshoe field" : "Sweeping ion front", magnet ? raceMagnetFront : racePulseFront, color);
            var sparks = AddRaceItemMesh(root, "Energy sparks", RaceItemShards(), magnet ? PendingTrapMaterial : ShieldTraceMaterial);
            sparks.transform.localRotation = Quaternion.Euler(90, 0, 0);
            root.gameObject.AddComponent<RaceItemPresentation>().ConfigureCast(ribbons.transform, head.transform, sparks.transform,
                Mathf.Clamp(length, .5f, magnet ? MagnetRange : PulseRange), magnet, reducedMotion);
        }

        private static void ShowRaceItemImpact(Transform kart, bool pulse, bool reducedMotion = false)
        {
            if (!Application.isPlaying || !kart) return;
            var root = new GameObject(pulse ? "Kart pulse impact" : "Kart trap impact").transform;
            root.SetParent(kart, false);
            if (!raceImpactRing) raceImpactRing = BuildRaceItemRing("Impact ripple", 1.05f, .09f, .48f);
            if (pulse && !racePulseImpact) racePulseImpact = BuildImpactBurst(true);
            if (!pulse && !raceTrapImpact) raceTrapImpact = BuildImpactBurst(false);
            var material = pulse ? PulseMaterialFx : ArmedTrapMaterial;
            var ring = AddRaceItemMesh(root, "Impact ripple", raceImpactRing, material);
            ring.transform.localPosition = Vector3.up * .14f;
            var shards = AddRaceItemMesh(root, pulse ? "Electrical forks" : "Trap splashes", pulse ? racePulseImpact : raceTrapImpact, material);
            var sparks = AddRaceItemMesh(root, "Impact sparks", RaceItemShards(), pulse ? ShieldTraceMaterial : PendingTrapMaterial);
            root.gameObject.AddComponent<RaceItemPresentation>().ConfigureImpact(ring.transform, shards.transform, sparks.transform, pulse, reducedMotion);
        }

        private static Mesh BuildRaceItemRing(string name, float radius, float width, float gap)
        {
            var draft = new CampusMeshDraft();
            for (int i = 0; i < 24; i++)
            {
                float a = i * Mathf.PI / 12;
                float b = (i + 1 - (i % 3 == 2 ? gap : 0f)) * Mathf.PI / 12;
                Vector3 start = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                Vector3 end = new Vector3(Mathf.Sin(b), 0, Mathf.Cos(b));
                draft.Quad(start * (radius - width), start * radius, end * radius, end * (radius - width));
                if (i % 6 != 0) continue;
                Vector3 side = Vector3.Cross(Vector3.up, start) * (width * .72f);
                draft.Triangle(start * (radius - width * 2.45f), start * (radius - width * 1.05f) - side,
                    start * (radius - width * 1.05f) + side, true);
            }
            return draft.ToMesh(name);
        }

        private static Mesh BuildTrapCore()
        {
            var draft = new CampusMeshDraft();
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI / 4f, next = (i + 1) * Mathf.PI / 4f;
                Vector3 a = ShieldPoint(angle, .52f, .07f);
                Vector3 b = ShieldPoint(next, .52f, .07f);
                Vector3 upperA = ShieldPoint(angle, .36f, .16f);
                Vector3 upperB = ShieldPoint(next, .36f, .16f);
                draft.Triangle(Vector3.up * .16f, upperA, upperB);
                draft.Quad(upperA, a, b, upperB);
                draft.Quad(a, a - Vector3.up * .07f, b - Vector3.up * .07f, b);
            }
            return draft.ToMesh("Low-profile trap plate");
        }

        private static Mesh BuildTrapGlyph()
        {
            var draft = new CampusMeshDraft();
            for (int i = 0; i < 6; i++)
            {
                float angle = i * Mathf.PI / 3f;
                var axis = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                var side = Vector3.Cross(Vector3.up, axis) * .11f;
                Vector3 basePoint = axis * .62f - Vector3.up * .14f;
                Vector3 tooth = axis * .43f + Vector3.up * .02f;
                draft.Triangle(basePoint - side, basePoint + side, tooth, true);
                draft.Triangle(basePoint - side, tooth, axis * .49f - Vector3.up * .14f, true);
            }
            draft.Rock(Vector3.up * .08f, new Vector3(.15f, .23f, .15f), .7f);
            return draft.ToMesh("Trap jaws and raised warning prism");
        }

        private static Mesh BuildShieldShell()
        {
            var draft = new CampusMeshDraft();
            const int sectors = 24;
            const float sector = 2 * Mathf.PI / sectors;
            float[] radii = { 1f, 1.04f, .86f, .48f };
            float[] heights = { .20f, .71f, 1.29f, 1.68f };
            for (int level = 0; level < heights.Length; level++)
            {
                for (int i = 0; i < sectors; i++)
                {
                    float start = sector * (i + .10f);
                    float end = sector * (i + (i % 4 == 3 ? .79f : 1.10f));
                    AddRaceBand(draft, ShieldPoint(start, radii[level], heights[level]), ShieldPoint(end, radii[level], heights[level]),
                        Vector3.up + ShieldPoint(start, 1, 0), level == 0 ? .028f : .018f);
                }
            }
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI / 4f;
                for (int level = 0; level < heights.Length - 1; level++)
                    AddRaceBand(draft, ShieldPoint(angle + level * .10f, radii[level], heights[level]),
                        ShieldPoint(angle + (level + 1) * .10f, radii[level + 1], heights[level + 1]), ShieldPoint(angle, 1, .4f), .026f);
            }
            for (int panel = 0; panel < 6; panel++)
            {
                float angle = (panel + .5f) * Mathf.PI / 3f;
                for (int i = 0; i < 6; i++)
                {
                    float a = i * Mathf.PI / 3f, b = (i + 1) * Mathf.PI / 3f;
                    Vector3 from = ShieldPoint(angle + Mathf.Cos(a) * .26f, 1.035f,
                        .80f + Mathf.Sin(a) * .29f);
                    Vector3 to = ShieldPoint(angle + Mathf.Cos(b) * .26f, 1.035f,
                        .80f + Mathf.Sin(b) * .29f);
                    AddRaceBand(draft, from, to, ShieldPoint(angle, 1, 0), .039f);
                }
            }
            return draft.ToMesh("Shield ellipsoid with hexagonal armour");
        }

        private static Mesh BuildShieldTrace()
        {
            var draft = new CampusMeshDraft();
            for (int orbit = 0; orbit < 4; orbit++)
            {
                float start = orbit * Mathf.PI / 2f;
                for (int i = 0; i < 4; i++)
                {
                    float a = start + i * .14f;
                    float b = a + .14f;
                    var from = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 1.37f + Vector3.up * (.47f + .17f * Mathf.Sin(a * 2f));
                    var to = new Vector3(Mathf.Sin(b), 0, Mathf.Cos(b)) * 1.37f + Vector3.up * (.47f + .17f * Mathf.Sin(b * 2f));
                    AddRaceBand(draft, from, to, Vector3.up + from, .029f - i * .004f);
                }
            }
            return draft.ToMesh("Four travelling shield tracers");
        }

        private static Vector3 ShieldPoint(float angle, float radius, float height) =>
            new Vector3(Mathf.Sin(angle) * radius * 1.18f, height, Mathf.Cos(angle) * radius * 1.53f);

        private static Mesh RaceItemShards()
        {
            if (raceItemShards) return raceItemShards;
            var draft = new CampusMeshDraft();
            for (int i = 0; i < 12; i++)
            {
                float angle = i * Mathf.PI / 6f;
                var axis = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                var p = axis * (.83f + .06f * (i % 3)) + Vector3.up * (.30f + .24f * (i % 4));
                var side = Vector3.Cross(Vector3.up, axis) * .045f;
                draft.Triangle(p - side, p + axis * .26f + Vector3.up * .09f, p + side, true);
                draft.Triangle(p - side, p + side, p - axis * .11f - Vector3.up * .055f, true);
            }
            return raceItemShards = draft.ToMesh("Item spark fragments");
        }

        private static Mesh BuildPulseFront()
        {
            var draft = new CampusMeshDraft();
            for (int arc = 0; arc < 3; arc++)
            {
                float breadth = 1.07f - arc * .22f;
                float elevation = .23f - arc * .04f;
                for (int i = 0; i < 12 - arc * 2; i++)
                {
                    float a = Mathf.Lerp(-1.12f, 1.12f, i / (12f - arc * 2));
                    float b = Mathf.Lerp(-1.12f, 1.12f, (i + 1) / (12f - arc * 2));
                    var from = new Vector3(Mathf.Sin(a) * breadth, elevation * Mathf.Cos(a) - arc * .12f,
                        .55f * Mathf.Cos(a) - arc * .27f);
                    var to = new Vector3(Mathf.Sin(b) * breadth, elevation * Mathf.Cos(b) - arc * .12f,
                        .55f * Mathf.Cos(b) - arc * .27f);
                    AddRaceBand(draft, from, to, Vector3.forward, .085f - .015f * arc);
                    AddRaceBand(draft, from, to, Vector3.up, .055f);
                }
            }
            draft.Rock(Vector3.forward * .45f, new Vector3(.28f, .19f, .31f), .5f);
            return draft.ToMesh("Three broad ion wavefronts");
        }

        private static Mesh BuildMagnetFront()
        {
            var draft = new CampusMeshDraft();
            for (int i = 0; i < 12; i++)
            {
                float a = Mathf.Lerp(-1.56f, 1.56f, i / 12f);
                float b = Mathf.Lerp(-1.56f, 1.56f, (i + 1) / 12f);
                var from = new Vector3(Mathf.Sin(a) * .62f, -.48f * Mathf.Cos(a), 0);
                var to = new Vector3(Mathf.Sin(b) * .62f, -.48f * Mathf.Cos(b), 0);
                AddRaceBand(draft, from, to, Vector3.forward, .108f);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .62f;
                AddRaceBand(draft, new Vector3(x, 0, 0), new Vector3(x, .61f, 0), Vector3.forward, .108f);
                draft.Box(new Vector3(x, .50f, 0), new Vector3(.29f, .17f, .21f));
            }
            return draft.ToMesh("Two-pole horseshoe beam");
        }

        private static Mesh BuildImpactBurst(bool pulse)
        {
            var draft = new CampusMeshDraft();
            int count = pulse ? 8 : 12;
            for (int i = 0; i < count; i++)
            {
                float angle = i * 2 * Mathf.PI / count;
                var radial = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                var tangent = Vector3.Cross(Vector3.up, radial);
                if (pulse)
                {
                    var bottom = radial * .53f + Vector3.up * .11f;
                    var middle = radial * (.73f + .07f * (i % 3)) + tangent * .17f + Vector3.up * .55f;
                    var top = radial * .92f - tangent * .11f + Vector3.up * (.96f + .17f * (i % 3));
                    AddRaceBand(draft, bottom, middle, radial, .094f);
                    AddRaceBand(draft, middle, top, radial, .063f);
                }
                else
                {
                    var bottom = radial * .63f + Vector3.up * .07f;
                    draft.Triangle(bottom - tangent * .13f, bottom + tangent * .14f,
                        radial * (1.03f + .09f * (i % 3)) + Vector3.up * (.24f + .12f * (i % 3)), true);
                }
            }
            return draft.ToMesh(pulse ? "Forked rising impact" : "Low trap splash crown");
        }

        private static Mesh BuildCastRibbons(bool magnet)
        {
            var draft = new CampusMeshDraft();
            int strands = magnet ? 2 : 3;
            for (int strand = 0; strand < strands; strand++)
            {
                float phase = strand * 2 * Mathf.PI / strands;
                for (int i = 0; i < 12; i++)
                {
                    if (magnet && i % 4 == 3) continue;
                    Vector3 from = CastPoint(phase, i / 12f, magnet);
                    Vector3 to = CastPoint(phase, (i + 1) / 12f, magnet);
                    AddRaceBand(draft, from, to, Vector3.up, magnet ? .036f : .027f);
                    AddRaceBand(draft, from, to, Vector3.right, magnet ? .027f : .019f);
                }
            }
            return draft.ToMesh(magnet ? "Open magnet funnel" : "Pulse ion trails");
        }

        private static Vector3 CastPoint(float phase, float along, bool magnet)
        {
            float spin = phase + along * (magnet ? 4.3f : 5.6f);
            float radius = magnet ? Mathf.Lerp(.23f, 1.05f, along) : Mathf.Lerp(.24f, .56f, along);
            return new Vector3(Mathf.Cos(spin) * radius, Mathf.Sin(spin) * radius * (magnet ? .61f : .42f), Mathf.Lerp(.04f, 1f, along));
        }

        private static void AddRaceBand(CampusMeshDraft draft, Vector3 from, Vector3 to, Vector3 normal, float halfWidth)
        {
            Vector3 across = Vector3.Cross(to - from, normal).normalized * halfWidth;
            draft.Quad(from - across, to - across, to + across, from + across, true);
        }

        private static MeshRenderer AddRaceItemMesh(Transform parent, string name, Mesh mesh, Material material)
        {
            var node = new GameObject(name);
            node.transform.SetParent(parent, false);
            node.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = node.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }
    }
}
