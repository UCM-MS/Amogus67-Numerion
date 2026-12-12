using UnityEngine;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        private sealed partial class Builder
        {
            private static readonly Vector3 SolarTerrace = new Vector3(-6.80f, 0, -16.15f);
            private static readonly Vector3 GardenTerrace = new Vector3(6.25f, 0, -17.05f);
            private static readonly Color SolarEnamel = new Color(.76f, .45f, .27f);
            private static readonly Color GardenGlaze = new Color(.20f, .47f, .43f);
            private static readonly Color TerraceFoliage = new Color(.29f, .52f, .36f);
            private static readonly Vector3 TerraceRail = new Vector3(0, .46f, -.62f);
            private static readonly Vector3 TerraceRailSize = new Vector3(2.28f, .92f, .24f);
            private static Mesh archLimestone, archEnamel, archBrass, archKeystone;
            private static Mesh terraceLimestone, terraceMosaic, terracePins, terraceGarden, terraceStems, terraceFlowers, terraceSolarDial, terraceSeed;

            private void ObservatorySunburstArch(Transform hall)
            {
                if (!archLimestone) BuildSunburstArch();
                Transform opening = MathGroup("Observatory / Sunrise arch", hall, new Vector3(0, 3.33f, 1.66f));
                AddIslandMotifMesh(opening, "Dressed limestone voussoirs", archLimestone,
                    LumenMaterials.Get("observatory-light-limestone", new Color(.84f, .78f, .65f), 0, .38f), Vector3.zero);
                AddIslandMotifMesh(opening, "Jade tympanum", archEnamel,
                    LumenMaterials.Get("observatory-glazed-enamel", MeridianJade, .24f, .55f), Vector3.zero);
                Material metal = LumenMaterials.Get("observatory-sunburst-brass", MeridianGold, .48f, .52f);
                AddIslandMotifMesh(opening, "Radial brass inlay", archBrass, metal, Vector3.zero);
                AddIslandMotifMesh(opening, "Polished rising-sun keystone", archKeystone, metal, new Vector3(0, 2.47f, .25f));
            }

            private static void BuildSunburstArch()
            {
                var stonework = new CampusMeshDraft();
                var enamel = new CampusMeshDraft();
                var brasswork = new CampusMeshDraft();
                const int blocks = 17;
                for (int block = 0; block < blocks; block++)
                {
                    float start = Mathf.PI * block / blocks;
                    float end = Mathf.PI * (block + 1) / blocks;
                    FaceRing(stonework, start + .006f, end - .006f, 2.55f, 2.72f, .145f, -.15f);
                    FaceRing(enamel, start, end, 2.30f, 2.55f, .102f);
                    FaceRing(brasswork, start, end, 2.287f, 2.322f, .150f);
                    FaceRing(brasswork, start, end, 2.510f, 2.554f, .151f);
                    float bearing = (start + end) * .5f;
                    brasswork.Quad(ArcPoint(bearing - .010f, 2.35f, .113f), ArcPoint(bearing - .010f, 2.47f, .113f),
                        ArcPoint(bearing + .010f, 2.47f, .113f), ArcPoint(bearing + .010f, 2.35f, .113f));
                }
                // The trim extends down the inside faces of the existing piers, outside their walk-through span.
                for (int side = -1; side <= 1; side += 2)
                {
                    stonework.Box(new Vector3(side * 2.64f, -1.52f, .015f), new Vector3(.15f, 3.04f, .23f));
                    brasswork.Box(new Vector3(side * 2.612f, -1.50f, .154f), new Vector3(.035f, 2.90f, .027f));
                }
                var keystone = new CampusMeshDraft();
                keystone.Rock(Vector3.zero, new Vector3(.235f, .29f, .12f), Mathf.PI / 4);
                archLimestone = stonework.ToMesh("rayed observatory stone arches and side trims");
                archEnamel = enamel.ToMesh("glazed observatory arch");
                archBrass = brasswork.ToMesh("sunburst inlaid trim");
                archKeystone = keystone.ToMesh("sunburst arch keystone");
            }

            private void ObservatoryTerraces()
            {
                Transform promenade = MathGroup("Commons / Observatory terraces", root, Vector3.zero);
                Transform solar = MathGroup("Solar alcove", promenade, SolarTerrace);
                Transform garden = MathGroup("Sky garden", promenade, GardenTerrace);
                foreach (Transform terrace in new[] { solar, garden })
                    ExpeditionSolidBox(terrace, "Terrace rear parapet collision", TerraceRail, TerraceRailSize);
                if (headless) return;

                if (!terraceLimestone) BuildObservatoryTerraceMeshes();
                var motion = promenade.gameObject.AddComponent<MathExhibitMotion>();
                Material stone = LumenMaterials.GetSurface("stone", new Color(.70f, .64f, .53f), 1.3f, .02f, .48f);
                Material brassMaterial = LumenMaterials.Get("observatory-sunburst-brass", MeridianGold, .48f, .52f);
                foreach (Transform terrace in new[] { solar, garden })
                {
                    bool warm = terrace == solar;
                    Color tint = warm ? SolarEnamel : GardenGlaze;
                    Material ceramic = LumenMaterials.GetSurface("stone", tint, .95f, .05f, .52f);
                    AddIslandMotifMesh(terrace, "Limestone wings and railing", terraceLimestone, stone, Vector3.zero);
                    AddIslandMotifMesh(terrace, "Glazed terrace mosaic", terraceMosaic, ceramic, Vector3.zero);
                    AddIslandMotifMesh(terrace, "Engraved footway and parapet finials", terracePins, brassMaterial, Vector3.zero);
                    if (warm)
                    {
                        Transform dial = AddIslandMotifMesh(terrace, "Suspended bronze solar dial", terraceSolarDial,
                            brassMaterial, new Vector3(0, 3.88f, -.56f));
                        motion.Add(dial, Vector3.up, 13, .015f, .72f);
                    }
                    else
                    {
                        AddIslandMotifMesh(terrace, "Copper trellis", terraceGarden, brassMaterial, Vector3.zero);
                        Material green = LumenMaterials.Get("observatory-sky-garden-foliage", TerraceFoliage, 0, .35f);
                        Material blossoms = LumenMaterials.Get("observatory-sky-garden-blooms", new Color(.88f, .66f, .57f), .03f, .45f);
                        AddIslandMotifMesh(terrace, "Hanging cordate leaves", terraceStems, green, Vector3.zero);
                        AddIslandMotifMesh(terrace, "Bells over the viewing rail", terraceFlowers, blossoms, Vector3.zero);
                        Transform seed = AddIslandMotifMesh(terrace, "Suspended jade seed", terraceSeed, ceramic, new Vector3(0, 3.62f, -.53f));
                        motion.Add(seed, Vector3.up, 9, .035f, .91f, 1.6f, 9f);
                    }
                }
            }

            private static void BuildObservatoryTerraceMeshes()
            {
                var masonry = new CampusMeshDraft();
                var tiles = new CampusMeshDraft();
                var pins = new CampusMeshDraft();
                masonry.Box(new Vector3(0, .014f, .04f), new Vector3(2.40f, .027f, 1.58f));
                masonry.Box(TerraceRail, TerraceRailSize);
                masonry.Box(new Vector3(0, .86f, -.62f), new Vector3(2.38f, .12f, .36f));
                masonry.Box(new Vector3(0, 2.66f, -.62f), new Vector3(2.16f, .13f, .17f));
                tiles.Box(new Vector3(0, .035f, .10f), new Vector3(2.16f, .016f, 1.26f));
                tiles.Box(new Vector3(0, .72f, -.485f), new Vector3(2.12f, .16f, .037f));
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * 1.02f;
                    masonry.Box(new Vector3(x, 1.72f, -.62f), new Vector3(.175f, 2.22f, .20f));
                    masonry.Box(new Vector3(x, 2.78f, -.62f), new Vector3(.26f, .19f, .31f));
                    tiles.Box(new Vector3(x, 1.83f, -.50f), new Vector3(.079f, 1.67f, .034f));
                    pins.Box(new Vector3(x, .050f, .13f), new Vector3(.025f, .010f, 1.23f));
                    pins.Rock(new Vector3(x, 2.91f, -.62f), new Vector3(.15f, .28f, .15f), 0);
                }
                for (int sector = 0; sector < 8; sector++)
                {
                    float angle = sector * Mathf.PI / 4f;
                    Vector3 direction = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                    FloorWedge(pins, new Vector3(0, .054f, .10f), direction, .105f, .53f, sector % 2 == 0 ? .050f : .021f);
                }
                terraceLimestone = masonry.ToMesh("observatory terrace stone");
                terraceMosaic = tiles.ToMesh("terrace enamel and tile work");
                terracePins = pins.ToMesh("terrace brass compass rose and edges");

                var dial = new CampusMeshDraft();
                const int dialSides = 32;
                for (int i = 0; i < dialSides; i++)
                {
                    float start = i * Mathf.PI * 2 / dialSides, end = (i + 1) * Mathf.PI * 2 / dialSides;
                    FaceRing(dial, start, end, .68f, .79f, .025f);
                    if (i % 2 == 0) FaceRing(dial, start + .02f, start + .05f, .56f, .68f, .026f);
                }
                dial.Triangle(new Vector3(-.31f, -.12f, 0), new Vector3(.34f, .38f, 0), new Vector3(.15f, -.14f, 0), true);
                // The center spindle reaches the masonry crossbeam.
                dial.Box(new Vector3(0, -1.075f, -.025f), new Vector3(.09f, .67f, .08f));
                terraceSolarDial = dial.ToMesh("open bronze solar dial");

                var metal = new CampusMeshDraft();
                for (int step = 0; step < 10; step++)
                {
                    float start = step * Mathf.PI / 10, end = (step + 1) * Mathf.PI / 10;
                    Vector3 front = new Vector3(0, 2.80f, -.40f);
                    Vector3 rear = new Vector3(0, 2.80f, -.78f);
                    FaceRing(metal, start, end, .99f, 1.07f, 0, origin: front);
                    FaceRing(metal, start, end, .99f, 1.07f, 0, origin: rear);
                    metal.Quad(front + ArcPoint(start, 1.07f, 0), rear + ArcPoint(start, 1.07f, 0),
                        rear + ArcPoint(end, 1.07f, 0), front + ArcPoint(end, 1.07f, 0), true);
                }
                var stems = new CampusMeshDraft();
                var flowers = new CampusMeshDraft();
                for (int vine = 0; vine < 7; vine++)
                {
                    float angle = (vine + 1) * Mathf.PI / 8;
                    Vector3 rootPoint = new Vector3(0, 2.82f, -.34f) + ArcPoint(angle, 1.01f, 0);
                    float length = vine % 2 == 0 ? .42f : .28f;
                    Vector3 foot = rootPoint - Vector3.up * length;
                    stems.Stem(foot, length, .017f);
                    stems.Leaf(Vector3.Lerp(foot, rootPoint, .48f), new Vector3(vine < 3 ? -.23f : .23f, .06f, .10f), .056f);
                    stems.Leaf(Vector3.Lerp(foot, rootPoint, .72f), new Vector3(vine < 3 ? .13f : -.13f, -.04f, .13f), .067f);
                    flowers.Rock(foot + Vector3.down * .047f, new Vector3(.075f, .093f, .067f), angle);
                }
                var ornament = new CampusMeshDraft();
                ornament.Rock(Vector3.zero, new Vector3(.175f, .22f, .14f), .2f);
                metal.Box(new Vector3(0, 3.805f, -.53f), new Vector3(.035f, .21f, .037f));
                terraceGarden = metal.ToMesh("vaulted garden trellis");
                terraceStems = stems.ToMesh("heavenly garden vines");
                terraceFlowers = flowers.ToMesh("heavenly garden flowers");
                terraceSeed = ornament.ToMesh("tinted garden crystal");
            }

            private static Vector3 ArcPoint(float radians, float radius, float depth) =>
                new Vector3(radius * Mathf.Cos(radians), radius * Mathf.Sin(radians), depth);

            private static void FaceRing(CampusMeshDraft draft, float start, float end, float inner, float outer,
                float depth, float? back = null, Vector3 origin = default)
            {
                Vector3 a = origin + ArcPoint(start, outer, depth);
                Vector3 b = origin + ArcPoint(end, outer, depth);
                Vector3 c = origin + ArcPoint(end, inner, depth);
                Vector3 d = origin + ArcPoint(start, inner, depth);
                draft.Quad(a, b, c, d, !back.HasValue);
                if (!back.HasValue) return;
                Vector3 step = Vector3.forward * (back.Value - depth);
                draft.Quad(d, c, c + step, d + step, true);
                draft.Quad(b, a, a + step, b + step, true);
                draft.Quad(a + step, d + step, c + step, b + step);
            }
        }
    }
}
