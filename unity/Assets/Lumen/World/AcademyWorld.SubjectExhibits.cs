using UnityEngine;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        private sealed partial class Builder
        {
            private const string SubjectExhibitPrefix = "Math exhibit / ";
            private static readonly string[] ExhibitNames = {
                "Rozdelený kruh", "Mierka 2 : 3", "Rovnováha", "Pravouhlý trojuholník", "Stĺpcový graf", "Mapa v mierke"
            };
            private static readonly Mesh[,] ExhibitMeshes = new Mesh[ExhibitNames.Length, 4];

            private void SubjectExhibit(Transform pavilion, int index, Color accent)
            {
                var exhibit = MathGroup(SubjectExhibitPrefix + ExhibitNames[index], pavilion, new Vector3(0, 1.30f, -1.2f));
                exhibit.localRotation = Quaternion.LookRotation(-SectionPositions[index].normalized, Vector3.up);
                if (!ExhibitMeshes[index, 0]) BuildExhibitMeshes(index);
                Color enamel = Color.Lerp(accent, cream, .11f);
                var colored = LumenMaterials.Get("plinth-enamel-" + index, enamel, .18f, .55f, .055f);
                var copper = LumenMaterials.GetSurface("metal", brass, 1.1f, .32f, .5f);
                AddIslandMotifMesh(exhibit, "Bronze mechanism", ExhibitMeshes[index, 0], copper, Vector3.zero);
                AddIslandMotifMesh(exhibit, "Subject enamel", ExhibitMeshes[index, 1], colored, Vector3.zero);
                var action = AddIslandMotifMesh(exhibit, "Moving measure", ExhibitMeshes[index, 2],
                    LumenMaterials.Get("plinth-light-enamel-" + index, Color.Lerp(enamel, cream, .61f), .21f, .55f), Vector3.up * .92f);
                var motion = exhibit.gameObject.AddComponent<MathExhibitMotion>();
                motion.Add(action, index == 0 || index == 2 ? Vector3.forward : Vector3.up,
                    index == 2 ? 8f : 3.5f, .01f, .86f + index * .10f, index * .8f, index == 0 ? 10f : 0f);
                var marker = MathGroup("Approach mosaic", pavilion, new Vector3(0, .074f, -1.2f));
                marker.localRotation = exhibit.localRotation;
                AddIslandMotifMesh(marker, "Math motif at foot of exhibit", ExhibitMeshes[index, 3], colored, Vector3.forward * 3.08f);
                WorldLabels.Create(exhibit, ExhibitNames[index], new Vector3(0, 1.95f, .18f), .36f, cream);
            }

            private static void BuildExhibitMeshes(int index)
            {
                var frame = new CampusMeshDraft();
                var enamel = new CampusMeshDraft();
                var moving = new CampusMeshDraft();
                var mosaic = new CampusMeshDraft();
                frame.Fan(Vector3.up * .035f, 1.22f, .95f, 4);
                switch (index)
                {
                    case 0: DivisionDisplay(frame, enamel, moving, mosaic); break;
                    case 1: RatioDisplay(frame, enamel, moving, mosaic); break;
                    case 2: BalanceDisplay(frame, enamel, moving, mosaic); break;
                    case 3: TriangleDisplay(frame, enamel, moving, mosaic); break;
                    case 4: GraphDisplay(frame, enamel, moving, mosaic); break;
                    case 5: ScaleDisplay(frame, enamel, moving, mosaic); break;
                }
                ExhibitMeshes[index, 0] = frame.ToMesh(ExhibitNames[index] + " · brass");
                ExhibitMeshes[index, 1] = enamel.ToMesh(ExhibitNames[index] + " · colored");
                ExhibitMeshes[index, 2] = moving.ToMesh(ExhibitNames[index] + " · animated");
                ExhibitMeshes[index, 3] = mosaic.ToMesh(ExhibitNames[index] + " · mosaic");
            }

            private static void DivisionDisplay(CampusMeshDraft frame, CampusMeshDraft enamel, CampusMeshDraft moving, CampusMeshDraft mosaic)
            {
                var axle = Vector3.up * .92f;
                frame.Box(Vector3.up * .38f, new Vector3(.29f, .71f, .40f));
                CrestArc(frame, axle, .69f, .81f, 0, 360, 32);
                for (int quarter = 0; quarter < 4; quarter++)
                {
                    float start = quarter * 90 + 8;
                    CrestArc(quarter == 3 ? frame : enamel, axle - Vector3.forward * .025f,
                        quarter == 3 ? .53f : .14f, .65f, start, start + 74, 7);
                    if (quarter < 3) ExhibitInlayArc(mosaic, .19f, .58f, start, start + 74, 6);
                }
                moving.Rock(new Vector3(.68f, 0, -.12f), new Vector3(.10f, .095f, .15f), 0);
            }

            private static void RatioDisplay(CampusMeshDraft frame, CampusMeshDraft enamel, CampusMeshDraft moving, CampusMeshDraft mosaic)
            {
                for (int row = 0; row < 2; row++)
                {
                    float y = .20f + row * .37f, z = row == 0 ? .45f : -.38f;
                    frame.Box(new Vector3(0, y * .5f, z), new Vector3(.93f + row * .57f, y, .59f));
                    for (int pot = 0; pot < row + 2; pot++)
                    {
                        float x = (pot - (row + 1) * .5f) * .43f;
                        enamel.Box(new Vector3(x, y + .11f, z), new Vector3(.29f, .22f, .33f));
                        frame.Box(new Vector3(x, y + .23f, z), new Vector3(.33f, .065f, .37f));
                        moving.Rock(new Vector3(x, y + .38f - .92f, z), new Vector3(.13f, .15f, .15f), x);
                        mosaic.Box(new Vector3(x * 1.42f, 0, z * .75f), new Vector3(.34f, .025f, .26f));
                    }
                }
            }

            private static void BalanceDisplay(CampusMeshDraft frame, CampusMeshDraft enamel, CampusMeshDraft moving, CampusMeshDraft mosaic)
            {
                frame.Box(new Vector3(0, .47f, .04f), new Vector3(.22f, .89f, .28f));
                enamel.Box(new Vector3(0, .16f, .04f), new Vector3(.62f, .22f, .47f));
                moving.Box(Vector3.zero, new Vector3(1.93f, .09f, .18f));
                for (int side = -1; side <= 1; side += 2)
                {
                    var axle = Vector3.right * (side * .74f);
                    CrestBeam(moving, axle, axle + new Vector3(-.22f, -.38f, 0), .06f);
                    CrestBeam(moving, axle, axle + new Vector3(.22f, -.38f, 0), .06f);
                    moving.Box(axle + Vector3.down * .39f, new Vector3(.52f, .09f, .42f));
                    moving.Box(axle + Vector3.down * .27f, new Vector3(.23f, .15f, .26f));
                }
                for (int row = -1; row <= 1; row += 2)
                    mosaic.Box(new Vector3(0, 0, row * .19f), new Vector3(1.24f, .026f, .12f));
            }

            private static void TriangleDisplay(CampusMeshDraft frame, CampusMeshDraft enamel, CampusMeshDraft moving, CampusMeshDraft mosaic)
            {
                var lower = new Vector3(-.70f, .13f, 0);
                var right = new Vector3(.76f, .13f, 0);
                var peak = new Vector3(-.70f, 1.44f, 0);
                CrestBeam(frame, lower, right, .14f);
                CrestBeam(frame, lower, peak, .14f);
                CrestBeam(enamel, peak, right, .19f);
                var angle = lower + new Vector3(.26f, .25f, .03f);
                CrestBeam(enamel, lower + new Vector3(0, .25f, .03f), angle, .038f);
                CrestBeam(enamel, lower + new Vector3(.26f, 0, .03f), angle, .038f);
                moving.Rock(new Vector3(-.28f, -.24f, .21f), new Vector3(.14f, .22f, .15f), 0);
                var left = new Vector3(-.62f, .003f, -.37f);
                var baseRight = new Vector3(.64f, .003f, -.37f);
                var north = new Vector3(-.62f, .003f, .44f);
                mosaic.Triangle(left, north, baseRight);
            }

            private static void GraphDisplay(CampusMeshDraft frame, CampusMeshDraft enamel, CampusMeshDraft moving, CampusMeshDraft mosaic)
            {
                frame.Box(new Vector3(0, .14f, -.1f), new Vector3(2.02f, .21f, .69f));
                int[] heights = { 2, 4, 3, 6, 5 };
                for (int column = 0; column < heights.Length; column++)
                {
                    float x = (column - 2) * .36f, height = heights[column] * .18f;
                    enamel.Box(new Vector3(x, .24f + height * .5f, -.12f), new Vector3(.28f, height, .44f));
                    moving.Box(new Vector3(x, .24f + height - .89f, -.12f), new Vector3(.31f, .07f, .48f));
                    float depth = heights[column] * .14f;
                    mosaic.Box(new Vector3(x, 0, -.44f + depth * .5f), new Vector3(.22f, .024f, depth));
                }
            }

            private static void ScaleDisplay(CampusMeshDraft frame, CampusMeshDraft enamel, CampusMeshDraft moving, CampusMeshDraft mosaic)
            {
                frame.Box(new Vector3(0, .28f, 0), new Vector3(1.87f, .42f, 1.11f));
                enamel.Box(new Vector3(0, .54f, 0), new Vector3(1.74f, .09f, 1.01f));
                for (int home = 0; home < 5; home++)
                {
                    float x = (home - 2) * .29f, z = home % 2 == 0 ? -.28f : .26f;
                    frame.Box(new Vector3(x, .68f, z), new Vector3(.20f, .19f, .18f));
                    frame.Rock(new Vector3(x, .79f, z), new Vector3(.14f, .15f, .14f), Mathf.PI * .25f);
                }
                frame.Box(new Vector3(0, .612f, 0), new Vector3(1.63f, .04f, .11f));
                moving.Rock(Vector3.zero, new Vector3(.22f, .22f, .18f), Mathf.PI * .25f);
                var front = Vector3.forward * .58f;
                var rear = Vector3.back * .48f;
                mosaic.Triangle(Vector3.left * .25f, front, Vector3.right * .25f);
                mosaic.Triangle(Vector3.right * .25f, rear, Vector3.left * .25f);
            }

            private static void ExhibitInlayArc(CampusMeshDraft draft, float inner, float outer, float from, float to, int segments)
            {
                for (int segment = 0; segment < segments; segment++)
                {
                    float a = Mathf.Lerp(from, to, segment / (float)segments) * Mathf.Deg2Rad;
                    float b = Mathf.Lerp(from, to, (segment + 1) / (float)segments) * Mathf.Deg2Rad;
                    var start = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                    var end = new Vector3(Mathf.Sin(b), 0, Mathf.Cos(b));
                    draft.Quad(start * inner, start * outer, end * outer, end * inner);
                }
            }
        }
    }
}
