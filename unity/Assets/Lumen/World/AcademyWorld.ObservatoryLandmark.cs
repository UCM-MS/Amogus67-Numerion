using UnityEngine;
using UnityEngine.Rendering;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        private sealed partial class Builder
        {
            private static readonly Color ObservatoryStone = new Color(.94f, .79f, .57f);
            private static readonly Color ObservatoryGlaze = new Color(.10f, .43f, .45f);
            private static readonly Color ObservatoryCopper = new Color(.96f, .69f, .32f);
            private static readonly Color ObservatoryIndigo = new Color(.12f, .28f, .46f);
            private static readonly Color ObservatoryGlass = new Color(.49f, .97f, .90f);
            private static readonly Vector3 Oculus = new Vector3(0, 9.36f, 3.03f);
            private static Mesh observatoryStone, observatoryGlaze, observatoryCopper, observatoryIndigo,
                observatoryGlass, observatoryRotor, observatoryNeedle;

            private void BuildObservatoryFacade(Transform hall)
            {
                if (!observatoryStone) CreateObservatoryMeshes();
                var limestone = LumenMaterials.Get("observatory honey limestone", ObservatoryStone, 0, .33f);
                var ceramic = LumenMaterials.Get("observatory green stoneware", ObservatoryGlaze, .12f, .61f);
                var copper = LumenMaterials.Get("observatory copper inlay", ObservatoryCopper, .38f, .62f);
                var indigo = LumenMaterials.Get("observatory lapis enamel", ObservatoryIndigo, .14f, .57f);
                var glass = LumenMaterials.Get("observatory lantern enamel", ObservatoryGlass, .13f, .58f, .38f);
                var masonry = AddIslandMotifMesh(hall, "Dressed columns and observatory drum", observatoryStone, limestone, Vector3.zero);
                masonry.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
                var roof = AddIslandMotifMesh(hall, "Glazed bell roof", observatoryGlaze, ceramic, Vector3.zero);
                roof.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
                AddIslandMotifMesh(hall, "Copper roof seams and astrolabe dial", observatoryCopper, copper, Vector3.zero);
                AddIslandMotifMesh(hall, "Lapis fascia and fenestration", observatoryIndigo, indigo, Vector3.zero);
                AddIslandMotifMesh(hall, "Backlit window petals", observatoryGlass, glass, Vector3.zero);

                Transform rotor = AddIslandMotifMesh(hall, "Turning celestial register", observatoryRotor, copper, Oculus + Vector3.forward * .12f);
                Transform needle = AddIslandMotifMesh(hall, "Moving transit needle", observatoryNeedle, glass, Oculus + Vector3.forward * .19f);
                var motion = hall.gameObject.AddComponent<MathExhibitMotion>();
                motion.Add(rotor, Vector3.forward, 0, 0, 0, spin: -9);
                motion.Add(needle, Vector3.forward, 0, 0, 0, spin: 17);

                WorldLabels.Create(hall, "N U M E R I O N", new Vector3(0, 6.92f, 2.17f), 5.2f, cream, false);
                WorldLabels.Create(hall, "AKADÉMIA OBJAVOV", new Vector3(0, 6.47f, 2.18f), 1.68f, ObservatoryGlass, false);
            }

            private static void CreateObservatoryMeshes()
            {
                var stone = new CampusMeshDraft();
                var glaze = new CampusMeshDraft();
                var copper = new CampusMeshDraft();
                var indigo = new CampusMeshDraft();
                var glass = new CampusMeshDraft();

                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * 3.4f;
                    indigo.Box(new Vector3(x, .25f, 0), new Vector3(2.1f, .50f, 3.6f));
                    stone.Box(new Vector3(x, 3.63f, 0), new Vector3(1.65f, 6.76f, 2.8f));
                    stone.Box(new Vector3(x, 7.10f, 0), new Vector3(2.1f, .42f, 3.40f));
                    for (int tier = 0; tier < 4; tier++)
                    {
                        float width = 2.10f - .12f * tier;
                        stone.Box(new Vector3(x, .54f + .10f * tier, 0), new Vector3(width, .098f, width + 1.03f));
                        glaze.Box(new Vector3(x, 6.22f + .15f * tier, 0), new Vector3(width, .105f, width + 1.07f));
                    }
                    for (int belt = 0; belt < 5; belt++)
                        glaze.Box(new Vector3(x, 1.03f + belt * 1.06f, 0), new Vector3(1.69f, .041f, 2.84f));

                    // Glazed lancets sit flush with the front of the masonry.
                    Vector3 window = new Vector3(x, 3.78f, 1.44f);
                    ObservatoryLancet(indigo, window, .57f, 2.23f);
                    ObservatoryLancet(copper, window + Vector3.forward * .026f, .46f, 2.01f);
                    ObservatoryLancet(glass, window + Vector3.forward * .044f, .385f, 1.86f);
                    copper.Box(window + new Vector3(0, -.06f, .060f), new Vector3(.045f, 3.38f, .048f));
                    for (int row = -1; row <= 1; row++)
                        ObservatoryJewel(copper, window + new Vector3(0, row * .62f, .065f), .37f, .25f);
                    copper.Box(window + new Vector3(0, -2.26f, .028f), new Vector3(1.21f, .15f, .25f));
                    copper.Box(new Vector3(x, 6.92f, 1.58f), new Vector3(1.75f, .08f, .13f));
                    copper.Rock(new Vector3(x, 8.04f, 1.4f), new Vector3(.18f, .61f, .18f), 0);
                    for (int stripe = -1; stripe <= 1; stripe += 2)
                        copper.Box(new Vector3(x + stripe * .71f, 3.86f, 1.435f), new Vector3(.07f, 5.05f, .13f));

                    // Smaller slatted vents flank the rose window.
                    float vent = side * 2.86f;
                    indigo.Box(new Vector3(vent, 8.72f, 2.28f), new Vector3(.97f, 1.25f, .50f));
                    for (int slat = -1; slat <= 1; slat++)
                        glass.Box(new Vector3(vent + slat * .23f, 8.75f, 2.543f), new Vector3(.079f, .90f, .025f));
                }
                stone.Box(new Vector3(0, 7.28f, 0), new Vector3(8.8f, .87f, 3.25f));
                stone.Box(new Vector3(0, 7.73f, 0), new Vector3(9.05f, .19f, 3.64f));
                glaze.Box(new Vector3(0, 7.49f, 0), new Vector3(9.12f, .17f, 3.75f));
                copper.Box(new Vector3(0, 7.57f, 0), new Vector3(9.18f, .04f, 3.80f));
                copper.Box(new Vector3(0, 6.73f, 1.91f), new Vector3(5.8f, 1.08f, .42f));
                indigo.Box(new Vector3(0, 6.73f, 2.109f), new Vector3(5.60f, .88f, .080f));
                for (int edge = -1; edge <= 1; edge += 2)
                    ObservatoryJewel(glass, new Vector3(edge * 2.51f, 6.75f, 2.17f), .12f, .22f);

                const int sectors = 48;
                for (int sector = 0; sector < sectors; sector++)
                {
                    float a = sector * Mathf.PI * 2f / sectors;
                    float b = (sector + 1) * Mathf.PI * 2f / sectors;
                    ObservatoryBand(stone, a, b, 7.80f, 9.53f, 3.72f, 3.54f, .70f);
                    ObservatoryBand(indigo, a, b, 8.00f, 8.25f, 3.76f, 3.73f, .70f);
                    ObservatoryBand(copper, a, b, 9.42f, 9.53f, 3.65f, 3.67f, .70f);
                    for (int row = 0; row < ObservatoryRoof.Length - 1; row++)
                    {
                        Vector2 foot = ObservatoryRoof[row], top = ObservatoryRoof[row + 1];
                        CampusMeshDraft finish = row == 0 ? copper : (sector / 6) % 2 == 0 ? glaze : indigo;
                        ObservatoryBand(finish, a, b, foot.x, top.x, foot.y, top.y, .73f);
                        if (sector % 6 == 0)
                            ObservatoryBand(copper, a - .014f, a + .014f, foot.x + .016f, top.x + .016f, foot.y + .026f, top.y + .026f, .73f);
                    }

                    indigo.Triangle(Oculus, Oculus + ArcPoint(a, 1.66f, 0), Oculus + ArcPoint(b, 1.66f, 0));
                    FaceRing(stone, a, b, 1.57f, 1.79f, .005f, -.17f, Oculus);
                    FaceRing(copper, a, b, 1.37f, 1.59f, .04f, origin: Oculus);
                    FaceRing(copper, a, b, .99f, 1.04f, .045f, origin: Oculus);
                    if (sector % 4 == 0)
                    {
                        FaceRing(glass, a + .02f, b - .02f, 1.24f, 1.39f, .068f, origin: Oculus);
                        Vector3 tip = Oculus + ArcPoint(a, .88f, .055f);
                        copper.Triangle(tip - ArcPoint(a + Mathf.PI * .5f, .066f, 0), Oculus + ArcPoint(a, .26f, .055f),
                            tip + ArcPoint(a + Mathf.PI * .5f, .066f, 0), true);
                    }
                }
                glass.Rock(Oculus + Vector3.forward * .24f, new Vector3(.29f, .37f, .17f), .2f);
                var rotor = new CampusMeshDraft();
                for (int segment = 0; segment < sectors; segment++)
                {
                    float a = segment * Mathf.PI * 2f / sectors, b = (segment + 1) * Mathf.PI * 2f / sectors;
                    if (segment % 12 < 9) FaceRing(rotor, a, b, .76f, .83f, 0);
                    if (segment % 12 == 0) ObservatoryJewel(rotor, ArcPoint(a, .80f, 0), .12f, .12f);
                }
                var needle = new CampusMeshDraft();
                needle.Triangle(new Vector3(-.075f, -.54f, 0), new Vector3(.075f, -.54f, 0), new Vector3(0, .98f, 0), true);
                observatoryStone = stone.ToMesh("dressed honey limestone");
                observatoryGlaze = glaze.ToMesh("green glazed tiles");
                observatoryCopper = copper.ToMesh("cast copper observatory trim");
                observatoryIndigo = indigo.ToMesh("lapis plaster and shaded glazed panels");
                observatoryGlass = glass.ToMesh("lancet glass and dials");
                observatoryRotor = rotor.ToMesh("moving celestial ring sections");
                observatoryNeedle = needle.ToMesh("moving transit needle");
            }

            private static readonly Vector2[] ObservatoryRoof =
            {
                new Vector2(9.48f, 3.91f), new Vector2(9.62f, 3.96f), new Vector2(9.83f, 3.67f),
                new Vector2(10.31f, 3.46f), new Vector2(10.85f, 3.09f), new Vector2(11.36f, 2.47f),
                new Vector2(11.77f, 1.65f), new Vector2(12.05f, .76f), new Vector2(12.15f, .06f)
            };

            private static void ObservatoryBand(CampusMeshDraft mesh, float a, float b, float bottom, float top,
                float lowerRadius, float upperRadius, float depth)
            {
                mesh.Quad(new Vector3(Mathf.Sin(a) * lowerRadius, bottom, Mathf.Cos(a) * lowerRadius * depth),
                    new Vector3(Mathf.Sin(b) * lowerRadius, bottom, Mathf.Cos(b) * lowerRadius * depth),
                    new Vector3(Mathf.Sin(b) * upperRadius, top, Mathf.Cos(b) * upperRadius * depth),
                    new Vector3(Mathf.Sin(a) * upperRadius, top, Mathf.Cos(a) * upperRadius * depth));
            }

            private static void ObservatoryLancet(CampusMeshDraft mesh, Vector3 center, float width, float height)
            {
                Vector3 left = center + new Vector3(-width, -height, 0), right = center + new Vector3(width, -height, 0);
                Vector3 nearLeft = center + new Vector3(-width, height * .69f, 0);
                Vector3 nearRight = center + new Vector3(width, height * .69f, 0);
                mesh.Quad(left, right, nearRight, nearLeft);
                mesh.Triangle(nearLeft, nearRight, center + Vector3.up * height);
            }

            private static void ObservatoryJewel(CampusMeshDraft mesh, Vector3 center, float width, float height)
            {
                mesh.Quad(center + Vector3.down * height, center + Vector3.right * width,
                    center + Vector3.up * height, center + Vector3.left * width);
            }
        }
    }
}
