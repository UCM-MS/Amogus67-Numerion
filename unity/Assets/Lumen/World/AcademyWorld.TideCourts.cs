using UnityEngine;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        // Reuse the old botanical plots so the new shore gardens stay outside the bridge and NPC paths.
        internal static bool IsTideCourtBed(int bed) => bed == 0 || bed == 5;

        private sealed partial class Builder
        {
            private const float TideCourtEdgeY = .18f;
            private const float TideCourtWaterY = .105f;
            private const int TideCourtSegments = 48;
            private static Mesh tideStone, tideTiles, tideWater, tideShallows, tideLeaves, tideBlossoms, tideSeedHeads,
                tideEtching, tideRipple;

            private void AddTideCourts()
            {
                if (!tideStone) BuildTideCourtMeshes();

                Transform courts = MathGroup("Commons / Tide gardens", root, Vector3.zero);
                var motion = courts.gameObject.AddComponent<MathExhibitMotion>();
                Material masonry = LumenMaterials.GetSurface("stone", new Color32(192, 163, 129, 255), 1.15f, 0, .39f);
                Material glaze = LumenMaterials.Get("tide gardens / celadon tiles", new Color32(55, 123, 114, 255), .04f, .54f);
                Material etchedBronze = LumenMaterials.Get("tide gardens / bronze water scale", MeridianGold, .46f, .48f);
                Material blue = LumenMaterials.Get("tide gardens / deeper water", new Color32(30, 103, 138, 255), .18f, .83f);
                Material cyan = LumenMaterials.Get("tide gardens / turquoise shallows", new Color32(69, 173, 165, 255), .13f, .77f);
                Material wake = LumenMaterials.Get("tide gardens / wake", new Color32(130, 213, 202, 255), 0, .69f, .08f);
                Material leaf = LumenMaterials.Get("tide gardens / water iris leaves", new Color32(63, 129, 84, 255), 0, .37f);
                foreach (int bed in new[] { 0, 5 })
                {
                    Vector3 point = LivingCampusArt.BedCenter(0, bed);
                    point.y = 0;
                    bool amber = bed == 0;
                    Transform pool = MathGroup(amber ? "Apricot tide garden" : "Iris tide garden", courts, point);
                    pool.localRotation = Quaternion.Euler(0, amber ? 30 : 150, 0);
                    Color bloom = amber ? new Color32(251, 176, 112, 255) : new Color32(190, 162, 237, 255);
                    Material petal = LumenMaterials.Get(amber ? "tide gardens / apricot water iris" : "tide gardens / violet water iris",
                        bloom, 0, .30f);

                    AddIslandMotifMesh(pool, "Bevelled limestone catch basin", tideStone, masonry, Vector3.zero);
                    AddIslandMotifMesh(pool, "Laid ceramic waterline", tideTiles, glaze, Vector3.zero);
                    AddIslandMotifMesh(pool, "Enamel-blue reflection pool", tideWater, blue, Vector3.zero);
                    AddIslandMotifMesh(pool, "Lighter scallops below the waterline", tideShallows, cyan, Vector3.zero);
                    AddIslandMotifMesh(pool, "Floating leaves and windward irises", tideLeaves, leaf, Vector3.zero);
                    AddIslandMotifMesh(pool, "Iris petal groups", tideBlossoms, petal, Vector3.zero);
                    AddIslandMotifMesh(pool, "Dried grasses", tideSeedHeads, etchedBronze, Vector3.zero);
                    AddIslandMotifMesh(pool, "Calibrated bronze tide marks", tideEtching, etchedBronze, Vector3.zero);

                    var ripples = AddIslandMotifMesh(pool, "Moving broken wake", tideRipple, wake, new Vector3(.10f, TideCourtWaterY + .009f, .44f));
                    motion.Add(ripples, Vector3.up, 12, 0, .67f, amber ? .3f : 2.7f, amber ? 14f : -11f);
                }
            }

            private static void BuildTideCourtMeshes()
            {
                var masonry = new CampusMeshDraft();
                var tiles = new CampusMeshDraft();
                var water = new CampusMeshDraft();
                var shallows = new CampusMeshDraft();
                var leaves = new CampusMeshDraft();
                var blossoms = new CampusMeshDraft();
                var seeds = new CampusMeshDraft();
                var etching = new CampusMeshDraft();
                var wake = new CampusMeshDraft();
                for (int segment = 0; segment < TideCourtSegments; segment++)
                {
                    float start = 2 * Mathf.PI * segment / TideCourtSegments;
                    float end = 2 * Mathf.PI * (segment + 1) / TideCourtSegments;
                    TideBand(masonry, start, end, 0, .028f, .045f, TideCourtEdgeY - .036f);
                    TideBand(masonry, start, end, .045f, TideCourtEdgeY - .036f, .091f, TideCourtEdgeY);
                    TideBand(masonry, start, end, .091f, TideCourtEdgeY, .23f, TideCourtEdgeY);
                    TideBand(masonry, start, end, .23f, TideCourtEdgeY, .27f, .09f);
                    TideBand(shallows, start, end, .268f, TideCourtWaterY, .47f + .06f * Mathf.Sin(start * 5), TideCourtWaterY + .001f);
                    water.Triangle(Vector3.up * TideCourtWaterY, TideEdge(start, .268f, TideCourtWaterY), TideEdge(end, .268f, TideCourtWaterY));
                    if (segment % 8 == 0)
                        TideBand(etching, start, end, .12f, TideCourtEdgeY + .003f, .201f, TideCourtEdgeY + .003f);
                    else
                        TideBand(tiles, start + .008f, end - .008f, .12f, TideCourtEdgeY + .003f, .201f, TideCourtEdgeY + .003f);

                    // Seed heads stay on the lawn-side half of the basin, away from the central path.
                    if (segment % 3 == 0 && Mathf.Sin(start) > .18f)
                    {
                        Vector3 footing = TideEdge(start, .08f, TideCourtEdgeY);
                        float height = .21f + .22f * (1 + Mathf.Cos(start * 13)) * .5f;
                        leaves.Stem(footing, height, .010f);
                        leaves.Leaf(footing, new Vector3(.19f, height * .76f, .11f), .048f);
                        leaves.Leaf(footing, new Vector3(-.07f, height * .51f, -.14f), .039f);
                        seeds.Rock(footing + Vector3.up * height, new Vector3(.025f, .055f, .025f), start);
                        if (segment % 6 == 0)
                            blossoms.Flower(footing + Vector3.up * height * .82f, .072f, start);
                    }
                }

                for (int i = 0; i < 13; i++)
                {
                    float bearing = .7f + i * 2.39996f;
                    float distance = Mathf.Sqrt((i + .25f) / 13f) * .82f;
                    var point = new Vector3(Mathf.Sin(bearing) * distance * .98f - .22f, TideCourtWaterY + .007f,
                        Mathf.Cos(bearing) * distance * 1.06f - .32f);
                    leaves.Fan(point, .091f + .05f * (i % 3), .83f, i);
                    if (i % 3 == 0)
                        blossoms.Flower(point + Vector3.up * .027f, .071f + i * .002f, bearing);
                }

                for (int arc = 0; arc < 3; arc++)
                    for (int slice = 0; slice < 11; slice++)
                    {
                        float a = arc * 2.3f + slice * .105f, b = a + .105f;
                        float radius = .19f + arc * .125f;
                        Vector3 u = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                        Vector3 v = new Vector3(Mathf.Sin(b), 0, Mathf.Cos(b));
                        wake.Quad(u * radius, v * radius, v * (radius + .017f), u * (radius + .017f), true);
                    }

                tideWater = water.ToMesh("tide garden blue water");
                tideShallows = shallows.ToMesh("tide garden scalloped shallows");
                tideTiles = tiles.ToMesh("tide garden inlaid celadon");
                tideLeaves = leaves.ToMesh("tide garden irises and floating leaves");
                tideBlossoms = blossoms.ToMesh("tide garden flowers");
                tideSeedHeads = seeds.ToMesh("tide garden dried reed heads");
                tideEtching = etching.ToMesh("tide garden bronze graduations");
                tideRipple = wake.ToMesh("tide garden wake arcs");
                tideStone = masonry.ToMesh("tide garden ashlar coping");
            }

            private static void TideBand(CampusMeshDraft draft, float a, float b, float outside, float outsideY, float inside, float insideY)
            {
                draft.Quad(TideEdge(a, outside, outsideY), TideEdge(b, outside, outsideY),
                    TideEdge(b, inside, insideY), TideEdge(a, inside, insideY));
            }

            private static Vector3 TideEdge(float bearing, float inset, float y)
            {
                float curve = 1 + .075f * Mathf.Cos(bearing * 3 - .48f);
                return new Vector3(Mathf.Sin(bearing) * (1.53f - inset) * curve, y,
                    Mathf.Cos(bearing) * (1.74f - inset) * curve);
            }
        }
    }
}
