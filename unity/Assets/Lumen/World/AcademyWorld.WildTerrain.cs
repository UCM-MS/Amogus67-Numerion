using System.Collections.Generic;
using UnityEngine;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        private sealed partial class Builder
        {
            private void DressWildGrove(Transform grove)
            {
                var clearance = new WildSceneryClearance(grove, WildWorldRadius);
                WildTrail(grove, clearance, "Arrival path", path, 1.18f, .024f,
                    new Vector2(0, -8.65f), new Vector2(.35f, -5.4f), new Vector2(0, -2.8f), new Vector2(0, -.65f));
                WildTrail(grove, clearance, "Tide path", WildHabitatAccents[0], .81f, .032f,
                    new Vector2(0, -.65f), new Vector2(-4.1f, -.6f), new Vector2(-8.6f, -.45f), new Vector2(-11.7f, 0));
                WildTrail(grove, clearance, "Crystal path", WildHabitatAccents[1], .72f, .035f,
                    new Vector2(0, -.65f), new Vector2(3, .65f), new Vector2(4.2f, 2.8f), new Vector2(5.3f, 2.8f));
                WildTrail(grove, clearance, "Amber path", WildHabitatAccents[2], .78f, .038f,
                    new Vector2(0, -.65f), new Vector2(-.4f, 2.6f), new Vector2(.6f, 6.1f), new Vector2(.6f, 7.2f));
                WildTrail(grove, clearance, "Northern crossing approach", WildHabitatAccents[5], .85f, .039f,
                    new Vector2(.6f, 7.2f), new Vector2(0, 9.2f), new Vector2(0, 11.5f));
                WildWaypost(grove, new Vector3(1.8f, 0, 9.8f), Vector3.forward,
                    "SEVERNÉ POBREŽIE", "Rovno cez most", WildHabitatAccents[5]);

                var spring = MathGroup("Zlomko / lily spring", grove, new Vector3(-7.9f, 0, 2.15f));
                Disc("Pond stone rim", spring, Vector3.up * .053f, 2.04f, .05f, new Color(.46f, .56f, .48f), false);
                Disc("Spring water", spring, Vector3.up * .062f, 1.86f, .04f, new Color(.17f, .48f, .58f), false, .12f, .84f);
                var pads = new CampusMeshDraft();
                var reeds = new CampusMeshDraft();
                for (int i = 0; i < 12; i++)
                {
                    float angle = i * 2.4f;
                    Vector3 direction = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                    pads.Fan(direction * (.55f + .09f * i) + Vector3.up * .079f, .18f + i % 3 * .045f, .8f, i);
                    Vector3 basePoint = direction * 2.01f;
                    reeds.Stem(basePoint, .32f + i % 4 * .11f, .027f);
                    reeds.Leaf(basePoint + Vector3.up * .15f, direction * .2f + Vector3.up * .22f, .049f);
                }
                AddIslandMotifMesh(spring, "Lily pads", pads.ToMesh("Wild spring lily pads"),
                    LumenMaterials.Get("wild-lilies", new Color(.32f, .62f, .33f)), Vector3.zero);
                AddIslandMotifMesh(spring, "Water reeds", reeds.ToMesh("Wild spring reeds"),
                    LumenMaterials.Get("wild-reeds", new Color(.30f, .50f, .30f)), Vector3.zero);
                for (int i = 0; i < 3; i++)
                    Ring(spring, new Vector3(-.25f + i * .36f, .083f, -.26f), .18f + i * .09f,
                        new Color(.49f, .76f, .73f), Vector3.zero);

                var ridge = MathGroup("Geora / faceted crystal ridge", grove, new Vector3(6.65f, 0, 3.9f));
                var crystals = new CampusMeshDraft();
                for (int i = 0; i < 11; i++)
                {
                    Vector3 point = new Vector3(Mathf.Sin(i * 1.55f) * 1.3f, .05f, (i - 4f) * .34f);
                    crystals.Rock(point, new Vector3(.23f + i % 4 * .13f, .55f + i % 4 * .43f, .27f + i % 3 * .11f), i * .81f);
                }
                AddIslandMotifMesh(ridge, "Crystal formation", crystals.ToMesh("Wild faceted amethyst formation"),
                    LumenMaterials.Get("wild-amethyst", WildHabitatAccents[1], .19f, .64f, .09f), Vector3.zero);
                // Broad ridge footing is outside Geora's approach and matches the visible shelf.
                Shape("Ridge stone shelf", PrimitiveType.Cube, ridge, new Vector3(.83f, .10f, .46f),
                    new Vector3(1.4f, .20f, 2.52f), new Color(.31f, .37f, .47f), true);
                WildFlowers(grove, new Vector3(-2.8f, 0, 8.31f), new Vector2(1.36f, .92f), WildHabitatAccents[2], 32);
                WildFlowers(grove, new Vector3(-3.7f, 0, -5.5f), new Vector2(1.4f, 1.5f), new Color(.80f, .51f, .64f), 13);
                WildFlowers(grove, new Vector3(6.9f, 0, -5.2f), new Vector2(2.5f, 1.7f), new Color(.57f, .67f, .95f), 17);

                WildWaypost(grove, new Vector3(1.46f, 0, -2.82f), Vector3.forward,
                    "← JAZIERKO", "↑ LÚKA    ↗ KRIŠTÁLE", WildHabitatAccents[2]);
                WildElderArch(grove, clearance);
                WildGroveScenery(grove, clearance);
            }

            private void BuildWildNorth(Transform grove)
            {
                var bridge = MathGroup("Wild bridge / North crossing", grove, WildNorthBridgeCenter - WildWorldCenter);
                var deck = Shape("North causeway", PrimitiveType.Cube, bridge, new Vector3(0, -.24f, 0),
                    new Vector3(4.3f, .48f, WildNorthBridgeLength), path, true);
                SeparateDeckFromMeadow(deck);
                var boards = new CampusMeshDraft();
                for (int i = 0; i < 13; i++)
                    boards.Box(new Vector3(0, .039f, (i - 6) * .5f), new Vector3(4.1f, .015f, .46f));
                AddIslandMotifMesh(bridge, "Northern bridge boards", boards.ToMesh("Wild north boards"),
                    LumenMaterials.GetSurface("wood", new Color(.51f, .38f, .28f), 1.35f), Vector3.zero);
                for (int side = -1; side <= 1; side += 2)
                {
                    Shape("North bridge guard", PrimitiveType.Cube, bridge, new Vector3(side * 2.05f, .40f, 0),
                        new Vector3(.16f, .80f, 6.55f), stone, true);
                    Shape("North bridge bronze lip", PrimitiveType.Cube, bridge, new Vector3(side * 2.05f, .82f, 0),
                        new Vector3(.24f, .065f, 6.65f), brass, false, .36f, .50f);
                    WildBridgeBeacon(bridge, new Vector3(side * 2.05f, .8525f, 2.92f), new Color(.50f, .89f, .83f));
                }

                var island = MathGroup("Divočina / Severné pobrežie", grove, WildNorthCenter - WildWorldCenter);
                Disc("Meadow", island, Vector3.zero, WildNorthRadius, 1.62f, new Color(.36f, .48f, .39f), true);
                IslandStonework(island, WildNorthRadius, new Color(.59f, .50f, .38f));
                var clearance = new WildSceneryClearance(island, WildNorthRadius);
                WildTrail(island, clearance, "North arrival path", path, 1.05f, .025f,
                    new Vector2(0, -12.4f), new Vector2(0, -9f), new Vector2(0, -5f), new Vector2(0, -.3f));
                WildTrail(island, clearance, "Lagoon loop", WildHabitatAccents[5], .81f, .028f,
                    new Vector2(0, -.3f), new Vector2(-3.7f, -.7f), new Vector2(-5.1f, 4.1f),
                    new Vector2(-3.8f, 7.4f), new Vector2(.9f, 8.5f), new Vector2(4.2f, 5.2f));
                WildTrail(island, clearance, "Cave loop", WildHabitatAccents[6], .81f, .030f,
                    new Vector2(4.2f, 5.2f), new Vector2(5.3f, 2.1f), new Vector2(6f, -1.1f),
                    new Vector2(3.2f, -4.3f), new Vector2(0, -5f));
                WildWaypost(island, new Vector3(-1.65f, 0, -4.0f), Vector3.forward,
                    "← JANTÁROVÁ LAGÚNA", "HRANOLOVÁ JASKYŇA →", WildHabitatAccents[5]);

                for (int i = 0; i < 6; i++)
                {
                    // Put the second tree behind the bank, clear of both the lagoon and its loop.
                    Vector3 edge = i == 1
                        ? new Vector3(-9.25f, 0, 7)
                        : Quaternion.Euler(0f, -104f + i * 46f, 0f) * Vector3.forward * (9.5f + .3f * (i % 3));
                    CompanionIsleTree(island, edge, .75f + i % 3 * .14f, i % 3);
                }
                WildFlowers(island, new Vector3(-4.1f, 0, 7.8f), new Vector2(3.3f, 1.8f), WildHabitatAccents[5], 29);
                WildFlowers(island, new Vector3(4.4f, 0, -5.7f), new Vector2(2.7f, 1.7f), WildHabitatAccents[6], 26);
                WildNorthLagoon(island);
                WildNorthCave(island);
                FrontierNorthTrail(island, clearance);
                WildNorthScenery(island, clearance);
                BuildWildNorthLookout(island);
            }

            private void WildNorthLagoon(Transform island)
            {
                var lagoon = MathGroup("Percenta / amber lagoon", island, new Vector3(-8.3f, 0f, 3.6f));
                Disc("Lagoon sandstone bank", lagoon, Vector3.up * .044f, 2.58f, .05f, new Color(.67f, .54f, .35f), false);
                Disc("Lagoon water", lagoon, Vector3.up * .063f, 2.37f, .031f, new Color(.24f, .54f, .53f), false, .14f, .85f);
                var reeds = new CampusMeshDraft();
                var quartz = new CampusMeshDraft();
                for (int i = 0; i < 23; i++)
                {
                    float a = i * 2.4f;
                    var at = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (2.22f + i % 3 * .08f);
                    reeds.Stem(at, .33f + i % 5 * .10f, .035f);
                    reeds.Leaf(at + Vector3.up * .16f, at.normalized * .24f + Vector3.up * .31f, .053f);
                    if (i % 3 == 0) quartz.Rock(at * 1.12f, new Vector3(.23f,.30f,.24f), i);
                }
                AddIslandMotifMesh(lagoon, "Amber reeds", reeds.ToMesh("North lagoon reeds"),
                    LumenMaterials.Get("north-lagoon-reeds", new Color(.73f, .59f, .27f)), Vector3.zero);
                AddIslandMotifMesh(lagoon, "Sunstone pebbles", quartz.ToMesh("North sunstones"),
                    LumenMaterials.Get("north-sunstone", new Color(.96f, .66f, .29f), .28f, .64f, .12f), Vector3.zero);
                for (int i = 0; i < 3; i++)
                    Ring(lagoon, new Vector3(.38f, .085f, -.24f), .28f + i * .33f, new Color(.69f, .81f, .60f), Vector3.zero);
            }

            private void WildNorthCave(Transform island)
            {
                var cave = MathGroup("Prizma / prism cavern", island, new Vector3(7.65f, 0, .95f));
                var ribs = new CampusMeshDraft();
                var facets = new CampusMeshDraft();
                for (int i = 0; i < 8; i++)
                {
                    float angle = (i + .25f) * Mathf.PI / 7.5f;
                    var stonePoint = new Vector3(Mathf.Cos(angle) * 1.76f, Mathf.Sin(angle) * 2.1f, .24f);
                    ribs.Rock(stonePoint, new Vector3(.63f, .63f, .76f), i * .82f);
                    facets.Rock(stonePoint * .84f + Vector3.forward * .40f, new Vector3(.22f, .38f + i % 3 * .12f, .27f), i * 1.64f);
                }
                AddIslandMotifMesh(cave, "Basalt ribs", ribs.ToMesh("North cave basalt"),
                    LumenMaterials.GetSurface("stone", new Color(.29f, .33f, .46f), 1.2f), Vector3.zero);
                AddIslandMotifMesh(cave, "Prismatic crystals", facets.ToMesh("North cave crystal facets"),
                    LumenMaterials.Get("north-prismatic-facets", WildHabitatAccents[6], .21f, .72f, .22f), Vector3.zero);
                var rubble = new CampusMeshDraft();
                for (int i = 0; i < 9; i++)
                    rubble.Rock(new Vector3((i - 4) * .39f, .055f, .83f + (i % 3) * .21f),
                        new Vector3(.19f, .14f + i % 3 * .08f, .23f), i * .93f);
                AddIslandMotifMesh(cave, "Cave scree", rubble.ToMesh("North cave scree"),
                    LumenMaterials.Get("north-cave-scree", new Color(.38f, .43f, .52f)), Vector3.zero);
            }

            private void BuildWildAnnex(Transform grove)
            {
                var bridge = MathGroup("Wild bridge / Western crossing", grove, WildBridgeCenter - WildWorldCenter);
                var deck = Shape("Western causeway", PrimitiveType.Cube, bridge, new Vector3(0, -.24f, 0),
                    new Vector3(5f, .48f, 3.6f), path, true);
                SeparateDeckFromMeadow(deck);
                var slats = new CampusMeshDraft();
                for (int slat = 0; slat < 10; slat++)
                    slats.Box(new Vector3((slat - 4.5f) * .48f, .039f, 0), new Vector3(.43f, .015f, 3.43f));
                AddIslandMotifMesh(bridge, "Weathered bridge planks", slats.ToMesh("Wild bridge planks"),
                    LumenMaterials.GetSurface("wood", new Color(.58f, .43f, .30f), 1.4f), Vector3.zero);
                for (int side = -1; side <= 1; side += 2)
                {
                    Shape("Bridge stone parapet", PrimitiveType.Cube, bridge, new Vector3(0, .46f, side * 1.71f),
                        new Vector3(4.68f, .92f, .23f), new Color(.39f, .44f, .46f), true);
                    Shape("Copper rail cap", PrimitiveType.Cube, bridge, new Vector3(0, .94f, side * 1.71f),
                        new Vector3(4.76f, .085f, .29f), brass, false, .36f, .5f);
                    WildBridgeBeacon(bridge, new Vector3(2.18f, .9825f, side * 1.71f), new Color(.99f, .71f, .39f));
                }

                var annex = MathGroup("Divočina / Western terraces", grove, WildAnnexCenter - WildWorldCenter);
                Disc("Meadow", annex, Vector3.zero, WildAnnexRadius, 1.36f, new Color(.49f, .44f, .30f), true);
                IslandStonework(annex, WildAnnexRadius, new Color(.60f, .44f, .31f));
                var clearance = new WildSceneryClearance(annex, WildAnnexRadius);
                WildTrail(annex, clearance, "Terrace arrival", path, 1.1f, .025f,
                    new Vector2(7.05f, 0), new Vector2(4.3f, 0), new Vector2(1.5f, 0), new Vector2(-2.35f, -.3f));
                WildTrail(annex, clearance, "Arch terrace", WildHabitatAccents[3], .91f, .029f,
                    new Vector2(1.5f, 0), new Vector2(.15f, 1.5f), new Vector2(-1.6f, 3.45f), new Vector2(-3.7f, 3.85f), new Vector2(-4.8f, 2.0f), new Vector2(-2.35f, -.3f));
                WildTrail(annex, clearance, "Chart garden terrace", WildHabitatAccents[4], .92f, .032f,
                    new Vector2(1.5f, 0), new Vector2(.48f, -1.6f), new Vector2(-1.2f, -4.2f), new Vector2(-3.25f, -4.45f), new Vector2(-4.9f, -2.8f), new Vector2(-2.35f, -.3f));

                WildWaypost(annex, new Vector3(3.35f, 0, 1.36f), Vector3.left,
                    "← ZÁHRADA GRAFOV", "DVOJITÉ OBLÚKY →", WildHabitatAccents[3]);
                WildWaypost(annex, new Vector3(-3.48f, 0, .33f), Vector3.left,
                    "ZÁPADNÁ VYHLIADKA", "", WildHabitatAccents[4]);
                WildTerraceArches(annex);
                WildGraphGarden(annex);
                CompanionIsleTree(annex, new Vector3(4.75f, 0, 3.6f), .74f, 1);
                CompanionIsleTree(annex, new Vector3(4.8f, 0, -4.0f), .82f, 2);
                CompanionIsleTree(annex, new Vector3(-3.8f, 0, 6.25f), .8f, 0);
                WildFlowers(annex, new Vector3(2.35f, 0, -5.1f), new Vector2(1.46f, .9f), WildHabitatAccents[4], 17);
                WildFlowers(annex, new Vector3(3.65f, 0, 2.05f), new Vector2(2.1f, 1.3f), WildHabitatAccents[3], 15);
                WildFlowers(annex, new Vector3(-5.3f, 0, .1f), new Vector2(1.7f, 1.0f), new Color(.93f, .74f, .36f), 17);
                var overlook = MathGroup("Terrace / west overlook", annex, new Vector3(-6.85f, 0, .05f));
                Shape("Overlook stone rail", PrimitiveType.Cube, overlook, new Vector3(0, .49f, 0),
                    new Vector3(.23f, .98f, 2.7f), stone, true);
                Shape("Overlook rail copper lip", PrimitiveType.Cube, overlook, new Vector3(0, .99f, 0),
                    new Vector3(.30f, .075f, 2.78f), brass, false, .4f, .5f);
                for (int side = -1; side <= 1; side += 2) Lantern(overlook, new Vector3(.12f, 0, side * 1.35f));
                FrontierAnnexTrail(annex, clearance);
                WildAnnexScenery(annex, clearance);
            }

            private void WildTerraceArches(Transform annex)
            {
                var arches = MathGroup("Rovnik / weathered twin arches", annex, new Vector3(-1.75f, 0, 4.9f));
                var voussoirs = new CampusMeshDraft();
                var bronze = new CampusMeshDraft();
                for (int arch = 0; arch < 2; arch++)
                {
                    float z = arch * 1.15f;
                    Vector3 axle = new Vector3(0, 1.75f - .2f * arch, z);
                    for (int side = -1; side <= 1; side += 2)
                        Shape("Twin arch stone pier", PrimitiveType.Cube, arches, new Vector3(side * 1.1f, axle.y * .5f, z),
                            new Vector3(.34f, axle.y, .55f), path, true);
                    for (int block = 0; block < 9; block++)
                    {
                        float a = Mathf.Lerp(0, Mathf.PI, block / 9f), b = Mathf.Lerp(0, Mathf.PI, (block + .91f) / 9f);
                        Vector3 first = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0), second = new Vector3(Mathf.Cos(b), Mathf.Sin(b), 0);
                        CrestBeam(voussoirs, axle + first * 1.08f, axle + second * 1.08f, .36f);
                    }
                    bronze.Rock(axle + Vector3.up * 1.10f - Vector3.forward * .21f, new Vector3(.16f, .19f, .12f), 0);
                }
                AddIslandMotifMesh(arches, "Sandstone arch blocks", voussoirs.ToMesh("Twin terrace arches"),
                    LumenMaterials.GetSurface("stone", path, 1.3f), Vector3.zero);
                AddIslandMotifMesh(arches, "Balance keystones", bronze.ToMesh("Rovnik keystones"),
                    LumenMaterials.Get("wild-arch-bronze", WildHabitatAccents[3], .38f, .48f), Vector3.zero);
            }

            private void WildGraphGarden(Transform annex)
            {
                var garden = MathGroup("Datax / living bar chart", annex, new Vector3(-1.05f, 0, -5.73f));
                var caps = new CampusMeshDraft();
                for (int i = 0; i < 5; i++)
                {
                    float height = .62f + ((i * 3) % 5) * .38f;
                    Vector3 foot = new Vector3((i - 2) * .74f, 0, -.07f * i);
                    Shape("Chart garden stone bar", PrimitiveType.Cube, garden, foot + Vector3.up * (height * .5f),
                        new Vector3(.54f, height, .58f), Color.Lerp(stone, WildHabitatAccents[4], .4f + .08f * i), true);
                    caps.Box(foot + Vector3.up * (height + .04f), new Vector3(.62f, .08f, .67f));
                }
                AddIslandMotifMesh(garden, "Survey enamel caps", caps.ToMesh("Wild chart garden enamel"),
                    LumenMaterials.Get("wild-graph-enamel", WildHabitatAccents[4], .12f, .48f, .10f), Vector3.zero);
            }

            private void WildWaypost(Transform parent, Vector3 position, Vector3 forward, string title, string direction, Color accent)
            {
                var post = MathGroup("Wild trail marker / " + title, parent, position);
                post.localRotation = Quaternion.LookRotation(forward, Vector3.up);
                Shape("Trail post", PrimitiveType.Cube, post, new Vector3(0, .75f, 0),
                    new Vector3(.14f, 1.5f, .14f), trunk, true);
                RoutePlate(post, Vector3.up * 1.82f, title, direction, accent, 3.06f);
            }

            private void WildBridgeBeacon(Transform bridge, Vector3 mount, Color lens)
            {
                var beacon = MathGroup("Bridge rail beacon", bridge, mount);
                Shape("Bronze mounting shoe", PrimitiveType.Cube, beacon, Vector3.up * .0275f,
                    new Vector3(.21f, .055f, .21f), brass, false, .48f, .56f);
                Shape("Enamel beacon pedestal", PrimitiveType.Cube, beacon, Vector3.up * .125f,
                    new Vector3(.125f, .15f, .125f), ink, false, .40f, .48f);
                Shape("Signal glass", PrimitiveType.Cube, beacon, Vector3.up * .315f,
                    new Vector3(.195f, .23f, .195f), lens, false, .09f, .63f, .38f);
                Shape("Bronze beacon roof", PrimitiveType.Cube, beacon, Vector3.up * .455f,
                    new Vector3(.235f, .055f, .235f), brass, false, .48f, .60f);
            }

            private static void WildTrail(Transform parent, WildSceneryClearance clearance, string name, Color color, float width, float y, params Vector2[] points)
            {
                clearance.KeepTrail(points, width + .1f);
                var samples = new List<Vector2> { points[0] };
                for (int i = 1; i < points.Length; i++)
                {
                    int divisions = Mathf.CeilToInt(Vector2.Distance(points[i - 1], points[i]) / .57f);
                    for (int step = 1; step <= divisions; step++)
                        samples.Add(Vector2.Lerp(points[i - 1], points[i], (float)step / divisions));
                }
                var trail = new CampusMeshDraft();
                Vector3 previousLeft = default, previousRight = default;
                for (int i = 0; i < samples.Count; i++)
                {
                    Vector2 tangent = (samples[Mathf.Min(i + 1, samples.Count - 1)] - samples[Mathf.Max(0, i - 1)]).normalized;
                    var side = new Vector3(-tangent.y, 0, tangent.x);
                    var center = new Vector3(samples[i].x, y, samples[i].y);
                    var left = center + side * (width + .09f * Mathf.Sin(i * 1.59f));
                    var right = center - side * (width + .08f * Mathf.Sin(i * 1.17f + 2.1f));
                    if (i > 0) trail.Quad(previousRight, previousLeft, left, right);
                    previousLeft = left;
                    previousRight = right;
                }
                AddIslandMotifMesh(parent, name, trail.ToMesh(name),
                    LumenMaterials.GetSurface("stone", Color.Lerp(new Color(.65f, .55f, .40f), color, .31f), 1.8f), Vector3.zero);
            }

            private static void WildFlowers(Transform parent, Vector3 center, Vector2 spread, Color accent, int count)
            {
                var stems = new CampusMeshDraft();
                var flowers = new CampusMeshDraft();
                for (int i = 0; i < count; i++)
                {
                    float angle = i * 2.39996f, distance = Mathf.Sqrt((i + 1f) / count);
                    Vector3 position = new Vector3(Mathf.Cos(angle) * distance * spread.x, .023f, Mathf.Sin(angle) * distance * spread.y);
                    float height = .19f + (i % 5) * .055f;
                    stems.Stem(position, height, .015f);
                    stems.Leaf(position + Vector3.up * (height * .35f), new Vector3(Mathf.Cos(angle) * .17f, .12f, Mathf.Sin(angle) * .17f), .042f);
                    flowers.Flower(position + Vector3.up * height, .078f + (i % 3) * .017f, angle);
                }
                AddIslandMotifMesh(parent, "Wild meadow leaves", stems.ToMesh("Wild meadow leaves"),
                    LumenMaterials.Get("wild-meadow-leaves", new Color(.27f, .50f, .28f)), center);
                AddIslandMotifMesh(parent, "Wild meadow flowers", flowers.ToMesh("Wild meadow flowers"),
                    LumenMaterials.Get("wild-flower-" + ColorUtility.ToHtmlStringRGB(accent), accent), center);
            }
        }
    }
}
