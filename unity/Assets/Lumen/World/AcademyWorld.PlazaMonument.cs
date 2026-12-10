using UnityEngine;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        private sealed partial class Builder
        {
            private static readonly Vector3 AstrolabeCentre = new Vector3(0, 2.17f, 0);
            private static Mesh basinStone, basinEnamel, astrolabeBronze, astrolabeGilt;
            private static Mesh astrolabeOrbit, astrolabeLuminousGlass, astrolabeGlassFaces;

            private void DressPlazaMonument(Vector3 position)
            {
                if (!basinStone) BuildPlazaMonumentMeshes();

                Transform fountain = MathGroup("Commons / Astrolabe Fountain", root, position);
                var stone = LumenMaterials.GetSurface("stone", new Color(.86f, .78f, .62f), 2f, .015f, .38f);
                var enamel = LumenMaterials.Get("plaza-astrolabe-enamel", new Color(.10f, .38f, .39f), .21f, .55f);
                var bronze = LumenMaterials.Get("plaza-astrolabe-bronze", new Color(.35f, .26f, .16f), .53f, .48f);
                var gilt = LumenMaterials.Get("plaza-astrolabe-gilt", new Color(.95f, .72f, .37f), .36f, .49f, .055f);
                var glass = LumenMaterials.Get("plaza-astrolabe-glass", new Color(.24f, .86f, .83f), .09f, .64f, .23f);
                var facet = LumenMaterials.Get("plaza-astrolabe-glass-shadow", new Color(.085f, .57f, .62f), .12f, .69f, .10f);

                AddIslandMotifMesh(fountain, "Carved limestone coping", basinStone, stone, Vector3.zero);
                AddIslandMotifMesh(fountain, "Jade glaze and instrument casing", basinEnamel, enamel, Vector3.zero);
                AddIslandMotifMesh(fountain, "Astrolabe frame and support", astrolabeBronze, bronze, Vector3.zero);
                AddIslandMotifMesh(fountain, "Gilded scale and cardinal points", astrolabeGilt, gilt, Vector3.zero);

                Transform orbit = MathGroup("Inner celestial orbit", fountain, AstrolabeCentre);
                orbit.localRotation = Quaternion.Euler(14, -42, 13);
                AddIslandMotifMesh(orbit, "Sweeping orrery dial", astrolabeOrbit, gilt, Vector3.zero);

                Transform crystal = MathGroup("Hanging lumen prism", fountain, AstrolabeCentre);
                AddIslandMotifMesh(crystal, "Lit faces of the faceted prism", astrolabeLuminousGlass, glass, Vector3.zero);
                AddIslandMotifMesh(crystal, "Dark faces of the faceted prism", astrolabeGlassFaces, facet, Vector3.zero);

                var motion = fountain.gameObject.AddComponent<MathExhibitMotion>();
                motion.Add(orbit, Vector3.up, 29f, 0, .48f);
                motion.Add(crystal, Vector3.up, 0, .089f, 1.18f, .9f, 24f);
            }

            private static void BuildPlazaMonumentMeshes()
            {
                var stone = new CampusMeshDraft();
                var enamel = new CampusMeshDraft();
                var bronze = new CampusMeshDraft();
                var gilt = new CampusMeshDraft();
                var innerOrbit = new CampusMeshDraft();
                var glass = new CampusMeshDraft();
                var shadedGlass = new CampusMeshDraft();

                // The coping sits inside the existing physical basin, with room for the animated water.
                PlazaBasinBand(stone, 2.29f, 2.57f, -.10f, .176f, 36);
                PlazaBasinBand(enamel, 2.40f, 2.59f, -.082f, -.040f, 36);
                PlazaBasinBand(enamel, .37f, .50f, .091f, .54f, 18);
                PlazaBasinBand(gilt, 2.28f, 2.335f, .147f, .190f, 36);
                PlazaBasinBand(gilt, 2.535f, 2.585f, .135f, .191f, 36);
                PlazaBasinBand(gilt, .43f, .53f, .25f, .295f, 18);
                PlazaBasinBand(enamel, .89f, 1.035f, .99f, 1.175f, 24);
                PlazaBasinBand(gilt, .895f, .975f, 1.148f, 1.198f, 24);

                for (int i = 0; i < 24; i++)
                {
                    float angle = i * Mathf.PI / 12f;
                    Vector3 radial = MeridianBearing(angle);
                    Vector3 tangent = Vector3.Cross(Vector3.up, radial);
                    Vector3 inlay = radial * 2.44f + Vector3.up * .183f;
                    enamel.Quad(inlay - radial * .079f, inlay - tangent * .055f,
                        inlay + radial * .079f, inlay + tangent * .055f);
                }

                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 heel = new Vector3(side * .34f, 1.06f, 0);
                    Vector3 elbow = new Vector3(side * .86f, 1.40f, 0);
                    Vector3 socket = new Vector3(side * 1.32f, 1.61f, 0);
                    PlazaBrace(bronze, heel, elbow, .18f, .19f);
                    PlazaBrace(bronze, elbow, socket, .14f, .17f);
                    PlazaBrace(gilt, heel + Vector3.forward * .189f, elbow + Vector3.forward * .189f, .046f, .020f);
                    PlazaBrace(gilt, elbow + Vector3.forward * .169f, socket + Vector3.forward * .169f, .036f, .020f);
                    gilt.Rock(socket, new Vector3(.30f, .24f, .39f), 0);
                }

                // The main oval is open and stays readable from both sides of the court.
                PlazaDialRing(bronze, AstrolabeCentre, 1.69f, 1.47f, .17f, .074f, 36);
                PlazaDialRing(gilt, AstrolabeCentre, 1.74f, 1.51f, .046f, .088f, 36);
                PlazaDialRing(enamel, AstrolabeCentre, 1.65f, 1.424f, .081f, .092f, 36);
                PlazaDialRing(gilt, AstrolabeCentre, 1.55f, 1.34f, .043f, .091f, 36);

                for (int tick = 0; tick < 24; tick++)
                {
                    float angle = tick * Mathf.PI / 12f;
                    Vector3 bearing = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
                    Vector3 centre = AstrolabeCentre + new Vector3(bearing.x * 1.594f, bearing.y * 1.373f, 0);
                    if (tick % 6 == 0)
                    {
                        PlazaDialMark(gilt, centre, bearing, .102f, .30f, .046f);
                    }
                    else
                    {
                        float length = tick % 3 == 0 ? .13f : .070f;
                        PlazaDialMark(gilt, centre - bearing * length * .50f, bearing,
                            .028f, length, .013f);
                    }
                }

                PlazaDialRing(innerOrbit, Vector3.zero, 1.37f, 1.23f, .057f, .035f, 32);
                innerOrbit.Rock(new Vector3(-1.37f, 0, 0), new Vector3(.14f, .14f, .14f), .4f);
                innerOrbit.Rock(new Vector3(1.37f, 0, 0), new Vector3(.14f, .14f, .14f), .4f);
                for (int side = -1; side <= 1; side += 2)
                    PlazaDialMark(innerOrbit, Vector3.up * (side * 1.19f), Vector3.up * side, .084f, .105f, .03f);

                var crown = new Vector3(0, 3.81f, 0);
                PlazaDialMark(gilt, crown, Vector3.up, .139f, .20f, .068f);
                PlazaDialMark(enamel, crown, Vector3.up, .074f, .13f, .071f);

                for (int i = 0; i < 6; i++)
                {
                    float a = (i + .1f) * Mathf.PI / 3f;
                    float b = (i + 1.1f) * Mathf.PI / 3f;
                    Vector3 left = new Vector3(Mathf.Cos(a) * .52f, .086f, Mathf.Sin(a) * .52f);
                    Vector3 right = new Vector3(Mathf.Cos(b) * .52f, .086f, Mathf.Sin(b) * .52f);
                    Vector3 lowerLeft = left * .72f - Vector3.up * .27f;
                    Vector3 lowerRight = right * .72f - Vector3.up * .27f;
                    var lit = i % 3 == 2 ? shadedGlass : glass;
                    var dim = i % 3 == 2 ? glass : shadedGlass;
                    lit.Triangle(Vector3.up * .74f, right, left);
                    lit.Quad(left, right, lowerRight, lowerLeft);
                    dim.Triangle(Vector3.down * .78f, lowerLeft, lowerRight);
                }

                basinStone = stone.ToMesh("astrolabe limestone coping");
                basinEnamel = enamel.ToMesh("astrolabe jade glaze");
                astrolabeBronze = bronze.ToMesh("astrolabe bronze supports and frame");
                astrolabeGilt = gilt.ToMesh("astrolabe gilded scales and inlay");
                astrolabeOrbit = innerOrbit.ToMesh("astrolabe moving dial");
                astrolabeLuminousGlass = glass.ToMesh("astrolabe glass facets");
                astrolabeGlassFaces = shadedGlass.ToMesh("astrolabe shaded glass facets");
            }

            private static void PlazaBasinBand(CampusMeshDraft draft, float inner, float outer,
                float baseHeight, float topHeight, int segments)
            {
                Vector3 top = Vector3.up * topHeight;
                Vector3 bottom = Vector3.up * baseHeight;
                for (int i = 0; i < segments; i++)
                {
                    Vector3 a = MeridianBearing(i * 2f * Mathf.PI / segments);
                    Vector3 b = MeridianBearing((i + 1) * 2f * Mathf.PI / segments);
                    draft.Quad(a * inner + top, a * outer + top, b * outer + top, b * inner + top);
                    draft.Quad(a * outer + top, a * outer + bottom, b * outer + bottom, b * outer + top);
                    draft.Quad(a * inner + top, b * inner + top, b * inner + bottom, a * inner + bottom);
                }
            }

            private static void PlazaDialRing(CampusMeshDraft draft, Vector3 centre, float width, float height,
                float faceWidth, float depth, int segments)
            {
                Vector3 front = centre + Vector3.forward * depth;
                Vector3 back = centre - Vector3.forward * depth;
                for (int i = 0; i < segments; i++)
                {
                    float a = i * 2f * Mathf.PI / segments;
                    float b = (i + 1) * 2f * Mathf.PI / segments;
                    Vector3 outerA = new Vector3(width * Mathf.Cos(a), height * Mathf.Sin(a), 0);
                    Vector3 outerB = new Vector3(width * Mathf.Cos(b), height * Mathf.Sin(b), 0);
                    Vector3 innerA = new Vector3((width - faceWidth) * Mathf.Cos(a), (height - faceWidth) * Mathf.Sin(a), 0);
                    Vector3 innerB = new Vector3((width - faceWidth) * Mathf.Cos(b), (height - faceWidth) * Mathf.Sin(b), 0);
                    draft.Quad(front + innerA, front + outerA, front + outerB, front + innerB);
                    draft.Quad(back + innerA, back + innerB, back + outerB, back + outerA);
                    draft.Quad(back + outerA, back + outerB, front + outerB, front + outerA);
                    draft.Quad(back + innerA, front + innerA, front + innerB, back + innerB);
                }
            }

            private static void PlazaBrace(CampusMeshDraft draft, Vector3 foot, Vector3 top, float halfWidth, float depth)
            {
                Vector3 side = Vector3.Cross(top - foot, Vector3.forward).normalized * halfWidth;
                Vector3 front = Vector3.forward * depth;
                draft.Quad(foot - side + front, foot + side + front, top + side + front, top - side + front);
                draft.Quad(foot + side - front, foot - side - front, top - side - front, top + side - front);
                draft.Quad(foot - side - front, foot - side + front, top - side + front, top - side - front);
                draft.Quad(foot + side + front, foot + side - front, top + side - front, top + side + front);
            }

            private static void PlazaDialMark(CampusMeshDraft draft, Vector3 centre, Vector3 bearing,
                float halfWidth, float length, float depth)
            {
                Vector3 side = Vector3.Cross(bearing, Vector3.forward) * halfWidth;
                Vector3 front = Vector3.forward * depth;
                Vector3 point = bearing * length;
                for (int face = -1; face <= 1; face += 2)
                {
                    Vector3 origin = centre + front * face;
                    draft.Quad(origin - point, origin + side * face,
                        origin + point, origin - side * face);
                }
            }
        }
    }
}
