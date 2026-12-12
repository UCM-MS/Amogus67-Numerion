using UnityEngine;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        private sealed partial class Builder
        {
            private const int SeaArchSegments = 22;
            private static readonly Vector3 SeaArch = new Vector3(30, 4.2f, -70);
            private static readonly HarborCliff LanternHeadland = new HarborCliff(-30, -71.5f, 10.6f, 8.5f, 9.1f, 2.63f);
            private static Mesh astralLimestone, astralStrata, astralGrass, astralFoliage, astralBrass,
                astralCeramic, astralGlass, astralFoam, astralHull, astralSail, astralTack, astralWake;

            private void AstralHarbor()
            {
                if (headless) return;
                if (!astralLimestone) BuildAstralHarborMeshes();

                Transform harbor = MathGroup("Meridian Sound / sea arch and lens tower", root, Vector3.zero);
                var motion = harbor.gameObject.AddComponent<MathExhibitMotion>();
                AddHarborMesh(harbor, "Honey limestone arch and tower base", astralLimestone, new Color32(157, 155, 126, 255), .025f);
                AddHarborMesh(harbor, "Ochre exposed beds", astralStrata, new Color32(190, 174, 132, 255), .03f);
                AddHarborMesh(harbor, "Saltgrass terraces", astralGrass, new Color32(98, 145, 102, 255));
                AddHarborMesh(harbor, "Wind-shaped dark pines", astralFoliage, new Color32(53, 104, 87, 255));
                AddHarborMesh(harbor, "Tidal observatory bronze", astralBrass, new Color32(204, 153, 88, 255), .035f);
                AddHarborMesh(harbor, "Night teal glazed tiles", astralCeramic, new Color32(33, 94, 96, 255));
                AddHarborMesh(harbor, "Warm lens glass", astralGlass, new Color32(255, 209, 131, 255), .24f);
                AddHarborMesh(harbor, "Foam on the headlands", astralFoam, new Color32(148, 206, 195, 255), .11f);

                AddHarborSkiff(harbor, motion, "Apricot survey sail", new Vector3(24, HarborWaterline, -42), 4.4f, 2.5f,
                    new Color32(234, 179, 118, 255));
                AddHarborSkiff(harbor, motion, "Indigo survey sail", new Vector3(-23.5f, HarborWaterline, -40), 4.9f, -2.1f,
                    new Color32(147, 179, 204, 255));
            }

            private static void AddHarborSkiff(Transform harbor, MathExhibitMotion motion, string name,
                Vector3 center, float radius, float spin, Color sailTint)
            {
                Transform channel = MathGroup(name + " / mooring loop", harbor, center);
                Transform skiff = MathGroup(name, channel, Vector3.right * radius);
                skiff.localRotation = Quaternion.Euler(0, spin > 0 ? 180 : 0, 0);
                AddHarborMesh(skiff, "Varnished cedar skiff", astralHull, new Color32(112, 80, 58, 255));
                AddHarborMesh(skiff, name + " textile", astralSail, sailTint, .045f);
                AddHarborMesh(skiff, "Bronze rig and gunwale", astralTack, new Color32(202, 165, 88, 255));
                Transform wake = MathGroup("Waterline trail", channel, skiff.localPosition);
                wake.localRotation = skiff.localRotation;
                AddHarborMesh(wake, "Parted water behind hull", astralWake, new Color32(124, 193, 183, 255), .12f);
                motion.Add(channel, Vector3.up, 0, 0, 0, 0, spin);
                motion.Add(skiff, Vector3.forward, 3.1f, .071f, 1.1f, spin);
            }

            private static void BuildAstralHarborMeshes()
            {
                var limestone = new CampusMeshDraft();
                var strata = new CampusMeshDraft();
                var grass = new CampusMeshDraft();
                var foliage = new CampusMeshDraft();
                var brass = new CampusMeshDraft();
                var tiles = new CampusMeshDraft();
                var glass = new CampusMeshDraft();
                var foam = new CampusMeshDraft();

                DraftHarborCliff(new HarborCliff(21.4f, -70.5f, 6.6f, 6.2f, 5.35f, 1.2f), limestone, strata, grass, null);
                DraftHarborCliff(new HarborCliff(40.2f, -71.5f, 8.5f, 7.2f, 5.18f, 2.12f), limestone, strata, grass, null);
                DraftHarborCliff(new HarborCliff(46.3f, -67.9f, 4.9f, 4.8f, -3.3f, 2.48f), limestone, strata, grass, null);
                DraftHarborCliff(LanternHeadland, limestone, strata, grass, null);
                DraftHarborCliff(new HarborCliff(-41, -77, 6.1f, 5.4f, 1.9f, 3.52f), limestone, strata, grass, foliage);
                DraftHarborCliff(new HarborCliff(-19.4f, -77, 4.7f, 4.1f, -5.75f, 2.8f), limestone, strata, grass, null);
                DraftSeaArch(limestone, strata, grass, foliage);
                DraftTidalTower(limestone, strata, brass, tiles, glass);

                DraftBreakwaterFoam(foam, new Vector3(22, HarborWaterline + .035f, -65.4f), 8, 3.2f, .8f);
                DraftBreakwaterFoam(foam, new Vector3(41.5f, HarborWaterline + .038f, -65.4f), 8.9f, 3.4f, 2.3f);
                DraftBreakwaterFoam(foam, new Vector3(-30, HarborWaterline + .037f, -64.1f), 11, 4.1f, 1.53f);

                astralLimestone = limestone.ToMesh("sea arch and limestone foundation");
                astralStrata = strata.ToMesh("sea arch strata and tower bands");
                astralGrass = grass.ToMesh("sea arch salt grass");
                astralFoliage = foliage.ToMesh("sea arch wind shaped pines");
                astralBrass = brass.ToMesh("tidal observatory copper");
                astralCeramic = tiles.ToMesh("tidal observatory glaze");
                astralGlass = glass.ToMesh("tidal observatory lens");
                astralFoam = foam.ToMesh("headlands broken foam");
                BuildHarborSkiffMeshes();
            }

            private static void DraftSeaArch(CampusMeshDraft limestone, CampusMeshDraft strata, CampusMeshDraft grass,
                CampusMeshDraft foliage)
            {
                for (int wedge = 0; wedge < SeaArchSegments; wedge++)
                {
                    float a = Mathf.PI * wedge / SeaArchSegments;
                    float b = Mathf.PI * (wedge + 1) / SeaArchSegments;
                    bool crest = wedge >= 4 && wedge <= 18;
                    DraftSeaArchFace(limestone, a, b, 0, .43f);
                    DraftSeaArchFace(strata, a, b, .43f, .51f);
                    DraftSeaArchFace(limestone, a, b, .51f, .79f);
                    DraftSeaArchFace(strata, a, b, .79f, .84f);
                    DraftSeaArchFace(crest ? grass : limestone, a, b, .84f, 1);

                    Vector3 outsideFrontA = SeaArchPoint(a, 1, true), outsideFrontB = SeaArchPoint(b, 1, true);
                    Vector3 outsideBackA = SeaArchPoint(a, 1, false), outsideBackB = SeaArchPoint(b, 1, false);
                    (crest ? grass : limestone).Quad(outsideFrontA, outsideBackA, outsideBackB, outsideFrontB);
                    Vector3 insideFrontA = SeaArchPoint(a, 0, true), insideFrontB = SeaArchPoint(b, 0, true);
                    Vector3 insideBackA = SeaArchPoint(a, 0, false), insideBackB = SeaArchPoint(b, 0, false);
                    limestone.Quad(insideBackA, insideFrontA, insideFrontB, insideBackB);
                }
                foreach (float edge in new[] { 0f, Mathf.PI })
                    limestone.Quad(SeaArchPoint(edge, 0, true), SeaArchPoint(edge, 0, false),
                        SeaArchPoint(edge, 1, false), SeaArchPoint(edge, 1, true), true);

                for (int tree = 0; tree < 7; tree++)
                {
                    float bearing = .69f + tree * .27f;
                    Vector3 foot = Vector3.Lerp(SeaArchPoint(bearing, 1, true), SeaArchPoint(bearing, 1, false), .2f + tree % 3 * .21f);
                    foot.y -= .19f;
                    float size = .59f + .23f * Mathf.Sin(.82f + tree * 2.4f);
                    foliage.Stem(foot, size * 1.7f, .084f);
                    foliage.Rock(foot + new Vector3(.25f, 1.58f * size, .07f), new Vector3(size * 1.12f, size, size * .66f), bearing);
                    foliage.Rock(foot + new Vector3(.54f, 1.63f * size, .08f), new Vector3(size, size * .67f, size * .51f), bearing + .8f);
                }
            }

            private static void DraftSeaArchFace(CampusMeshDraft draft, float a, float b, float inner, float outer)
            {
                draft.Quad(SeaArchPoint(a, outer, true), SeaArchPoint(b, outer, true),
                    SeaArchPoint(b, inner, true), SeaArchPoint(a, inner, true));
                draft.Quad(SeaArchPoint(a, inner, false), SeaArchPoint(b, inner, false),
                    SeaArchPoint(b, outer, false), SeaArchPoint(a, outer, false));
            }

            private static Vector3 SeaArchPoint(float bearing, float shell, bool front)
            {
                float cos = Mathf.Cos(bearing);
                float rise = Mathf.Sin(bearing);
                float eroded = .52f * Mathf.Sin(bearing * 4.37f) * Mathf.Lerp(.54f, 1, shell);
                float width = Mathf.Lerp(6.9f, 11.2f, shell) + eroded;
                float height = Mathf.Lerp(7.05f, 11.2f, shell) + eroded;
                float ledge = Mathf.Sin(bearing * 3.7f + .6f) * .51f + .63f * (1 - shell);
                float depth = Mathf.Lerp(2.21f, 3.12f, shell) + .44f * Mathf.Cos(bearing * 3.6f);
                return SeaArch + new Vector3(cos * width + rise * .63f, rise * height + cos * .45f + ledge,
                    cos * -.69f + (front ? depth : -depth));
            }

            private static void DraftTidalTower(CampusMeshDraft limestone, CampusMeshDraft strata, CampusMeshDraft brass,
                CampusMeshDraft tiles, CampusMeshDraft glass)
            {
                Vector3 basePoint = HarborCrownCenter(LanternHeadland) + new Vector3(-1.02f, -.54f, .47f);
                DraftTidalBand(limestone, basePoint, 0, .54f, 3.5f, 3.29f);
                DraftTidalBand(strata, basePoint, .54f, .77f, 3.29f, 3.11f);
                DraftTidalDeck(strata, basePoint + Vector3.up * .77f, 3.11f);
                DraftTidalBand(limestone, basePoint, .77f, 3.92f, 2.45f, 1.66f);
                DraftTidalBand(tiles, basePoint, 3.92f, 4.27f, 1.70f, 2.12f);
                DraftTidalBand(strata, basePoint, 4.27f, 4.61f, 2.12f, 2.35f);
                DraftTidalBand(brass, basePoint, 4.61f, 4.7f, 2.35f, 2.35f);
                DraftTidalDeck(strata, basePoint + Vector3.up * 4.7f, 2.35f);
                DraftTidalBand(brass, basePoint, 7.18f, 7.33f, 2.23f, 2.44f);
                DraftTidalDeck(tiles, basePoint + Vector3.up * 7.18f, 2.23f);
                DraftTidalBand(tiles, basePoint, 7.33f, 8.68f, 2.44f, .51f);
                DraftTidalBand(brass, basePoint, 8.68f, 8.87f, .51f, .46f);
                glass.Rock(basePoint + Vector3.up * 9.05f, new Vector3(.29f, .63f, .29f), .7f);
                glass.Rock(basePoint + Vector3.up * 5.88f, new Vector3(.76f, 1.13f, .76f), .72f);
                brass.Box(basePoint + Vector3.up * 4.91f, new Vector3(.64f, .37f, .64f));

                for (int upright = 0; upright < 8; upright++)
                {
                    float a = (upright + .5f) * Mathf.PI / 4;
                    var fromCenter = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                    var tangent = new Vector3(Mathf.Cos(a), 0, -Mathf.Sin(a));
                    Vector3 pillar = basePoint + fromCenter * 1.79f + Vector3.up * 5.95f;
                    tiles.Box(pillar, new Vector3(.25f, 2.53f, .25f));
                    brass.Box(pillar + Vector3.up * 1.11f, new Vector3(.36f, .26f, .36f));
                    brass.Box(pillar - Vector3.up * 1.11f, new Vector3(.39f, .26f, .39f));
                    Vector3 socket = basePoint + fromCenter * 2.03f + Vector3.up * 2.22f;
                    tiles.Quad(socket - tangent * .22f + Vector3.up * .48f,
                        socket - tangent * .22f - Vector3.up * .48f, socket + tangent * .22f - Vector3.up * .48f,
                        socket + tangent * .22f + Vector3.up * .48f, true);
                    DraftTidalPlatformDentil(strata, basePoint, fromCenter);
                }
            }

            private static void DraftTidalPlatformDentil(CampusMeshDraft stoneDeck, Vector3 center, Vector3 radial)
            {
                Vector3 a = radial * 2.13f;
                Vector3 side = Vector3.Cross(Vector3.up, radial) * .23f;
                stoneDeck.Triangle(center + a + side + Vector3.up * 4.71f,
                    center + a + radial * .14f + Vector3.up * 4.73f, center + a - side + Vector3.up * 4.71f, true);
            }

            private static void DraftTidalDeck(CampusMeshDraft mesh, Vector3 center, float radius)
            {
                for (int side = 0; side < 8; side++)
                {
                    float a = side * Mathf.PI / 4;
                    float b = (side + 1) * Mathf.PI / 4;
                    var first = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                    var second = new Vector3(Mathf.Sin(b), 0, Mathf.Cos(b));
                    mesh.Triangle(center, center + first * radius, center + second * radius, true);
                }
            }

            private static void DraftTidalBand(CampusMeshDraft mesh, Vector3 center, float low, float high,
                float lowRadius, float highRadius)
            {
                for (int side = 0; side < 8; side++)
                {
                    float a = side * Mathf.PI / 4;
                    float b = (side + 1) * Mathf.PI / 4;
                    var first = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                    var second = new Vector3(Mathf.Sin(b), 0, Mathf.Cos(b));
                    mesh.Quad(center + first * lowRadius + Vector3.up * low, center + second * lowRadius + Vector3.up * low,
                        center + second * highRadius + Vector3.up * high, center + first * highRadius + Vector3.up * high);
                }
            }

            private static void DraftBreakwaterFoam(CampusMeshDraft foam, Vector3 center, float length, float depth, float phase)
            {
                for (int ring = 0; ring < 2; ring++)
                    for (int bead = 0; bead < 17; bead++)
                    {
                        if ((ring + bead) % 4 == 1) continue;
                        float a = (bead + .85f) * .14f + phase * .1f;
                        float b = a + .11f;
                        float spread = 1 + ring * .17f;
                        var first = new Vector3(Mathf.Cos(a) * length, 0, Mathf.Sin(a) * depth) * spread;
                        var second = new Vector3(Mathf.Cos(b) * length, 0, Mathf.Sin(b) * depth) * spread;
                        var taper = Vector3.forward * (.085f + .04f * Mathf.Sin(bead * 2.7f + phase));
                        foam.Quad(center + first, center + first + taper, center + second + taper, center + second, true);
                    }
            }

            private static void BuildHarborSkiffMeshes()
            {
                var hull = new CampusMeshDraft();
                var sail = new CampusMeshDraft();
                var tack = new CampusMeshDraft();
                var wake = new CampusMeshDraft();
                Vector3[] gunwale = { new Vector3(0, .32f, 1.89f), new Vector3(.44f, .29f, 1.24f),
                    new Vector3(.68f, .27f, .14f), new Vector3(.62f, .29f, -.92f), new Vector3(0, .33f, -1.57f),
                    new Vector3(-.62f, .29f, -.92f), new Vector3(-.68f, .27f, .14f), new Vector3(-.44f, .29f, 1.24f) };
                for (int edge = 0; edge < gunwale.Length; edge++)
                {
                    Vector3 a = gunwale[edge], b = gunwale[(edge + 1) % gunwale.Length];
                    Vector3 lowerA = new Vector3(a.x * .53f, -.23f, a.z * .86f), lowerB = new Vector3(b.x * .53f, -.23f, b.z * .86f);
                    hull.Quad(lowerA, lowerB, b, a);
                    hull.Triangle(Vector3.up * .26f, a, b);
                    tack.Quad(a, b, b - Vector3.up * .055f, a - Vector3.up * .055f, true);
                }
                tack.Box(new Vector3(0, 1.56f, .36f), new Vector3(.073f, 2.65f, .073f));
                tack.Box(new Vector3(0, .34f, -.63f), new Vector3(1.09f, .08f, .21f));
                tack.Rock(new Vector3(0, 2.94f, .36f), new Vector3(.082f, .11f, .082f), .2f);

                Vector3 crown = new Vector3(0, 2.77f, .34f);
                Vector3 tackCorner = new Vector3(0, .74f, .38f);
                Vector3 sailFoot = new Vector3(.13f, .63f, -1.22f);
                Vector3 center = new Vector3(.26f, 1.25f, -.30f);
                Vector3 leech = new Vector3(.072f, 1.67f, -.67f);
                sail.Triangle(crown, leech, center, true);
                sail.Triangle(crown, center, tackCorner, true);
                sail.Triangle(tackCorner, center, sailFoot, true);
                sail.Triangle(center, leech, sailFoot, true);
                sail.Triangle(new Vector3(0, 2.98f, .37f), new Vector3(.06f, 2.85f, .79f), new Vector3(0, 2.81f, .37f), true);

                for (int side = -1; side <= 1; side += 2)
                    for (int i = 0; i < 3; i++)
                    {
                        float near = i * .68f;
                        Vector3 start = new Vector3(side * (.41f + .14f * i), .043f, -.91f - near);
                        Vector3 end = start + new Vector3(side * .115f, 0, -.46f - i * .07f);
                        wake.Quad(start, start + Vector3.right * .066f, end + Vector3.right * .033f, end, true);
                    }

                astralHull = hull.ToMesh("cedar skiff hull");
                astralSail = sail.ToMesh("billed skiff canvas");
                astralTack = tack.ToMesh("skiff mast and bronze gunwale");
                astralWake = wake.ToMesh("skiff broken wake");
            }
        }
    }
}
