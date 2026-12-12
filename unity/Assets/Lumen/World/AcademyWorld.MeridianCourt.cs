using UnityEngine;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        private sealed partial class Builder
        {
            private static readonly Color MeridianJade = new Color(.14f, .43f, .43f);
            private static readonly Color MeridianDeepJade = new Color(.08f, .27f, .31f);
            private static readonly Color MeridianGold = new Color(.89f, .69f, .37f);
            private static readonly Color MeridianGlass = new Color(1f, .84f, .56f);
            private static readonly Mesh[] MeridianRoutes = new Mesh[6];
            private static Mesh meridianTiles, meridianGoldwork, meridianLimestone, meridianMetal, meridianGlass;
            private static Mesh meridianStandard, meridianEmbroidery, meridianRod;

            private void MeridianCourt()
            {
                if (!meridianTiles) BuildMeridianCourtMeshes();

                Transform court = MathGroup("Commons / Meridian Court", root, Vector3.zero);
                var jade = LumenMaterials.GetSurface("stone", MeridianJade, 1.15f, .02f, .37f);
                var gold = LumenMaterials.Get("meridian-inlaid-gold", MeridianGold, .22f, .47f);
                var limestone = LumenMaterials.GetSurface("stone", cream, 1.2f, .02f, .45f);
                var frame = LumenMaterials.Get("meridian-patinated-frame", MeridianDeepJade, .3f, .46f);
                var glass = LumenMaterials.Get("meridian-lantern-glass", MeridianGlass, .02f, .49f, .54f);
                AddIslandMotifMesh(court, "Jade promenade and compass ceramic", meridianTiles, jade, Vector3.zero);
                AddIslandMotifMesh(court, "Engraved bearings and gold lane edges", meridianGoldwork, gold, Vector3.zero);
                AddIslandMotifMesh(court, "Dressed limestone lantern plinths", meridianLimestone, limestone, Vector3.zero);
                AddIslandMotifMesh(court, "Oxidised lantern frames and finials", meridianMetal, frame, Vector3.zero);
                AddIslandMotifMesh(court, "Twelve faceted lantern cores", meridianGlass, glass, Vector3.zero);
                for (int i = 0; i < MeridianRoutes.Length; i++)
                {
                    Color accent = CampusAccents[i];
                    var enamel = LumenMaterials.Get("meridian-causeway-enamel-" + i, accent, .08f, .43f);
                    AddIslandMotifMesh(court, SchoolSubjectNames[i] + " / inlaid borders and colored lantern facets",
                        MeridianRoutes[i], enamel, Vector3.zero);
                }
            }

            private static void BuildMeridianCourtMeshes()
            {
                var jade = new CampusMeshDraft();
                var gold = new CampusMeshDraft();
                var limestone = new CampusMeshDraft();
                var frame = new CampusMeshDraft();
                var glass = new CampusMeshDraft();

                // The existing walkable floor is at .04 m, and the medallion is at .18 m.
                MeridianRing(jade, .049f, 8.43f, 9.49f, 72);
                MeridianRing(jade, .049f, 5.23f, 5.52f, 48);
                MeridianRing(jade, .19f, 3.28f, 3.51f, 48);
                MeridianRing(gold, .052f, 8.45f, 8.52f, 72);
                MeridianRing(gold, .052f, 8.62f, 8.65f, 72);
                MeridianRing(gold, .052f, 9.42f, 9.48f, 72);
                MeridianRing(gold, .052f, 5.24f, 5.28f, 48);
                MeridianRing(gold, .192f, 3.41f, 3.44f, 48);

                for (int tick = 0; tick < 36; tick++)
                {
                    Vector3 bearing = MeridianBearing(tick * 10f * Mathf.Deg2Rad);
                    float length = tick % 3 == 0 ? .28f : .15f;
                    FloorWedge(gold, Vector3.up * .052f, bearing, 9.19f - length, 9.19f, tick % 3 == 0 ? .047f : .022f);
                }
                for (int i = 0; i < MeridianRoutes.Length; i++)
                {
                    var enamel = new CampusMeshDraft();
                    Vector3 along = SectionPositions[i].normalized;
                    Vector3 across = Vector3.Cross(Vector3.up, along);
                    MeridianCompassTile(jade, gold, enamel, along, across);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        // Colored lines lead toward the bridge. Posts sit outside the 4.9 m path and the nearby signs.
                        MeridianPavingStrip(enamel, along, across * (side * 1.82f), 11.95f, 19.72f, .085f);
                        MeridianPavingStrip(gold, along, across * (side * 1.96f), 11.95f, 19.72f, .024f);
                        // The northeast bridge shares its approach with the route to the activity ridge.
                        float setback = i == 1 ? 19.05f : 16.95f;
                        Vector3 post = along * setback + across * (side * 3.34f);
                        MeridianLantern(limestone, frame, glass, enamel, post, along);
                    }
                    MeridianRoutes[i] = enamel.ToMesh("causeway enamel " + i);
                }

                meridianGoldwork = gold.ToMesh("meridian insignia and brass inlay");
                meridianLimestone = limestone.ToMesh("meridian plinths");
                meridianMetal = frame.ToMesh("meridian lantern frames");
                meridianGlass = glass.ToMesh("meridian lantern cores");
                meridianTiles = jade.ToMesh("meridian glazed paving");
            }

            private static void MeridianCompassTile(CampusMeshDraft jade, CampusMeshDraft gold,
                CampusMeshDraft enamel, Vector3 along, Vector3 across)
            {
                Vector3 lift = Vector3.up * .051f;
                Vector3 heel = along * 7.4f + lift;
                Vector3 shoulder = along * 8.38f + lift;
                jade.Triangle(heel, shoulder - across * .52f, shoulder + across * .52f);

                // The color of each tile matches the bridge it points toward.
                Vector3 centre = along * 10.49f + lift;
                Vector3 front = along * .89f;
                gold.Quad(centre - front, centre - across * .57f, centre + front, centre + across * .57f);
                centre += Vector3.up * .003f;
                enamel.Quad(centre - front * .86f, centre - across * .44f,
                    centre + front * .86f, centre + across * .44f);
            }

            private static Vector3 MeridianBearing(float angle) => new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));

            private static void MeridianRing(CampusMeshDraft draft, float height, float inner, float outer, int segments)
            {
                Vector3 lift = Vector3.up * height;
                for (int i = 0; i < segments; i++)
                {
                    Vector3 a = MeridianBearing(i * 2f * Mathf.PI / segments);
                    Vector3 b = MeridianBearing((i + 1) * 2f * Mathf.PI / segments);
                    draft.Quad(lift + inner * a, lift + outer * a, lift + outer * b, lift + inner * b);
                }
            }

            private static void MeridianPavingStrip(CampusMeshDraft draft, Vector3 along, Vector3 offset,
                float start, float end, float halfWidth)
            {
                Vector3 left = Vector3.Cross(along, Vector3.up) * halfWidth;
                Vector3 baseHeight = offset + Vector3.up * .056f;
                Vector3 from = baseHeight + along * start;
                Vector3 to = baseHeight + along * end;
                draft.Quad(from + left, to + left, to - left, from - left);
            }

            private static void MeridianLantern(CampusMeshDraft limestone, CampusMeshDraft frame, CampusMeshDraft glass,
                CampusMeshDraft enamel, Vector3 post, Vector3 forward)
            {
                limestone.Box(post + Vector3.up * .10f, new Vector3(.65f, .20f, .65f));
                MeridianLanternRing(limestone, post, .199f, .26f, .29f, .205f);
                MeridianLanternRing(frame, post, .26f, .34f, .11f, .095f);
                MeridianLanternRing(frame, post, .34f, 2.20f, .068f, .065f);
                MeridianLanternRing(enamel, post, 1.97f, 2.08f, .061f, .085f);
                MeridianLanternRing(frame, post, 2.20f, 2.49f, .065f, .16f);
                MeridianLanternRing(frame, post, 2.49f, 2.61f, .16f, .286f);
                MeridianLanternRing(enamel, post, 2.61f, 2.653f, .279f, .27f);
                MeridianLanternRing(frame, post, 3.17f, 3.23f, .33f, .33f);
                MeridianLanternRing(frame, post, 3.23f, 3.36f, .33f, .13f);
                MeridianLanternRing(enamel, post, 3.35f, 3.40f, .132f, .077f);
                MeridianLanternRing(glass, post, 2.66f, 2.79f, .08f, .155f, 12);
                MeridianLanternRing(glass, post, 2.79f, 3.04f, .155f, .135f, 12);
                MeridianLanternRing(glass, post, 3.04f, 3.17f, .135f, .035f, 12);
                for (int rib = 0; rib < 6; rib++)
                {
                    Vector3 direction = MeridianBearing(Mathf.PI * rib / 3);
                    Vector3 stem = post + direction * .224f + Vector3.up * 2.636f;
                    Vector3 bow = post + direction * .295f + Vector3.up * 2.94f;
                    Vector3 shoulder = post + direction * .289f + Vector3.up * 3.19f;
                    AddTreeLimb(frame, stem, bow, .022f, .019f, 5);
                    AddTreeLimb(frame, bow, shoulder, .019f, .025f, 5);
                }
                frame.Rock(post + Vector3.up * 3.39f, new Vector3(.078f, .123f, .078f), Mathf.PI * .25f);
                for (int side = -1; side <= 1; side += 2)
                    frame.Rock(post + Vector3.up * 2.20f + forward * (side * .095f), new Vector3(.14f, .13f, .14f), 0);
            }

            private static void MeridianLanternRing(CampusMeshDraft draft, Vector3 post, float lowY, float highY,
                float lowRadius, float highRadius, int sides = 12)
            {
                for (int corner = 0; corner < sides; corner++)
                {
                    Vector3 from = MeridianBearing(Mathf.PI * 2 * corner / sides);
                    Vector3 to = MeridianBearing(Mathf.PI * 2 * (corner + 1) / sides);
                    draft.Quad(post + from * lowRadius + Vector3.up * lowY, post + to * lowRadius + Vector3.up * lowY,
                        post + to * highRadius + Vector3.up * highY, post + from * highRadius + Vector3.up * highY);
                }
            }

            private void MeridianStandards(Transform hall)
            {
                if (!meridianStandard) BuildMeridianStandardMeshes();
                Material silk = LumenMaterials.Get("observatory-woven-jade", MeridianJade, 0, .32f);
                Material thread = LumenMaterials.Get("observatory-brass-thread", MeridianGold, .15f, .45f, .065f);
                var animation = hall.gameObject.AddComponent<MathExhibitMotion>();
                for (int i = -1; i <= 1; i += 2)
                {
                    Transform support = MathGroup("Observatory / embroidered academy standard", hall,
                        new Vector3(i * 3.38f, 6.03f, 1.94f));
                    AddIslandMotifMesh(support, "Suspension rod and finials", meridianRod, thread, Vector3.zero);
                    Transform flag = MathGroup("Hanging silk and stitched compass", support, Vector3.zero);
                    AddIslandMotifMesh(flag, "Tailored double-faced pennant", meridianStandard, silk, Vector3.zero);
                    AddIslandMotifMesh(flag, "Compass and border embroidery", meridianEmbroidery, thread, Vector3.zero);
                    animation.Add(flag, new Vector3(1, 0, i * .16f).normalized, 7.5f, 0, .93f, i * 1.4f);
                }
            }

            private static void BuildMeridianStandardMeshes()
            {
                var silk = new CampusMeshDraft();
                var thread = new CampusMeshDraft();
                var rod = new CampusMeshDraft();
                rod.Box(new Vector3(0, .03f, 0), new Vector3(1.61f, .085f, .09f));
                for (int i = -1; i <= 1; i += 2)
                    rod.Rock(new Vector3(i * .82f, .026f, 0), new Vector3(.10f, .08f, .08f), 0);

                const float top = -.06f, shoulder = -1.97f, tail = -2.57f;
                silk.Quad(new Vector3(-.66f, top, 0), new Vector3(0, top, .052f),
                    new Vector3(0, shoulder, .10f), new Vector3(-.60f, shoulder, .045f), true);
                silk.Quad(new Vector3(0, top, .052f), new Vector3(.66f, top, 0),
                    new Vector3(.60f, shoulder, .045f), new Vector3(0, shoulder, .10f), true);
                var tip = new Vector3(0, tail, .08f);
                silk.Triangle(new Vector3(-.60f, shoulder, .045f), new Vector3(0, shoulder, .10f), tip, true);
                silk.Triangle(new Vector3(0, shoulder, .10f), new Vector3(.60f, shoulder, .045f), tip, true);

                // The decorated face is toward the plaza. The visible back keeps the same woven color.
                for (int i = -1; i <= 1; i += 2)
                {
                    thread.Quad(new Vector3(i * .60f, -.14f, .024f), new Vector3(i * .56f, -.14f, .024f),
                        new Vector3(i * .51f, shoulder, .080f), new Vector3(i * .56f, shoulder, .080f), true);
                    thread.Quad(new Vector3(i * .56f, shoulder, .080f), new Vector3(i * .51f, shoulder, .080f),
                        new Vector3(0, -2.43f, .113f), new Vector3(0, -2.48f, .113f), true);
                }
                var crest = new Vector3(0, -1.05f, .108f);
                UprightArc(thread, crest, .36f, .026f, 0, 360, 24, 0);
                for (int spoke = 0; spoke < 8; spoke++)
                {
                    Quaternion rotation = Quaternion.Euler(0, 0, spoke * 45f);
                    thread.Triangle(crest + rotation * (Vector3.right * .07f),
                        crest + rotation * (Vector3.up * (spoke % 2 == 0 ? .44f : .245f)),
                        crest + rotation * (Vector3.left * .07f), true);
                }
                meridianRod = rod.ToMesh("meridian standard curtain rod");
                meridianEmbroidery = thread.ToMesh("meridian standard stitched crest");
                meridianStandard = silk.ToMesh("meridian standard handbill");
            }
        }
    }
}
