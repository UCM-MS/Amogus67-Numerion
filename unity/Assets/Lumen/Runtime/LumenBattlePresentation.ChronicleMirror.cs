using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class LumenBattlePresentation
    {
        private static void BuildMirrorBossBackdrop(CampusMeshDraft stone, CampusMeshDraft ink,
            CampusMeshDraft brass, CampusMeshDraft crystal, CampusMeshDraft backdrop)
        {
            ink.Box(new Vector3(0, .085f, -3.02f), new Vector3(9.2f, .20f, 2.04f));
            stone.Box(new Vector3(0, .22f, -3.70f), new Vector3(8.6f, .27f, .77f));
            brass.Box(new Vector3(0, .184f, -2.012f), new Vector3(8.9f, .026f, .038f));

            // The raised center keeps the moving reflection axis below the camera's top edge.
            Vector3 archiveMirror = new Vector3(0, .63f, -2.92f);
            MirrorOctagon(stone, archiveMirror - Vector3.forward * .045f, .99f, .58f, .18f, 0, .20f);
            MirrorOctagon(brass, archiveMirror + Vector3.forward * .065f, .90f, .515f, .135f, .91f, .026f);
            MirrorOctagon(ink, archiveMirror + Vector3.forward * .054f, .84f, .46f, .12f, 0, 0);
            stone.Box(new Vector3(0, .27f, -2.55f), new Vector3(1.22f, .19f, .25f));
            brass.Box(new Vector3(0, .369f, -2.53f), new Vector3(1.08f, .025f, .20f));

            for (int side = -1; side <= 1; side += 2)
            {
                // An axis in the inlay leads from the floor to the vault and repeats across both wings.
                Vector3 near = new Vector3(side * .16f, .203f, -2.04f);
                Vector3 middle = new Vector3(side * .41f, .204f, -2.33f);
                Vector3 far = new Vector3(side * .88f, .205f, -2.86f);
                MirrorFloorTrace(brass, near, middle, .032f);
                MirrorFloorTrace(brass, middle, far, .023f);
                MirrorOctagon(backdrop, new Vector3(side * 2.31f, .87f, -4.49f), 1.80f, .78f, .39f, 0, .38f);
                MirrorOctagon(ink, new Vector3(side * 2.28f, .91f, -4.25f), 1.54f, .64f, .30f, .92f, .13f);

                Vector3 spine = new Vector3(side * 1.20f, .70f, -2.77f);
                stone.Box(spine, new Vector3(.31f, 1.13f, .36f));
                ink.Box(spine + Vector3.forward * .19f, new Vector3(.22f, .84f, .022f));
                brass.Box(spine + Vector3.forward * .206f, new Vector3(.036f, .75f, .018f));
                brass.Box(spine + Vector3.up * .515f, new Vector3(.44f, .08f, .44f));
                MirrorFacet(crystal, spine + new Vector3(0, .55f, .11f), .10f, .14f, .08f);

                for (int bay = 0; bay < 3; bay++)
                {
                    float x = side * (1.81f + bay * .67f);
                    float z = -3.28f - bay * .27f;
                    Vector3 pane = new Vector3(x, .78f - bay * .04f, z);
                    MirrorOctagon(stone, pane, .29f, .43f, .095f, 0, .21f);
                    MirrorOctagon(brass, pane + Vector3.forward * .026f, .243f, .379f, .075f, .89f, .036f);
                    MirrorOctagon(ink, pane + Vector3.forward * .018f, .221f, .349f, .069f, 0, 0);

                    // Split geometric foil. The ambient lighting treats the front and angled faces differently.
                    Vector3 leaf = pane + Vector3.forward * .053f;
                    Vector3 centerline = leaf + new Vector3(0, 0, .055f);
                    Vector3 top = leaf + Vector3.up * .28f;
                    Vector3 bottom = leaf + Vector3.down * .28f;
                    Vector3 left = leaf + Vector3.left * .132f;
                    Vector3 right = leaf + Vector3.right * .132f;
                    CampusMeshDraft leftFoil = side < 0 ? backdrop : stone;
                    CampusMeshDraft rightFoil = side < 0 ? stone : backdrop;
                    leftFoil.Quad(left, bottom, centerline, top);
                    rightFoil.Quad(centerline, bottom, right, top);
                    MirrorFacet(brass, leaf + new Vector3(0, -.02f, .075f), .042f, .064f, .025f);
                    stone.Box(new Vector3(x, .264f, z + .031f), new Vector3(.44f, .105f, .45f));
                }

                Vector3 wing = new Vector3(side * 3.68f, .66f, -3.23f);
                stone.Box(wing, new Vector3(.40f, .99f, .49f));
                brass.Box(wing + new Vector3(0, .50f, .045f), new Vector3(.54f, .085f, .54f));
                MirrorFacet(crystal, wing + new Vector3(0, .57f, .166f), .14f, .17f, .10f);
            }

            // Trapezoidal coving recedes above the side panes and gives the archive a room silhouette.
            backdrop.Quad(new Vector3(-4.88f, .52f, -5.71f), new Vector3(4.88f, .52f, -5.71f),
                new Vector3(3.58f, 1.66f, -5.71f), new Vector3(-3.58f, 1.66f, -5.71f));
            MirrorOctagon(stone, new Vector3(0, .73f, -5.10f), 1.84f, .31f, .26f, .94f, .06f);
        }

        private static void MirrorOctagon(CampusMeshDraft mesh, Vector3 center, float halfWidth, float halfHeight,
            float corner, float inset, float depth)
        {
            var contour = new[]
            {
                new Vector2(-halfWidth + corner, -halfHeight), new Vector2(halfWidth - corner, -halfHeight),
                new Vector2(halfWidth, -halfHeight + corner), new Vector2(halfWidth, halfHeight - corner),
                new Vector2(halfWidth - corner, halfHeight), new Vector2(-halfWidth + corner, halfHeight),
                new Vector2(-halfWidth, halfHeight - corner), new Vector2(-halfWidth, -halfHeight + corner),
            };
            Vector3 rear = Vector3.back * depth;
            for (int i = 0; i < contour.Length; i++)
            {
                Vector2 a = contour[i];
                Vector2 b = contour[(i + 1) % contour.Length];
                Vector3 offsetA = new Vector3(a.x, a.y, 0);
                Vector3 offsetB = new Vector3(b.x, b.y, 0);
                Vector3 frontA = center + offsetA;
                Vector3 frontB = center + offsetB;
                if (inset > 0)
                    mesh.Quad(frontA, frontB, center + offsetB * inset, center + offsetA * inset);
                else
                    mesh.Triangle(center, frontA, frontB);

                if (depth > 0)
                    mesh.Quad(frontB, frontA, frontA + rear, frontB + rear);
            }
        }

        private static void MirrorFacet(CampusMeshDraft mesh, Vector3 center, float width, float height, float depth)
        {
            Vector3 top = center + Vector3.up * height;
            Vector3 bottom = center + Vector3.down * height;
            Vector3 left = center + Vector3.left * width;
            Vector3 right = center + Vector3.right * width;
            Vector3 front = center + Vector3.forward * depth;
            Vector3 back = center + Vector3.back * depth;
            mesh.Triangle(left, bottom, front);
            mesh.Triangle(bottom, right, front);
            mesh.Triangle(right, top, front);
            mesh.Triangle(top, left, front);
            mesh.Triangle(bottom, left, back);
            mesh.Triangle(right, bottom, back);
            mesh.Triangle(top, right, back);
            mesh.Triangle(left, top, back);
        }

        private static void MirrorFloorTrace(CampusMeshDraft mesh, Vector3 a, Vector3 b, float halfWidth)
        {
            Vector3 perpendicular = Vector3.Cross(Vector3.up, b - a).normalized * halfWidth;
            mesh.Quad(a + perpendicular, a - perpendicular, b - perpendicular, b + perpendicular);
        }
    }
}
