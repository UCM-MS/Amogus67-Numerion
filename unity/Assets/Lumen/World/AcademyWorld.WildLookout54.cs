using UnityEngine;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        private sealed partial class Builder
        {
            private static void BuildWildNorthLookout(Transform island)
            {
                // The skerry sits beyond the walkable shore with no false bridge or collider.
                Vector3 site = new Vector3(17.4f, 0f, 10.2f);
                Transform group = MathGroup("Severné pobrežie / Prílivová stráž", island, site);
                group.localRotation = Quaternion.LookRotation(-site.normalized);

                var rock = new CampusMeshDraft();
                var paleStrata = new CampusMeshDraft();
                var tower = new CampusMeshDraft();
                var verdigris = new CampusMeshDraft();
                var brasswork = new CampusMeshDraft();

                // A crooked sea stack widens at the waterline and supports a narrow octagonal watch house.
                for (int face = 0; face < 8; face++)
                {
                    Vector3 baseA = LookoutRockPoint(face, -16f, 3.65f, new Vector2(.7f, -.35f));
                    Vector3 baseB = LookoutRockPoint(face + 1, -16f, 3.65f, new Vector2(.7f, -.35f));
                    Vector3 waveA = LookoutRockPoint(face, -7.8f, 2.76f, new Vector2(.18f, -.22f));
                    Vector3 waveB = LookoutRockPoint(face + 1, -7.8f, 2.76f, new Vector2(.18f, -.22f));
                    Vector3 ledgeA = LookoutRockPoint(face, -1.65f, 2.22f, new Vector2(-.18f, .15f));
                    Vector3 ledgeB = LookoutRockPoint(face + 1, -1.65f, 2.22f, new Vector2(-.18f, .15f));
                    Vector3 capA = LookoutRockPoint(face, -.58f, 1.71f, Vector2.zero);
                    Vector3 capB = LookoutRockPoint(face + 1, -.58f, 1.71f, Vector2.zero);
                    rock.Quad(baseA, baseB, waveB, waveA);
                    rock.Quad(waveA, waveB, ledgeB, ledgeA);
                    rock.Quad(ledgeA, ledgeB, capB, capA);
                    rock.Triangle(Vector3.down * .58f, capA, capB);

                    float band = (face % 3) * .074f;
                    Vector3 relief = LookoutSector(face + .5f) * .032f;
                    paleStrata.Quad(
                        Vector3.Lerp(ledgeA, waveA, .26f + band) + relief,
                        Vector3.Lerp(ledgeB, waveB, .30f - band * .15f) + relief,
                        Vector3.Lerp(ledgeB, waveB, .26f - band * .15f) + relief,
                        Vector3.Lerp(ledgeA, waveA, .22f + band) + relief);
                }

                LookoutTier(tower, -.58f, -.31f, 1.40f, 1.46f);
                LookoutTier(tower, -.31f, 2.65f, 1.18f, .76f);
                LookoutTier(brasswork, 1.06f, 1.13f, 1.005f, .99f, false);
                LookoutTier(tower, 2.57f, 2.74f, .83f, .93f);
                LookoutTier(verdigris, 2.74f, 2.89f, .93f, 1.08f);
                LookoutTier(verdigris, 3.74f, 3.88f, 1.15f, 1.08f);
                LookoutTier(verdigris, 3.88f, 4.53f, 1.08f, .31f);
                LookoutTier(brasswork, 4.53f, 4.61f, .31f, .19f);

                var panes = new CampusMeshDraft();
                LookoutTier(panes, 2.89f, 3.75f, .76f, .70f, false);
                for (int face = 0; face < 8; face++)
                {
                    Vector3 edge = LookoutSector(face);
                    Vector3 nextEdge = LookoutSector((face + 1) % 8);
                    Vector3 underside = Vector3.up * 3.74f;
                    verdigris.Quad(underside + edge * .70f, underside + nextEdge * .70f,
                        underside + nextEdge * 1.15f, underside + edge * 1.15f);
                    Vector3 upright = edge * .78f;
                    brasswork.Box(upright + Vector3.up * 3.31f, new Vector3(.094f, .91f, .094f));
                    Vector3 window = LookoutSector(face + .5f);
                    Vector3 half = Vector3.Cross(Vector3.up, window) * .095f;
                    Vector3 lower = window * .837f + Vector3.up * 1.70f;
                    Vector3 upper = window * .761f + Vector3.up * 2.29f;
                    brasswork.Quad(lower - half, lower + half, upper + half, upper - half);
                }

                AddIslandMotifMesh(group, "Shaped basalt skerry", rock.ToMesh("north lookout basalt"),
                    LumenMaterials.GetSurface("stone", new Color(.23f, .29f, .33f), 1.55f), Vector3.zero);
                AddIslandMotifMesh(group, "Salt seams across the sea stack", paleStrata.ToMesh("north lookout rock seams"),
                    LumenMaterials.Get("north-lookout-strata", new Color(.35f, .47f, .47f)), Vector3.zero);
                AddIslandMotifMesh(group, "Weathered stone watch house", tower.ToMesh("north lookout masonry"),
                    LumenMaterials.GetSurface("stone", new Color(.69f, .62f, .49f), 1.35f), Vector3.zero);
                AddIslandMotifMesh(group, "Verdigris roof and eaves", verdigris.ToMesh("north lookout copper canopy"),
                    LumenMaterials.Get("north-lookout-copper", new Color(.21f, .43f, .40f), .30f, .43f), Vector3.zero);
                AddIslandMotifMesh(group, "Window casements and gallery trim", brasswork.ToMesh("north lookout frame"),
                    LumenMaterials.Get("north-lookout-brass", new Color(.43f, .29f, .19f), .35f, .38f), Vector3.zero);
                AddIslandMotifMesh(group, "Amber signal lantern", panes.ToMesh("north lookout lantern"),
                    LumenMaterials.Get("north-lookout-amber", new Color(.98f, .67f, .31f), .13f, .54f, .24f), Vector3.zero);

                var vane = new CampusMeshDraft();
                vane.Box(Vector3.up * .27f, new Vector3(.07f, .57f, .07f));
                vane.Box(Vector3.up * .48f, new Vector3(1.02f, .048f, .06f));
                vane.Quad(new Vector3(-.51f, .48f, 0f), new Vector3(-.33f, .48f, 0f),
                    new Vector3(-.33f, .71f, 0f), new Vector3(-.60f, .75f, 0f), true);
                vane.Triangle(new Vector3(.34f, .36f, 0f), new Vector3(.67f, .48f, 0f),
                    new Vector3(.34f, .60f, 0f), true);
                Transform needle = AddIslandMotifMesh(group, "Turning weather vane", vane.ToMesh("north lookout weather vane"),
                    LumenMaterials.Get("north-lookout-vane", new Color(.69f, .46f, .25f), .42f, .40f), Vector3.up * 4.6f);
                needle.gameObject.AddComponent<WildLandmarkMotion>().Initialize(9f);
            }

            private static Vector3 LookoutSector(float face)
            {
                float angle = face * Mathf.PI / 4f - Mathf.PI / 8f;
                return new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
            }

            private static Vector3 LookoutRockPoint(int face, float height, float radius, Vector2 center)
            {
                // Fixed angular variation keeps adjacent rock faces joined and avoids per-run scenery changes.
                float ridge = 1f + Mathf.Sin((face % 8) * 2.38f) * .14f;
                return LookoutSector(face % 8) * (radius * ridge) + new Vector3(center.x, height, center.y);
            }

            private static void LookoutTier(CampusMeshDraft draft, float lower, float upper, float bottomRadius, float topRadius,
                bool cover = true)
            {
                for (int face = 0; face < 8; face++)
                {
                    Vector3 a = LookoutSector(face);
                    Vector3 b = LookoutSector((face + 1) % 8);
                    Vector3 upperA = a * topRadius + Vector3.up * upper;
                    Vector3 upperB = b * topRadius + Vector3.up * upper;
                    draft.Quad(a * bottomRadius + Vector3.up * lower, b * bottomRadius + Vector3.up * lower, upperB, upperA);
                    if (cover) draft.Triangle(Vector3.up * upper, upperA, upperB);
                }
            }
        }
    }
}
