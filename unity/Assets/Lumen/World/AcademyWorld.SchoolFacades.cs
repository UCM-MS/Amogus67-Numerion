using UnityEngine;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        private sealed partial class Builder
        {
            private static readonly Mesh[,] SchoolFronts = new Mesh[SchoolSubjectSlugs.Length, 4];
            private static readonly string[] SchoolFrontMotifs =
            {
                "Rose of proportions", "Alchemical glassware", "Resonance and interference",
                "Glasshouse branches", "Cartographer's skyline", "Archive codex"
            };

            private void SchoolFacade(Transform frontage, int district, Color accent)
            {
                // The two end pavilions use the ends of the existing roof. The four side
                // pavilions use the eaves that are visible from the central court.
                Vector3 site = SectionPositions[district];
                bool onEnd = Mathf.Abs(site.x) < .01f;
                Vector3 towardCourt = onEnd
                    ? Vector3.back * Mathf.Sign(site.z)
                    : Vector3.left * Mathf.Sign(site.x);
                float halfSpan = onEnd ? 5.16f : 4.02f;
                Vector3 roofCenter = new Vector3(0, 0, -1.4f);
                Vector3 position = roofCenter + towardCourt * (onEnd ? 4.3f : 5.5f);
                // The existing front facing +Z already has a cornice and a subject plaque.
                // Raise the conservatory over them and leave the original sign readable.
                if (towardCourt.z > 0) position.y = 1.26f;
                Transform facade = MathGroup("Court-facing gallery / " + SchoolFrontMotifs[district], frontage, position);
                facade.localRotation = Quaternion.LookRotation(towardCourt);

                if (!SchoolFronts[district, 0]) BuildSchoolFacade(district, halfSpan);
                Material limestone = LumenMaterials.Get("school-facade-limestone", new Color(.84f, .74f, .59f), .04f, .39f);
                Material copper = LumenMaterials.Get("school-facade-copper", new Color(.91f, .66f, .32f), .26f, .64f);
                Color glazed = Color.Lerp(accent, Color.white, .13f);
                Material ceramic = LumenMaterials.Get("school-facade-glaze-" + SchoolSubjectSlugs[district], glazed, .10f, .69f, .12f);
                Color dark = Color.Lerp(new Color(.063f, .13f, .15f), accent, .27f);
                Material timber = LumenMaterials.Get("school-facade-shadow-" + SchoolSubjectSlugs[district], dark, .07f, .37f);

                AddIslandMotifMesh(facade, "Dressed limestone and shadow mouldings", SchoolFronts[district, 0], limestone, Vector3.zero);
                AddIslandMotifMesh(facade, "Recessed gallery and crest", SchoolFronts[district, 1], timber, Vector3.zero);
                AddIslandMotifMesh(facade, "Colored ceramics / " + SchoolFrontMotifs[district], SchoolFronts[district, 2], ceramic, Vector3.zero);
                AddIslandMotifMesh(facade, "Copper ribs, seams and engraving", SchoolFronts[district, 3], copper, Vector3.zero);
            }

            private static void BuildSchoolFacade(int district, float halfSpan)
            {
                var stone = new CampusMeshDraft();
                var timber = new CampusMeshDraft();
                var glaze = new CampusMeshDraft();
                var copper = new CampusMeshDraft();
                if (district != 3) BuildSchoolGallery(halfSpan, district, stone, timber, glaze, copper);

                if (district == 0)
                {
                    FacadeArch(timber, 2.03f, 5.22f, 6.03f, 1.20f, .34f);
                    FacadeCrown(stone, 2.03f, 6.03f, 1.20f, .367f, .19f);
                    FacadeRose(glaze, copper);
                }
                else if (district == 1)
                {
                    FacadeBlock(timber, 0, 6.00f, .22f, 4.26f, 1.69f, .35f);
                    FacadeBlock(stone, 0, 6.88f, .22f, 4.54f, .19f, .53f);
                    FacadeGlassware(glaze, copper);
                }
                else if (district == 2)
                {
                    FacadeArch(timber, 1.88f, 5.24f, 5.96f, 1.18f, .34f);
                    FacadeCrown(stone, 1.88f, 5.96f, 1.18f, .367f, .19f);
                    FacadeResonance(glaze, copper);
                }
                else if (district == 3)
                {
                    // A shallow cap sits on the existing greenhouse cornice, above the subject plate.
                    FacadeBlock(stone, 0, 5.15f, .065f, 4.07f, .27f, .54f);
                    FacadeArch(timber, 1.92f, 5.22f, 5.92f, .64f, .34f);
                    FacadeCrown(stone, 2.04f, 5.92f, .76f, .355f, .22f);
                    FacadeCrown(copper, 1.92f, 5.92f, .64f, .365f, .10f);
                    for (int side = -1; side <= 1; side += 2)
                        FacadeBlock(stone, side * 1.94f, 5.58f, .12f, .24f, .76f, .49f);
                    FacadeTree(glaze, copper);
                }
                else if (district == 4)
                {
                    FacadeCrown(stone, 2.03f, 5.98f, .78f, .369f, .20f);
                    FacadeArch(timber, 2.02f, 5.27f, 5.98f, .77f, .34f);
                    FacadeRidges(glaze, copper);
                }
                else if (district == 5)
                {
                    FacadeArch(timber, 2.10f, 5.24f, 6.08f, .94f, .34f);
                    FacadeCrown(stone, 2.10f, 6.08f, .94f, .367f, .19f);
                    FacadeBlock(copper, 0, 7.01f, .41f, .31f, .27f, .21f);
                    FacadeCodex(glaze, copper);
                }

                SchoolFronts[district, 0] = stone.ToMesh(SchoolFrontMotifs[district] + " / masonry");
                SchoolFronts[district, 1] = timber.ToMesh(SchoolFrontMotifs[district] + " / framing");
                SchoolFronts[district, 2] = glaze.ToMesh(SchoolFrontMotifs[district] + " / ceramic");
                SchoolFronts[district, 3] = copper.ToMesh(SchoolFrontMotifs[district] + " / copperwork");
            }

            private static void BuildSchoolGallery(float halfSpan, int district, CampusMeshDraft stone, CampusMeshDraft timber,
                CampusMeshDraft glaze, CampusMeshDraft copper)
            {
                float width = halfSpan * 2;
                FacadeBlock(stone, 0, 5.12f, .03f, width, .20f, .46f);
                FacadeBlock(stone, 0, 6.08f, .03f, width, .20f, .48f);
                FacadeBlock(timber, 0, 5.60f, .07f, width - .16f, .82f, .32f);
                FacadeBlock(copper, 0, 5.21f, .29f, width - .38f, .065f, .09f);
                FacadeBlock(copper, 0, 6.00f, .30f, width - .38f, .060f, .09f);

                // The bay mesh begins above head height and sits on the existing eaves.
                for (int side = -1; side <= 1; side += 2)
                {
                    float edge = side * (halfSpan - .27f);
                    FacadeBlock(stone, edge, 5.60f, .14f, .31f, 1.27f, .49f);
                    FacadeBlock(stone, edge, 5.03f, .22f, .53f, .14f, .43f);
                    FacadeBlock(stone, edge, 6.16f, .22f, .54f, .15f, .43f);
                    for (int bay = 0; bay < 2; bay++)
                    {
                        float x = side * (2.48f + .71f * bay);
                        FacadeBlock(glaze, x, 5.60f, .255f, .55f, .62f, .059f);
                        FacadeStroke(copper, x - .24f, 5.36f, x + .24f, 5.84f, .043f, .298f);
                        if ((district & 1) == 0)
                            FacadeStroke(copper, x - .24f, 5.84f, x + .24f, 5.36f, .043f, .299f);
                        FacadeBlock(stone, x, 5.25f, .255f, .64f, .075f, .18f);
                    }
                }
            }

            private static void FacadeRose(CampusMeshDraft glaze, CampusMeshDraft copper)
            {
                Vector3 center = new Vector3(0, 6.14f, .43f);
                for (int sector = 0; sector < 8; sector++)
                {
                    float angle = sector * 45f;
                    CrestArc(glaze, center, .17f, .77f, angle + 3, angle + 42, 4);
                    CrestArc(copper, center + Vector3.forward * .015f, .76f, .86f, angle, angle + 45, 5);
                }
                FacadeDiamond(copper, 0, 6.14f, .21f, .21f, .47f);
                FacadeDiamond(glaze, -1.28f, 5.84f, .27f, .37f, .41f);
                FacadeDiamond(glaze, 1.28f, 5.84f, .27f, .37f, .41f);
            }

            private static void FacadeGlassware(CampusMeshDraft glaze, CampusMeshDraft copper)
            {
                for (int vessel = -1; vessel <= 1; vessel++)
                {
                    float center = vessel * 1.10f;
                    float rim = vessel == 0 ? 6.66f : 6.45f;
                    float baseWidth = vessel == 0 ? .38f : .31f;
                    FacadePolygon(glaze, center, 5.91f, .42f, new[]
                    {
                        new Vector2(-baseWidth, -.45f), new Vector2(baseWidth, -.45f),
                        new Vector2(baseWidth, -.19f), new Vector2(.13f, .25f),
                        new Vector2(-.13f, .25f), new Vector2(-baseWidth, -.19f)
                    });
                    FacadeBlock(glaze, center, (rim + 6.14f) * .5f, .40f, .24f, rim - 6.14f, .09f);
                    FacadeBlock(copper, center, rim, .45f, .37f, .105f, .16f);
                    FacadeStroke(copper, center - baseWidth + .05f, 5.81f, center + baseWidth - .05f, 5.81f, .057f, .45f);
                }
            }

            private static void FacadeResonance(CampusMeshDraft glaze, CampusMeshDraft copper)
            {
                Vector3 origin = new Vector3(0, 6.05f, .43f);
                for (int ring = 0; ring < 3; ring++)
                {
                    float outer = .36f + .25f * ring;
                    CrestArc(glaze, origin, outer - .12f, outer, 22, 157, 11);
                    CrestArc(glaze, origin, outer - .12f, outer, 202, 337, 11);
                }
                FacadeStroke(copper, -1.57f, 5.63f, 1.57f, 6.47f, .06f, .46f);
                FacadeDiamond(copper, -1.44f, 5.665f, .21f, .21f, .46f);
                FacadeDiamond(copper, 1.44f, 6.435f, .21f, .21f, .46f);
                FacadeDiamond(copper, 0, 6.05f, .26f, .33f, .47f);
            }

            private static void FacadeTree(CampusMeshDraft glaze, CampusMeshDraft copper)
            {
                FacadeStroke(copper, 0, 5.35f, 0, 6.34f, .074f, .45f);
                for (int side = -1; side <= 1; side += 2)
                {
                    FacadeStroke(copper, 0, 5.48f, side * 1.34f, 6.08f, .063f, .45f);
                    FacadeStroke(copper, 0, 5.80f, side * .91f, 6.32f, .056f, .45f);
                    FacadeDiamond(glaze, side * 1.11f, 5.99f, .44f, .19f, .44f);
                    FacadeDiamond(glaze, side * .68f, 6.20f, .34f, .18f, .44f);
                }
                FacadeDiamond(glaze, 0, 6.32f, .17f, .23f, .44f);
            }

            private static void FacadeRidges(CampusMeshDraft glaze, CampusMeshDraft copper)
            {
                var skyline = new[]
                {
                    new Vector3(-1.67f, 5.63f, .42f), new Vector3(-.78f, 6.37f, .42f),
                    new Vector3(-.06f, 5.74f, .42f), new Vector3(.79f, 6.08f, .42f),
                    new Vector3(1.67f, 5.59f, .42f)
                };
                for (int ridge = 1; ridge < skyline.Length; ridge++)
                {
                    Vector3 left = skyline[ridge - 1];
                    Vector3 right = skyline[ridge];
                    glaze.Quad(new Vector3(left.x, 5.42f, left.z), new Vector3(right.x, 5.42f, right.z), right, left);
                }
                FacadeStroke(copper, -.79f, 6.36f, -.23f, 5.86f, .050f, .45f);
                FacadeStroke(copper, .79f, 6.07f, 1.41f, 5.72f, .050f, .45f);
                FacadeDiamond(copper, .59f, 6.43f, .15f, .20f, .45f);
            }

            private static void FacadeCodex(CampusMeshDraft glaze, CampusMeshDraft copper)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 fold = new Vector3(side * .04f, 5.50f, .44f);
                    Vector3 bottom = new Vector3(side * 1.49f, 5.66f, .42f);
                    Vector3 top = new Vector3(side * 1.49f, 6.58f, .42f);
                    Vector3 spine = new Vector3(side * .04f, 6.43f, .44f);
                    if (side > 0) glaze.Quad(fold, bottom, top, spine);
                    else glaze.Quad(bottom, fold, spine, top);
                    for (int line = 0; line < 3; line++)
                    {
                        float y = 5.80f + .18f * line;
                        FacadeStroke(copper, side * .36f, y, side * 1.20f, y + .095f, .048f, .475f);
                    }
                }
                FacadeDiamond(copper, 0, 6.74f, .12f, .19f, .46f);
            }

            private static void FacadeArch(CampusMeshDraft draft, float radius, float bottom, float spring, float height,
                float depth)
            {
                Vector3 rear = Vector3.back * .275f;
                Vector3 hub = new Vector3(0, spring, depth);
                Vector3 lowerLeft = new Vector3(-radius, bottom, depth);
                Vector3 lowerRight = new Vector3(radius, bottom, depth);
                Vector3 upperRight = new Vector3(radius, spring, depth);
                Vector3 upperLeft = new Vector3(-radius, spring, depth);
                draft.Quad(lowerLeft, lowerRight, upperRight, upperLeft);
                draft.Quad(lowerRight + rear, lowerLeft + rear, upperLeft + rear, upperRight + rear);
                draft.Quad(lowerRight, lowerRight + rear, upperRight + rear, upperRight);
                draft.Quad(lowerLeft + rear, lowerLeft, upperLeft, upperLeft + rear);
                draft.Quad(lowerLeft + rear, lowerRight + rear, lowerRight, lowerLeft);
                for (int segment = 0; segment < 16; segment++)
                {
                    float first = segment * Mathf.PI / 16;
                    float second = (segment + 1) * Mathf.PI / 16;
                    Vector3 a = hub + new Vector3(Mathf.Cos(first) * radius, Mathf.Sin(first) * height, 0);
                    Vector3 b = hub + new Vector3(Mathf.Cos(second) * radius, Mathf.Sin(second) * height, 0);
                    draft.Triangle(hub, a, b);
                    draft.Triangle(hub + rear, b + rear, a + rear);
                    draft.Quad(b, a, a + rear, b + rear);
                }
            }

            private static void FacadeCrown(CampusMeshDraft draft, float radius, float spring, float height, float z, float width)
            {
                for (int edge = 0; edge < 16; edge++)
                {
                    float a = edge * Mathf.PI / 16;
                    float b = (edge + 1) * Mathf.PI / 16;
                    var first = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    var second = new Vector2(Mathf.Cos(b), Mathf.Sin(b));
                    Vector3 innerA = new Vector3(first.x * (radius - width), spring + first.y * (height - width), z);
                    Vector3 innerB = new Vector3(second.x * (radius - width), spring + second.y * (height - width), z);
                    Vector3 outerA = new Vector3(first.x * radius, spring + first.y * height, z);
                    Vector3 outerB = new Vector3(second.x * radius, spring + second.y * height, z);
                    draft.Quad(innerA, outerA, outerB, innerB);
                    draft.Quad(outerB, outerA, outerA - Vector3.forward * .31f, outerB - Vector3.forward * .31f);
                }
            }

            private static void FacadeBlock(CampusMeshDraft draft, float x, float y, float z, float width, float height,
                float depth)
            {
                draft.Box(new Vector3(x, y, z), new Vector3(width, height, depth));
                float underside = y - height * .5f;
                float left = x - width * .5f;
                float right = x + width * .5f;
                float back = z - depth * .5f;
                float front = z + depth * .5f;
                draft.Quad(new Vector3(left, underside, back), new Vector3(right, underside, back),
                    new Vector3(right, underside, front), new Vector3(left, underside, front));
            }

            private static void FacadeStroke(CampusMeshDraft draft, float x1, float y1, float x2, float y2, float width,
                float z)
            {
                var first = new Vector3(x1, y1, z);
                var second = new Vector3(x2, y2, z);
                Vector3 delta = second - first;
                Vector3 edge = new Vector3(-delta.y, delta.x, 0).normalized * (width * .5f);
                draft.Quad(first - edge, second - edge, second + edge, first + edge);
            }

            private static void FacadeDiamond(CampusMeshDraft draft, float x, float y, float halfWidth, float halfHeight,
                float z)
            {
                draft.Quad(new Vector3(x, y - halfHeight, z), new Vector3(x + halfWidth, y, z),
                    new Vector3(x, y + halfHeight, z), new Vector3(x - halfWidth, y, z));
            }

            private static void FacadePolygon(CampusMeshDraft draft, float x, float y, float z, Vector2[] points)
            {
                Vector3 origin = new Vector3(x + points[0].x, y + points[0].y, z);
                for (int i = 1; i < points.Length - 1; i++)
                    draft.Triangle(origin, new Vector3(x + points[i].x, y + points[i].y, z),
                        new Vector3(x + points[i + 1].x, y + points[i + 1].y, z));
            }
        }
    }
}
