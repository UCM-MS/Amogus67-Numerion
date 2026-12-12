using UnityEngine;
using UnityEngine.Rendering;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        public const string ChronicleStationId = "academy-story";
        public const string ChronicleStationName = "Príbeh Akadémie";
        public static readonly Vector3 ChroniclePosition = new Vector3(-6.8f, .04f, -.2f);

        private sealed partial class Builder
        {
            private static Mesh chronicleLimestone, chronicleEnamel, chronicleBrass, chronicleIvory, chronicleLight;

            private void AcademyChronicle()
            {
                Transform stand = MathGroup("Commons / Chronicle lectern", root, ChroniclePosition);
                var station = stand.gameObject.AddComponent<InteractiveStation>();
                station.Id = ChronicleStationId;
                station.Mode = ChronicleStationId;
                station.Subject = "math";
                station.Prompt = ChronicleStationName;
                station.InteractionRadius = 2.45f;
                layout.Stations.Add(station);

                // The book and its counter share one collider. The brass floor inlay is walkable.
                ExpeditionSolidBox(stand, "Chronicle lectern solid base",
                    new Vector3(0, .54f, 0), new Vector3(1.15f, 1.08f, .79f));
                if (headless) return;

                if (!chronicleLimestone) BuildChronicleMeshes();
                var limestone = LumenMaterials.GetSurface("stone", cream, 1.2f);
                var enamel = LumenMaterials.Get("chronicle-indigo-enamel", new Color(.10f, .24f, .36f), .14f, .51f);
                var metal = LumenMaterials.Get("chronicle-brushed-brass", new Color(.87f, .63f, .34f), .40f, .48f);
                var paper = LumenMaterials.Get("chronicle-ivory-paper", new Color(.95f, .86f, .64f), 0, .32f);
                var light = LumenMaterials.Get("chronicle-reader-light", new Color(.26f, .92f, .82f), .08f, .62f, .30f);
                Transform body = AddIslandMotifMesh(stand, "Carved limestone plinth", chronicleLimestone, limestone, Vector3.zero);
                body.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
                AddIslandMotifMesh(stand, "Indigo enamel and book cover", chronicleEnamel, enamel, Vector3.zero);
                AddIslandMotifMesh(stand, "Brass page marks and compass inlay", chronicleBrass, metal, Vector3.zero);
                AddIslandMotifMesh(stand, "Open chronicle in ivory", chronicleIvory, paper, Vector3.zero);

                Transform seal = AddIslandMotifMesh(stand, "Suspended archive seal", chronicleLight, light, new Vector3(0, 1.57f, .24f));
                stand.gameObject.AddComponent<MathExhibitMotion>().Add(seal, Vector3.up, 0, .039f, 1.45f, 0, 39f);

                Transform plaque = MathGroup("Chronicle enamel plaque", stand, new Vector3(0, 1.93f, -.33f));
                RoutePlate(plaque, Vector3.zero, "PRÍBEH AKADÉMIE", null, brass, 1.84f, true);
            }

            private static void BuildChronicleMeshes()
            {
                var limestone = new CampusMeshDraft();
                var enamel = new CampusMeshDraft();
                var brass = new CampusMeshDraft();
                var ivory = new CampusMeshDraft();
                var light = new CampusMeshDraft();

                limestone.Box(new Vector3(0, .08f, 0), new Vector3(1.15f, .16f, .79f));
                limestone.Box(new Vector3(0, .19f, 0), new Vector3(.94f, .16f, .65f));
                limestone.Box(new Vector3(0, .56f, 0), new Vector3(.84f, .70f, .56f));
                limestone.Box(new Vector3(0, .94f, 0), new Vector3(1.02f, .16f, .70f));
                enamel.Box(new Vector3(0, .52f, .286f), new Vector3(.56f, .43f, .024f));
                enamel.Box(new Vector3(0, 1.04f, .025f), new Vector3(1.14f, .13f, .75f));
                AddChronicleBookRest(enamel);
                brass.Box(new Vector3(0, .998f, .025f), new Vector3(1.16f, .025f, .77f));

                for (int side = -1; side <= 1; side += 2)
                {
                    brass.Box(new Vector3(side * .54f, 1.52f, -.33f), new Vector3(.054f, .91f, .057f));
                    brass.Box(new Vector3(side * .31f, .53f, .29f), new Vector3(.034f, .53f, .016f));
                    brass.Rock(new Vector3(side * .17f, .59f, .307f), new Vector3(.055f, .046f, .020f), .24f);
                    AddChroniclePage(ivory, enamel, brass, side);
                }

                // The inlaid compass stays just above the plaza and entirely below player step height.
                MeridianRing(brass, .009f, .82f, .846f, 32);
                for (int i = 0; i < 4; i++)
                {
                    Vector3 forward = MeridianBearing(i * Mathf.PI * .5f);
                    FloorWedge(brass, Vector3.up * .010f, forward, .856f, 1.02f, .047f);
                }
                light.Rock(Vector3.zero, new Vector3(.105f, .19f, .105f), .38f);

                chronicleLimestone = limestone.ToMesh("chronicle stonework");
                chronicleEnamel = enamel.ToMesh("chronicle enamel");
                chronicleBrass = brass.ToMesh("chronicle goldwork");
                chronicleIvory = ivory.ToMesh("chronicle parchment");
                chronicleLight = light.ToMesh("chronicle archive seal");
            }

            private static void AddChronicleBookRest(CampusMeshDraft enamel)
            {
                Vector3 a = new Vector3(-.44f, 1.21f, .27f);
                Vector3 b = new Vector3(.44f, 1.21f, .27f);
                Vector3 c = new Vector3(.44f, 1.324f, -.20f);
                Vector3 d = new Vector3(-.44f, 1.324f, -.20f);
                Vector3 Feet(Vector3 point) => new Vector3(point.x, 1.095f, point.z);
                enamel.Quad(a, b, c, d);
                enamel.Quad(b, a, Feet(a), Feet(b));
                enamel.Quad(c, b, Feet(b), Feet(c));
                enamel.Quad(d, c, Feet(c), Feet(d));
                enamel.Quad(a, d, Feet(d), Feet(a));
            }

            private static void AddChroniclePage(CampusMeshDraft ivory, CampusMeshDraft enamel, CampusMeshDraft brass, int side)
            {
                // The book opens toward the library route at positive Z. Separate folds catch the light.
                Vector3 Page(float u, float v) => new Vector3(side * Mathf.LerpUnclamped(.025f, .52f, u),
                    1.23f + .15f * v + .088f * u * u, Mathf.LerpUnclamped(.34f, -.25f, v));
                void Patch(CampusMeshDraft target, float u0, float u1, float v0, float v1, float height)
                {
                    Vector3 lift = Vector3.up * height;
                    Vector3 a = Page(u0, v0) + lift;
                    Vector3 b = Page(u1, v0) + lift;
                    Vector3 c = Page(u1, v1) + lift;
                    Vector3 d = Page(u0, v1) + lift;
                    if (side > 0) target.Quad(a, b, c, d);
                    else target.Quad(d, c, b, a);
                }

                Patch(enamel, 0, 1.06f, -.024f, 1.035f, -.035f);
                for (int fold = 0; fold < 4; fold++)
                    Patch(ivory, fold * .25f, (fold + 1) * .25f, 0, 1, 0);
                for (int edge = 0; edge < 3; edge++)
                    Patch(ivory, .04f, .994f, -.008f - edge * .007f, 1, -.009f - edge * .007f);

                Patch(brass, .15f, .65f, .73f, .755f, .011f);
                for (int line = 0; line < 5; line++)
                {
                    float v = .59f - line * .088f;
                    Patch(brass, .15f, line == 4 ? .70f : .87f, v, v + .013f, .013f);
                }
            }
        }
    }
}
