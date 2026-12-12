using UnityEngine;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        private sealed partial class Builder
        {
            private static Mesh arrivalChartBases, arrivalChartBrass, arrivalChartEnamel, arrivalChartJewels;

            private void StellarArrival()
            {
                if (headless) return;
                if (!arrivalChartBases) BuildStellarApproach();

                // Inlaid into the northern radial path. Its central direction markers and both sides of the route stay open.
                Transform charts = MathGroup("Commons / Orchard star charts", root, Vector3.zero);
                AddIslandMotifMesh(charts, "Chamfered blue slate chart plates", arrivalChartBases,
                    LumenMaterials.GetSurface("stone", new Color(.183f, .282f, .335f), 1f, 0, .48f), Vector3.zero);
                AddIslandMotifMesh(charts, "Brass orbital engravings", arrivalChartBrass,
                    LumenMaterials.Get("orchard-astrometry-brass", new Color(.86f, .663f, .359f), .32f, .51f), Vector3.zero);
                AddIslandMotifMesh(charts, "Lapis star fields", arrivalChartEnamel,
                    LumenMaterials.Get("orchard-astrometry-enamel", new Color(.116f, .397f, .453f), .12f, .56f), Vector3.zero);
                AddIslandMotifMesh(charts, "Mint star cabochons", arrivalChartJewels,
                    LumenMaterials.Get("orchard-astrometry-glass", new Color(.48f, .87f, .77f), .08f, .62f, .14f), Vector3.zero);
            }

            private static void BuildStellarApproach()
            {
                var slate = new CampusMeshDraft();
                var gold = new CampusMeshDraft();
                var enamel = new CampusMeshDraft();
                var jewels = new CampusMeshDraft();
                for (int side = -1; side <= 1; side += 2)
                {
                    const float chartX = 1.24f;
                    for (int bay = 0; bay < 3; bay++)
                    {
                        Vector3 center = new Vector3(side * chartX, .048f, 12.76f + bay * 1.69f);
                        float length = bay == 1 ? .63f : .53f;
                        ArrivalChartBorder(slate, center, .47f, length, 0);
                        ArrivalChartBorder(gold, center + Vector3.up * .003f, .425f, length - .045f, .010f);
                        Vector3 field = center + new Vector3(0, .004f, .03f);
                        ArrivalChartRing(enamel, field, 0, .316f, 1.12f);
                        ArrivalChartRing(gold, field + Vector3.up * .002f, .279f, .288f, 1.12f);

                        // The long lines and uneven triangle make each plate read as an engraved sky measurement.
                        var a = field + new Vector3(-.151f, .005f, -.07f);
                        var b = field + new Vector3(.127f, .005f, .115f + bay * .021f);
                        var c = field + new Vector3(.108f - bay * .022f, .005f, -.137f);
                        var d = field + new Vector3(.033f, .005f, .235f);
                        ArrivalChartLine(gold, a, b, .009f);
                        ArrivalChartLine(gold, b, c, .009f);
                        ArrivalChartLine(gold, c, a, .009f);
                        ArrivalChartLine(gold, b, d, .009f);
                        ArrivalChartGem(jewels, a, .029f, .040f);
                        ArrivalChartGem(jewels, b, .046f, .061f);
                        ArrivalChartGem(jewels, c, .027f, .035f);
                        ArrivalChartGem(jewels, d, .024f, .033f);

                        for (int slot = 0; slot < 7; slot++)
                        {
                            float angle = slot * Mathf.PI * 2f / 7f + .26f;
                            Vector3 ray = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle) * 1.12f);
                            Vector3 lift = Vector3.up * .003f;
                            ArrivalChartLine(gold, field + ray * .333f + lift, field + ray * .365f + lift, .014f);
                        }

                        Vector3 arm = Vector3.right * side;
                        Vector3 basePoint = center + Vector3.up * .011f + arm * .48f;
                        ArrivalChartLine(gold, basePoint, basePoint + arm * .26f, .018f);
                        ArrivalChartGem(jewels, basePoint + arm * .28f, .05f, .074f);
                    }
                }

                arrivalChartBases = slate.ToMesh("orchard chart slate");
                arrivalChartBrass = gold.ToMesh("orchard chart engraved lines");
                arrivalChartEnamel = enamel.ToMesh("orchard chart enamel");
                arrivalChartJewels = jewels.ToMesh("orchard chart cabochons");
            }

            private static void ArrivalChartBorder(CampusMeshDraft mesh, Vector3 center, float width,
                float length, float inset)
            {
                const float bevel = .18f;
                Vector3[] corners =
                {
                    new Vector3(-width + bevel, 0, -length), new Vector3(width - bevel, 0, -length),
                    new Vector3(width, 0, -length + bevel), new Vector3(width, 0, length - bevel),
                    new Vector3(width - bevel, 0, length), new Vector3(-width + bevel, 0, length),
                    new Vector3(-width, 0, length - bevel), new Vector3(-width, 0, -length + bevel)
                };
                var interior = new Vector3(1 - inset / width, 0, 1 - inset / length);

                for (int edge = 0; edge < 8; edge++)
                {
                    int next = (edge + 1) % 8;
                    if (inset > 0)
                        mesh.Quad(center + corners[next], center + corners[edge],
                            center + Vector3.Scale(corners[edge], interior), center + Vector3.Scale(corners[next], interior));
                    else mesh.Triangle(center, center + corners[next], center + corners[edge]);
                }
            }

            private static void ArrivalChartRing(CampusMeshDraft mesh, Vector3 center, float inner, float outer,
                float depth)
            {
                const int segments = 24;
                for (int segment = 0; segment < segments; segment++)
                {
                    float start = segment * Mathf.PI * 2 / segments;
                    float end = (segment + 1) * Mathf.PI * 2 / segments;
                    var from = new Vector3(Mathf.Cos(start), 0, Mathf.Sin(start) * depth);
                    var to = new Vector3(Mathf.Cos(end), 0, Mathf.Sin(end) * depth);
                    if (inner == 0)
                        mesh.Triangle(center, center + to * outer, center + from * outer);
                    else
                        mesh.Quad(center + to * inner, center + to * outer, center + from * outer, center + from * inner);
                }
            }

            private static void ArrivalChartLine(CampusMeshDraft mesh, Vector3 a, Vector3 b, float width)
            {
                Vector3 across = Vector3.Cross(Vector3.up, (b - a).normalized) * (width * .5f);
                mesh.Quad(a - across, b - across, b + across, a + across);
            }

            private static void ArrivalChartGem(CampusMeshDraft mesh, Vector3 center, float width, float depth)
            {
                Vector3 right = Vector3.right * width;
                Vector3 along = Vector3.forward * depth;
                Vector3 face = center + Vector3.up * .008f;
                mesh.Triangle(face, center + along, center + right);
                mesh.Triangle(face, center + right, center - along);
                mesh.Triangle(face, center - along, center - right);
                mesh.Triangle(face, center - right, center + along);
            }
        }
    }
}
