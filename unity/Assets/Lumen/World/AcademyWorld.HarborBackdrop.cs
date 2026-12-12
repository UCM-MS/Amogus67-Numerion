using UnityEngine;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        private sealed partial class Builder
        {
            private const float HarborWaterline = -15.62f;
            private const int HarborCliffSides = 14;

            // The tilted beds read as a single eroded coast. The three short intervals
            // at the foot, middle and brow expose the pale strata inside the rock.
            private static readonly float[] HarborElevations = { 0, .145f, .175f, .47f, .497f, .76f, .79f, .88f, 1 };
            private static readonly float[] HarborWidths = { 1.05f, 1, 1.015f, .70f, .74f, .59f, .62f, .51f, .38f };
            private static readonly float[] HarborShifts = { 0, -.02f, -.02f, -.07f, -.07f, -.13f, -.13f, -.17f, -.22f };
            private static Mesh harborStonework, harborStrata, harborTurf, harborWindbreak, harborBeaconMetal,
                harborCurtain, harborSpray, harborOuterStone, harborOuterTurf;

            private struct HarborCliff
            {
                public readonly Vector2 Center;
                public readonly Vector2 Radius;
                public readonly float Summit;
                public readonly float Phase;

                public HarborCliff(float x, float z, float radiusX, float radiusZ, float summit, float phase)
                {
                    Center = new Vector2(x, z);
                    Radius = new Vector2(radiusX, radiusZ);
                    Summit = summit;
                    Phase = phase;
                }
            }

            private static readonly HarborCliff[] NearHarborCliffs =
            {
                new HarborCliff(-30, -101, 15, 10, 25, .8f),
                new HarborCliff(-49, -112, 10.5f, 9, 16, 1.65f),
                new HarborCliff(-56, -98, 9, 7, 4.0f, 2.3f),
                new HarborCliff(37, -106, 17, 13, 24, 2.35f),
                new HarborCliff(54, -112, 17, 9, 15, 3.6f),
                new HarborCliff(55, -94, 10, 9, 5.5f, 3.9f),
                new HarborCliff(21, -93, 6, 6, .6f, .3f)
            };

            private static readonly HarborCliff[] OuterHarborCliffs =
            {
                new HarborCliff(-76, -151, 24, 20, 36, .4f),
                new HarborCliff(-55, -167, 23, 15, 30, 1.1f),
                new HarborCliff(-9, -181, 24, 15, 12, 2.3f),
                new HarborCliff(30, -175, 17, 10, 19, 1.7f),
                new HarborCliff(72, -147, 28, 15, 30, 3.2f),
                new HarborCliff(96, -153, 19, 18, 43, 3.8f)
            };

            private void AddObservatoryHarborBackdrop(GameObject academy)
            {
                if (!harborStonework) BuildHarborMeshes();
                var harbor = MathGroup("Meridian Sound / coastal skyline", academy.transform, Vector3.zero);
                AddHarborMesh(harbor, "Broken limestone escarpments", harborStonework, new Color(.37f, .52f, .56f));
                AddHarborMesh(harbor, "Weathered strata and survey beacon", harborStrata, new Color(.62f, .67f, .59f));
                AddHarborMesh(harbor, "Salt meadow on terraces", harborTurf, new Color(.32f, .57f, .45f));
                AddHarborMesh(harbor, "Windswept canopy silhouettes", harborWindbreak, new Color(.22f, .45f, .43f));
                AddHarborMesh(harbor, "Survey beacon teal cap", harborBeaconMetal, new Color(.29f, .50f, .56f));
                AddHarborMesh(harbor, "Braided bluewater", harborCurtain, new Color(.44f, .72f, .76f), .07f);
                AddHarborMesh(harbor, "Silver channels and broken plunge rings", harborSpray, new Color(.71f, .86f, .84f), .11f);
                AddHarborMesh(harbor, "Haze / outer cliffs", harborOuterStone, new Color(.46f, .59f, .66f), .11f);
                AddHarborMesh(harbor, "Haze / outer cliff crowns", harborOuterTurf, new Color(.44f, .59f, .61f), .11f);
            }

            private static void BuildHarborMeshes()
            {
                var stonework = new CampusMeshDraft();
                var strata = new CampusMeshDraft();
                var turf = new CampusMeshDraft();
                var windbreak = new CampusMeshDraft();
                var beaconMetal = new CampusMeshDraft();
                var curtain = new CampusMeshDraft();
                var spray = new CampusMeshDraft();
                var outerStone = new CampusMeshDraft();
                var outerTurf = new CampusMeshDraft();

                foreach (HarborCliff cliff in NearHarborCliffs)
                    DraftHarborCliff(cliff, stonework, strata, turf, windbreak);
                foreach (HarborCliff cliff in OuterHarborCliffs)
                    DraftHarborCliff(cliff, outerStone, outerStone, outerTurf, null);

                DraftSurveyBeacon(NearHarborCliffs[0], strata, beaconMetal);
                DraftHarborFalls(NearHarborCliffs[3], 2.75f, 1.32f, 8, curtain, spray);
                DraftHarborFalls(NearHarborCliffs[3], 4.35f, .59f, 7, curtain, spray);

                harborStonework = stonework.ToMesh("Harbor cliff faces");
                harborStrata = strata.ToMesh("Harbor limestone strata");
                harborTurf = turf.ToMesh("Harbor salt grass");
                harborWindbreak = windbreak.ToMesh("Harbor cliff trees");
                harborBeaconMetal = beaconMetal.ToMesh("Harbor roof");
                harborCurtain = curtain.ToMesh("Harbor falls");
                harborSpray = spray.ToMesh("Harbor cascade highlights");
                harborOuterStone = outerStone.ToMesh("Harbor outer cliffs");
                harborOuterTurf = outerTurf.ToMesh("Harbor outer cliff crowns");
            }

            private static void AddHarborMesh(Transform harbor, string name, Mesh mesh, Color tint, float glow = 0)
            {
                var material = LumenMaterials.Get("meridian harbor / " + name, tint, 0, .25f, glow);
                var part = AddIslandMotifMesh(harbor, name, mesh, material, Vector3.zero);
                part.GetComponent<MeshRenderer>().receiveShadows = false;
            }

            private static void DraftHarborCliff(HarborCliff cliff, CampusMeshDraft stonework, CampusMeshDraft strata,
                CampusMeshDraft turf, CampusMeshDraft windbreak)
            {
                for (int band = 1; band < HarborElevations.Length; band++)
                {
                    bool exposedStratum = band == 2 || band == 4 || band == 6;
                    var draft = band == 8 ? turf : exposedStratum ? strata : stonework;
                    for (int side = 0; side < HarborCliffSides; side++)
                    {
                        Vector3 a = HarborCliffPoint(cliff, band - 1, side);
                        Vector3 b = HarborCliffPoint(cliff, band, side);
                        Vector3 c = HarborCliffPoint(cliff, band, side + 1);
                        Vector3 d = HarborCliffPoint(cliff, band - 1, side + 1);
                        draft.Quad(a, b, c, d);
                    }
                }

                int top = HarborElevations.Length - 1;
                Vector3 crest = HarborCrownCenter(cliff);
                for (int side = 0; side < HarborCliffSides; side++)
                    turf.Triangle(crest, HarborCliffPoint(cliff, top, side + 1), HarborCliffPoint(cliff, top, side));

                if (windbreak == null) return;
                for (int cluster = 0; cluster < 5; cluster++)
                {
                    float turn = cliff.Phase + cluster * 2.39996f;
                    Vector3 stem = crest + new Vector3(Mathf.Cos(turn) * cliff.Radius.x * .23f, -.46f,
                        Mathf.Sin(turn) * cliff.Radius.y * .25f);
                    float crown = .56f + .38f * (1 + Mathf.Sin(turn * 2.4f));
                    windbreak.Stem(stem, crown * 1.35f, .14f);
                    windbreak.Rock(stem + new Vector3(.29f, crown * 1.14f, .12f), new Vector3(crown * 1.39f, crown, crown * .77f), turn);
                    windbreak.Rock(stem + new Vector3(.72f, crown * 1.30f, .04f), new Vector3(crown * 1.08f, crown * .78f, crown * .57f), turn * .65f);
                }
            }

            private static Vector3 HarborCrownCenter(HarborCliff cliff)
            {
                int top = HarborElevations.Length - 1;
                return new Vector3(cliff.Center.x + cliff.Radius.x * HarborShifts[top], cliff.Summit + .37f, cliff.Center.y);
            }

            private static Vector3 HarborCliffPoint(HarborCliff cliff, int band, int side)
            {
                float angle = Mathf.PI * 2 * (side % HarborCliffSides) / HarborCliffSides;
                float profile = HarborWidths[band] * (1 + .11f * Mathf.Sin(angle * 3 + cliff.Phase)
                    + .085f * Mathf.Cos(angle * 5 - cliff.Phase));
                float dip = Mathf.Cos(angle * 2 + cliff.Phase) * .63f + Mathf.Sin(angle + cliff.Phase) * 1.19f;
                return new Vector3(
                    cliff.Center.x + cliff.Radius.x * (Mathf.Cos(angle) * profile + HarborShifts[band]),
                    Mathf.Lerp(HarborWaterline - 1.2f, cliff.Summit, HarborElevations[band]) + dip * HarborElevations[band],
                    cliff.Center.y + cliff.Radius.y * Mathf.Sin(angle) * profile);
            }

            private static void DraftSurveyBeacon(HarborCliff cliff, CampusMeshDraft stonework, CampusMeshDraft metal)
            {
                Vector3 floor = HarborCrownCenter(cliff) + new Vector3(.25f, -.29f, 1.10f);
                stonework.Box(floor, new Vector3(4.8f, .6f, 3.4f));
                stonework.Box(floor + Vector3.up * .37f, new Vector3(3.9f, .32f, 2.6f));
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 pier = floor + new Vector3(side * 1.54f, 1.83f, 0);
                    stonework.Box(pier, new Vector3(.49f, 2.9f, 1.2f));
                    stonework.Box(pier + Vector3.up * 1.35f, new Vector3(.75f, .32f, 1.38f));
                }
                var eave = floor + Vector3.up * 3.2f;
                metal.Box(eave, new Vector3(3.92f, .25f, 1.88f));
                Vector3 ridge = eave + Vector3.up * 1.01f;
                metal.Triangle(eave + new Vector3(-1.95f, .125f, .95f), eave + new Vector3(1.95f, .125f, .95f), ridge);
                metal.Triangle(eave + new Vector3(1.95f, .125f, -.95f), eave + new Vector3(-1.95f, .125f, -.95f), ridge);
                metal.Triangle(eave + new Vector3(-1.95f, .125f, -.95f), eave + new Vector3(-1.95f, .125f, .95f), ridge);
                metal.Triangle(eave + new Vector3(1.95f, .125f, .95f), eave + new Vector3(1.95f, .125f, -.95f), ridge);
                metal.Rock(ridge + Vector3.up * .21f, new Vector3(.19f, .55f, .19f), .8f);
            }

            private static void DraftHarborFalls(HarborCliff cliff, float outlet, float width, int sourceBand,
                CampusMeshDraft curtain, CampusMeshDraft spray)
            {
                Vector3 previous = HarborOutlet(cliff, sourceBand, outlet);
                float previousWidth = width * .61f;
                for (int band = sourceBand - 1; band >= 0; band--)
                {
                    Vector3 point = HarborOutlet(cliff, band, outlet);
                    if (band == 0) point.y = HarborWaterline + .045f;
                    float spread = 1f - band / (float)sourceBand;
                    float currentWidth = width * Mathf.Lerp(.61f, 1.26f, spread);
                    AddHarborWaterSheet(curtain, previous, point, previousWidth, currentWidth, 0, 0, 1);
                    AddHarborWaterSheet(spray, previous, point, previousWidth, currentWidth, -.49f, -.29f, .20f);
                    AddHarborWaterSheet(spray, previous, point, previousWidth, currentWidth, .34f, .48f, .11f);
                    previous = point;
                    previousWidth = currentWidth;
                }

                // Preserve the clean bank silhouette. Broken foam arcs hug the lagoon below it.
                for (int ring = 0; ring < 2; ring++)
                {
                    float radius = width * (1.12f + .82f * ring);
                    Vector3 foamCenter = previous + new Vector3(0, .04f, .8f + .19f * ring);
                    for (int part = 0; part < 12; part++)
                    {
                        if ((part + ring) % 4 == 0) continue;
                        float a = part * Mathf.PI / 6;
                        float b = a + Mathf.PI * .15f;
                        Vector3 from = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a) * .51f);
                        Vector3 to = new Vector3(Mathf.Sin(b), 0, Mathf.Cos(b) * .51f);
                        spray.Quad(foamCenter + from * radius, foamCenter + from * (radius + .21f),
                            foamCenter + to * (radius + .21f), foamCenter + to * radius);
                    }
                }
            }

            private static Vector3 HarborOutlet(HarborCliff cliff, int band, float outlet)
            {
                int side = Mathf.FloorToInt(outlet);
                return Vector3.Lerp(HarborCliffPoint(cliff, band, side), HarborCliffPoint(cliff, band, side + 1),
                    outlet - side) + Vector3.forward * (.74f + .115f * (HarborElevations.Length - 1 - band));
            }

            private static void AddHarborWaterSheet(CampusMeshDraft mesh, Vector3 high, Vector3 low,
                float upperWidth, float lowerWidth, float upperBias, float lowerBias, float fraction)
            {
                Vector3 upper = high + new Vector3(upperWidth * upperBias, 0, fraction < 1 ? .055f : 0);
                Vector3 lower = low + new Vector3(lowerWidth * lowerBias, 0, fraction < 1 ? .055f : 0);
                Vector3 upperEdge = Vector3.right * upperWidth * fraction;
                Vector3 lowerEdge = Vector3.right * lowerWidth * fraction;
                mesh.Quad(upper + upperEdge, upper - upperEdge, lower - lowerEdge, lower + lowerEdge);
            }
        }
    }
}
