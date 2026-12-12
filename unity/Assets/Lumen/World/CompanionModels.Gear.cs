using UnityEngine;

namespace Lumen.World
{
    public static partial class CompanionModels
    {
        private static readonly Color ScarfThread = new Color(.94f, .82f, .58f);
        private static readonly Color CrownFiligree = new Color(.98f, .87f, .53f);
        private static readonly Color CrownMetal = new Color(.78f, .56f, .24f);
        private static readonly Mesh[] ScarfBands = new Mesh[MaximumVisualId];
        private static readonly Mesh[] ScarfSeams = new Mesh[MaximumVisualId];
        private static readonly Mesh[] ScarfFolds = new Mesh[MaximumVisualId];
        private static readonly Mesh[] ScarfFoldSeams = new Mesh[MaximumVisualId];
        private static readonly Mesh[] Circlets = new Mesh[MaximumVisualId];
        private static readonly Mesh[] CircletEtching = new Mesh[MaximumVisualId];

        private readonly struct CollarFit
        {
            public readonly float Y, Center, Width, Depth, Height, Drop;
            public readonly bool Angular;

            public CollarFit(float y, float center, float width, float depth, float height, float drop, bool angular = false)
            { Y = y; Center = center; Width = width; Depth = depth; Height = height; Drop = drop; Angular = angular; }
        }

        private readonly struct CircletFit
        {
            public readonly float Y, Center, Width, Depth, Peak;

            public CircletFit(float y, float center, float width, float depth, float peak)
            { Y = y; Center = center; Width = width; Depth = depth; Peak = peak; }
        }

        // The rings are authored against each body cross-section. Shallow bands keep fingers,
        // wings and a retracting turtle head away from their forward fold.
        private static readonly CollarFit[] Collars = {
            new CollarFit(-.094f, .032f, .298f, .333f, .086f, .149f), // Iskra
            new CollarFit(.094f, .007f, .287f, .262f, .064f, .130f, true), // Volt
            new CollarFit(-.190f, .006f, .292f, .283f, .076f, .127f), // Astra
            new CollarFit(-.143f, .000f, .389f, .362f, .064f, .135f), // Zlomko
            new CollarFit(-.081f, .020f, .289f, .354f, .077f, .138f), // Percenta
            new CollarFit(-.087f, -.071f, .371f, .352f, .075f, .142f, true), // Rovnik
            new CollarFit(-.208f, .133f, .326f, .290f, .067f, .101f), // Geora
            new CollarFit(-.121f, .054f, .241f, .262f, .057f, .102f), // Prizma
            new CollarFit(-.132f, .121f, .283f, .347f, .062f, .124f), // Datax
            new CollarFit(.002f, .006f, .264f, .269f, .062f, .138f), // Ratio
            new CollarFit(-.099f, -.016f, .337f, .352f, .063f, .155f), // Machor
            new CollarFit(-.164f, .015f, .293f, .359f, .052f, .115f), // Kvapka
            new CollarFit(-.128f, -.016f, .263f, .346f, .055f, .136f), // Iskrovec
            new CollarFit(-.112f, -.012f, .301f, .356f, .053f, .137f), // Krysolit
        };

        // Open-front circlets fit between horns, ears and antennae. The miniature Geora
        // circlet follows the existing extending head rather than the shell.
        private static readonly CircletFit[] Foreheads = {
            new CircletFit(.385f, .266f, .188f, .195f, .104f),
            new CircletFit(.437f, .372f, .245f, .015f, .117f),
            new CircletFit(.352f, .292f, .129f, .042f, .108f),
            new CircletFit(.127f, .158f, .196f, .139f, .122f),
            new CircletFit(.464f, .292f, .137f, .201f, .121f),
            new CircletFit(.343f, .284f, .182f, .228f, .133f),
            new CircletFit(.142f, .516f, .124f, .122f, .087f),
            new CircletFit(.163f, .173f, .134f, .118f, .118f),
            new CircletFit(.188f, .401f, .122f, .129f, .103f),
            new CircletFit(.431f, .183f, .119f, .170f, .105f),
            new CircletFit(.352f, .253f, .224f, .235f, .101f),
            new CircletFit(.259f, .266f, .250f, .197f, .090f),
            new CircletFit(.259f, .237f, .200f, .213f, .088f),
            new CircletFit(.305f, .268f, .212f, .219f, .105f),
        };

        private static void BuildGear(Transform rig, CompanionModelMotion motion, int style, Color accent, int gear)
        {
            int index = style - 1;
            if (gear == 1) BuildScarf(rig, motion, index, accent);
            else if (gear == 2) BuildCirclet(rig, motion.HeadRig, index, accent);
        }

        private static void BuildScarf(Transform rig, CompanionModelMotion motion, int index, Color accent)
        {
            var fit = Collars[index];
            var collar = Pivot("Companion expedition scarf", rig, 0, fit.Y, fit.Center);
            Color cloth = Color.Lerp(new Color(.09f, .21f, .29f), accent, .73f);
            if (!ScarfBands[index])
            {
                var band = new CampusMeshDraft();
                var seams = new CampusMeshDraft();
                for (int i = 0; i < 24; i++)
                {
                    float a = i * Mathf.PI / 12f;
                    float b = (i + 1) * Mathf.PI / 12f;
                    band.Quad(CollarPoint(fit, a, -.5f), CollarPoint(fit, b, -.5f),
                        CollarPoint(fit, b, .5f), CollarPoint(fit, a, .5f), true);
                    seams.Quad(CollarPoint(fit, a, -.35f, .003f), CollarPoint(fit, b, -.35f, .003f),
                        CollarPoint(fit, b, -.26f, .003f), CollarPoint(fit, a, -.26f, .003f));
                }
                ScarfBands[index] = band.ToMesh("fitted expedition collar");
                ScarfSeams[index] = seams.ToMesh("fitted woven collar border");
                ScarfFolds[index] = ScarfFold(fit, false);
                ScarfFoldSeams[index] = ScarfFold(fit, true);
            }
            WearMesh("Woven collar", collar, ScarfBands[index], cloth);
            WearMesh("Woven edging", collar, ScarfSeams[index], ScarfThread);

            var point = CollarPoint(fit, .20f, -.28f, .019f);
            var fold = Pivot("Companion scarf pennant", collar, point.x, point.y, point.z);
            WearMesh("Shaped neckerchief", fold, ScarfFolds[index], cloth);
            WearMesh("Stitched neckerchief", fold, ScarfFoldSeams[index], ScarfThread);
            D("Academy scarf clasp", fold, 0, .015f, .015f, .078f, .071f, .032f, CrownFiligree);
            motion.Sway(fold, Vector3.forward, 5f, 2.15f, index * .51f);
        }

        private static Vector3 CollarPoint(CollarFit fit, float angle, float height, float additional = 0)
        {
            float x = Mathf.Sin(angle), z = Mathf.Cos(angle);
            if (fit.Angular)
            {
                x = Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), .20f);
                z = Mathf.Sign(z) * Mathf.Pow(Mathf.Abs(z), .20f);
            }
            return new Vector3(x * (fit.Width + additional), height * fit.Height - .013f * z,
                z * (fit.Depth + additional));
        }

        private static Mesh ScarfFold(CollarFit fit, bool stitch)
        {
            var fabric = new CampusMeshDraft();
            float width = Mathf.Min(.076f, fit.Width * .29f);
            var left = new Vector3(-width, .007f, .012f);
            var ridge = new Vector3(.006f, -.032f, .039f);
            var right = new Vector3(width, .003f, .011f);
            var hem = new Vector3(width * .29f, -fit.Drop, .026f);
            if (!stitch)
            {
                fabric.Triangle(left, hem, ridge, true);
                fabric.Triangle(ridge, hem, right, true);
            }
            else
            {
                Vector3 face = Vector3.forward * .003f;
                Vector3 first = Vector3.Lerp(left, hem, .68f), last = Vector3.Lerp(right, hem, .68f);
                Vector3 seam = Vector3.Lerp(ridge, hem, .59f);
                fabric.Quad(first + face, seam + face, seam + face + Vector3.down * .009f, first + face + Vector3.down * .009f, true);
                fabric.Quad(seam + face, last + face, last + face + Vector3.down * .009f, seam + face + Vector3.down * .009f, true);
            }
            return fabric.ToMesh(stitch ? "woven pennant stitch" : "shaped expedition neckerchief");
        }

        private static void BuildCirclet(Transform rig, Transform head, int index, Color accent)
        {
            var fit = Foreheads[index];
            var circlet = Pivot("Companion earned crown", rig, 0, fit.Y, fit.Center);
            if (head) circlet.SetParent(head, true);
            if (!Circlets[index])
            {
                var baseMetal = new CampusMeshDraft();
                var detail = new CampusMeshDraft();
                for (int i = 0; i < 16; i++)
                {
                    float a = (-75 + i * 9.375f) * Mathf.Deg2Rad;
                    float b = (-75 + (i + 1) * 9.375f) * Mathf.Deg2Rad;
                    baseMetal.Quad(CrownPoint(fit, a, false), CrownPoint(fit, b, false), CrownPoint(fit, b, true), CrownPoint(fit, a, true), true);
                    var aTrim = CrownPoint(fit, a, false) + new Vector3(0, .012f, .003f);
                    var bTrim = CrownPoint(fit, b, false) + new Vector3(0, .012f, .003f);
                    detail.Quad(aTrim, bTrim, bTrim + Vector3.up * .008f, aTrim + Vector3.up * .008f);
                }
                Circlets[index] = baseMetal.ToMesh("shaped hand-hammered diadem");
                CircletEtching[index] = detail.ToMesh("crown filigree seam");
            }
            WearMesh("Hammered crown band", circlet, Circlets[index], CrownMetal, .48f);
            WearMesh("Crown filigree", circlet, CircletEtching[index], CrownFiligree, .30f);

            Color enamel = Color.Lerp(accent, new Color(.41f, .85f, .88f), .48f);
            D("Companion crown jewel", circlet, 0, fit.Peak * .76f, fit.Depth + .018f,
                fit.Width * .39f, fit.Peak * .70f, .048f, enamel);
            for (int side = -1; side <= 1; side += 2)
                D("Crown filigree stud", circlet, side * fit.Width * .55f, .038f, fit.Depth * .85f + .015f,
                    .032f, .037f, .026f, CrownFiligree);
        }

        private static Vector3 CrownPoint(CircletFit fit, float angle, bool top)
        {
            float x = Mathf.Sin(angle);
            float elevation = top ? .035f + fit.Peak * Mathf.Pow(1 - Mathf.Abs(x), 4) : 0f;
            return new Vector3(fit.Width * x, elevation - .016f * Mathf.Abs(x), fit.Depth * Mathf.Cos(angle));
        }

        private static void WearMesh(string name, Transform parent, Mesh mesh, Color color, float metallic = 0)
        {
            var attachment = new GameObject(name).transform;
            attachment.SetParent(parent, false);
            attachment.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = attachment.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = LumenMaterials.Get("companion-gear-" + ColorUtility.ToHtmlStringRGB(color), color, metallic, .38f);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
