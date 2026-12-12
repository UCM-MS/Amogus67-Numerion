using UnityEngine;

namespace Lumen.World
{
    public static partial class AvatarCraftDetails
    {
        private const int NorthstarJacket = 24;
        private const int HerbariumJacket = 25;
        private const int CopperScoutBoot = 26;
        private const int SandstoneBoot = 27;
        private static readonly float[] AcademyBootDepths = { -.50f, -.38f, -.08f, .24f, .43f, .50f };
        private static readonly float[] CopperBootHeights = { .72f, .98f, .89f, .44f, .21f, .08f };
        private static readonly float[] SandstoneBootHeights = { .79f, .91f, .78f, .48f, .28f, .10f };

        internal static Color AcademyJacketColor(int style, Color outfit)
        {
            Color cloth = style == NorthstarJacket
                ? new Color32(46, 45, 86, 255)
                : new Color32(114, 148, 122, 255);
            return Color.Lerp(cloth, outfit, .10f);
        }

        internal static Color AcademyBootColor(int style) => style == CopperScoutBoot
            ? new Color32(82, 48, 43, 255)
            : new Color32(173, 126, 77, 255);

        private static float[] AcademyBootTopProfile(int style) => style switch
        {
            CopperScoutBoot => CopperBootHeights,
            33 => TidalBootHeights,
            _ => SandstoneBootHeights
        };

        private static void AddAcademyJacket(Transform body, int style)
        {
            bool northstar = style == NorthstarJacket;
            Color panels = northstar ? new Color32(74, 59, 104, 255) : new Color32(64, 99, 72, 255);
            Color binding = northstar ? new Color32(186, 178, 226, 255) : new Color32(218, 198, 130, 255);
            Color crest = northstar ? new Color32(249, 223, 176, 255) : new Color32(157, 194, 113, 255);
            Attach(northstar ? "Northstar crossover panels" : "Herbarium folded panels", body,
                Shared(2400 + style, () => AcademyJacketPanels(style)), panels, true);
            Attach(northstar ? "Northstar silver piping" : "Herbarium flax binding", body,
                Shared(2430 + style, () => AcademyJacketBinding(style)), binding);
            Attach(northstar ? "Northstar embroidered compass" : "Herbarium embroidered sprig", body,
                Shared(2460 + style, () => AcademyJacketCrest(style)), crest);
        }

        private static Mesh AcademyJacketPanels(int style)
        {
            var draft = new Draft();
            if (style == NorthstarJacket)
            {
                // Slanted overlap and low pockets stay inside the shoulder straps.
                draft.Quad(new Vector3(-.149f, .774f, .199f), new Vector3(.019f, .774f, .199f),
                    new Vector3(.162f, 1.264f, .199f), new Vector3(-.034f, 1.266f, .199f));
                draft.Box(new Vector3(-.121f, .929f, .200f), new Vector3(.114f, .118f, .034f));
                draft.Box(new Vector3(.125f, .914f, .201f), new Vector3(.102f, .086f, .032f));
                draft.Box(new Vector3(0, .754f, -.003f), new Vector3(.639f, .038f, .382f));
                return draft.Finish("Northstar stitched twill jacket");
            }

            for (int side = -1; side <= 1; side += 2)
            {
                draft.Box(new Vector3(side * .132f, .879f, .203f), new Vector3(.103f, .154f, .036f));
                float outer = side * .178f;
                float inner = side * .029f;
                var lower = new Vector3(inner, 1.130f, .204f);
                var upperInner = new Vector3(side * .091f, 1.259f, .205f);
                var upperOuter = new Vector3(outer, 1.247f, .205f);
                if (side < 0) draft.Triangle(lower, upperInner, upperOuter);
                else draft.Triangle(lower, upperOuter, upperInner);
            }
            draft.Box(new Vector3(0, .758f, 0), new Vector3(.650f, .039f, .401f));
            return draft.Finish("Herbarium linen jacket folds");
        }

        private static Mesh AcademyJacketBinding(int style)
        {
            var draft = new Draft();
            if (style == NorthstarJacket)
            {
                draft.Stroke(new Vector3(.155f, 1.245f, .207f), new Vector3(.026f, .791f, .210f), .0047f);
                draft.Stroke(new Vector3(-.173f, .98f, .219f), new Vector3(-.082f, .95f, .219f), .0045f);
                draft.Stroke(new Vector3(.078f, .950f, .219f), new Vector3(.174f, .956f, .219f), .0045f);
                draft.Stroke(new Vector3(-.176f, .772f, .201f), new Vector3(.179f, .772f, .201f), .004f);
                return draft.Finish("Northstar silver cord piping");
            }

            draft.Stroke(new Vector3(0, 1.165f, .208f), new Vector3(0, .782f, .209f), .007f);
            for (int side = -1; side <= 1; side += 2)
            {
                draft.Stroke(new Vector3(side * .166f, 1.246f, .211f), new Vector3(side * .036f, 1.137f, .211f), .0045f);
                draft.Stroke(new Vector3(side * .089f, .934f, .223f), new Vector3(side * .178f, .934f, .223f), .0045f);
            }
            for (int button = 0; button < 3; button++)
                draft.Ellipsoid(new Vector3(0, .871f + button * .089f, .218f),
                    new Vector3(.020f, .020f, .010f), Quaternion.identity, 8, 4);
            return draft.Finish("Herbarium bound edges and fasteners");
        }

        private static Mesh AcademyJacketCrest(int style)
        {
            var draft = new Draft();
            if (style == NorthstarJacket)
            {
                var center = new Vector3(-.111f, 1.131f, .210f);
                for (int point = 0; point < 8; point++)
                {
                    float angle = point * Mathf.PI * .25f;
                    float next = angle + Mathf.PI * .25f;
                    float length = point % 2 == 0 ? .052f : .012f;
                    float nextLength = point % 2 == 1 ? .052f : .012f;
                    var first = center + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * length;
                    var end = center + new Vector3(Mathf.Cos(next), Mathf.Sin(next), 0) * nextLength;
                    draft.Triangle(center, first, end);
                }
                draft.Ellipsoid(center + Vector3.forward * .005f, Vector3.one * .019f, Quaternion.identity, 8, 4);
                return draft.Finish("Northstar stitched four-point compass");
            }

            var root = new Vector3(-.143f, .990f, .213f);
            for (int leaf = 0; leaf < 3; leaf++)
            {
                Vector3 height = root + new Vector3(leaf * .011f, leaf * .047f, 0);
                draft.Stroke(height, height + new Vector3(.012f, .047f, 0), .0038f);
                for (int side = -1; side <= 1; side += 2)
                    draft.Ellipsoid(height + new Vector3(side * .020f, .027f, .005f),
                        new Vector3(.022f, .046f, .012f), Quaternion.Euler(0, 0, -side * 48), 8, 4);
            }
            return draft.Finish("Herbarium stitched sage sprig");
        }

        private static void AddAcademyBootTrim(Transform boot, int style)
        {
            bool copper = style == CopperScoutBoot;
            Color leather = copper ? new Color32(139, 78, 58, 255) : new Color32(106, 80, 55, 255);
            Color fasteners = copper ? new Color32(222, 150, 88, 255) : new Color32(233, 213, 164, 255);
            Attach(copper ? "Scout cuff and reinforcements" : "Sandstone panels and tread", boot,
                Shared(2490 + style, () => AcademyBootPanels(style)), leather);
            Attach(copper ? "Scout copper hardware" : "Sandstone braided lacing", boot,
                Shared(2520 + style, () => AcademyBootFasteners(style)), fasteners, false, copper ? .29f : 0);
        }

        private static float AcademyBootTop(int style, float depth)
        {
            float fraction = depth / .42f;
            float[] heights = AcademyBootTopProfile(style);
            for (int i = 1; i < AcademyBootDepths.Length; i++)
            {
                if (fraction <= AcademyBootDepths[i])
                {
                    float t = Mathf.InverseLerp(AcademyBootDepths[i - 1], AcademyBootDepths[i], fraction);
                    return Mathf.Lerp(heights[i - 1], heights[i], t) * .17f;
                }
            }
            return heights[heights.Length - 1] * .17f;
        }

        private static Mesh AcademyBootPanels(int style)
        {
            var draft = new Draft();
            bool copper = style == CopperScoutBoot;
            if (copper)
            {
                float y = AcademyBootTop(style, -.105f);
                draft.Box(new Vector3(0, y, -.105f), new Vector3(.204f, .030f, .034f));
                for (int side = -1; side <= 1; side += 2)
                    draft.Stroke(new Vector3(side * .132f, .055f, -.123f),
                        new Vector3(side * .141f, .030f, .073f), .011f);
            }
            else
            {
                // The toe overlay follows the top of the boot as the toe slopes down.
                float rear = AcademyBootTop(style, .116f) + .004f;
                float front = AcademyBootTop(style, .185f) + .004f;
                draft.Quad(new Vector3(-.070f, rear, .116f), new Vector3(-.057f, front, .185f),
                    new Vector3(.057f, front, .185f), new Vector3(.070f, rear, .116f));
                for (int side = -1; side <= 1; side += 2)
                    draft.Stroke(new Vector3(side * .117f, .054f, -.183f),
                        new Vector3(side * .138f, -.010f, -.140f), .012f);
            }

            for (int side = -1; side <= 1; side += 2)
                for (int lug = 0; lug < 3; lug++)
                    draft.Box(new Vector3(side * .146f, -.070f, -.098f + lug * .071f),
                        new Vector3(.018f, .026f, .035f));
            return draft.Finish(copper ? "Copper scout reinforced cuffs and sole" : "Sandstone heel toe and lug overlays");
        }

        private static Mesh AcademyBootFasteners(int style)
        {
            var draft = new Draft();
            bool copper = style == CopperScoutBoot;
            if (copper)
            {
                float y = AcademyBootTop(style, -.105f) + .018f;
                draft.Box(new Vector3(0, y, -.105f), new Vector3(.081f, .015f, .044f));
                for (int row = 0; row < 2; row++)
                {
                    float z = -.019f + row * .052f;
                    float lace = AcademyBootTop(style, z) + .006f;
                    draft.Stroke(new Vector3(-.069f, lace, z), new Vector3(.069f, lace, z), .005f);
                }
            }
            else
            {
                for (int row = 0; row < 3; row++)
                {
                    float z = -.064f + row * .047f;
                    float near = AcademyBootTop(style, z - .014f) + .008f;
                    float far = AcademyBootTop(style, z + .014f) + .008f;
                    draft.Stroke(new Vector3(-.073f, near, z - .014f), new Vector3(.073f, far, z + .014f), .004f);
                    draft.Stroke(new Vector3(.073f, near, z - .014f), new Vector3(-.073f, far, z + .014f), .004f);
                }
            }
            return draft.Finish(copper ? "Copper scout buckle and bars" : "Sandstone cross-laced flax");
        }
    }
}
