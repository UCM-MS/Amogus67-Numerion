using UnityEngine;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        public static readonly string[] SchoolSubjectSlugs =
        {
            "math", "chemistry", "physics", "biology", "geography", "history"
        };

        internal static readonly string[] SchoolSubjectNames =
        {
            "Matematika", "Chémia", "Fyzika", "Biológia", "Geografia", "Dejepis"
        };

        internal static readonly string[] SchoolDistrictNames =
        {
            "Ateliér vzorov", "Laboratórium", "Rezonančná veža",
            "Skleník", "Kartografická terasa", "Archív dejín"
        };

        public static readonly Vector3 SchoolDirectoryPosition = new Vector3(5.2f, 0, 9.35f);
        public static Vector3 SchoolStationPosition(int district) => SectionPositions[district] + new Vector3(.6f, 0, 8);

        private sealed partial class Builder
        {
            private static readonly Mesh[,] DistrictRoofs = new Mesh[6, 3];
            private static readonly Mesh[] SchoolPadMarks = new Mesh[SchoolSubjectSlugs.Length + 1];
            private static Mesh ObservatoryCrownBand, ObservatoryCompass;

            private void SchoolCampusDirectory()
            {
                Transform directory = SchoolStation("school-directory", "math", "school-directory",
                    "Mapa predmetov", SchoolDirectoryPosition, brass, -1);
                if (headless) return;

                // The pad sits just off the arrival lane. The colored stone routes fan out from the central plaza.
                var emblem = new CampusMeshDraft();
                for (int index = 0; index < SchoolSubjectSlugs.Length; index++)
                {
                    float angle = index * Mathf.PI / 3;
                    Vector3 spoke = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                    Vector3 position = spoke * .71f + Vector3.up * .086f;
                    var point = new CampusMeshDraft();
                    point.Rock(position, new Vector3(.075f, .105f, .075f), angle);
                    AddIslandMotifMesh(directory, "Directory point / " + SchoolSubjectSlugs[index],
                        point.ToMesh("directory point"), DistrictEnamel(index), Vector3.zero);
                    FloorWedge(emblem, Vector3.up * .082f, spoke, .30f, .61f, .068f);

                    Vector3 direction = SectionPositions[index].normalized;
                    Vector3 across = Vector3.Cross(Vector3.up, direction);
                    Transform trail = MathGroup("Subject causeway / " + SchoolSubjectSlugs[index], root, Vector3.zero);
                    Vector3 destinationPost = index == 0 ? direction * 19.05f + across * 5.18f : direction * 18f + across * 3.8f;
                    ArrivalPost(trail, "Bridge destination", destinationPost, direction,
                        SchoolSubjectNames[index].ToUpperInvariant(), SchoolDistrictNames[index], CampusAccents[index], 2.43f);
                    for (int marker = 0; marker < 3; marker++)
                        ArrivalArrow(trail, "Subject direction", direction * (13.45f + marker * 1.95f)
                            + Vector3.up * .059f, direction, CampusAccents[index]);
                }
                AddIslandMotifMesh(directory, "Map compass", emblem.ToMesh("directory radial compass"),
                    LumenMaterials.Get("academy-lacquered-brass", brass, .44f, .58f), Vector3.zero);
            }

            private void SchoolDistrict(Transform pavilion, int index, Color accent)
            {
                SchoolStation("school-" + SchoolSubjectSlugs[index], SchoolSubjectSlugs[index], "study-subject",
                    SchoolSubjectNames[index] + " · " + SchoolDistrictNames[index].ToLowerInvariant(),
                    SchoolStationPosition(index), accent, index);
                if (headless) return;

                var roof = MathGroup("District silhouette / " + SchoolDistrictNames[index], pavilion, new Vector3(0, 5.28f, -2.2f));
                roof.localRotation = Quaternion.LookRotation(-SectionPositions[index].normalized);
                if (!DistrictRoofs[index, 0]) BuildDistrictRoof(index);
                AddIslandMotifMesh(roof, "Dark structure", DistrictRoofs[index, 0],
                    LumenMaterials.Get("school-roof-structure", ink, .15f, .49f), Vector3.zero);
                AddIslandMotifMesh(roof, "Colored silhouette", DistrictRoofs[index, 1], DistrictEnamel(index), Vector3.zero);
                AddIslandMotifMesh(roof, "Metal trim", DistrictRoofs[index, 2],
                    LumenMaterials.Get("academy-lacquered-brass", brass, .44f, .58f), Vector3.zero);
                var frontage = MathGroup("Pavilion frontage / " + SchoolDistrictNames[index], pavilion, Vector3.zero);
                var plaque = MathGroup("Subject pavilion plate", frontage, new Vector3(0, 5.91f, 3.18f));
                plaque.localRotation = Quaternion.Euler(0, 180, 0);
                RoutePlate(plaque, Vector3.zero, SchoolSubjectNames[index].ToUpperInvariant(), null, accent, 3.05f);
                SchoolFacade(frontage, index, accent);
            }

            private Transform SchoolStation(string id, string subject, string mode, string title, Vector3 position, Color accent,
                int district)
            {
                Transform holder = MathGroup("Study station / " + id, root, position);
                var station = holder.gameObject.AddComponent<InteractiveStation>();
                station.Id = id;
                station.Subject = subject;
                station.Mode = mode;
                station.Prompt = title;
                station.InteractionRadius = 1.85f;
                layout.Stations.Add(station);
                if (headless) return holder;

                int badge = district + 1;
                if (!SchoolPadMarks[badge])
                {
                    var marks = new CampusMeshDraft();
                    for (int index = 0; index < 8; index++)
                    {
                        float angle = index * 45f * Mathf.Deg2Rad;
                        Vector3 outward = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                        FloorWedge(marks, Vector3.zero, outward, .77f, .94f, .16f);
                    }
                    DistrictBadge(marks, district);
                    SchoolPadMarks[badge] = marks.ToMesh("school station ceramic inlay");
                }
                Disc("Recessed study pad", holder, Vector3.up * .062f, .76f, .014f, ink, false);
                AddIslandMotifMesh(holder, "Enamel subject badge", SchoolPadMarks[badge],
                    LumenMaterials.Get("school-pad-" + ColorUtility.ToHtmlStringRGB(accent), accent, .12f, .61f),
                    Vector3.up * .069f);
                WorldLabels.Create(holder, title, Vector3.up * .86f, .52f, cream);
                return holder;
            }

            private static void DistrictBadge(CampusMeshDraft marks, int district)
            {
                switch (district)
                {
                    case 0:
                        BadgeLine(marks, .10f, -.37f, .10f, -.10f);
                        BadgeLine(marks, -.035f, -.235f, .235f, -.235f);
                        BadgeLine(marks, -.22f, -.14f, .22f, .30f);
                        BadgeLine(marks, -.285f, .18f, -.055f, .18f);
                        break;
                    case 1:
                        BadgeLine(marks, -.15f, .35f, .15f, .35f);
                        BadgeLine(marks, -.09f, .35f, -.09f, .06f);
                        BadgeLine(marks, .09f, .35f, .09f, .06f);
                        BadgeLine(marks, -.09f, .06f, -.26f, -.30f);
                        BadgeLine(marks, .09f, .06f, .26f, -.30f);
                        BadgeLine(marks, -.26f, -.30f, .26f, -.30f);
                        BadgeLine(marks, -.19f, -.16f, .19f, -.16f);
                        break;
                    case 2:
                        Vector2 previous = new Vector2(-.39f, 0);
                        for (int sample = 1; sample <= 24; sample++)
                        {
                            float phase = sample / 24f;
                            var next = new Vector2(Mathf.Lerp(-.39f, .39f, phase), Mathf.Sin(phase * Mathf.PI * 4) * .19f);
                            BadgeLine(marks, previous.x, previous.y, next.x, next.y, .042f, overlap: .007f);
                            previous = next;
                        }
                        break;
                    case 3:
                        marks.Triangle(new Vector3(-.18f, 0, -.14f), new Vector3(-.20f, 0, .105f), new Vector3(.28f, 0, .31f));
                        marks.Triangle(new Vector3(-.18f, 0, -.14f), new Vector3(.28f, 0, .31f), new Vector3(.12f, 0, -.18f));
                        BadgeLine(marks, -.34f, -.36f, -.15f, -.15f);
                        break;
                    case 4:
                        BadgeLine(marks, -.34f, -.22f, -.07f, .24f);
                        BadgeLine(marks, -.07f, .24f, .09f, -.025f);
                        BadgeLine(marks, .09f, -.025f, .20f, .125f);
                        BadgeLine(marks, .20f, .125f, .36f, -.22f);
                        BadgeLine(marks, -.19f, -.22f, .23f, -.22f);
                        break;
                    case 5:
                        BadgeLine(marks, -.26f, .12f, 0, .30f);
                        BadgeLine(marks, 0, .30f, .26f, .12f);
                        BadgeLine(marks, -.26f, .12f, .26f, .12f);
                        for (int pillar = -1; pillar <= 1; pillar++)
                            BadgeLine(marks, pillar * .15f, -.21f, pillar * .15f, .045f);
                        BadgeLine(marks, -.28f, -.28f, .28f, -.28f);
                        break;
                }
            }

            private static void BadgeLine(CampusMeshDraft marks, float x1, float z1, float x2, float z2, float width = .055f,
                float overlap = .02f)
            {
                var from = new Vector3(x1, 0, z1);
                var to = new Vector3(x2, 0, z2);
                Vector3 along = (to - from).normalized;
                from -= along * overlap;
                to += along * overlap;
                Vector3 side = Vector3.Cross(Vector3.up, along) * (width * .5f);
                marks.Quad(from - side, to - side, to + side, from + side);
            }

            private void ObservatoryCrown(Transform hall)
            {
                var crown = MathGroup("Observatory / Compass of the academy", hall, new Vector3(0, 14.43f, 0));
                if (!ObservatoryCrownBand || !ObservatoryCompass)
                {
                    var band = new CampusMeshDraft();
                    var compass = new CampusMeshDraft();
                    UprightArc(band, Vector3.zero, 1.26f, .14f, 0, 360, 28, .12f);
                    UprightArc(band, Vector3.zero, 1.51f, .045f, 0, 360, 28, -.12f);
                    for (int point = 0; point < 8; point++)
                    {
                        Quaternion direction = Quaternion.Euler(0, 0, point * 45);
                        float length = point % 2 == 0 ? 1.38f : .75f;
                        Vector3 tip = direction * Vector3.up * length;
                        Vector3 right = direction * Vector3.right * .14f;
                        Vector3 ridge = Vector3.forward * .13f;
                        compass.Triangle(ridge, right, tip, true);
                        compass.Triangle(ridge, tip, -right, true);
                    }
                    ObservatoryCrownBand = band.ToMesh("observatory circular compass frame");
                    ObservatoryCompass = compass.ToMesh("observatory eight-point star");
                }
                Shape("Observatory crown support", PrimitiveType.Cylinder, hall, new Vector3(0, 12.95f, 0),
                    new Vector3(.26f, .88f, .26f), brass, false, .48f, .55f);
                var metal = LumenMaterials.Get("academy-lacquered-brass", brass, .44f, .58f);
                for (int angle = 0; angle < 2; angle++)
                {
                    Transform surface = MathGroup("Astronomical compass face", crown, Vector3.zero);
                    surface.localRotation = Quaternion.Euler(0, angle * 90f, 0);
                    AddIslandMotifMesh(surface, "Compass gimbal", ObservatoryCrownBand, metal, Vector3.zero);
                    AddIslandMotifMesh(surface, "Eight gold bearings", ObservatoryCompass, metal, Vector3.zero);
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 basePosition = new Vector3(side * 3.55f, 7.49f, .28f);
                    Cone("Crown of the pier", hall, basePosition + Vector3.up * 1.56f, .47f, .82f, 1.6f, teal);
                    Cone("Slim spire of the pier", hall, basePosition + Vector3.up * 2.57f, .04f, .56f, 1.1f, brass);
                }
            }

            private static void BuildDistrictRoof(int index)
            {
                var frame = new CampusMeshDraft();
                var inlay = new CampusMeshDraft();
                var metal = new CampusMeshDraft();
                frame.Box(new Vector3(0, .09f, 0), new Vector3(6.6f, .18f, 4.2f));
                switch (index)
                {
                    case 0: PatternTerraces(inlay, metal); break;
                    case 1: LaboratoryTowers(frame, inlay, metal); break;
                    case 2: ResonanceTower(frame, inlay, metal); break;
                    case 3: Conservatory(inlay, metal); break;
                    case 4: CartographyRoof(frame, inlay, metal); break;
                    case 5: ArchiveRoof(frame, inlay, metal); break;
                }
                DistrictRoofs[index, 0] = frame.ToMesh(SchoolDistrictNames[index] + " structure");
                DistrictRoofs[index, 1] = inlay.ToMesh(SchoolDistrictNames[index] + " colored body");
                DistrictRoofs[index, 2] = metal.ToMesh(SchoolDistrictNames[index] + " trim");
            }

            private static void PatternTerraces(CampusMeshDraft inlay, CampusMeshDraft metal)
            {
                for (int tier = 0; tier < 4; tier++)
                {
                    float width = 6.45f - tier * .95f;
                    float depth = 3.95f - tier * .58f;
                    inlay.Box(new Vector3(0, .41f + tier * .44f, -.20f * tier), new Vector3(width, .43f, depth));
                    metal.Box(new Vector3(0, .61f + tier * .44f, -.20f * tier), new Vector3(width + .10f, .052f, depth + .10f));
                }
                Vector3 center = new Vector3(-1.65f, 1.91f, -.65f);
                inlay.Rock(center + Vector3.up * .43f, new Vector3(.84f, 1.28f, .80f), Mathf.PI / 4);
                metal.Rock(center, new Vector3(.82f, .09f, .78f), Mathf.PI / 4);
            }

            private static void LaboratoryTowers(CampusMeshDraft frame, CampusMeshDraft inlay, CampusMeshDraft metal)
            {
                for (int index = 0; index < 3; index++)
                {
                    Vector3 p = new Vector3((index - 1) * 2.04f, .15f, (index == 1 ? -1.1f : -.30f));
                    float neck = 1.12f + index * .34f;
                    Frustum(frame, p, .95f, .78f, .29f, 12);
                    Frustum(inlay, p + Vector3.up * .29f, .78f, .46f, .78f, 12);
                    Frustum(inlay, p + Vector3.up * 1.07f, .46f, .46f, neck, 12);
                    Frustum(metal, p + Vector3.up * (1.05f + neck), .58f, .58f, .13f, 12);
                    Frustum(inlay, p + Vector3.up * (1.18f + neck), .57f, .05f, .52f, 12);
                    metal.Box(p + new Vector3(0, .51f, .73f), new Vector3(.61f, .26f, .1f));
                }
                metal.Box(new Vector3(0, .79f, -.76f), new Vector3(5.05f, .16f, .16f));
            }

            private static void ResonanceTower(CampusMeshDraft frame, CampusMeshDraft inlay, CampusMeshDraft metal)
            {
                Vector3 ground = new Vector3(0, .15f, -.35f);
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 p = ground + Vector3.right * side * 2.28f;
                    Frustum(frame, p, .72f, .49f, 1.9f, 6);
                    Frustum(inlay, p + Vector3.up * 1.9f, .52f, .16f, .72f, 6);
                }
                Vector3 center = ground + Vector3.up * 2.05f;
                UprightArc(metal, center, 1.45f, .14f, 0, 360, 26, 0);
                UprightArc(inlay, center, 1.11f, .13f, 0, 360, 22, 0);
                inlay.Rock(center, new Vector3(.66f, 1.13f, .58f), Mathf.PI / 4);
                metal.Box(ground + Vector3.up * .21f, new Vector3(4.75f, .14f, .16f));
            }

            private static void Conservatory(CampusMeshDraft inlay, CampusMeshDraft metal)
            {
                Vector3 center = new Vector3(0, .35f, 0);
                const float width = 2.78f;
                const float height = 2.53f;
                const int glassPanels = 12;
                for (int panel = 0; panel < glassPanels; panel++)
                {
                    float a = panel * Mathf.PI / glassPanels;
                    float b = (panel + 1) * Mathf.PI / glassPanels;
                    Vector3 start = center + new Vector3(Mathf.Cos(a) * width, Mathf.Sin(a) * height, 0);
                    Vector3 end = center + new Vector3(Mathf.Cos(b) * width, Mathf.Sin(b) * height, 0);
                    inlay.Quad(start - Vector3.forward * 1.86f, end - Vector3.forward * 1.86f,
                        end + Vector3.forward * 1.86f, start + Vector3.forward * 1.86f, true);
                }
                for (int rib = -2; rib <= 2; rib++)
                    UprightArc(metal, center, width + .025f, .105f, 0, 180, 20, rib * .92f, height / width);
                metal.Box(center + new Vector3(0, height + .024f, 0), new Vector3(.07f, .075f, 3.8f));
            }

            private static void CartographyRoof(CampusMeshDraft frame, CampusMeshDraft inlay, CampusMeshDraft metal)
            {
                frame.Box(new Vector3(0, .28f, 0), new Vector3(6.25f, .20f, 4.0f));
                for (int peak = 0; peak < 3; peak++)
                {
                    float x = (peak - 1) * 1.84f;
                    Vector3 p = new Vector3(x, .38f, .24f - peak * .36f);
                    float height = 1.75f + (peak == 1 ? 1.30f : .22f * peak);
                    Frustum(inlay, p, 1.18f, .75f, height * .42f, 5);
                    Frustum(inlay, p + Vector3.up * height * .42f, .75f, .45f, height * .37f, 5);
                    Frustum(metal, p + Vector3.up * height * .79f, .45f, .025f, height * .21f, 5);
                }
                for (int cross = -2; cross <= 2; cross++)
                    metal.Box(new Vector3(cross * .65f, .41f, 1.51f), new Vector3(.075f, .075f, .34f));
            }

            private static void ArchiveRoof(CampusMeshDraft frame, CampusMeshDraft inlay, CampusMeshDraft metal)
            {
                frame.Box(new Vector3(0, .47f, 0), new Vector3(6.33f, .58f, 3.85f));
                inlay.Box(new Vector3(0, .83f, 0), new Vector3(5.99f, .30f, 3.56f));
                metal.Box(new Vector3(0, 1.00f, 0), new Vector3(6.07f, .065f, 3.65f));
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 tower = new Vector3(side * 1.74f, .86f, -.44f);
                    Frustum(inlay, tower, 1.3f, .91f, 1.28f, 8);
                    Frustum(metal, tower + Vector3.up * 1.26f, 1.01f, 1.01f, .13f, 8);
                    for (int tooth = 0; tooth < 8; tooth++)
                    {
                        float angle = tooth * Mathf.PI / 4;
                        Vector3 position = tower + new Vector3(Mathf.Cos(angle) * .79f, 1.56f, Mathf.Sin(angle) * .79f);
                        inlay.Box(position, new Vector3(.31f, .37f, .31f));
                    }
                }
            }

            private static void Frustum(CampusMeshDraft geometry, Vector3 center, float bottomRadius, float topRadius, float height, int sides)
            {
                Vector3 top = center + Vector3.up * height;
                for (int index = 0; index < sides; index++)
                {
                    float a = index * Mathf.PI * 2 / sides;
                    float b = (index + 1) * Mathf.PI * 2 / sides;
                    Vector3 start = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    Vector3 end = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b));
                    geometry.Quad(center + start * bottomRadius, top + start * topRadius,
                        top + end * topRadius, center + end * bottomRadius);
                    geometry.Triangle(top, top + end * topRadius, top + start * topRadius);
                }
            }

            private static void UprightArc(CampusMeshDraft geometry, Vector3 center, float radius, float width,
                float start, float end, int segments, float offset, float verticalScale = 1f)
            {
                float inner = radius - width;
                center += Vector3.forward * offset;
                for (int segment = 0; segment < segments; segment++)
                {
                    float startAngle = Mathf.Lerp(start, end, (float)segment / segments) * Mathf.Deg2Rad;
                    float endAngle = Mathf.Lerp(start, end, (float)(segment + 1) / segments) * Mathf.Deg2Rad;
                    Vector3 a = new Vector3(Mathf.Cos(startAngle), Mathf.Sin(startAngle) * verticalScale, 0);
                    Vector3 b = new Vector3(Mathf.Cos(endAngle), Mathf.Sin(endAngle) * verticalScale, 0);
                    geometry.Quad(center + a * inner, center + a * radius, center + b * radius, center + b * inner, true);
                }
            }

            private static void FloorWedge(CampusMeshDraft geometry, Vector3 point, Vector3 outward, float inner, float outer, float halfWidth)
            {
                Vector3 crosswise = Vector3.Cross(Vector3.up, outward) * halfWidth;
                geometry.Quad(point + outward * inner - crosswise, point + outward * outer - crosswise,
                    point + outward * outer + crosswise, point + outward * inner + crosswise);
            }

            private static Material DistrictEnamel(int index) => LumenMaterials.Get("school-district-enamel-" + index,
                Color.Lerp(CampusAccents[index], new Color(.72f, .80f, .79f), .14f), .17f, .57f, .035f);
        }
    }
}
