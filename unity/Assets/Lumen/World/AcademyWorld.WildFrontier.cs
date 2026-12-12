using UnityEngine;
using UnityEngine.Rendering;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        internal const float WildForestRadius = 16f;
        internal const float WildBasinRadius = 17f;
        internal static readonly Vector3 WildForestCenter = new(-122f, 0f, -14f);
        internal static readonly Vector3 WildBasinCenter = new(-117f, 0f, 27f);

        // These segments define the actual decks, the visitor chart and the shared pose envelope.
        // Keep their centers, radii and widths in sync with web/worker/unity-wild.mjs.
        internal static (Vector3 Start, Vector3 End, float Width)[] WildFrontierCrossings => FrontierGeometry.Crossings;
        private static class FrontierGeometry
        {
            internal static readonly (Vector3 Start, Vector3 End, float Width)[] Crossings =
            {
                FrontierCrossing(WildAnnexCenter, WildAnnexRadius, WildForestCenter, WildForestRadius, 5.2f),
                FrontierCrossing(WildForestCenter, WildForestRadius, WildBasinCenter, WildBasinRadius, 5.8f),
                FrontierCrossing(WildNorthCenter, WildNorthRadius, WildBasinCenter, WildBasinRadius, 5.4f)
            };
        }

        private static (Vector3 Start, Vector3 End, float Width) FrontierCrossing(
            Vector3 from, float fromRadius, Vector3 to, float toRadius, float width)
        {
            Vector3 heading = (to - from).normalized;
            return (from + heading * (fromRadius - .95f), to - heading * (toRadius - .95f), width);
        }

        private static bool IsInsideWildFrontier(Vector2 position, float padding)
        {
            float forestRadius = WildForestRadius + padding;
            float basinRadius = WildBasinRadius + padding;
            if ((position - new Vector2(WildForestCenter.x, WildForestCenter.z)).sqrMagnitude <= forestRadius * forestRadius
                || (position - new Vector2(WildBasinCenter.x, WildBasinCenter.z)).sqrMagnitude <= basinRadius * basinRadius)
                return true;
            foreach (var crossing in WildFrontierCrossings)
            {
                Vector2 delta = new(crossing.End.x - crossing.Start.x, crossing.End.z - crossing.Start.z);
                Vector2 relative = position - new Vector2(crossing.Start.x, crossing.Start.z);
                float progress = Vector2.Dot(relative, delta) / delta.sqrMagnitude;
                float width = crossing.Width * .5f + .35f;
                if (progress >= 0f && progress <= 1f
                    && (relative - delta * progress).sqrMagnitude <= width * width)
                    return true;
            }
            return false;
        }

        private sealed partial class Builder
        {
            private static readonly Color ForestJade = new(.29f, .78f, .57f);
            private static readonly Color BasinLilac = new(.65f, .71f, .98f);

            private void BuildWildFrontier(Transform grove)
            {
                Transform forest = MathGroup("Divočina / Hmlistý les", grove, WildForestCenter - WildWorldCenter);
                Transform basin = MathGroup("Divočina / Krištáľová kotlina", grove, WildBasinCenter - WildWorldCenter);
                Disc("Meadow", forest, Vector3.zero, WildForestRadius, 1.82f, new Color(.22f, .45f, .34f), true);
                Disc("Meadow", basin, Vector3.zero, WildBasinRadius, 2.04f, new Color(.37f, .43f, .53f), true);
                FrontierBridge(grove, 0, "Lesný most", ForestJade, new Color(.42f, .31f, .23f));
                FrontierBridge(grove, 1, "Sedlo nad hmlou", BasinLilac, new Color(.41f, .37f, .52f));
                FrontierBridge(grove, 2, "Most severného priesmyku", BasinLilac, new Color(.48f, .49f, .60f));
                DressFrontierForest(forest);
                DressFrontierBasin(basin);
            }

            private void FrontierBridge(Transform grove, int index, string title, Color accent, Color timber)
            {
                var crossing = WildFrontierCrossings[index];
                Vector3 span = crossing.End - crossing.Start;
                float length = span.magnitude;
                Transform bridge = MathGroup("Wild frontier bridge / " + title, grove,
                    (crossing.Start + crossing.End) * .5f - WildWorldCenter);
                bridge.localRotation = Quaternion.LookRotation(span);
                var deck = Shape("Frontier walkable deck", PrimitiveType.Cube, bridge, new Vector3(0, -.24f, 0),
                    new Vector3(crossing.Width, .48f, length), new Color(.27f, .32f, .39f), true);
                SeparateDeckFromMeadow(deck);
                var planks = new CampusMeshDraft();
                var finish = new CampusMeshDraft();
                int rows = Mathf.CeilToInt(length / .53f);
                float slat = length / rows;
                for (int row = 0; row < rows; row++)
                {
                    float at = -length * .5f + (row + .5f) * slat;
                    planks.Box(new Vector3(0, .038f, at), new Vector3(crossing.Width - .27f, .027f, slat - .027f));
                    if (row % 5 == 2)
                        finish.Box(new Vector3(0, .059f, at), new Vector3(.17f, .015f, .24f));
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    float edge = side * (crossing.Width * .5f - .15f);
                    Shape("Frontier stone safety rail", PrimitiveType.Cube, bridge, new Vector3(edge, .4f, 0),
                        new Vector3(.22f, .80f, length - .36f), timber, true);
                    finish.Box(new Vector3(edge, .82f, 0), new Vector3(.30f, .06f, length - .31f));
                    for (int end = -1; end <= 1; end += 2)
                        WildBridgeBeacon(bridge, new Vector3(edge, .85f, end * (length * .5f - .67f)), accent);
                }
                AddIslandMotifMesh(bridge, "Individual tread boards", planks.ToMesh("Frontier bridge treads"),
                    LumenMaterials.GetSurface(index == 0 ? "wood" : "stone", timber, 1.65f), Vector3.zero);
                AddIslandMotifMesh(bridge, "Weathered enameling", finish.ToMesh("Frontier bridge enamel"),
                    LumenMaterials.Get("wild-frontier bridge finish " + index, accent, .27f, .45f, .08f), Vector3.zero);
            }

            private static Vector2 FrontierLocal(Vector3 world, Vector3 origin) =>
                new(world.x - origin.x, world.z - origin.z);

            private void FrontierAnnexTrail(Transform region, WildSceneryClearance clearance)
            {
                WildTrail(region, clearance, "Lesná odbočka", ForestJade, .81f, .046f,
                    new Vector2(-2.35f, -.3f), new Vector2(-3.75f, -1.28f), new Vector2(-5.34f, -2.25f),
                    FrontierLocal(WildFrontierCrossings[0].Start, WildAnnexCenter));
                WildWaypost(region, new Vector3(-4.24f, 0, -2.55f), new Vector3(-.9f, 0, -.48f),
                    "HMLISTÝ LES", "Cez lesný most", ForestJade);
            }

            private void FrontierNorthTrail(Transform region, WildSceneryClearance clearance)
            {
                WildTrail(region, clearance, "Priesmyk z pobrežia", BasinLilac, .95f, .047f,
                    new Vector2(-3.7f, -.7f), new Vector2(-6.7f, -1.05f), new Vector2(-9.55f, -1.28f),
                    FrontierLocal(WildFrontierCrossings[2].Start, WildNorthCenter));
                WildWaypost(region, new Vector3(-6.1f, 0, -2.65f), Vector3.left,
                    "KRIŠTÁĽOVÁ KOTLINA", "Priesmykom na západ", BasinLilac);
            }

            private void DressFrontierForest(Transform forest)
            {
                IslandStonework(forest, WildForestRadius, new Color(.45f, .54f, .37f));
                var clearance = new WildSceneryClearance(forest, WildForestRadius);
                clearance.KeepCircle(new Vector3(-10, 0, -4), 2.45f);
                clearance.KeepCircle(new Vector3(2, 0, 5), 2.0f);
                clearance.KeepCircle(new Vector3(-5, 0, 4), 3.45f);
                WildTrail(forest, clearance, "Lesný nástup", ForestJade, 1.24f, .023f,
                    FrontierLocal(WildFrontierCrossings[0].End, WildForestCenter), new Vector2(9.0f, 5.4f),
                    new Vector2(5.5f, 3.5f), new Vector2(3.3f, 2.9f), new Vector2(.1f, .1f));
                WildTrail(forest, clearance, "Cesta do sedla", ForestJade, 1.14f, .031f,
                    new Vector2(3.3f, 2.9f), new Vector2(2, 5), new Vector2(2.5f, 8.2f), new Vector2(1.9f, 11.6f),
                    FrontierLocal(WildFrontierCrossings[1].Start, WildForestCenter));
                WildTrail(forest, clearance, "Okruh pod korunami", ForestJade, .92f, .032f,
                    new Vector2(.1f, .1f), new Vector2(-2.5f, -3.1f), new Vector2(-6.4f, -5.8f), new Vector2(-9, -4.45f),
                    new Vector2(-11.5f, -1.7f), new Vector2(-9.5f, 6.2f), new Vector2(-6.1f, 8.6f),
                    new Vector2(-2.3f, 9.05f), new Vector2(2.5f, 8.2f));
                WildTrail(forest, clearance, "Cesta k tichej toni", ForestJade, .65f, .035f,
                    new Vector2(.1f, .1f), new Vector2(-2.15f, .5f), new Vector2(-4.2f, .43f));
                WildWaypost(forest, new Vector3(7.7f, 0, 7.05f), new Vector3(-1f, 0, -.2f),
                    "HMLISTÝ LES", "Tôňou až k horskému sedlu", ForestJade);
                WildWaypost(forest, new Vector3(4.15f, 0, 10.95f), Vector3.forward,
                    "KRIŠTÁĽOVÁ KOTLINA", "Cez sedlo", BasinLilac);
                FrontierPool(forest, new Vector3(-5, 0, 4), 3f, new Color(.16f, .46f, .49f),
                    new Color(.41f, .52f, .39f), true);
                FrontierForestCanopy(forest, clearance);
                var bed = MathGroup("Les / Understory", forest, Vector3.zero);
                BuildWildPlantBeds(bed, clearance, 137, new Color(.19f, .49f, .30f),
                    new Color(.52f, .76f, .34f), new Color(.96f, .73f, .38f), WildPlantForm.Fern,
                    new WildPlantBed(9, -.35f, 2.5f, 2.1f, .95f, 74),
                    new WildPlantBed(4.6f, -6.7f, 3.8f, 2.7f, 1.05f, 110),
                    new WildPlantBed(-2.1f, -8.6f, 2.7f, 3.2f, .83f, 94),
                    new WildPlantBed(-10.8f, -7.3f, 2.3f, 1.5f, .83f, 57),
                    new WildPlantBed(-13.05f, 3.0f, 1.6f, 2.6f, 1.15f, 70),
                    new WildPlantBed(-5.6f, 12.2f, 2.5f, 1.5f, 1.05f, 69),
                    new WildPlantBed(6.0f, 9.6f, 3.2f, 2.6f, .9f, 92),
                    new WildPlantBed(-.1f, 5.2f, 1.1f, 2.1f, .73f, 60));
                BuildWildShoreFaces(bed, WildForestRadius, new Color(.33f, .42f, .38f),
                    new Color(.58f, .64f, .44f), 137, -.70f, .40f, 1.89f, 2.85f, 4.16f, 5.05f);
            }

            private void DressFrontierBasin(Transform basin)
            {
                IslandStonework(basin, WildBasinRadius, new Color(.54f, .52f, .72f));
                var clearance = new WildSceneryClearance(basin, WildBasinRadius);
                clearance.KeepCircle(new Vector3(-9, 0, 8), 2.45f);
                clearance.KeepCircle(new Vector3(3, 0, -3), 1.9f);
                clearance.KeepCircle(new Vector3(6, 0, .8f), 1.7f);
                clearance.KeepCircle(new Vector3(5, 0, 5), 3.65f);
                WildTrail(basin, clearance, "Cesta zo sedla", BasinLilac, 1.23f, .023f,
                    FrontierLocal(WildFrontierCrossings[1].End, WildBasinCenter), new Vector2(-1.3f, -11.6f),
                    new Vector2(-.4f, -7.5f), new Vector2(.6f, -4.7f), new Vector2(3, -3));
                WildTrail(basin, clearance, "Cesta od severného priesmyku", BasinLilac, 1.2f, .030f,
                    FrontierLocal(WildFrontierCrossings[2].End, WildBasinCenter), new Vector2(11.1f, 1.2f),
                    new Vector2(8.8f, -.3f), new Vector2(6.3f, -.6f), new Vector2(3, -3));
                WildTrail(basin, clearance, "Okruh trblietavých stien", BasinLilac, .96f, .037f,
                    new Vector2(.6f, -4.7f), new Vector2(-4.6f, -2.7f), new Vector2(-7.1f, 1.4f),
                    new Vector2(-8.1f, 5.4f), new Vector2(-7.2f, 8.4f), new Vector2(-4.0f, 10.6f),
                    new Vector2(-.25f, 10.9f), new Vector2(.35f, 5.5f), new Vector2(1.3f, 1.6f),
                    new Vector2(3.5f, .75f), new Vector2(6, .8f), new Vector2(8.8f, -.3f));
                WildWaypost(basin, new Vector3(-3.45f, 0, -10.9f), Vector3.forward,
                    "KRIŠTÁĽOVÁ KOTLINA", "Okruh okolo prameňa", BasinLilac);
                WildWaypost(basin, new Vector3(12.0f, 0, 3.45f), Vector3.left,
                    "KRIŠTÁĽOVÝ PRAMEŇ", "Chodník sa vracia cez sedlo", BasinLilac);
                FrontierPool(basin, new Vector3(5, 0, 5), 3.25f, new Color(.24f, .64f, .78f),
                    new Color(.53f, .57f, .75f), false);
                FrontierCrystalCliffs(basin, clearance);
                var bed = MathGroup("Kotlina / Ozdobné trávy", basin, Vector3.zero);
                BuildWildPlantBeds(bed, clearance, 241, new Color(.29f, .43f, .56f),
                    new Color(.43f, .73f, .75f), new Color(.64f, .78f, .97f), WildPlantForm.Heather,
                    new WildPlantBed(-5.6f, -8.1f, 2.9f, 3.5f, .78f, 72),
                    new WildPlantBed(4.7f, -8.0f, 2.6f, 2.9f, .89f, 81),
                    new WildPlantBed(-11.8f, .9f, 2.4f, 3.2f, .82f, 77),
                    new WildPlantBed(-4.8f, 4.3f, 2.9f, 2.7f, .88f, 77),
                    new WildPlantBed(11.1f, 6.7f, 3.3f, 1.7f, .76f, 66),
                    new WildPlantBed(.05f, 14.1f, 3.15f, 1.0f, .91f, 81),
                    new WildPlantBed(-9, -4.8f, 2.3f, 2.9f, .69f, 75));
                BuildWildShoreFaces(bed, WildBasinRadius, new Color(.36f, .39f, .53f),
                    new Color(.67f, .65f, .85f), 241, -.20f, .71f, 1.92f, 2.44f, 3.66f, 4.87f);
            }

            private void FrontierPool(Transform region, Vector3 center, float radius, Color water, Color beach, bool forest)
            {
                Transform pool = MathGroup(forest ? "Lesná tôň" : "Krištáľový prameň", region, center);
                Disc("Eroded spring gravel", pool, Vector3.up * .030f, radius + .28f, .06f, beach, false);
                Disc("Shallow water", pool, Vector3.up * .052f, radius, .035f, water, false, .09f, .90f);
                var bank = new CampusMeshDraft();
                var leaves = new CampusMeshDraft();
                for (int i = 0; i < 20; i++)
                {
                    float yaw = i * Mathf.PI / 10f;
                    Vector3 radial = new(Mathf.Sin(yaw), 0, Mathf.Cos(yaw));
                    if (i % 4 != 2)
                        bank.Rock(radial * (radius + .12f) + Vector3.up * .035f,
                            new Vector3(.34f + .11f * (i % 3), .16f + .08f * (i % 4), .38f), yaw);
                    if (forest && i % 3 == 0)
                        leaves.Fan(radial * (radius * .80f) + Vector3.up * .063f, .22f + .035f * (i % 4), .76f, i);
                }
                AddIslandMotifMesh(pool, "Exposed spring rim", bank.ToMesh("Hand-shaped pool embankment"),
                    LumenMaterials.GetSurface("stone", beach, 1.45f), Vector3.zero);
                if (forest)
                    AddIslandMotifMesh(pool, "Floating leaf clusters", leaves.ToMesh("Forest water lily leaves"),
                        LumenMaterials.Get("wild-frontier pool leaves", new Color(.33f, .64f, .36f)), Vector3.zero);
            }

            private static void FrontierForestCanopy(Transform forest, WildSceneryClearance clearance)
            {
                var bark = new CampusMeshDraft();
                var shade = new CampusMeshDraft();
                var needles = new CampusMeshDraft();
                var light = new CampusMeshDraft();
                var roots = new CampusMeshDraft();
                var glades = new[]
                {
                    new Vector2(9.5f, 0), new Vector2(8.6f, -4.5f), new Vector2(5.7f, -7.5f),
                    new Vector2(1.3f, -9.7f), new Vector2(-3.5f, -10.4f), new Vector2(-6.8f, -9.1f),
                    new Vector2(-11.9f, -6.4f), new Vector2(-13.4f, -.9f), new Vector2(-12.7f, 3.5f),
                    new Vector2(-9.7f, 9.6f), new Vector2(-5.5f, 11.2f), new Vector2(-3.3f, 13.1f),
                    new Vector2(.3f, 12.8f), new Vector2(4.5f, 11.7f), new Vector2(6.7f, 8.6f),
                    new Vector2(1.7f, -.3f), new Vector2(-.55f, 5.8f), new Vector2(-8.15f, -.45f),
                    new Vector2(-8.95f, 3.65f), new Vector2(10.45f, 7.0f), new Vector2(12.5f, 3.4f)
                };
                for (int i = 0; i < glades.Length; i++)
                {
                    Vector2 point = glades[i];
                    if (!clearance.Fits(point, .65f)) continue;
                    var foot = new Vector3(point.x, 0, point.y);
                    float scale = .75f + (i % 5) * .168f;
                    bark.Stem(foot, 3.9f * scale, .24f * scale);
                    ExpeditionSolidBox(forest, "Pine trunk collision", foot + Vector3.up * .83f * scale,
                        new Vector3(.39f, 1.66f, .39f) * scale);
                    for (int root = 0; root < 4; root++)
                    {
                        float angle = i * .82f + root * Mathf.PI * .5f;
                        var outward = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                        roots.Rock(foot + outward * .22f, new Vector3(.61f, .15f, .32f) * scale, angle);
                    }
                    for (int tier = 0; tier < 4; tier++)
                    {
                        Vector3 baseCenter = foot + Vector3.up * ((2.12f + tier * .83f) * scale);
                        baseCenter.x += Mathf.Sin(i + tier * .4f) * .22f * scale;
                        FrontierCrown(baseCenter, (1.78f - .36f * tier) * scale, (1.62f - .12f * tier) * scale,
                            i * .48f + tier * .33f, shade, needles, light);
                    }
                }
                AddIslandMotifMesh(forest, "Amber trunk fibers", bark.ToMesh("Forest bark"), LumenMaterials.GetSurface("wood",
                    new Color(.42f, .31f, .24f), .7f), Vector3.zero);
                AddIslandMotifMesh(forest, "Raised pine roots", roots.ToMesh("Forest timber roots"),
                    LumenMaterials.Get("wild-frontier forest roots", new Color(.37f, .34f, .23f)), Vector3.zero);
                AddIslandMotifMesh(forest, "Pine silhouettes", shade.ToMesh("Pine bough shade"),
                    LumenMaterials.Get("wild-frontier pine shade", new Color(.17f, .36f, .29f)), Vector3.zero);
                var canopy = AddIslandMotifMesh(forest, "Layered pine crowns", needles.ToMesh("Pine crowns"),
                    LumenMaterials.Get("wild-frontier pine needles", new Color(.25f, .58f, .35f)), Vector3.zero);
                canopy.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.TwoSided;
                AddIslandMotifMesh(forest, "Gold leaf bands", light.ToMesh("Pine bough highlights"),
                    LumenMaterials.Get("wild-frontier pine highlights", new Color(.61f, .75f, .35f)), Vector3.zero);
            }

            private static void FrontierCrown(Vector3 center, float width, float height, float phase,
                CampusMeshDraft shade, CampusMeshDraft needles, CampusMeshDraft light)
            {
                const int sectors = 9;
                Vector3 lower = center + Vector3.up * (.30f * height);
                Vector3 tip = center + Vector3.up * height;
                for (int sector = 0; sector < sectors; sector++)
                {
                    float a = phase + sector * 2f * Mathf.PI / sectors;
                    float b = phase + (sector + 1) * 2f * Mathf.PI / sectors;
                    Vector3 first = center + new Vector3(Mathf.Sin(a) * width, .083f * Mathf.Sin(3f * a), Mathf.Cos(a) * width);
                    Vector3 second = center + new Vector3(Mathf.Sin(b) * width, .083f * Mathf.Sin(3f * b), Mathf.Cos(b) * width);
                    Vector3 shoulderA = Vector3.Lerp(first, tip, .54f);
                    Vector3 shoulderB = Vector3.Lerp(second, tip, .54f);
                    shade.Triangle(first, lower, second, true);
                    needles.Quad(first, second, shoulderB, shoulderA, true);
                    (sector == 1 || sector == 2 || sector == 6 ? light : needles).Triangle(shoulderA, shoulderB, tip, true);
                }
            }

            private static void FrontierCrystalCliffs(Transform basin, WildSceneryClearance clearance)
            {
                var stone = new CampusMeshDraft();
                var beds = new CampusMeshDraft();
                var facets = new CampusMeshDraft();
                var aura = new CampusMeshDraft();
                var falls = new CampusMeshDraft();
                var spray = new CampusMeshDraft();
                var landmarks = new[]
                {
                    new Vector2(7.0f, 11.95f), new Vector2(9.65f, 9.75f), new Vector2(3.78f, 12.3f),
                    new Vector2(-5.85f, 13.4f), new Vector2(-11.8f, 6.1f), new Vector2(-12.3f, -3.8f),
                    new Vector2(-6.45f, -11.90f), new Vector2(1.70f, -11.1f), new Vector2(7.25f, -7.6f),
                    new Vector2(11.7f, -4.6f), new Vector2(4.5f, -4.55f), new Vector2(-1.85f, .25f)
                };
                for (int i = 0; i < landmarks.Length; i++)
                {
                    Vector2 point = landmarks[i];
                    float span = i < 3 ? 1.87f : 1.05f;
                    if (!clearance.Fits(point, span)) continue;
                    Vector3 foot = new(point.x, 0, point.y);
                    float height = (i < 3 ? 4.5f : 1.55f) + i % 4 * .39f;
                    if (i < 3)
                        BasinLayeredBluff(stone, beds, foot, span, height, i * .79f);
                    else
                        stone.Rock(foot, new Vector3(span + .36f, height * .69f, span + .07f), i * .79f);
                    ExpeditionSolidBox(basin, "Basin rock collision", foot + Vector3.up * (height * .25f),
                        new Vector3(span * 1.02f, height * .50f, span * .90f));
                    for (int shard = 0; shard < 3; shard++)
                    {
                        Vector3 start = foot + new Vector3((shard - 1) * span * .75f, height * (.27f + .11f * shard), -.16f * span);
                        Vector3 rise = new((shard - 1) * .34f, height * (.34f + .14f * (shard % 2)), .16f);
                        FrontierPrism(start, rise, .32f + .12f * shard, i * .78f, facets, aura);
                    }
                    if (i < 2)
                    {
                        // The wide curtain breaks up into strands at the ledge and turns to foam at the foot.
                        BasinFallLane(falls, foot, span, height, -.08f, .47f);
                        for (int ribbon = 0; ribbon < 5; ribbon++)
                            BasinFallLane(spray, foot + Vector3.back * .016f, span, height,
                                (ribbon - 2) * .176f, .028f + .013f * (ribbon % 2));
                        BasinFallFoam(spray, foot + new Vector3(-.07f, .083f, -span * 1.04f));
                    }
                }
                AddIslandMotifMesh(basin, "Weathered amethyst cliff", stone.ToMesh("Basin cliff columns"),
                    LumenMaterials.GetSurface("stone", new Color(.42f, .42f, .57f), 1.5f), Vector3.zero);
                AddIslandMotifMesh(basin, "Silver seams in the cliffs", beds.ToMesh("Banded basin layers"),
                    LumenMaterials.GetSurface("stone", new Color(.60f, .59f, .69f), 1.4f), Vector3.zero);
                AddIslandMotifMesh(basin, "Blue stalactite prisms", facets.ToMesh("Basin subtle violet crystals"),
                    LumenMaterials.Get("wild-frontier crystal cut", new Color(.44f, .58f, .85f), .25f, .72f, .12f), Vector3.zero);
                AddIslandMotifMesh(basin, "Opal facets", aura.ToMesh("Basin opal accents"),
                    LumenMaterials.Get("wild-frontier crystal opal", new Color(.49f, .89f, .94f), .12f, .74f, .18f), Vector3.zero);
                AddIslandMotifMesh(basin, "Silver cliff water", falls.ToMesh("Cliff water sheets"),
                    LumenMaterials.Get("wild-frontier crystal waterfall", new Color(.34f, .75f, .84f), .08f, .55f, .18f), Vector3.zero);
                AddIslandMotifMesh(basin, "White water ribbons", spray.ToMesh("White cliff water sheets"),
                    LumenMaterials.Get("wild-frontier crystal whitewater", new Color(.68f, .91f, .93f), .06f, .6f, .19f), Vector3.zero);
            }

            private static void BasinLayeredBluff(CampusMeshDraft rock, CampusMeshDraft seams, Vector3 at,
                float span, float height, float seed)
            {
                const int edges = 9;
                var rings = new Vector3[6, edges];
                float[] levels = { -.15f, .11f, .15f, .34f, .38f, .65f };
                float[] profiles = { .98f, 1.12f, .90f, .96f, .78f, .47f };
                for (int level = 0; level < levels.Length; level++)
                {
                    for (int edge = 0; edge < edges; edge++)
                    {
                        float heading = edge * (2 * Mathf.PI / edges) + seed + level * .011f;
                        float contour = profiles[level] * (1 + .09f * Mathf.Cos(edge * 1.82f + seed));
                        rings[level, edge] = at + new Vector3(Mathf.Sin(heading) * span * contour,
                            height * (levels[level] + .028f * Mathf.Sin(heading * 2 - seed)),
                            Mathf.Cos(heading) * span * contour * .89f + levels[level] * .16f);
                    }
                }
                Vector3 crest = at + new Vector3(.12f * Mathf.Sin(seed + .4f), .68f * height, .17f);
                int top = levels.Length - 1;
                for (int edge = 0; edge < edges; edge++)
                {
                    int next = (edge + 1) % edges;
                    for (int level = 0; level < top; level++)
                    {
                        var face = level == 1 || level == 3 ? seams : rock;
                        face.Quad(rings[level, edge], rings[level, next], rings[level + 1, next], rings[level + 1, edge]);
                    }
                    rock.Triangle(crest, rings[top, edge], rings[top, next]);
                }
            }

            private static void BasinFallLane(CampusMeshDraft surface, Vector3 foot, float span, float height,
                float offset, float halfWidth)
            {
                var lip = foot + new Vector3(offset, height * .56f, -span * .55f);
                var shelf = foot + new Vector3(offset * 1.12f, height * .37f, -span * .78f);
                var knee = foot + new Vector3(offset * .97f, height * .17f, -span * .98f);
                var ground = foot + new Vector3(offset * 1.64f, .071f, -span * 1.04f);
                Vector3 wide = Vector3.right * halfWidth;
                surface.Quad(lip - wide * .78f, lip + wide * .78f, shelf + wide, shelf - wide, true);
                surface.Quad(shelf - wide, shelf + wide, knee + wide * .76f, knee - wide * .76f, true);
                surface.Quad(knee - wide * .76f, knee + wide * .76f, ground + wide * 1.20f, ground - wide * 1.20f, true);
            }

            private static void BasinFallFoam(CampusMeshDraft foam, Vector3 center)
            {
                for (int i = 0; i < 8; i++)
                {
                    float sway = Mathf.Sin(i * 2.4f);
                    Vector3 tip = center + new Vector3(sway * .56f, .026f + .02f * (i % 3), -.07f - .047f * (i % 4));
                    Vector3 rise = Vector3.up * (.040f + (i % 4) * .036f);
                    foam.Rock(tip + rise, new Vector3(.035f, .022f + .021f * (i % 3), .030f), i * .4f);
                }
            }

            private static void FrontierPrism(Vector3 origin, Vector3 rise, float size, float phase,
                CampusMeshDraft crystal, CampusMeshDraft glint)
            {
                Vector3 tip = origin + rise;
                const int sides = 6;
                for (int i = 0; i < sides; i++)
                {
                    float a = phase + i * Mathf.PI / 3f;
                    float b = phase + (i + 1) * Mathf.PI / 3f;
                    Vector3 start = origin + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * size;
                    Vector3 end = origin + new Vector3(Mathf.Sin(b), 0, Mathf.Cos(b)) * size;
                    Vector3 nearTip = start + rise * .70f;
                    Vector3 nextTip = end + rise * .70f;
                    var face = i % 3 == 0 ? glint : crystal;
                    face.Quad(start, end, nextTip, nearTip, true);
                    face.Triangle(nearTip, nextTip, tip, true);
                }
            }
        }
    }
}
