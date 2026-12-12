using UnityEngine;
using UnityEngine.Rendering;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        private sealed partial class Builder
        {
            private const float ApproachWidth = 4.65f;
            private const float ApproachDepth = 11.8f;
            private static readonly Bounds[] IslandStandParts =
            {
                new Bounds(Vector3.up * .09f, new Vector3(.88f, .18f, .78f)),
                new Bounds(Vector3.up * .2f, new Vector3(.63f, .12f, .57f)),
                new Bounds(new Vector3(0, .84f, -.16f), new Vector3(.13f, 1.27f, .16f)),
                new Bounds(Vector3.up * 1.46f, new Vector3(.22f, .19f, .37f))
            };
            private static readonly string[] IslandMotifNames =
            {
                "Divided water wheel", "Reed vanes", "Balance chimes",
                "Triangle frames", "Constellation", "Compass gear"
            };
            private static readonly Mesh[] IslandMotifs = new Mesh[IslandMotifNames.Length];
            private static Mesh islandMotifStands, islandArrivalPaving, islandWindReeds;

            private void IslandAtmospheres()
            {
                var group = MathGroup("Numerion / island atmospheres", root, Vector3.zero);
                MathExhibitMotion motion = null;
                Material limestone = null;
                if (!headless)
                {
                    motion = group.gameObject.AddComponent<MathExhibitMotion>();
                    limestone = LumenMaterials.Get("island-motif-limestone", new Color(.51f, .50f, .44f), 0, .35f);
                    if (!islandMotifStands) islandMotifStands = IslandMotifStands();
                    if (!islandArrivalPaving) islandArrivalPaving = IslandArrivalPaving();
                    if (!islandWindReeds) islandWindReeds = IslandWindReeds();
                }

                for (int island = 0; island < SectionPositions.Length; island++)
                {
                    Vector3 center = SectionPositions[island];
                    var shore = MathGroup(SubjectNames[island], group, center);
                    shore.localRotation = Quaternion.LookRotation(-center.normalized, Vector3.up);
                    for (int side = -1; side <= 1; side += 2)
                        foreach (Bounds part in IslandStandParts)
                        {
                            var collider = shore.gameObject.AddComponent<BoxCollider>();
                            collider.center = IslandStandAnchor(side) + part.center;
                            collider.size = part.size;
                        }

                    if (headless) continue;
                    AddIslandMotifMesh(shore, "Paired approach stands", islandMotifStands, limestone, Vector3.zero);

                    var color = Color.Lerp(SectionAccent(island), cream, .14f);
                    var glaze = LumenMaterials.Get("island-motif-enamel-" + island, color, .12f, .52f, .10f);
                    AddIslandMotifMesh(shore, "Step-free flagstone landing", islandArrivalPaving,
                        LumenMaterials.GetSurface("stone", Color.Lerp(path, color, .16f), 2), Vector3.zero);
                    var reeds = LumenMaterials.Get("island-wind-reeds-" + island, Color.Lerp(AtlasGreens[island], color, .22f));
                    if (!IslandMotifs[island]) IslandMotifs[island] = BuildIslandMotif(island);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var ornament = AddIslandMotifMesh(shore, IslandMotifNames[island], IslandMotifs[island], glaze,
                            IslandStandAnchor(side) + Vector3.up * 1.46f);
                        ornament.localRotation = Quaternion.Euler(0, side * -12, 0);
                        bool turns = island == 0 || island == 5;
                        motion.Add(ornament, turns || island == 2 ? Vector3.forward : Vector3.up,
                            3.5f + (island % 3) * 2, 0, .65f + island * .11f, island + side * 1.2f,
                            turns ? side * (island == 0 ? 8 : 13) : 0);

                        var grassClump = AddIslandMotifMesh(shore, "Windward seed heads", islandWindReeds, reeds,
                            new Vector3(side * 6.9f, .035f, 12.8f));
                        grassClump.localRotation = Quaternion.Euler(0, island * 47 + side * 28, 0);
                        grassClump.localScale = Vector3.one * (.8f + island % 3 * .15f);
                        motion.Add(grassClump, Vector3.forward, 6.5f, 0, 1.15f, island + side * .7f);
                    }
                }
            }

            private static Transform AddIslandMotifMesh(Transform parent, string name, Mesh mesh, Material material, Vector3 position)
            {
                var item = MathGroup(name, parent, position);
                item.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = item.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                return item;
            }

            private static Mesh IslandMotifStands()
            {
                var draft = new CampusMeshDraft();
                for (int side = -1; side <= 1; side += 2)
                    foreach (Bounds part in IslandStandParts)
                        draft.Box(IslandStandAnchor(side) + part.center, part.size);
                return draft.ToMesh("island approach stands");
            }

            private static Vector3 IslandStandAnchor(int side) => new Vector3(side * ApproachWidth, 0, ApproachDepth);

            private static Mesh IslandArrivalPaving()
            {
                var draft = new CampusMeshDraft();
                for (int row = 0; row < 8; row++)
                {
                    float z = 8.8f + row * .9f;
                    for (int slab = 0; slab < 4; slab++)
                    {
                        float x = (slab - 1.5f) * 1.15f + Mathf.Sin(row * 1.9f + slab) * .025f;
                        draft.Box(new Vector3(x, .014f, z), new Vector3(1.12f, .028f, .87f));
                    }
                }
                return draft.ToMesh("flush flagstones from bridge to pavilion");
            }

            private static Mesh IslandWindReeds()
            {
                var draft = new CampusMeshDraft();
                for (int reed = 0; reed < 9; reed++)
                {
                    float a = reed * 2.4f;
                    Vector3 direction = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                    Vector3 root = direction * (.11f + reed * .045f);
                    float height = .42f + (reed % 4) * .17f;
                    draft.Stem(root, height, .014f);
                    draft.Leaf(root + Vector3.up * (height * .33f), direction * .27f + Vector3.up * .17f, .041f);
                    draft.Leaf(root + Vector3.up * (height * .57f), -direction * .18f + Vector3.up * .18f, .028f);
                    draft.Rock(root + Vector3.up * height, new Vector3(.047f, .13f, .034f), a);
                }
                return draft.ToMesh("windward reed and seed heads");
            }

            private static Mesh BuildIslandMotif(int island)
            {
                var draft = new CampusMeshDraft();
                switch (island)
                {
                    case 0: DrawWaterWheel(draft); break;
                    case 1: DrawReedVanes(draft); break;
                    case 2: DrawBalanceChimes(draft); break;
                    case 3: DrawTriangleFrames(draft); break;
                    case 4: DrawConstellation(draft); break;
                    case 5: DrawCompassGear(draft); break;
                }
                return draft.ToMesh(IslandMotifNames[island]);
            }

            private static void DrawWaterWheel(CampusMeshDraft draft)
            {
                for (int fraction = 0; fraction < 4; fraction++)
                {
                    float start = fraction * 90 + 6;
                    for (int segment = 0; segment < 4; segment++)
                    {
                        float a = start + segment * 19.5f;
                        float b = a + 19.5f;
                        draft.Quad(MotifRadial(a, .37f), MotifRadial(a, .72f), MotifRadial(b, .72f), MotifRadial(b, .37f), true);
                    }
                    draft.Rock(MotifRadial(start + 39, .89f), new Vector3(.08f, .14f, .07f), 0);
                }
                draft.Rock(Vector3.zero, new Vector3(.13f, .28f, .10f), 0);
            }

            private static void DrawReedVanes(CampusMeshDraft draft)
            {
                draft.Box(Vector3.down * .28f, new Vector3(1.5f, .08f, .15f));
                for (int reed = 0; reed < 5; reed++)
                {
                    float x = reed < 2 ? -.65f + reed * .26f : .08f + (reed - 2) * .26f;
                    float height = .63f + reed * .10f;
                    var foot = new Vector3(x, -.26f, 0);
                    var tip = foot + Vector3.up * height;
                    draft.Stem(foot, height, .028f);
                    draft.Leaf(tip - Vector3.up * .23f, new Vector3(.17f, .26f, .12f), .075f);
                    draft.Rock(tip, new Vector3(.067f, .14f, .067f), 0);
                }
            }

            private static void DrawBalanceChimes(CampusMeshDraft draft)
            {
                draft.Box(Vector3.up * .31f, new Vector3(1.9f, .08f, .12f));
                draft.Rock(Vector3.up * .29f, new Vector3(.14f, .28f, .14f), 0);
                for (int side = -1; side <= 1; side += 2)
                    for (int chime = 0; chime < 3; chime++)
                    {
                        float height = .3f + chime * .11f;
                        var x = new Vector3(side * (.35f + chime * .25f), 0, 0);
                        draft.Box(x + Vector3.up * (.22f - height * .5f), new Vector3(.033f, height + .09f, .04f));
                        draft.Rock(x + Vector3.up * (.14f - height), new Vector3(.10f, .23f, .085f), 0);
                    }
            }

            private static void DrawTriangleFrames(CampusMeshDraft draft)
            {
                for (int layer = 0; layer < 3; layer++)
                {
                    float radius = .87f - layer * .22f;
                    float z = -.14f + layer * .14f;
                    for (int edge = 0; edge < 3; edge++)
                    {
                        float a = 90 + edge * 120 + layer * 15;
                        float b = a + 120;
                        draft.Quad(MotifRadial(a, radius, z), MotifRadial(a, radius - .17f, z),
                            MotifRadial(b, radius - .17f, z), MotifRadial(b, radius, z), true);
                    }
                }
            }

            private static void DrawConstellation(CampusMeshDraft draft)
            {
                var points = new[]
                {
                    new Vector3(-.85f, -.36f), new Vector3(-.46f, .16f), new Vector3(-.10f, -.14f),
                    new Vector3(.36f, .51f), new Vector3(.82f, .29f)
                };
                for (int point = 0; point < points.Length; point++)
                {
                    Vector3 start = points[point];
                    draft.Rock(start, new Vector3(.11f, .16f, .09f), 0);
                    if (point == points.Length - 1) continue;
                    Vector3 end = points[point + 1];
                    Vector3 edge = Vector3.Cross(Vector3.forward, end - start).normalized * .023f;
                    draft.Quad(start - edge, end - edge, end + edge, start + edge, true);
                }
            }

            private static void DrawCompassGear(CampusMeshDraft draft)
            {
                for (int tooth = 0; tooth < 12; tooth++)
                {
                    float a = tooth * 30;
                    draft.Quad(MotifRadial(a, .56f), MotifRadial(a, .69f),
                        MotifRadial(a + 30, .69f), MotifRadial(a + 30, .56f), true);
                    draft.Quad(MotifRadial(a + 4, .68f), MotifRadial(a + 7, .77f),
                        MotifRadial(a + 23, .77f), MotifRadial(a + 26, .68f), true);
                }
                for (int point = 0; point < 4; point++)
                {
                    float angle = point * 90;
                    draft.Quad(Vector3.zero, MotifRadial(angle - 45, .17f, .065f),
                        MotifRadial(angle, point % 2 == 0 ? .38f : .54f, .065f), MotifRadial(angle + 45, .17f, .065f), true);
                }
            }

            private static Vector3 MotifRadial(float degrees, float radius, float depth = 0)
            {
                float angle = degrees * Mathf.Deg2Rad;
                return new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, depth);
            }
        }
    }
}
