using UnityEngine;

namespace Lumen.World
{
    public static partial class AvatarCraftDetails
    {
        private static readonly Color SurveyGold = new Color32(233, 178, 86, 255);
        private static readonly Color SurveyOchre = new Color32(161, 101, 45, 255);
        private static readonly Color MirrorBlue = new Color32(103, 188, 217, 255);
        private static readonly Color MirrorPale = new Color32(201, 240, 238, 255);
        private static readonly Color TidalMint = new Color32(99, 211, 180, 255);
        private static readonly Color TidalPine = new Color32(43, 111, 105, 255);
        private static readonly float[] TidalBootHeights = { .82f, 1.03f, .94f, .52f, .23f, .09f };

        internal static Color MeridianCoatColor(Color outfit) =>
            Color.Lerp(new Color32(43, 53, 83, 255), outfit, .09f);

        internal static Color TidalBootColor => new Color32(66, 83, 93, 255);

        internal static void AddNavigatorHat(Transform head)
        {
            Attach("Navigator hat / pinched felt crown", head, Shared(2800, NavigatorHatShell), SurveyOchre, true);
            Attach("Navigator hat / compass rose and bound brim", head,
                Shared(2801, NavigatorHatTrim), SurveyGold, false, .28f);
            Attach("Navigator hat / sapphire band", head,
                Shared(2802, NavigatorHatBand), new Color32(50, 64, 95, 255));
        }

        private static Mesh NavigatorHatShell()
        {
            var draft = new Draft();
            const int segments = 20;
            for (int i = 0; i < segments; i++)
            {
                float angle = i * Mathf.PI * 2 / segments;
                draft.Vertex(NavigatorBrimPoint(angle, 1.36f));
                draft.Vertex(NavigatorBrimPoint(angle, 1.36f) - Vector3.up * .024f);
                draft.Vertex(NavigatorBrimPoint(angle, 1));
                draft.Vertex(new Vector3(.276f * Mathf.Sin(angle), .339f + .014f * Mathf.Cos(angle), .254f * Mathf.Cos(angle) - .023f));
                float peak = .406f + .024f * Mathf.Abs(Mathf.Sin(angle)) - .014f * Mathf.Cos(angle * 2);
                draft.Vertex(new Vector3(.178f * Mathf.Sin(angle), peak, .147f * Mathf.Cos(angle) - .022f));
                draft.Vertex(NavigatorBrimPoint(angle, 1) - Vector3.up * .023f);
            }

            int crown = draft.Vertex(new Vector3(0, .419f, -.032f));
            for (int i = 0; i < segments; i++)
            {
                int from = i * 6, to = (i + 1) % segments * 6;
                draft.Quad(from, to, to + 2, from + 2);
                draft.Quad(from, from + 1, to + 1, to);
                draft.Quad(from + 1, from + 5, to + 5, to + 1);
                draft.Quad(from + 2, to + 2, to + 3, from + 3);
                draft.Quad(from + 3, to + 3, to + 4, from + 4);
                draft.Triangle(from + 4, to + 4, crown);
            }
            return draft.Finish("navigator pinched broad-brim felt");
        }

        private static Vector3 NavigatorBrimPoint(float angle, float width)
        {
            float front = Mathf.Cos(angle);
            float lift = (width - 1) * (.07f - .13f * front);
            return new Vector3(.320f * width * Mathf.Sin(angle), .200f + .022f * front + lift,
                .297f * width * front - .025f);
        }

        private static Mesh NavigatorHatBand()
        {
            var draft = new Draft();
            const int segments = 20;
            for (int i = 0; i < segments; i++)
            {
                float angle = i * Mathf.PI * 2 / segments;
                Vector3 lower = NavigatorBrimPoint(angle, 1.014f) + Vector3.up * .017f;
                float sin = Mathf.Sin(angle), cos = Mathf.Cos(angle);
                draft.Vertex(lower);
                draft.Vertex(new Vector3(sin * .311f, lower.y + .047f, cos * .287f - .025f));
            }
            for (int i = 0; i < segments; i++)
            {
                int from = i * 2, to = (i + 1) % segments * 2;
                draft.Quad(from, to, to + 1, from + 1);
            }
            return draft.Finish("navigator navy grosgrain band");
        }

        private static Mesh NavigatorHatTrim()
        {
            var draft = new Draft();
            const int segments = 20;
            for (int i = 0; i < segments; i++)
            {
                float angle = i * Mathf.PI * 2 / segments;
                draft.Vertex(NavigatorBrimPoint(angle, 1.331f) + Vector3.up * .006f);
                draft.Vertex(NavigatorBrimPoint(angle, 1.373f) + Vector3.up * .006f);
            }
            for (int i = 0; i < segments; i++)
            {
                int from = i * 2, to = (i + 1) % segments * 2;
                draft.Quad(from, from + 1, to + 1, to);
            }

            var center = new Vector3(-.109f, .275f, .267f);
            Vector3[] points = {
                center + new Vector3(0, .071f, -.014f), center + new Vector3(.013f, .014f, -.003f),
                center + new Vector3(.048f, 0, .004f), center + new Vector3(.013f, -.014f, .005f),
                center + new Vector3(0, -.048f, .009f), center + new Vector3(-.013f, -.014f, .002f),
                center + new Vector3(-.047f, 0, -.008f), center + new Vector3(-.013f, .014f, -.007f)
            };
            for (int i = 0; i < points.Length; i++)
                ChronicleFacet(draft, center + Vector3.forward * .016f, points[i], points[(i + 1) % points.Length], Vector3.forward);
            return draft.Finish("navigator brass compass pin and brim binding");
        }

        internal static void AddMirrorGlasses(Transform head)
        {
            Attach("Mirror glasses / brass hinge and frame", head, Shared(2810, MirrorFrame), new Color32(103, 86, 65, 255), false, .25f);
            Attach("Mirror glasses / cold blue split facets", head, Shared(2811, () => MirrorFacets(false)), MirrorBlue, false, .25f);
            Attach("Mirror glasses / pale engraved facets", head, Shared(2812, () => MirrorFacets(true)), MirrorPale);
        }

        private static Vector3 MirrorCorner(int side, int corner) => corner switch
        {
            0 => new Vector3(side * .034f, .077f, .307f),
            1 => new Vector3(side * .157f, .117f, .301f),
            2 => new Vector3(side * .241f, .069f, .258f),
            3 => new Vector3(side * .207f, -.029f, .267f),
            _ => new Vector3(side * .071f, -.042f, .301f)
        };

        private static Mesh MirrorFrame()
        {
            var draft = new Draft();
            draft.Stroke(MirrorCorner(-1, 0), MirrorCorner(1, 0), .009f);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 5; i++)
                    draft.Stroke(MirrorCorner(side, i), MirrorCorner(side, (i + 1) % 5), .0074f);
                var temple = new Vector3(side * .313f, .049f, .103f);
                draft.Stroke(MirrorCorner(side, 2), temple, .009f);
                draft.Stroke(temple, new Vector3(side * .323f, .035f, -.035f), .008f);
            }
            return draft.Finish("mirror watch open angular frame");
        }

        private static Mesh MirrorFacets(bool highlight)
        {
            var draft = new Draft();
            for (int side = -1; side <= 1; side += 2)
            {
                var center = new Vector3(side * .170f, .044f, .317f);
                Vector3 top = MirrorCorner(side, 1);
                Vector3 outer = MirrorCorner(side, 2);
                Vector3 bottom = MirrorCorner(side, 3);
                if (highlight)
                {
                    var a = Vector3.Lerp(top, outer, .21f) + Vector3.forward * .005f;
                    var b = Vector3.Lerp(top, outer, .73f) + Vector3.forward * .005f;
                    var c = Vector3.Lerp(center, top, .15f) + Vector3.forward * .006f;
                    ChronicleFacet(draft, a, b, c, Vector3.forward);
                }
                else
                {
                    // Outer facets retain an opening over the expressive eyes.
                    ChronicleFacet(draft, top, outer, center, Vector3.forward);
                    ChronicleFacet(draft, center, outer, bottom, Vector3.forward);
                }
            }
            return draft.Finish(highlight ? "mirror watch pale etch" : "mirror watch split azurite lenses");
        }

        internal static Transform AddTidalKnot(Transform body)
        {
            Attach("Tidal knot / waxed deck scarf", body, Shared(2820, TidalKnotCollar), TidalPine, true);
            var tail = new GameObject("Tidal knot flutter pivot").transform;
            tail.SetParent(body, false);
            tail.localPosition = new Vector3(.080f, 1.242f, .267f);
            Attach("Tidal knot / double braid", tail, Shared(2821, TidalKnotBraids), TidalMint, true);
            Attach("Tidal knot / binding and endcaps", tail, Shared(2822, TidalKnotBinding), SurveyGold);
            return tail;
        }

        private static Mesh TidalKnotCollar()
        {
            var draft = new Draft();
            draft.Ellipsoid(new Vector3(0, 1.287f, .065f), new Vector3(.301f, .087f, .409f), Quaternion.Euler(7, 0, -4), 16, 6);
            draft.Ellipsoid(new Vector3(.08f, 1.247f, .247f), new Vector3(.152f, .09f, .062f), Quaternion.Euler(8, 5, -12), 12, 6);
            return draft.Finish("waterproof tidal scarf with tied collar");
        }

        private static Mesh TidalKnotBraids()
        {
            var draft = new Draft();
            for (int side = -1; side <= 1; side += 2)
            {
                draft.OvalRing(new Vector3(side * .035f, .006f, .022f), new Vector2(.039f, .022f), .01f,
                    Quaternion.Euler(9, side * 13, side * 30));
                var end = new Vector3(side * .038f, side > 0 ? -.178f : -.122f, .043f);
                draft.Ellipsoid(end * .57f + Vector3.forward * .019f, new Vector3(.053f, -end.y * 1.18f, .021f),
                    Quaternion.Euler(-4, 0, side * 17), 10, 5);
            }
            return draft.Finish("tidal rope double loop with woven scarf tips");
        }

        private static Mesh TidalKnotBinding()
        {
            var draft = new Draft();
            draft.Ellipsoid(new Vector3(0, .004f, .034f), new Vector3(.036f, .049f, .032f), Quaternion.Euler(0, 9, -25), 8, 4);
            draft.Stroke(new Vector3(-.055f, -.096f, .054f), new Vector3(-.025f, -.110f, .048f), .006f);
            draft.Stroke(new Vector3(.018f, -.154f, .055f), new Vector3(.055f, -.135f, .05f), .006f);
            return draft.Finish("small copper coil and sewn tide scarf binders");
        }

        internal static Transform AddMirrorPrism(Transform body, int jacketStyle)
        {
            var pack = new GameObject("Mirror prism pivot").transform;
            pack.SetParent(body, false);
            pack.localPosition = new Vector3(0, 1.065f, -.253f);
            Attach("Mirror prism / folded leather mount", pack, Shared(2830, PrismMount), new Color32(89, 63, 54, 255), true);
            Attach("Mirror prism / brass ridges", pack, Shared(2831, () => PrismPanels(false)), SurveyGold, false, .46f);
            Attach("Mirror prism / azure reflectors", pack, Shared(2832, () => PrismPanels(true)), MirrorPale, false, .30f);
            AddPackHarness(body, new Color32(82, 57, 48, 255), jacketStyle, SurveyGold);
            return pack;
        }

        private static Mesh PrismMount()
        {
            var draft = new Draft();
            draft.Box(new Vector3(0, -.054f, -.121f), new Vector3(.427f, .421f, .238f));
            draft.Stroke(new Vector3(-.112f, .159f, -.216f), new Vector3(.113f, .186f, -.216f), .023f);
            for (int side = -1; side <= 1; side += 2)
                draft.Stroke(new Vector3(side * .104f, .151f, -.213f), new Vector3(side * .149f, .053f, -.208f), .017f);
            return draft.Finish("flared leather carriage for folded survey prism");
        }

        private static Mesh PrismPanels(bool reflective)
        {
            var draft = new Draft();
            for (int side = -1; side <= 1; side += 2)
            {
                var crease = new Vector3(side * .04f, -.032f, -.337f);
                var point = new Vector3(side * .223f, .096f, -.274f);
                var heel = new Vector3(side * .188f, -.167f, -.263f);
                var apex = new Vector3(side * .114f, .206f, -.244f);
                if (reflective)
                {
                    var inset = Vector3.back * .004f;
                    ChronicleFacet(draft, Vector3.Lerp(crease, point, .09f) + inset,
                        Vector3.Lerp(point, crease, .12f) + inset, Vector3.Lerp(apex, crease, .13f) + inset, Vector3.back);
                    ChronicleFacet(draft, Vector3.Lerp(crease, point, .16f) + inset,
                        Vector3.Lerp(point, heel, .20f) + inset, Vector3.Lerp(heel, crease, .17f) + inset, Vector3.back);
                }
                else
                {
                    ChronicleFacet(draft, crease, point, apex, Vector3.back);
                    ChronicleFacet(draft, crease, heel, point, Vector3.back);
                    ChronicleFacet(draft, crease, apex, new Vector3(0, .14f, -.247f), Vector3.back);
                    ChronicleFacet(draft, crease, new Vector3(0, -.206f, -.243f), heel, Vector3.back);
                    draft.Stroke(apex, point, .012f);
                    draft.Stroke(point, heel, .012f);
                    draft.Stroke(heel, crease, .010f);
                }
            }
            if (!reflective)
                draft.Ellipsoid(new Vector3(0, -.042f, -.331f), new Vector3(.095f, .114f, .047f), Quaternion.identity, 8, 5);
            return draft.Finish(reflective ? "prism polished blue-white inset facets" : "survey prism hinged brass quadrants");
        }

        private static void AddMeridianCoat(Transform body)
        {
            Attach("Meridian coat / diagonal twill panels", body, Shared(2840, MeridianCoatPanels), new Color32(35, 41, 62, 255), true);
            Attach("Meridian coat / gold piping and sun mark", body, Shared(2841, MeridianCoatTrim), SurveyGold);
        }

        private static Mesh MeridianCoatPanels()
        {
            var draft = new Draft();
            var leftBottom = new Vector3(-.175f, .768f, .205f);
            var rightBottom = new Vector3(.045f, .768f, .205f);
            var rightTop = new Vector3(.162f, 1.255f, .205f);
            var leftTop = new Vector3(-.073f, 1.257f, .205f);
            draft.Quad(leftBottom, rightBottom, rightTop, leftTop);
            draft.Box(new Vector3(0, .754f, 0), new Vector3(.652f, .056f, .402f));
            for (int side = -1; side <= 1; side += 2)
                draft.Box(new Vector3(side * .132f, .879f, .208f), new Vector3(.102f, .117f, .026f));
            return draft.Finish("Meridian coat folded twill front, hem and inset pockets");
        }

        private static Mesh MeridianCoatTrim()
        {
            var draft = new Draft();
            draft.Stroke(new Vector3(.156f, 1.236f, .211f), new Vector3(.046f, .775f, .211f), .006f);
            for (int side = -1; side <= 1; side += 2)
                draft.Stroke(new Vector3(side * .085f, .925f, .227f), new Vector3(side * .176f, .914f, .227f), .0044f);
            var crest = new Vector3(-.124f, 1.095f, .211f);
            draft.OvalRing(crest, new Vector2(.039f, .041f), .0037f, Quaternion.identity);
            draft.Stroke(crest + Vector3.down * .054f, crest + Vector3.up * .058f, .0043f);
            draft.Stroke(crest - Vector3.right * .03f, crest + Vector3.right * .03f, .0038f);
            return draft.Finish("cross-front Meridian gold cord and embroidered latitude");
        }

        private static void AddTidalBootTrim(Transform boot)
        {
            Attach("Tidal boot / waterproof ankle cuff", boot, Shared(2850, TidalBootCuff), TidalPine);
            Attach("Tidal boot / mint deck straps", boot, Shared(2851, TidalBootStraps), TidalMint, false, .24f);
        }

        private static Mesh TidalBootCuff()
        {
            var draft = new Draft();
            draft.Box(new Vector3(0, .120f, -.122f), new Vector3(.206f, .067f, .105f));
            for (int side = -1; side <= 1; side += 2)
            {
                draft.Stroke(new Vector3(side * .137f, .028f, -.13f), new Vector3(side * .133f, -.012f, .105f), .013f);
                draft.Stroke(new Vector3(side * .133f, -.012f, .105f), new Vector3(side * .073f, -.028f, .182f), .012f);
            }
            return draft.Finish("tidal boots waterproof heel, ankle cuff and bumper");
        }

        private static Mesh TidalBootStraps()
        {
            var draft = new Draft();
            for (int i = 0; i < 2; i++)
            {
                float depth = -.054f + i * .073f;
                float top = AcademyBootTop(33, depth) + .008f;
                draft.Stroke(new Vector3(-.086f, top - .018f, depth), new Vector3(0, top, depth), .005f);
                draft.Stroke(new Vector3(0, top, depth), new Vector3(.086f, top - .018f, depth), .005f);
            }
            draft.Box(new Vector3(0, .158f, -.136f), new Vector3(.055f, .021f, .063f));
            return draft.Finish("tidal boots crossed mint deck bindings and ankle latch");
        }

        private static void ChronicleFacet(Draft draft, Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) >= 0)
                draft.Triangle(a, b, c);
            else
                draft.Triangle(a, c, b);
        }
    }
}
