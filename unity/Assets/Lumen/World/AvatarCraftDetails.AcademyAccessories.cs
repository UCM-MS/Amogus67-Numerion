using UnityEngine;

namespace Lumen.World
{
    public static partial class AvatarCraftDetails
    {
        private static readonly Color AirshipIndigo = new Color32(61, 75, 127, 255);
        private static readonly Color TealEnamel = new Color32(43, 110, 102, 255);
        private static readonly Color BrushedCopper = new Color32(203, 126, 67, 255);
        private static readonly Color OldGold = new Color32(235, 193, 115, 255);
        private static readonly Color Saffron = new Color32(240, 177, 78, 255);
        private static readonly Color Parchment = new Color32(250, 225, 162, 255);

        internal static void AddCappedHair(Transform head, Color color)
        {
            Attach("Short hair fitted under cap and helmet", head, Shared(2100, CappedHair), color, true);
        }

        internal static void AddAirshipCap(Transform head)
        {
            Attach("Airship cap / indigo canvas crown and brim", head,
                Shared(2110, () => ExpeditionHeadwear(false)), AirshipIndigo, true);
            Attach("Airship cap / saffron piping and wind badge", head, Shared(2111, AirshipCapTrim), Saffron);
        }

        internal static void AddSunwatchHelmet(Transform head)
        {
            Attach("Sunwatch helmet / teal raised shell", head,
                Shared(2120, () => ExpeditionHeadwear(true)), TealEnamel, true);
            Attach("Sunwatch helmet / copper band and temple plates", head,
                Shared(2121, HelmetHardware), BrushedCopper, false, .46f);
            Attach("Sunwatch helmet / inset sun crest", head, Shared(2122, HelmetSunBadge), OldGold, false, .34f);
        }

        internal static void AddSurveyVisor(Transform head)
        {
            var baseTint = new Color32(59, 50, 47, 255);
            Attach("Survey visor / twin angular frames", head, Shared(2130, SurveyVisorFrame), baseTint);
            Attach("Survey visor / amber brow panels", head, Shared(2131, SurveyVisorLenses), Saffron, false, .36f);
            Attach("Survey visor / reflected highlights", head, Shared(2132, SurveyVisorHighlights), Parchment);
        }

        internal static void AddJadeMonocle(Transform head)
        {
            Attach("Jade monocle / brass rim and short chain", head, Shared(2140, JadeMonocleRim), OldGold, false, .48f);
            Attach("Jade monocle / cut stone accents", head, Shared(2141, JadeMonocleStone),
                new Color32(99, 214, 168, 255), false, .2f);
        }

        internal static Transform AddWindBraid(Transform body)
        {
            Attach("Wind braid / woven terracotta collar", body, Shared(2150, WindBraidCollar), new Color32(166, 80, 57, 255), true);
            var tassel = new GameObject("Wind braid / tassel pivot").transform;
            tassel.SetParent(body, false);
            tassel.localPosition = new Vector3(.075f, 1.235f, .265f);
            Attach("Wind braid / braided tassel", tassel, Shared(2151, WindBraidTail), BrushedCopper, true);
            Attach("Wind braid / pale wrap and tassels", tassel, Shared(2152, WindBraidBinding), Parchment);
            return tassel;
        }

        internal static void AddCompassPendant(Transform body)
        {
            Attach("Compass pendant / worn leather cord", body, Shared(2160, CompassCord), new Color32(124, 90, 56, 255));
            Attach("Compass pendant / brass housing", body, Shared(2161, CompassPendantCase), OldGold, true, .48f);
            Attach("Compass pendant / enamel dial", body, Shared(2162, CompassPendantDial), TealEnamel);
            Attach("Compass pendant / cardinal pointer", body, Shared(2163, CompassPendantNeedle), Parchment);
        }

        internal static Transform AddSurveySatchel(Transform body, int jacketStyle)
        {
            var pack = new GameObject("Survey satchel pivot").transform;
            pack.SetParent(body, false);
            pack.localPosition = new Vector3(0, 1.07f, -.279f);
            Attach("Survey satchel / waxed teal folio and flap", pack, Shared(2170, SurveySatchelCanvas), TealEnamel, true);
            Attach("Survey satchel / leather bindings", pack, Shared(2171, SurveySatchelBindings), new Color32(126, 82, 61, 255));
            Attach("Survey satchel / rolled map and border stitching", pack, Shared(2172, SurveySatchelMap), Parchment);
            Attach("Survey satchel / brass buckles and compass clasp", pack, Shared(2173, SurveySatchelClasp), OldGold, false, .42f);
            AddPackHarness(body, new Color32(66, 82, 73, 255), jacketStyle, OldGold);
            return pack;
        }

        internal static Transform AddExplorerAstrolabe(Transform body, int jacketStyle)
        {
            var pack = new GameObject("Explorer astrolabe pivot").transform;
            pack.SetParent(body, false);
            pack.localPosition = new Vector3(0, 1.085f, -.255f);
            Attach("Explorer astrolabe / leather carrying plate", pack, Shared(2180, AstrolabeMount),
                new Color32(69, 58, 55, 255), true);
            Attach("Explorer astrolabe / brass orbits and hour marks", pack, Shared(2181, AstrolabeOrbits), BrushedCopper, true, .52f);
            Attach("Explorer astrolabe / gnomon and central brass star", pack, Shared(2182, AstrolabeNeedle), OldGold, false, .39f);
            Attach("Explorer astrolabe / meridian and malachite cabochon", pack,
                Shared(2183, AstrolabeStones), new Color32(84, 171, 147, 255), false, .22f);
            AddPackHarness(body, new Color32(80, 62, 55, 255), jacketStyle, OldGold);
            return pack;
        }

        private static Mesh CappedHair()
        {
            var draft = new Draft();
            draft.Ellipsoid(new Vector3(0, .112f, -.176f), new Vector3(.554f, .239f, .239f),
                Quaternion.identity, 14, 6);
            for (int side = -1; side <= 1; side += 2)
                draft.Ellipsoid(new Vector3(side * .251f, .118f, .041f), new Vector3(.084f, .188f, .215f),
                    Quaternion.Euler(7, 0, -side * 11), 10, 5);
            return draft.Finish("fitted nape and temple locks");
        }

        private static Mesh ExpeditionHeadwear(bool helmet)
        {
            var draft = new Draft();
            const int around = 20, bands = 5;
            float crownX = helmet ? .352f : .351f;
            float crownZ = helmet ? .329f : .324f;
            float crownY = helmet ? .437f : .412f;
            for (int band = 0; band < bands; band++)
            {
                float phase = band / (float)bands * Mathf.PI * .5f;
                float rise = Mathf.Sin(phase), radius = Mathf.Cos(phase);
                for (int edge = 0; edge < around; edge++)
                {
                    float a = edge * Mathf.PI * 2 / around;
                    float front = Mathf.Cos(a);
                    float lower = helmet ? Mathf.Lerp(-.014f, .223f, Mathf.SmoothStep(0, 1, (front + 1) * .5f))
                        : Mathf.Lerp(.125f, .219f, (front + 1) * .5f);
                    draft.Vertex(new Vector3(Mathf.Sin(a) * crownX * radius, Mathf.Lerp(lower, crownY, rise),
                        front * crownZ * radius - .025f));
                }
            }
            int top = draft.Vertex(new Vector3(0, crownY, -.025f));
            for (int edge = 0; edge < around; edge++)
            {
                int next = (edge + 1) % around;
                for (int band = 0; band < bands - 1; band++)
                {
                    int from = band * around, to = from + around;
                    draft.Quad(from + edge, from + next, to + next, to + edge);
                }
                draft.Triangle((bands - 1) * around + edge, (bands - 1) * around + next, top);
            }
            if (helmet)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    var pivot = new Vector3(side * .308f, .036f, -.065f);
                    draft.Ellipsoid(pivot, new Vector3(.112f, .285f, .247f), Quaternion.Euler(-12, 0, 0), 12, 6);
                }
            }
            else
            {
                draft.Ellipsoid(new Vector3(0, .208f, .311f), new Vector3(.617f, .052f, .314f),
                    Quaternion.Euler(9, 0, 0), 20, 6);
            }
            return draft.Finish(helmet ? "open-face bronze watch helmet with raised nape" : "airship cap fitted curved crown");
        }

        private static Mesh AirshipCapTrim()
        {
            var draft = new Draft();
            draft.OvalRing(new Vector3(0, .166f, -.025f), new Vector2(.351f, .324f), .01f,
                Quaternion.Euler(81, 0, 0));
            draft.Stroke(new Vector3(-.284f, .188f, .365f), new Vector3(-.147f, .179f, .441f), .007f);
            draft.Stroke(new Vector3(-.147f, .179f, .441f), new Vector3(.147f, .179f, .441f), .007f);
            draft.Stroke(new Vector3(.147f, .179f, .441f), new Vector3(.284f, .188f, .365f), .007f);
            draft.Ellipsoid(new Vector3(0, .41f, -.025f), new Vector3(.075f, .035f, .075f), Quaternion.identity, 10, 4);
            var badge = new Vector3(0, .3f, .272f);
            draft.Ellipsoid(badge, new Vector3(.085f, .092f, .026f), Quaternion.Euler(-20, 0, 0), 10, 6);
            for (int side = -1; side <= 1; side += 2)
            {
                draft.Stroke(badge + new Vector3(side * .03f, .004f, -.002f), badge + new Vector3(side * .111f, .039f, -.019f), .009f);
                draft.Stroke(badge + new Vector3(side * .032f, -.019f, .008f), badge + new Vector3(side * .078f, -.002f, -.004f), .005f);
            }
            return draft.Finish("airship cap rope edge and double wing");
        }

        private static Mesh HelmetHardware()
        {
            var draft = new Draft();
            draft.OvalRing(new Vector3(0, .104f, -.026f), new Vector2(.346f, .326f), .013f,
                Quaternion.Euler(71, 0, 0));
            draft.Ellipsoid(new Vector3(0, .294f, .277f), new Vector3(.185f, .158f, .04f),
                Quaternion.Euler(-32, 0, 0), 12, 6);
            for (int side = -1; side <= 1; side += 2)
            {
                draft.Ellipsoid(new Vector3(side * .348f, .055f, -.026f), new Vector3(.031f, .119f, .117f),
                    Quaternion.identity, 12, 6);
                draft.Stroke(new Vector3(side * .325f, -.033f, .019f), new Vector3(side * .318f, -.105f, -.027f), .008f);
            }
            return draft.Finish("sunwatch forehead mounting plate and copper temple studs");
        }

        private static Mesh HelmetSunBadge()
        {
            var draft = new Draft();
            Vector3 center = new Vector3(0, .299f, .309f);
            draft.Ellipsoid(center, new Vector3(.057f, .06f, .023f), Quaternion.identity, 10, 5);
            for (int ray = 0; ray < 8; ray++)
            {
                float a = ray * Mathf.PI / 4;
                Vector3 direction = new Vector3(Mathf.Sin(a), Mathf.Cos(a), -.45f * Mathf.Cos(a));
                draft.Stroke(center + direction * .035f, center + direction * .067f, .0042f);
            }
            return draft.Finish("sun crest with eight raised rays");
        }

        private static Vector3 SurveyLensPoint(int side, int corner)
        {
            return corner switch
            {
                0 => new Vector3(side * .029f, .102f, .304f),
                1 => new Vector3(side * .239f, .118f, .257f),
                2 => new Vector3(side * .257f, .054f, .242f),
                3 => new Vector3(side * .195f, -.024f, .275f),
                4 => new Vector3(side * .065f, -.019f, .303f),
                _ => new Vector3(side * .04f, .035f, .307f)
            };
        }

        private static Mesh SurveyVisorFrame()
        {
            var draft = new Draft();
            draft.Stroke(SurveyLensPoint(-1, 0), SurveyLensPoint(1, 0), .011f);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int corner = 0; corner < 6; corner++)
                    draft.Stroke(SurveyLensPoint(side, corner), SurveyLensPoint(side, (corner + 1) % 6), .0085f);
                draft.Stroke(SurveyLensPoint(side, 2), new Vector3(side * .301f, .047f, .082f), .011f);
                draft.Stroke(new Vector3(side * .301f, .047f, .082f), new Vector3(side * .317f, .043f, -.021f), .011f);
            }
            return draft.Finish("survey visor open twin eye frames and temple hinges");
        }

        private static Mesh SurveyVisorLenses()
        {
            var draft = new Draft();
            // The brows catch amber light and the open center leaves the animated eyes visible.
            for (int side = -1; side <= 1; side += 2)
            {
                var bridge = SurveyLensPoint(side, 0) + Vector3.forward * .005f;
                var temple = SurveyLensPoint(side, 1) + Vector3.forward * .005f;
                var outer = SurveyLensPoint(side, 2) + Vector3.forward * .006f;
                var inset = new Vector3(side * .104f, .07f, .3f);
                var corner = new Vector3(side * .211f, .076f, .274f);
                draft.Quad(bridge, inset, corner, temple);
                draft.Quad(temple, corner, inset, bridge);
                draft.Triangle(temple, corner, outer);
                draft.Triangle(outer, corner, temple);
            }
            return draft.Finish("angular amber visor brow filters");
        }

        private static Mesh SurveyVisorHighlights()
        {
            var draft = new Draft();
            for (int side = -1; side <= 1; side += 2)
                draft.Stroke(new Vector3(side * .118f, .101f, .292f), new Vector3(side * .211f, .108f, .271f), .004f);
            return draft.Finish("two narrow etched visor glints");
        }

        private static Mesh JadeMonocleRim()
        {
            var draft = new Draft();
            draft.OvalRing(new Vector3(.125f, .049f, .301f), new Vector2(.081f, .087f), .0085f,
                Quaternion.Euler(0, 9, -8));
            draft.Stroke(new Vector3(.194f, .086f, .281f), new Vector3(.258f, .067f, .197f), .008f);
            draft.Stroke(new Vector3(.202f, .025f, .284f), new Vector3(.254f, -.044f, .231f), .005f);
            draft.Stroke(new Vector3(.254f, -.044f, .231f), new Vector3(.274f, -.105f, .164f), .005f);
            draft.Ellipsoid(new Vector3(.274f, -.107f, .16f), new Vector3(.025f, .038f, .022f), Quaternion.identity, 8, 4);
            return draft.Finish("monocle rim with keeper and chain hugging the jaw");
        }

        private static Mesh JadeMonocleStone()
        {
            var draft = new Draft();
            draft.Ellipsoid(new Vector3(.199f, .077f, .293f), new Vector3(.041f, .04f, .026f), Quaternion.identity, 7, 4);
            draft.Ellipsoid(new Vector3(.257f, .068f, .205f), new Vector3(.038f, .026f, .024f), Quaternion.identity, 7, 4);
            draft.Stroke(new Vector3(.057f, .079f, .318f), new Vector3(.074f, .113f, .32f), .005f);
            return draft.Finish("monocle inset jade studs and lens reflection");
        }

        private static Mesh WindBraidCollar()
        {
            var draft = new Draft();
            draft.OvalRing(new Vector3(0, 1.278f, .042f), new Vector2(.185f, .168f), .02f,
                Quaternion.Euler(80, 0, 0));
            draft.OvalRing(new Vector3(0, 1.258f, .047f), new Vector2(.182f, .186f), .019f,
                Quaternion.Euler(83, 0, 0));
            draft.Ellipsoid(new Vector3(.072f, 1.247f, .235f), new Vector3(.093f, .076f, .075f),
                Quaternion.Euler(18, 0, 23), 12, 6);
            return draft.Finish("wind braid wrapped collar and forward knot");
        }

        private static Mesh WindBraidTail()
        {
            var draft = new Draft();
            for (int braid = 0; braid < 3; braid++)
            {
                var before = new Vector3(braid * .012f - .013f, 0, 0);
                for (int turn = 1; turn <= 9; turn++)
                {
                    float phase = (turn / 9f * 1.4f + braid / 3f) * Mathf.PI * 2;
                    var after = new Vector3(Mathf.Sin(phase) * .018f - turn * .0037f, -turn * .026f,
                        Mathf.Cos(phase) * .017f + turn * .004f);
                    draft.Stroke(before, after, .011f);
                    before = after;
                }
            }
            return draft.Finish("three stranded wind braid relief");
        }

        private static Mesh WindBraidBinding()
        {
            var draft = new Draft();
            draft.Ellipsoid(new Vector3(-.03f, -.239f, .036f), new Vector3(.055f, .03f, .046f),
                Quaternion.Euler(-8, 0, -8), 10, 5);
            for (int end = 0; end < 5; end++)
            {
                float x = end * .009f - .046f;
                draft.Stroke(new Vector3(x, -.249f, .039f), new Vector3(x * 1.25f, -.29f - end * .002f, .05f), .003f);
            }
            return draft.Finish("wind braid woven binding and light tassels");
        }

        private static Mesh CompassCord()
        {
            var draft = new Draft();
            draft.OvalRing(new Vector3(0, 1.279f, .026f), new Vector2(.153f, .145f), .008f,
                Quaternion.Euler(86, 0, 0));
            for (int side = -1; side <= 1; side += 2)
            {
                var clasp = new Vector3(side * .12f, 1.252f, .206f);
                draft.Stroke(new Vector3(side * .137f, 1.28f, .116f), clasp, .008f);
                draft.Stroke(clasp, new Vector3(side * .042f, 1.153f, .243f), .007f);
                draft.Stroke(new Vector3(side * .042f, 1.153f, .243f), new Vector3(0, 1.118f, .251f), .007f);
            }
            return draft.Finish("compass pendant fitted leather cord");
        }

        private static Mesh CompassPendantCase()
        {
            var draft = new Draft();
            draft.Ellipsoid(new Vector3(0, 1.068f, .251f), new Vector3(.127f, .129f, .043f), Quaternion.identity, 14, 7);
            draft.Ellipsoid(new Vector3(0, 1.133f, .25f), new Vector3(.027f, .035f, .024f), Quaternion.identity, 8, 4);
            return draft.Finish("compass pendant rounded brass case and bail");
        }

        private static Mesh CompassPendantDial()
        {
            var draft = new Draft();
            draft.Ellipsoid(new Vector3(0, 1.068f, .269f), new Vector3(.101f, .104f, .018f), Quaternion.identity, 12, 6);
            return draft.Finish("compass pendant dark enamel dial");
        }

        private static Mesh CompassPendantNeedle()
        {
            var draft = new Draft();
            var origin = new Vector3(0, 1.068f, .283f);
            draft.Stroke(origin + new Vector3(-.021f, -.028f, 0), origin + new Vector3(.021f, .028f, 0), .005f);
            for (int tick = 0; tick < 4; tick++)
            {
                var radial = new Vector3(Mathf.Sin(tick * Mathf.PI / 2), Mathf.Cos(tick * Mathf.PI / 2), 0);
                draft.Stroke(origin + radial * .037f, origin + radial * .046f, .003f);
            }
            return draft.Finish("compass pendant four cardinal marks and picked needle");
        }

        private static Mesh SurveySatchelCanvas()
        {
            var draft = new Draft();
            draft.Box(new Vector3(0, -.048f, -.125f), new Vector3(.494f, .446f, .322f));
            draft.Ellipsoid(new Vector3(0, .108f, -.167f), new Vector3(.513f, .263f, .293f), Quaternion.identity, 14, 7);
            draft.Box(new Vector3(0, -.095f, -.271f), new Vector3(.381f, .204f, .12f));
            return draft.Finish("cartographers waxed canvas satchel and large flap");
        }

        private static Mesh SurveySatchelBindings()
        {
            var draft = new Draft();
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .148f;
                draft.Stroke(new Vector3(x, .162f, -.257f), new Vector3(x, .09f, -.318f), .018f);
                draft.Stroke(new Vector3(x, .09f, -.318f), new Vector3(x, -.071f, -.335f), .018f);
            }
            draft.Stroke(new Vector3(-.066f, .227f, -.063f), new Vector3(.066f, .227f, -.063f), .014f);
            return draft.Finish("satchel leather tie-downs and handle");
        }

        private static Mesh SurveySatchelMap()
        {
            var draft = new Draft();
            draft.Ellipsoid(new Vector3(0, .212f, -.193f), new Vector3(.576f, .106f, .102f),
                Quaternion.Euler(0, 0, 7), 16, 7);
            for (int edge = 0; edge < 7; edge++)
            {
                float x = edge * .043f - .13f;
                draft.Stroke(new Vector3(x, -.141f, -.327f), new Vector3(x + .016f, -.141f, -.327f), .0032f);
            }
            return draft.Finish("satchel rolled field map and hand-stitched pocket edge");
        }

        private static Mesh SurveySatchelClasp()
        {
            var draft = new Draft();
            for (int side = -1; side <= 1; side += 2)
                draft.Box(new Vector3(side * .148f, .026f, -.338f), new Vector3(.051f, .052f, .024f));
            draft.Ellipsoid(new Vector3(0, -.08f, -.326f), new Vector3(.073f, .081f, .029f), Quaternion.identity, 10, 5);
            draft.OvalRing(new Vector3(0, -.08f, -.341f), new Vector2(.03f, .034f), .0035f, Quaternion.identity);
            return draft.Finish("cartographers pack buckles and raised brass clasp");
        }

        private static Mesh AstrolabeMount()
        {
            var draft = new Draft();
            draft.Ellipsoid(new Vector3(0, -.005f, -.103f), new Vector3(.525f, .516f, .251f),
                Quaternion.identity, 16, 8);
            draft.Box(new Vector3(0, -.147f, -.043f), new Vector3(.39f, .165f, .139f));
            return draft.Finish("astrolabe quilted carrying plate");
        }

        private static Mesh AstrolabeOrbits()
        {
            var draft = new Draft();
            var center = new Vector3(0, .018f, -.238f);
            draft.OvalRing(center, new Vector2(.239f, .242f), .022f, Quaternion.identity);
            draft.OvalRing(center - Vector3.forward * .016f, new Vector2(.178f, .185f), .008f, Quaternion.identity);
            for (int tick = 0; tick < 12; tick++)
            {
                var direction = new Vector3(Mathf.Sin(tick * Mathf.PI / 6), Mathf.Cos(tick * Mathf.PI / 6), 0);
                var origin = center - Vector3.forward * .023f;
                draft.Stroke(origin + direction * .198f, origin + direction * .227f, .005f);
            }
            draft.OvalRing(center + Vector3.up * .25f, new Vector2(.038f, .04f), .010f, Quaternion.identity);
            return draft.Finish("astrolabe suspension loop and engraved brass rings");
        }

        private static Mesh AstrolabeNeedle()
        {
            var draft = new Draft();
            var center = new Vector3(0, .018f, -.287f);
            draft.Stroke(center + new Vector3(-.104f, -.106f, .016f), center + new Vector3(.132f, .14f, -.013f), .012f);
            draft.Ellipsoid(center, new Vector3(.076f, .076f, .053f), Quaternion.identity, 10, 5);
            var tip = center + new Vector3(.122f, .129f, -.018f);
            draft.Stroke(tip + new Vector3(-.065f, -.017f, 0), tip, .009f);
            draft.Stroke(tip + new Vector3(-.018f, -.07f, 0), tip, .009f);
            return draft.Finish("raised astrolabe sighting arm and pointer");
        }

        private static Mesh AstrolabeStones()
        {
            var draft = new Draft();
            var center = new Vector3(0, .018f, -.263f);
            draft.OvalRing(center, new Vector2(.126f, .168f), .01f, Quaternion.Euler(-16, -13, -32));
            draft.Ellipsoid(center - Vector3.forward * .05f, Vector3.one * .053f, Quaternion.identity, 9, 5);
            draft.Ellipsoid(center + new Vector3(-.162f, -.016f, -.018f), Vector3.one * .046f, Quaternion.identity, 8, 4);
            return draft.Finish("astrolabe tilted malachite meridian insert and gem");
        }
    }
}
