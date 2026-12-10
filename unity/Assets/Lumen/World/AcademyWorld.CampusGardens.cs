using UnityEngine;
using UnityEngine.Rendering;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        private sealed partial class Builder
        {
            private static readonly Vector3[] ArrivalGardenCenters =
            {
                new Vector3(-3.61f, 0, 13.57f), new Vector3(3.68f, 0, 13.96f)
            };

            private const float ArrivalBedWidth = .92f;
            private const float ArrivalBedLength = 1.94f;
            private static Mesh gardenCoping, gardenSoil, gardenCeramic, gardenLeaves, gardenIris, gardenCalyx;
            private static Mesh gardenTrunk, gardenCrownShade, gardenCrownSun, gardenBlossoms,
                gardenRacemes, gardenRacemeStems, gardenPetal;

            private void AddCampusGardens()
            {
                var gardens = MathGroup("Commons / orchard walk", root, Vector3.zero);
                for (int i = 0; i < ArrivalGardenCenters.Length; i++)
                {
                    float side = i == 0 ? -1 : 1;
                    Vector3 tree = ArrivalGardenCenters[i] + (i == 0 ?
                        new Vector3(-.23f, 0, -.82f) : new Vector3(.51f, 0, .57f));
                    // These sit behind the guided spawn routes. Match the trunk on clients and servers.
                    Transform planting = MathGroup(i == 0 ? "Apricot garden" : "Wisteria garden", gardens, ArrivalGardenCenters[i]);
                    ExpeditionSolidBox(gardens, "Orchard trunk collision", tree + Vector3.up * 1.15f,
                        new Vector3(.35f, 2.3f, .35f));
                    if (headless) continue;

                    if (!gardenCoping) BuildArrivalGardenMeshes();
                    var wind = planting.gameObject.AddComponent<MathExhibitMotion>();
                    var foliage = MathGroup("Skyward branches", planting, tree - ArrivalGardenCenters[i]);
                    foliage.localRotation = Quaternion.Euler(0, side * 28 + (i == 0 ? 0 : 180), 0);
                    var cork = LumenMaterials.Get("orchard-umber-bark", new Color(.30f, .20f, .16f), 0, .28f);
                    var lowerCrown = LumenMaterials.Get(i == 0 ? "orchard-salmon" : "orchard-dusk-purple",
                        i == 0 ? new Color(.79f, .34f, .30f) : new Color(.46f, .30f, .63f), 0, .29f);
                    var upperCrown = LumenMaterials.Get(i == 0 ? "orchard-apricot" : "orchard-periwinkle",
                        i == 0 ? new Color(1f, .65f, .43f) : new Color(.73f, .60f, .90f), 0, .29f);
                    var pollen = LumenMaterials.Get(i == 0 ? "orchard-ivory-pollen" : "orchard-lilac-pollen",
                        i == 0 ? new Color(1f, .87f, .66f) : new Color(.96f, .80f, .94f), 0, .35f);

                    AddIslandMotifMesh(planting, "Dressed limestone bed and bevels", gardenCoping,
                        LumenMaterials.GetSurface("stone", new Color(.68f, .63f, .53f), 1.35f), Vector3.zero);
                    AddIslandMotifMesh(planting, "Low dark soil", gardenSoil,
                        LumenMaterials.Get("orchard-dark-soil", new Color(.24f, .28f, .19f), 0, .16f), Vector3.zero);
                    AddIslandMotifMesh(planting, "Ceramic ribbon", gardenCeramic,
                        LumenMaterials.Get("orchard-glazed-trim", new Color(.15f, .43f, .40f), .08f, .52f), Vector3.zero);
                    AddIslandMotifMesh(planting, "Sword fern leaves", gardenLeaves,
                        LumenMaterials.Get("orchard-fern", new Color(.30f, .52f, .28f), 0, .37f), Vector3.zero);
                    AddIslandMotifMesh(planting, "Iris drifts", gardenIris, upperCrown, Vector3.zero);
                    AddIslandMotifMesh(planting, "Iris calyces", gardenCalyx, pollen, Vector3.zero);

                    var canopy = MathGroup("Flower crown in the wind", foliage, Vector3.up * 3.27f);
                    AddOrchardShadowCaster(foliage, "Forked tapered tree trunk", gardenTrunk, cork, Vector3.zero);
                    AddOrchardShadowCaster(canopy, "Layered lower flower boughs", gardenCrownShade, lowerCrown, Vector3.zero);
                    AddIslandMotifMesh(canopy, "Layers of lit flowers", gardenCrownSun, upperCrown, Vector3.zero);
                    AddIslandMotifMesh(canopy, "Sculpted blossom sprays", gardenBlossoms, pollen, Vector3.zero);
                    if (i == 1)
                    {
                        Material shadeStem = LumenMaterials.Get("wisteria stem", new Color(.28f, .33f, .33f), 0, .27f);
                        AddIslandMotifMesh(canopy, "Pendant wisteria stems", gardenRacemeStems, shadeStem, Vector3.zero);
                        AddIslandMotifMesh(canopy, "Folded wisteria blooms", gardenRacemes, pollen, Vector3.zero);
                    }
                    wind.Add(canopy, Vector3.forward, 2.5f, .023f, .85f, .9f + i * 2.4f);

                    // Small local loops keep ambient movement in the lawns and out of the crossing.
                    for (int petal = 0; petal < 3; petal++)
                    {
                        Vector3 pivot = foliage.localPosition + new Vector3(side * .24f, 1.42f + petal * .40f, -.22f + petal * .46f);
                        var orbit = MathGroup("Drifting petal", planting, pivot);
                        AddIslandMotifMesh(orbit, "Petal", gardenPetal, pollen,
                            new Vector3(side * .55f, .27f * (petal % 2), 0));
                        wind.Add(orbit, new Vector3(.32f, .16f, 1).normalized, 23, .21f, 1.1f + petal * .11f,
                            petal * 2.17f + i * .9f, 35 + petal * 6);
                    }
                }
            }

            private static void AddOrchardShadowCaster(Transform parent, string name, Mesh mesh, Material material, Vector3 position)
            {
                Transform piece = AddIslandMotifMesh(parent, name, mesh, material, position);
                piece.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
            }

            private static void BuildArrivalGardenMeshes()
            {
                var coping = new CampusMeshDraft();
                var soil = new CampusMeshDraft();
                var ceramic = new CampusMeshDraft();
                const int segments = 36;
                Vector3 Edge(int index, float inset, float height)
                {
                    float angle = index * Mathf.PI * 2 / segments;
                    return new Vector3(Mathf.Sin(angle) * (ArrivalBedWidth - inset), height,
                        Mathf.Cos(angle) * (ArrivalBedLength - inset));
                }
                for (int section = 0; section < segments; section++)
                {
                    int next = section + 1;
                    coping.Quad(Edge(section, 0, .011f), Edge(next, 0, .011f), Edge(next, 0, .074f), Edge(section, 0, .074f));
                    coping.Quad(Edge(section, 0, .074f), Edge(next, 0, .074f), Edge(next, .040f, .127f), Edge(section, .040f, .127f));
                    coping.Quad(Edge(section, .15f, .127f), Edge(section, .040f, .127f), Edge(next, .040f, .127f), Edge(next, .15f, .127f));
                    coping.Quad(Edge(next, .15f, .076f), Edge(section, .15f, .076f), Edge(section, .15f, .127f), Edge(next, .15f, .127f));
                    soil.Triangle(Vector3.up * .077f, Edge(section, .15f, .077f), Edge(next, .15f, .077f));
                    if (section % 6 != 0)
                        ceramic.Quad(Edge(section, .109f, .132f), Edge(section, .075f, .132f), Edge(next, .075f, .132f), Edge(next, .109f, .132f));
                }

                var leaves = new CampusMeshDraft();
                var iris = new CampusMeshDraft();
                var calyx = new CampusMeshDraft();
                for (int clump = 0; clump < 24; clump++)
                {
                    float angle = clump * 2.39996f;
                    float distance = .20f + .72f * Mathf.Sqrt((clump + .5f) / 24f);
                    Vector3 point = new Vector3(Mathf.Sin(angle) * .68f * distance, .08f, Mathf.Cos(angle) * 1.65f * distance);
                    for (int frond = 0; frond < 5; frond++)
                    {
                        float turn = angle + frond * 1.26f;
                        leaves.Leaf(point, new Vector3(Mathf.Sin(turn) * .22f, .19f + frond * .043f, Mathf.Cos(turn) * .23f), .06f);
                    }
                    float height = .24f + .19f * (.5f + .5f * Mathf.Sin(angle * 2));
                    leaves.Stem(point, height, .019f);
                    Vector3 tips = point + Vector3.up * height;
                    iris.Flower(tips, .11f + .024f * Mathf.Sin(angle), angle);
                    calyx.Rock(tips + Vector3.up * .014f, new Vector3(.034f, .046f, .034f), angle);
                }

                var bark = new CampusMeshDraft();
                var shade = new CampusMeshDraft();
                var sun = new CampusMeshDraft();
                var flowers = new CampusMeshDraft();
                var racemes = new CampusMeshDraft();
                var racemeStems = new CampusMeshDraft();
                Vector3 crown = Vector3.up * 3.27f;
                Vector3 elbow = new Vector3(-.14f, 1.47f, -.04f);
                Vector3 fork = new Vector3(.16f, 2.56f, .13f);
                AddTreeLimb(bark, Vector3.up * .03f, elbow, .24f, .132f, 8);
                AddTreeLimb(bark, elbow, fork, .132f, .09f, 8);
                for (int rootIndex = 0; rootIndex < 4; rootIndex++)
                {
                    float angle = rootIndex * Mathf.PI / 2 + .23f;
                    Vector3 end = new Vector3(Mathf.Cos(angle) * .34f, .08f, Mathf.Sin(angle) * .33f);
                    AddTreeLimb(bark, Vector3.up * .43f, end, .074f, .020f, 6);
                }
                for (int branch = 0; branch < 5; branch++)
                {
                    float angle = branch * Mathf.PI * .4f + .38f;
                    Vector3 direction = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                    Vector3 across = Vector3.Cross(Vector3.up, direction);
                    float reach = branch % 2 == 0 ? 1.08f : .73f;
                    Vector3 blossom = direction * reach + Vector3.up * (.12f + branch * .13f);
                    AddTreeLimb(bark, Vector3.Lerp(elbow, fork, .69f + .075f * branch), crown + blossom,
                        .095f, .032f, 6);
                    AddCanopyLobe(shade, blossom, new Vector3(.71f, .32f, .67f), branch * 1.42f, 5, 11);
                    AddCanopyLobe(sun, blossom + new Vector3(.02f, .21f, .03f), new Vector3(.62f, .35f, .56f), angle, 5, 11);
                    for (int cluster = 0; cluster < 3; cluster++)
                    {
                        float flank = cluster - 1;
                        Vector3 fringe = blossom + direction * (.52f - .08f * Mathf.Abs(flank))
                            + across * (flank * .41f) - Vector3.up * (.04f + .08f * (cluster % 2));
                        AddCanopyLobe(shade, fringe, new Vector3(.30f, .17f, .29f), angle + cluster, 4, 8);
                        AddCanopyLobe(sun, fringe + Vector3.up * .12f, new Vector3(.24f, .17f, .22f), angle + cluster, 4, 7);
                        for (int bloom = 0; bloom < 3; bloom++)
                        {
                            Vector3 spray = fringe + direction * (.21f - bloom * .035f)
                                + across * ((bloom - 1) * .15f) + Vector3.up * (.17f + bloom * .025f);
                            OrchardBlossom(flowers, spray, direction + Vector3.up * .45f, .072f + bloom * .009f, angle + bloom);
                        }
                    }
                    for (int cluster = 0; cluster < 2; cluster++)
                    {
                        Vector3 root = blossom + direction * (.51f + cluster * .12f)
                            + across * ((cluster - .5f) * .35f) - Vector3.up * .15f;
                        float drop = .53f + ((branch * 5 + cluster) % 4) * .092f;
                        Vector3 tip = root - Vector3.up * drop + across * ((cluster - .5f) * .16f);
                        AddTreeLimb(racemeStems, root, tip, .014f, .006f, 5);
                        for (int level = 0; level < 6; level++)
                        {
                            float weight = (level + 1) / 7f;
                            Vector3 face = level % 2 == 0 ? direction + across * .40f : direction - across * .58f;
                            float radius = Mathf.Lerp(.106f, .046f, weight);
                            Vector3 flower = Vector3.Lerp(root, tip, weight) + face.normalized * radius * .34f;
                            OrchardBlossom(racemes, flower, face - Vector3.up * .4f, radius, angle + level * .58f);
                        }
                    }
                }
                AddCanopyLobe(shade, new Vector3(.02f, .15f, -.03f), new Vector3(.95f, .51f, .91f), 1, 5, 11);
                AddCanopyLobe(sun, new Vector3(.11f, .76f, -.13f), new Vector3(.77f, .48f, .69f), 2, 5, 11);
                var petal = new CampusMeshDraft();
                petal.Leaf(Vector3.left * .07f, new Vector3(.14f, .045f, 0), .046f);

                gardenSoil = soil.ToMesh("dark soil inset");
                gardenCeramic = ceramic.ToMesh("glazed planter border");
                gardenLeaves = leaves.ToMesh("fern and iris blades");
                gardenIris = iris.ToMesh("iris flowers");
                gardenCalyx = calyx.ToMesh("iris gold centres");
                gardenTrunk = bark.ToMesh("orchard branches");
                gardenCrownShade = shade.ToMesh("orchard crown shaded boughs");
                gardenCrownSun = sun.ToMesh("orchard crown sunlit boughs");
                gardenBlossoms = flowers.ToMesh("orchard blossom sprays");
                gardenRacemes = racemes.ToMesh("wisteria pendants");
                gardenRacemeStems = racemeStems.ToMesh("wisteria pendant stems");
                gardenPetal = petal.ToMesh("orchard petals");
                gardenCoping = coping.ToMesh("chamfered limestone planter");
            }

            private static void OrchardBlossom(CampusMeshDraft mesh, Vector3 center, Vector3 face, float radius, float phase)
            {
                face.Normalize();
                Vector3 right = Vector3.Cross(Vector3.up, face).normalized;
                Vector3 up = Vector3.Cross(face, right);
                for (int petal = 0; petal < 5; petal++)
                {
                    float angle = phase + petal * Mathf.PI * .4f;
                    var radial = right * Mathf.Cos(angle) + up * Mathf.Sin(angle);
                    var across = Vector3.Cross(face, radial);
                    Vector3 fold = center + radial * (radius * .60f) + face * (radius * .26f);
                    Vector3 outer = center + radial * radius + face * (radius * .09f);
                    mesh.Triangle(center, fold - across * (radius * .28f), outer, true);
                    mesh.Triangle(center, outer, fold + across * (radius * .28f), true);
                }
            }
        }
    }
}
