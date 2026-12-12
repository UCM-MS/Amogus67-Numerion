using UnityEngine;
using UnityEngine.Rendering;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        private sealed partial class Builder
        {
            private static Mesh instrumentMasonry, instrumentIron, instrumentBrass;
            private static Mesh instrumentTideGlass, instrumentDawnGlass, instrumentMeridian, instrumentEcliptic;
            private static Mesh instrumentCrystal, instrumentCrystalContrast;
            private static readonly Vector3 InstrumentCenter = new Vector3(0, 13.42f, -.04f);

            private void ObservatoryInstrument(Transform hall)
            {
                if (!instrumentMasonry) BuildObservatoryInstrument();

                Transform gallery = MathGroup("Observatory / Twin optical galleries", hall, Vector3.zero);
                Material limestone = LumenMaterials.Get("Optical gallery / honey limestone", new Color(.81f, .74f, .61f), 0, .34f);
                Material patina = LumenMaterials.Get("Optical gallery / patinated slate", new Color(.095f, .31f, .35f), .17f, .41f);
                Material brassTone = LumenMaterials.Get("Optical gallery / hammered brass", new Color(.90f, .65f, .32f), .32f, .43f);
                Material day = LumenMaterials.Get("Optical gallery / solar glass", new Color(.95f, .73f, .49f), .07f, .59f, .20f);
                Material tide = LumenMaterials.Get("Optical gallery / tidal glass", new Color(.27f, .75f, .73f), .12f, .64f, .23f);
                Material pale = LumenMaterials.Get("Meridian instrument / illuminated inner prism", new Color(.71f, .93f, .79f), .09f, .64f, .30f);

                Transform walls = AddIslandMotifMesh(gallery, "Limestone cantilevers and shadow courses", instrumentMasonry, limestone, Vector3.zero);
                walls.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
                AddIslandMotifMesh(gallery, "Lapis rain aprons and lattice backs", instrumentIron, patina, Vector3.zero);
                AddIslandMotifMesh(gallery, "Glazing cames and orrery supports", instrumentBrass, brassTone, Vector3.zero);
                AddIslandMotifMesh(gallery, "Etched honey-colored panes", instrumentDawnGlass, day, Vector3.zero);
                AddIslandMotifMesh(gallery, "Etched sea-green panes", instrumentTideGlass, tide, Vector3.zero);

                Transform mount = MathGroup("Observatory / Meridian orrery", hall, InstrumentCenter);
                Transform meridian = AddIslandMotifMesh(mount, "Precessing calibrated brass hoop", instrumentMeridian, brassTone, Vector3.zero);
                meridian.localRotation = Quaternion.Euler(7, -22, -13);
                Transform ecliptic = AddIslandMotifMesh(mount, "Revolving blue-green ecliptic", instrumentEcliptic, tide, Vector3.zero);
                ecliptic.localRotation = Quaternion.Euler(32, 42, 18);
                Transform core = MathGroup("Pleochroic prism", mount, Vector3.zero);
                AddIslandMotifMesh(core, "Prism light faces", instrumentCrystal, pale, Vector3.zero);
                AddIslandMotifMesh(core, "Prism shade faces", instrumentCrystalContrast, tide, Vector3.zero);
                var motion = mount.gameObject.AddComponent<MathExhibitMotion>();
                motion.Add(meridian, Vector3.up, 11, 0, .41f);
                motion.Add(ecliptic, Vector3.right, 14, 0, .36f, 1.54f, -6.8f);
                motion.Add(core, Vector3.up, 0, .11f, .96f, spin: 21);
            }

            private static void BuildObservatoryInstrument()
            {
                var masonry = new CampusMeshDraft();
                var iron = new CampusMeshDraft();
                var metal = new CampusMeshDraft();
                var dawnGlass = new CampusMeshDraft();
                var tideGlass = new CampusMeshDraft();
                for (int side = -1; side <= 1; side += 2)
                    BuildOpticalGallery(masonry, iron, metal, side < 0 ? dawnGlass : tideGlass, side);

                var stand = new Vector3(0, 12.14f, -.10f);
                masonry.Box(stand, new Vector3(1.27f, .27f, 1.03f));
                iron.Box(stand + Vector3.up * .22f, new Vector3(.94f, .23f, .81f));
                for (int side = -1; side <= 1; side += 2)
                {
                    var foot = stand + new Vector3(side * .42f, .30f, .02f);
                    var axle = InstrumentCenter + new Vector3(side * 1.95f, -.36f, -.12f);
                    AddTreeLimb(metal, foot, axle, .19f, .09f, 7);
                    AddTreeLimb(iron, foot + Vector3.back * .16f, axle + Vector3.back * .16f, .085f, .045f, 6);
                    metal.Rock(axle, new Vector3(.16f, .19f, .17f), 0);
                }

                var ring = new CampusMeshDraft();
                var orbit = new CampusMeshDraft();
                const int segments = 64;
                for (int segment = 0; segment < segments; segment++)
                {
                    float a = segment * (2f * Mathf.PI / segments);
                    float b = (segment + 1) * (2f * Mathf.PI / segments);
                    FaceRing(ring, a, b, 1.82f, 2.09f, .082f, -.082f);
                    if (segment % 4 == 0)
                    {
                        float depth = segment % 16 == 0 ? .21f : .13f;
                        FaceRing(ring, a + .013f, a + .037f, 1.68f, 2.04f, depth, -depth);
                    }
                    FaceRing(orbit, a, b, 1.38f, 1.49f, .056f, -.056f);
                    if (segment % 16 == 0)
                        orbit.Rock(ArcPoint(a, 1.49f, 0), new Vector3(.128f, .16f, .11f), a);
                }

                var bright = new CampusMeshDraft();
                var dim = new CampusMeshDraft();
                BuildAxialPrism(bright, dim);
                instrumentMasonry = masonry.ToMesh("twin optical galleries and instrument saddle");
                instrumentIron = iron.ToMesh("lapped blue-green roof and steel struts");
                instrumentBrass = metal.ToMesh("glazing cames and copper axle mounts");
                instrumentDawnGlass = dawnGlass.ToMesh("dawn lens panes");
                instrumentTideGlass = tideGlass.ToMesh("tide lens panes");
                instrumentMeridian = ring.ToMesh("calibrated meridian hoop");
                instrumentEcliptic = orbit.ToMesh("ecliptic hoop with four bearings");
                instrumentCrystal = bright.ToMesh("alternating light crystal facets");
                instrumentCrystalContrast = dim.ToMesh("alternating shade crystal facets");
            }

            private static void BuildOpticalGallery(CampusMeshDraft masonry, CampusMeshDraft iron,
                CampusMeshDraft trim, CampusMeshDraft glass, int side)
            {
                float center = side * 5.70f;
                var wall = new Vector3(center, 5.12f, .10f);
                masonry.Box(wall + Vector3.down * .56f, new Vector3(3.00f, .27f, 1.92f));
                iron.Box(wall + Vector3.down * .42f, new Vector3(2.87f, .12f, 1.81f));
                iron.Box(wall + Vector3.up * 1.17f, new Vector3(3.12f, .12f, 2.03f));
                trim.Box(wall + Vector3.up * 1.23f, new Vector3(3.19f, .052f, 2.09f));
                float ridge = wall.y + 1.72f;
                float eave = wall.y + 1.23f;
                for (int pitch = -1; pitch <= 1; pitch += 2)
                {
                    var ridgeLeft = new Vector3(center - 1.47f, ridge, .10f);
                    var ridgeRight = new Vector3(center + 1.47f, ridge, .10f);
                    var eastEdge = new Vector3(center + 1.55f, eave, .10f + pitch * 1.06f);
                    var westEdge = new Vector3(center - 1.55f, eave, .10f + pitch * 1.06f);
                    iron.Quad(ridgeLeft, ridgeRight, eastEdge, westEdge, true);
                    for (int seam = 0; seam < 6; seam++)
                    {
                        float x = center + (seam - 2.5f) * .55f;
                        Vector3 from = new Vector3(x, ridge + .012f, .10f);
                        Vector3 to = new Vector3(x, eave + .019f, .10f + pitch * 1.04f);
                        AddTreeLimb(trim, from, to, .023f, .021f, 4);
                    }
                }
                trim.Box(new Vector3(center, ridge + .035f, .10f), new Vector3(3.04f, .055f, .085f));
                for (int end = -1; end <= 1; end += 2)
                {
                    float x = center + end * 1.47f;
                    masonry.Box(new Vector3(x, wall.y + .32f, wall.z), new Vector3(.18f, 1.66f, 1.72f));
                    iron.Triangle(new Vector3(x, ridge, .10f), new Vector3(x, eave, 1.10f), new Vector3(x, eave, -.90f), true);
                    trim.Rock(new Vector3(x, ridge + .085f, .10f), new Vector3(.095f, .21f, .095f), 0);
                }

                for (int face = -1; face <= 1; face += 2)
                {
                    float depth = wall.z + face * .861f;
                    iron.Box(new Vector3(center, wall.y + .37f, depth), new Vector3(2.76f, 1.69f, .096f));
                    trim.Box(new Vector3(center, wall.y + 1.11f, depth + face * .061f), new Vector3(2.86f, .055f, .056f));
                    trim.Box(new Vector3(center, wall.y - .32f, depth + face * .061f), new Vector3(2.91f, .072f, .075f));
                    for (int window = -1; window <= 1; window++)
                    {
                        var frame = new Vector3(center + window * .86f, wall.y + .22f, depth + face * .061f);
                        TrimmedGlassPane(trim, glass, frame, face);
                    }
                    Vector3 footing = new Vector3(side * 4.04f, 3.33f, wall.z + face * .48f);
                    Vector3 shoulder = new Vector3(side * 6.95f, 4.46f, wall.z + face * .48f);
                    AddTreeLimb(masonry, footing, shoulder, .239f, .193f, 6);
                    AddTreeLimb(trim, footing + Vector3.up * .13f, shoulder + Vector3.up * .13f, .038f, .031f, 4);
                }
            }

            private static void TrimmedGlassPane(CampusMeshDraft trim, CampusMeshDraft glass, Vector3 frame, int face)
            {
                Vector3 sash = frame + Vector3.up * .13f;
                Vector3 left = sash + new Vector3(-.356f, -.626f, 0);
                Vector3 right = sash + new Vector3(.356f, -.626f, 0);
                Vector3 shoulderLeft = sash + new Vector3(-.356f, .43f, 0);
                Vector3 shoulderRight = sash + new Vector3(.356f, .43f, 0);
                trim.Quad(left, right, shoulderRight, shoulderLeft, true);
                trim.Triangle(shoulderLeft, shoulderRight, sash + Vector3.up * .626f, true);
                Vector3 pane = frame + new Vector3(0, .127f, face * .013f);
                Vector3 bl = pane + new Vector3(-.287f, -.55f, 0);
                Vector3 br = pane + new Vector3(.287f, -.55f, 0);
                Vector3 ul = pane + new Vector3(-.287f, .361f, 0);
                Vector3 ur = pane + new Vector3(.287f, .361f, 0);
                Vector3 leaf = pane + Vector3.up * .534f;
                glass.Quad(bl, br, ur, ul, true);
                glass.Triangle(ul, ur, leaf, true);
                Vector3 mark = pane + new Vector3(0, .012f, face * .01f);
                trim.Box(mark + Vector3.down * .045f, new Vector3(.028f, .54f, .021f));
                trim.Box(mark + Vector3.down * .14f, new Vector3(.46f, .027f, .021f));
                trim.Quad(mark + Vector3.up * .237f, mark + Vector3.right * .13f, mark - Vector3.up * .075f,
                    mark - Vector3.right * .13f, true);
            }

            private static void BuildAxialPrism(CampusMeshDraft light, CampusMeshDraft shade)
            {
                const int sides = 6;
                Vector3 top = Vector3.up * .82f;
                Vector3 bottom = Vector3.down * .79f;
                for (int side = 0; side < sides; side++)
                {
                    float a = side * (2f * Mathf.PI / sides);
                    float b = (side + 1) * (2f * Mathf.PI / sides);
                    var p = new Vector3(Mathf.Cos(a) * .44f, 0, Mathf.Sin(a) * .44f);
                    var q = new Vector3(Mathf.Cos(b) * .44f, 0, Mathf.Sin(b) * .44f);
                    CampusMeshDraft face = side % 2 == 0 ? light : shade;
                    face.Triangle(q + Vector3.up * .14f, p + Vector3.up * .14f, top);
                    face.Quad(p + Vector3.up * .14f, q + Vector3.up * .14f, q - Vector3.up * .17f, p - Vector3.up * .17f);
                    face.Triangle(p - Vector3.up * .17f, q - Vector3.up * .17f, bottom);
                }
            }
        }
    }
}
