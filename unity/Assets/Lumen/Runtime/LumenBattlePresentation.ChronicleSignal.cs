using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class LumenBattlePresentation
    {
        private static void BuildSignalBossBackdrop(CampusMeshDraft stone, CampusMeshDraft ink,
            CampusMeshDraft brass, CampusMeshDraft crystal, CampusMeshDraft backdrop)
        {
            // Two radio masts and paired signal receivers leave the center of the arena open.
            const float socketZ = -2.34f;
            for (int side = -1; side <= 1; side += 2)
            {
                BuildSignalMast(stone, ink, brass, crystal, side);
                BuildSignalSocket(stone, ink, brass, crystal, side * 2.36f, .97f, socketZ);
                BuildSignalSocket(stone, ink, brass, crystal, side * 1.16f, 1.10f, socketZ);

                var near = new Vector3(side * 1.16f, 1.37f, -2.57f);
                var far = new Vector3(side * 2.36f, 1.27f, -2.57f);
                var mast = new Vector3(side * 2.98f, 1.40f, -2.57f);
                SignalRibbon(ink, near, far, .057f);
                SignalRibbon(ink, far, mast, .057f);
                SignalRibbon(brass, near + Vector3.up * .015f + Vector3.forward * .010f,
                    far + Vector3.up * .015f + Vector3.forward * .010f, .021f);
                SignalRibbon(brass, far + Vector3.up * .015f + Vector3.forward * .010f,
                    mast + Vector3.up * .015f + Vector3.forward * .010f, .021f);

                for (int step = 0; step < 5; step++)
                {
                    float x = side * (1.42f + step * .25f);
                    float y = .09f + step * .042f;
                    stone.Box(new Vector3(x, y * .5f, -2.73f),
                        new Vector3(.23f, y, .44f));
                    brass.Box(new Vector3(x, y + .012f, -2.54f),
                        new Vector3(.14f, .010f, .028f));
                }

                for (int building = 0; building < 6; building++)
                {
                    float x = side * (.82f + building * .83f);
                    float height = .66f + .24f * ((building * 3 + 2) % 4);
                    float width = .54f + .12f * (building % 3);
                    float z = -5.7f - building * .11f;
                    Vector3 tower = new Vector3(x, -.83f + height * .5f, z);
                    backdrop.Box(tower, new Vector3(width, height, .29f));
                    backdrop.Box(tower + Vector3.up * (height * .5f + .035f),
                        new Vector3(width + .11f, .08f, .36f));
                    if (building % 2 == 0)
                    {
                        backdrop.Stem(tower + Vector3.up * (height * .5f), .22f, .043f);
                        crystal.Box(tower + new Vector3(0, height * .36f, .151f),
                            new Vector3(.039f, .068f, .01f));
                    }
                }
            }

            // The low relay floor copies the same four-beat rhythm while preserving the open skyline.
            ink.Box(new Vector3(0, -.03f, -3.34f), new Vector3(6.36f, .20f, .53f));
            brass.Box(new Vector3(0, .072f, -3.15f), new Vector3(6.20f, .013f, .028f));
            for (int beat = 0; beat < 4; beat++)
            {
                float x = (beat - 1.5f) * .36f;
                crystal.Rock(new Vector3(x, .15f, -3.10f), new Vector3(.060f, .086f, .052f), .78f);
            }

            var arrowRoot = new Vector3(0, .18f, -3.66f);
            for (int sweep = 0; sweep < 3; sweep++)
            {
                float depth = .22f * sweep;
                var tip = arrowRoot + new Vector3(0, .035f - depth * .13f, .27f + depth);
                var left = arrowRoot + new Vector3(-.38f, -.052f - depth * .13f, depth);
                var right = arrowRoot + new Vector3(.38f, -.052f - depth * .13f, depth);
                SignalRibbon(ink, left, tip, .052f);
                SignalRibbon(ink, tip, right, .052f);
            }
        }

        private static void BuildSignalMast(CampusMeshDraft stone, CampusMeshDraft ink,
            CampusMeshDraft brass, CampusMeshDraft crystal, int side)
        {
            float x = side * 2.98f;
            const float z = -2.67f;
            stone.Box(new Vector3(x, .096f, z), new Vector3(.53f, .20f, .68f));
            brass.Box(new Vector3(x, .204f, z), new Vector3(.50f, .026f, .57f));
            SignalTaper(stone, x, z, .22f, 1.34f, .39f, .26f, .45f);
            SignalTaper(ink, x, z + .230f, .27f, 1.30f, .29f, .15f, .025f);
            for (int panel = 0; panel < 4; panel++)
            {
                float y = .43f + panel * .22f;
                brass.Box(new Vector3(x, y, z + .256f), new Vector3(.029f, .145f, .018f));
                brass.Box(new Vector3(x, y + .077f, z + .262f), new Vector3(.108f, .020f, .020f));
                ink.Box(new Vector3(x + side * .24f, y, z - .12f),
                    new Vector3(.16f, .064f, .32f));
            }
            stone.Box(new Vector3(x, 1.37f, z), new Vector3(.38f, .080f, .54f));
            brass.Box(new Vector3(x, 1.423f, z), new Vector3(.48f, .042f, .60f));
            ink.Box(new Vector3(x, 1.47f, z), new Vector3(.31f, .052f, .38f));
            brass.Stem(new Vector3(x, 1.491f, z), .24f, .051f);
            crystal.Rock(new Vector3(x, 1.72f, z), new Vector3(.078f, .115f, .076f), .8f);
        }

        private static void BuildSignalSocket(CampusMeshDraft stone, CampusMeshDraft ink,
            CampusMeshDraft brass, CampusMeshDraft crystal, float x, float y, float z)
        {
            Vector3 top = new Vector3(x, y + .218f, z - .326f);
            ink.Box(new Vector3(x, .115f, z - .12f), new Vector3(.36f, .226f, .53f));
            stone.Box(new Vector3(x, .245f, z - .12f), new Vector3(.27f, .035f, .40f));
            SignalTaper(stone, x, z - .20f, .26f, y - .245f, .206f, .116f, .182f);
            brass.Box(new Vector3(x, y - .221f, z - .077f), new Vector3(.292f, .045f, .290f));
            ink.Box(top, new Vector3(.37f, .091f, .343f));
            brass.Box(top + new Vector3(0, .040f, 0), new Vector3(.42f, .036f, .394f));

            // Open mouths keep the parent-supplied lamps visible and allow their short lift animation.
            for (int side = -1; side <= 1; side += 2)
            {
                float edge = x + side * .236f;
                var foot = new Vector3(x + side * .146f, y - .191f, z - .026f);
                var shoulder = new Vector3(edge, y - .108f, z - .027f);
                var crown = new Vector3(edge, y + .168f, z - .037f);
                SignalRibbon(brass, foot, shoulder, .026f);
                SignalRibbon(brass, shoulder, crown, .026f);
                SignalRibbon(brass, crown, top + new Vector3(side * .148f, -.021f, .087f), .026f);
                ink.Box(shoulder + Vector3.back * .075f, new Vector3(.072f, .096f, .18f));
                crystal.Rock(crown + new Vector3(0, .012f, .022f), new Vector3(.028f, .062f, .029f), side * .64f);
            }
        }

        private static void SignalRibbon(CampusMeshDraft mesh, Vector3 from, Vector3 to, float width)
        {
            Vector3 tangent = (to - from).normalized;
            Vector3 across = Vector3.Cross(Vector3.forward, tangent) * width * .5f;
            mesh.Quad(from - across, to - across, to + across, from + across, true);
        }

        private static void SignalTaper(CampusMeshDraft mesh, float x, float z, float bottom, float top,
            float baseWidth, float topWidth, float depth)
        {
            Vector3 baseCenter = new Vector3(x, bottom, z);
            Vector3 topCenter = new Vector3(x, top, z);
            float halfDepth = depth * .5f;
            Vector3 b0 = baseCenter + new Vector3(-baseWidth * .5f, 0, halfDepth);
            Vector3 b1 = baseCenter + new Vector3(baseWidth * .5f, 0, halfDepth);
            Vector3 b2 = baseCenter + new Vector3(baseWidth * .5f, 0, -halfDepth);
            Vector3 b3 = baseCenter + new Vector3(-baseWidth * .5f, 0, -halfDepth);
            Vector3 t0 = topCenter + new Vector3(-topWidth * .5f, 0, halfDepth);
            Vector3 t1 = topCenter + new Vector3(topWidth * .5f, 0, halfDepth);
            Vector3 t2 = topCenter + new Vector3(topWidth * .5f, 0, -halfDepth);
            Vector3 t3 = topCenter + new Vector3(-topWidth * .5f, 0, -halfDepth);
            mesh.Quad(b0, b1, t1, t0);
            mesh.Quad(b1, b2, t2, t1);
            mesh.Quad(b2, b3, t3, t2);
            mesh.Quad(b3, b0, t0, t3);
            mesh.Quad(t0, t1, t2, t3);
        }
    }
}
