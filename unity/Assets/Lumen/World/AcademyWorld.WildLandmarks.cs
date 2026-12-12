using UnityEngine;
using UnityEngine.Rendering;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        private sealed partial class Builder
        {
            private static readonly Vector3 WestElderRoot = new(-3.05f, 0, 2.6f);
            private static readonly Vector3 EastElderRoot = new(2.1f, 0, 2.6f);
            private static readonly Color ElderBark = new(.38f, .25f, .17f);
            private static readonly Color ElderSunBark = new(.54f, .37f, .22f);
            private static readonly Color ElderLeaf = new(.24f, .49f, .26f);
            private static readonly Color ElderSunLeaf = new(.68f, .69f, .26f);

            private void WildElderArch(Transform grove, WildSceneryClearance clearance)
            {
                if (headless || !clearance.Fits(new Vector2(WestElderRoot.x, WestElderRoot.z), .94f)
                    || !clearance.Fits(new Vector2(EastElderRoot.x, EastElderRoot.z), .78f))
                    return;

                var arch = MathGroup("Divočina / Elder tree arch", grove, new Vector3(0, 0, 2.6f));
                var bark = new CampusMeshDraft();
                var barkLight = new CampusMeshDraft();
                var leaf = new CampusMeshDraft();
                var leafLight = new CampusMeshDraft();
                var flowers = new CampusMeshDraft();

                var west = new[]
                {
                    new Vector3(WestElderRoot.x, -.04f, 0), new Vector3(-3.29f, .74f, .1f),
                    new Vector3(-3.2f, 1.69f, .29f), new Vector3(-2.95f, 2.78f, .34f),
                    new Vector3(-2.38f, 3.52f, .24f), new Vector3(-1.45f, 4.13f, .12f),
                    new Vector3(-.49f, 4.35f, -.03f), new Vector3(.27f, 4.49f, -.25f)
                };
                var east = new[]
                {
                    new Vector3(EastElderRoot.x, -.04f, 0), new Vector3(2.36f, .58f, .13f),
                    new Vector3(2.57f, 1.46f, .38f), new Vector3(2.38f, 2.57f, .44f),
                    new Vector3(1.86f, 3.45f, .30f), new Vector3(1.13f, 4.05f, .08f),
                    new Vector3(.40f, 4.39f, -.13f), new Vector3(-.31f, 4.51f, -.33f)
                };
                ElderBranch(bark, barkLight, west, new[] { .49f, .41f, .31f, .26f, .22f, .15f, .09f, .031f });
                ElderBranch(bark, barkLight, east, new[] { .36f, .31f, .28f, .24f, .18f, .13f, .087f, .032f });
                ElderOutgrowth(bark, barkLight, west[2], new Vector3(-3.83f, 2.4f, .26f), new Vector3(-4.32f, 2.59f, -.24f), .22f);
                ElderOutgrowth(bark, barkLight, west[4], new Vector3(-2.91f, 4.21f, .39f), new Vector3(-3.77f, 4.72f, .47f), .19f);
                ElderOutgrowth(bark, barkLight, east[3], new Vector3(3.25f, 3.10f, .29f), new Vector3(3.72f, 3.34f, -.07f), .19f);
                ElderOutgrowth(bark, barkLight, east[5], new Vector3(1.63f, 4.61f, .55f), new Vector3(2.62f, 4.96f, .75f), .15f);
                ElderOutgrowth(bark, barkLight, west[6], new Vector3(-.76f, 4.69f, -.6f), new Vector3(-.81f, 4.99f, -1f), .09f);

                ElderRoots(bark, barkLight, west[0], -.11f, 1);
                ElderRoots(bark, barkLight, east[0], .56f, .78f);
                ElderCrown(leaf, leafLight, new Vector3(-3.74f, 4.88f, .48f), new Vector3(1.28f, .65f, .83f), .24f);
                ElderCrown(leaf, leafLight, new Vector3(-2.48f, 4.65f, .2f), new Vector3(1.23f, .57f, .76f), 2.55f);
                ElderCrown(leaf, leafLight, new Vector3(-4.28f, 2.87f, -.18f), new Vector3(.88f, .43f, .66f), 1.32f);
                ElderCrown(leaf, leafLight, new Vector3(3.61f, 3.58f, -.07f), new Vector3(1.06f, .52f, .72f), .6f);
                ElderCrown(leaf, leafLight, new Vector3(2.56f, 5.09f, .74f), new Vector3(1.31f, .61f, .91f), 2.28f);
                ElderCrown(leaf, leafLight, new Vector3(1.65f, 4.78f, -.10f), new Vector3(1.05f, .49f, .78f), 4.02f);
                ElderCrown(leaf, leafLight, new Vector3(-.80f, 5.05f, -.97f), new Vector3(.68f, .36f, .56f), 1.03f);

                for (int i = 0; i < 13; i++)
                {
                    bool westTrunk = i % 2 == 0;
                    float side = westTrunk ? -1 : 1;
                    float stem = westTrunk ? WestElderRoot.x : EastElderRoot.x;
                    var crown = new Vector3(stem + side * (.18f + .046f * i), .13f + .056f * (i % 4),
                        -.6f + i * .098f);
                    flowers.Rock(crown, new Vector3(.07f, .037f, .084f), i * .5f);
                }

                var trunks = AddIslandMotifMesh(arch, "Weathered trunks and braided roots", bark.ToMesh("Elder arch weathered bark"),
                    LumenMaterials.GetSurface("wood", ElderBark, .88f), Vector3.zero);
                AddIslandMotifMesh(arch, "Sunlit bark ridges", barkLight.ToMesh("Elder arch split bark"),
                    LumenMaterials.GetSurface("wood", ElderSunBark, .88f), Vector3.zero);
                var canopy = AddIslandMotifMesh(arch, "Layered elder canopies", leaf.ToMesh("Elder crowns"),
                    LumenMaterials.Get("wild-elder-leaves", ElderLeaf), Vector3.zero);
                AddIslandMotifMesh(arch, "Sunstruck perimeters", leafLight.ToMesh("Elder crown highlights"),
                    LumenMaterials.Get("wild-elder-light", ElderSunLeaf, 0, .36f, .03f), Vector3.zero);
                AddIslandMotifMesh(arch, "Pink lichen at the roots", flowers.ToMesh("Elder lichen"),
                    LumenMaterials.Get("wild-elder-lichen", new Color(.91f, .54f, .51f), 0, .27f, .045f), Vector3.zero);
                trunks.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
                canopy.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;

                clearance.KeepCircle(WestElderRoot, .94f);
                clearance.KeepCircle(EastElderRoot, .78f);
            }

            private static void ElderOutgrowth(CampusMeshDraft core, CampusMeshDraft ribs,
                Vector3 start, Vector3 bend, Vector3 tip, float radius)
            {
                ElderBranch(core, ribs, new[] { start, bend, tip }, new[] { radius, radius * .6f, radius * .18f });
            }

            private static void ElderRoots(CampusMeshDraft bark, CampusMeshDraft light, Vector3 root, float phase, float scale)
            {
                for (int i = 0; i < 4; i++)
                {
                    float angle = phase + i * Mathf.PI * .5f;
                    Vector3 heading = new(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                    ElderOutgrowth(bark, light, root + Vector3.up * (.24f * scale),
                        root + heading * (.55f * scale) + Vector3.up * (.105f * scale),
                        root + heading * (.9f * scale), (.13f + .018f * i) * scale);
                }
            }

            private static void ElderBranch(CampusMeshDraft core, CampusMeshDraft edges, Vector3[] points, float[] radii)
            {
                const int sides = 8;
                var rings = new Vector3[points.Length, sides];
                for (int point = 0; point < points.Length; point++)
                {
                    Vector3 axis = (points[Mathf.Min(point + 1, points.Length - 1)] - points[Mathf.Max(0, point - 1)]).normalized;
                    Vector3 x = Vector3.Cross(Mathf.Abs(axis.z) < .95f ? Vector3.forward : Vector3.up, axis).normalized;
                    Vector3 z = Vector3.Cross(axis, x);
                    for (int side = 0; side < sides; side++)
                    {
                        float angle = (side + .11f * point) * (2 * Mathf.PI / sides);
                        float ripple = 1 + .09f * Mathf.Sin(side * 1.53f + point * .45f);
                        rings[point, side] = points[point] + (Mathf.Cos(angle) * x + Mathf.Sin(angle) * z * .83f) * radii[point] * ripple;
                    }
                }
                for (int point = 0; point < points.Length - 1; point++)
                {
                    for (int side = 0; side < sides; side++)
                    {
                        int next = (side + 1) % sides;
                        var face = side == 2 || side == 3 || side == 6 ? edges : core;
                        face.Quad(rings[point, side], rings[point, next], rings[point + 1, next], rings[point + 1, side]);
                    }
                }
                int end = points.Length - 1;
                for (int side = 0; side < sides; side++)
                    core.Triangle(points[end], rings[end, side], rings[end, (side + 1) % sides]);
            }

            private static void ElderCrown(CampusMeshDraft shadow, CampusMeshDraft light, Vector3 center, Vector3 size, float phase)
            {
                for (int lobe = 0; lobe < 5; lobe++)
                {
                    float heading = lobe * 2.4f + phase;
                    float spread = lobe == 0 ? 0 : .53f;
                    Vector3 middle = center + new Vector3(Mathf.Sin(heading) * size.x * spread,
                        lobe == 0 ? size.y * .24f : -.10f, Mathf.Cos(heading) * size.z * spread);
                    Vector3 width = size * (lobe == 0 ? .80f : .55f + .10f * Mathf.Sin(heading));
                    float tilt = .18f * Mathf.Cos(heading);
                    Vector3 top = middle + new Vector3(tilt, width.y, .13f);
                    Vector3 bottom = middle + new Vector3(-tilt * .35f, -width.y * .59f, -.07f);
                    for (int side = 0; side < 7; side++)
                    {
                        Vector3 start = ElderLeafEdge(middle, width, heading, side);
                        Vector3 end = ElderLeafEdge(middle, width, heading, (side + 1) % 7);
                        (side < 2 || side == 6 ? light : shadow).Triangle(top, start, end);
                        shadow.Triangle(bottom, end, start);
                    }
                }
            }

            private static Vector3 ElderLeafEdge(Vector3 middle, Vector3 width, float heading, int side)
            {
                float angle = heading + side * (2 * Mathf.PI / 7f);
                float taper = 1 + .09f * Mathf.Cos(side * 2.15f + heading);
                return middle + new Vector3(Mathf.Sin(angle) * width.x * taper,
                    Mathf.Sin(angle * 1.8f) * width.y * .24f, Mathf.Cos(angle) * width.z * taper);
            }
        }
    }
}
