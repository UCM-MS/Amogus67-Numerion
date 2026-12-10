using UnityEngine;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        private sealed partial class Builder
        {
            private static readonly string[] SubjectCrestNames =
            {
                "Three quarters", "Two to three", "Equation scales",
                "Survey triangle", "Data skyline", "Drafting compass"
            };
            private static readonly Mesh[,] SubjectCrestMeshes = new Mesh[6, 2];

            private void SubjectFacadeCrest(Transform pavilion, int index, Color accent)
            {
                // The roof belongs to the school's landmark. Keep the original math emblem beside the facade's label.
                var mount = MathGroup("Math facade relief / " + SubjectCrestNames[index], pavilion, new Vector3(-3.45f, 5.45f, 3.27f));
                Shape("Relief backplate", PrimitiveType.Cube, mount, new Vector3(0, .36f, -.065f),
                    new Vector3(1.10f, .88f, .12f), ink, false);
                var carving = MathGroup("Miniature crest", mount, Vector3.zero);
                carving.localScale = Vector3.one * .29f;
                if (!SubjectCrestMeshes[index, 0]) BuildSubjectCrestMeshes(index);
                Color bronze = new Color(.76f, .52f, .29f);
                AddIslandMotifMesh(carving, "Riveted bronze frame", SubjectCrestMeshes[index, 0],
                    LumenMaterials.Get("subject-crest-bronze", bronze, .35f, .55f), Vector3.zero);
                AddIslandMotifMesh(carving, "Subject enamel", SubjectCrestMeshes[index, 1],
                    LumenMaterials.Get("subject-crest-enamel-" + index, Color.Lerp(accent, cream, .20f), .1f, .66f, .10f), Vector3.zero);
            }

            private static void BuildSubjectCrestMeshes(int index)
            {
                var bronze = new CampusMeshDraft();
                var enamel = new CampusMeshDraft();
                bronze.Box(new Vector3(0, .10f, 0), new Vector3(1.05f, .20f, .64f));
                switch (index)
                {
                    case 0: FractionCrest(bronze, enamel); break;
                    case 1: RatioCrest(bronze, enamel); break;
                    case 2: BalanceCrest(bronze, enamel); break;
                    case 3: TriangleCrest(bronze, enamel); break;
                    case 4: DataCrest(bronze, enamel); break;
                    case 5: CompassCrest(bronze, enamel); break;
                }
                SubjectCrestMeshes[index, 0] = bronze.ToMesh(SubjectCrestNames[index] + " frame");
                SubjectCrestMeshes[index, 1] = enamel.ToMesh(SubjectCrestNames[index] + " enamel");
            }

            private static void FractionCrest(CampusMeshDraft bronze, CampusMeshDraft enamel)
            {
                Vector3 axle = new Vector3(0, 1.45f, 0);
                bronze.Box(new Vector3(0, .32f, 0), new Vector3(.31f, .64f, .28f));
                CrestArc(bronze, axle, .99f, 1.11f, 0, 360, 24);
                for (int quarter = 0; quarter < 4; quarter++)
                {
                    float from = 90 * quarter + 4;
                    CrestArc(quarter == 3 ? bronze : enamel, axle, quarter == 3 ? .84f : .18f,
                        .94f, from, from + 82, 6);
                }
                bronze.Rock(axle, new Vector3(.17f, .24f, .23f), 0);
            }

            private static void RatioCrest(CampusMeshDraft bronze, CampusMeshDraft enamel)
            {
                bronze.Box(new Vector3(0, .35f, 0), new Vector3(.48f, .65f, .34f));
                bronze.Box(new Vector3(0, .62f, 0), new Vector3(2.36f, .16f, .34f));
                bronze.Box(new Vector3(0, 2.19f, 0), new Vector3(2.36f, .16f, .34f));
                for (int side = -1; side <= 1; side += 2)
                    bronze.Box(new Vector3(side * 1.07f, 1.40f, 0), new Vector3(.15f, 1.58f, .30f));
                for (int row = 0; row < 2; row++)
                {
                    float height = .99f + row * .66f;
                    bronze.Box(new Vector3(0, height, 0), new Vector3(2.14f, .07f, .10f));
                    for (int bead = 0; bead < row + 2; bead++)
                        enamel.Box(new Vector3((bead - row * .5f - .5f) * .43f, height, 0), new Vector3(.33f, .37f, .45f));
                }
            }

            private static void BalanceCrest(CampusMeshDraft bronze, CampusMeshDraft enamel)
            {
                bronze.Box(new Vector3(0, 1.18f, 0), new Vector3(.23f, 2.05f, .33f));
                bronze.Box(new Vector3(0, 2.13f, 0), new Vector3(2.68f, .17f, .30f));
                bronze.Rock(new Vector3(0, 2.2f, 0), new Vector3(.20f, .34f, .23f), .1f);
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 top = new Vector3(side * .98f, 2.05f, 0);
                    Vector3 tray = new Vector3(side * .98f, 1.22f, 0);
                    CrestBeam(bronze, top, tray + Vector3.left * .29f, .061f);
                    CrestBeam(bronze, top, tray + Vector3.right * .29f, .061f);
                    enamel.Box(tray, new Vector3(.78f, .17f, .54f));
                }
            }

            private static void TriangleCrest(CampusMeshDraft bronze, CampusMeshDraft enamel)
            {
                Vector3 left = new Vector3(-1.19f, .25f, 0), right = new Vector3(1.19f, .25f, 0);
                Vector3 peak = new Vector3(-1.19f, 2.42f, 0);
                CrestBeam(bronze, left, right, .18f);
                CrestBeam(bronze, left, peak, .18f);
                CrestBeam(enamel, right, peak, .24f);
                var rightAngle = left + new Vector3(.38f, .38f, 0);
                CrestBeam(enamel, left + Vector3.up * .38f, rightAngle, .065f);
                CrestBeam(enamel, left + Vector3.right * .38f, rightAngle, .065f);
            }

            private static void DataCrest(CampusMeshDraft bronze, CampusMeshDraft enamel)
            {
                bronze.Box(new Vector3(0, .35f, 0), new Vector3(2.47f, .19f, .45f));
                for (int column = 0; column < 4; column++)
                {
                    float height = .56f + (column == 2 ? .55f : column * .51f);
                    var basePoint = new Vector3((column - 1.5f) * .55f, .42f, 0);
                    enamel.Box(basePoint + Vector3.up * height * .5f, new Vector3(.40f, height, .50f));
                    bronze.Box(basePoint + Vector3.up * height, new Vector3(.46f, .13f, .57f));
                }
            }

            private static void CompassCrest(CampusMeshDraft bronze, CampusMeshDraft enamel)
            {
                Vector3 hinge = new Vector3(0, 2.25f, 0);
                CrestBeam(bronze, hinge, new Vector3(-.90f, .23f, 0), .18f);
                CrestBeam(enamel, hinge, new Vector3(.90f, .23f, 0), .21f);
                CrestArc(bronze, hinge, .23f, .33f, 0, 360, 12);
                bronze.Box(new Vector3(0, .70f, 0), new Vector3(1.72f, .22f, .22f));
                for (int tick = 0; tick < 5; tick++)
                    enamel.Box(new Vector3((tick - 2) * .26f, .735f, .12f), new Vector3(.035f, .11f, .035f));
            }

            private static void CrestBeam(CampusMeshDraft draft, Vector3 start, Vector3 end, float width)
            {
                Vector3 normal = Vector3.Cross(Vector3.forward, end - start).normalized * width * .5f;
                Vector3 depth = Vector3.forward * (width * .42f);
                Vector3 a = start - normal, b = start + normal, c = end + normal, d = end - normal;
                draft.Quad(a + depth, b + depth, c + depth, d + depth, true);
                draft.Quad(a - depth, b - depth, c - depth, d - depth, true);
                draft.Quad(a - depth, a + depth, d + depth, d - depth, true);
                draft.Quad(b - depth, b + depth, c + depth, c - depth, true);
            }

            private static void CrestArc(CampusMeshDraft draft, Vector3 center, float inner, float outer, float from, float to, int segments)
            {
                for (int i = 0; i < segments; i++)
                {
                    float a = Mathf.Lerp(from, to, i / (float)segments) * Mathf.Deg2Rad;
                    float b = Mathf.Lerp(from, to, (i + 1f) / segments) * Mathf.Deg2Rad;
                    Vector3 first = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                    Vector3 second = new Vector3(Mathf.Cos(b), Mathf.Sin(b), 0);
                    draft.Quad(center + first * inner, center + first * outer, center + second * outer, center + second * inner, true);
                }
            }
        }
    }
}
