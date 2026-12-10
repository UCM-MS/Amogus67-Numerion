using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class LumenBattlePresentation
    {
        private static void BuildTideBossBackdrop(CampusMeshDraft stone, CampusMeshDraft ink,
            CampusMeshDraft brass, CampusMeshDraft crystal, CampusMeshDraft backdrop)
        {
            const float railZ = -2.14f;
            ink.Box(new Vector3(0, -.07f, railZ), new Vector3(15, .22f, .73f));
            stone.Box(new Vector3(0, .13f, railZ - .22f), new Vector3(15, .19f, .27f));
            brass.Box(new Vector3(0, .239f, railZ - .11f), new Vector3(15, .018f, .044f));
            backdrop.Quad(new Vector3(-9, .04f, -5.16f), new Vector3(-9, .04f, -1.98f),
                new Vector3(9, .04f, -1.98f), new Vector3(9, .04f, -5.16f));

            // The chamber is cut out of the coastal cliff. The dry bronze framework stands in front of it.
            for (int i = -4; i <= 4; i++)
            {
                float x = i * 1.65f;
                float height = 1.44f + .23f * Mathf.Sin(i * 2.67f);
                backdrop.Rock(new Vector3(x, .38f, -5.31f),
                    new Vector3(1.04f, height, .54f), .1f + i * .32f);
            }

            DrawTideArch(stone, new Vector3(0, .25f, -3.43f), 1.47f, 1.66f, .31f, 15, 0);
            DrawTideArch(brass, new Vector3(0, .25f, -3.233f), 1.32f, 1.37f, .045f, 24, 0);
            DrawTideArch(crystal, new Vector3(0, .25f, -3.20f), 1.20f, 1.23f, .030f, 8, .25f);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 3; i++)
                {
                    float x = side * (1.56f + i * .86f);
                    float z = -3.39f + .24f * i;
                    float height = 1.22f - .17f * i;
                    TidePier(stone, ink, brass, crystal, x, z, height);
                }

                // The graduated sluice channels bring the quarter motif into the architecture.
                for (int i = 0; i < 5; i++)
                {
                    float x = side * (1.86f + i * .39f);
                    float y = .28f + .058f * i;
                    float z = -2.50f - .053f * i;
                    ink.Box(new Vector3(x, y - .044f, z), new Vector3(.38f, .114f, .58f));
                    stone.Box(new Vector3(x, y, z), new Vector3(.36f, .062f, .57f));
                    brass.Box(new Vector3(x, y + .035f, z + .247f), new Vector3(.31f, .013f, .023f));
                    crystal.Box(new Vector3(x, y + .039f, z), new Vector3(.235f, .012f, .18f));
                }
            }

            stone.Box(new Vector3(0, .17f, -2.73f), new Vector3(1.82f, .25f, .62f));
            ink.Box(new Vector3(0, .13f, -2.407f), new Vector3(1.69f, .123f, .018f));
            brass.Box(new Vector3(0, .307f, -2.72f), new Vector3(1.9f, .028f, .69f));
            for (int i = 0; i <= 4; i++)
            {
                float x = (i - 2) * .34f;
                brass.Box(new Vector3(x, .13f, -2.395f), new Vector3(.018f, .067f, .016f));
            }
        }

        private static void TidePier(CampusMeshDraft stone, CampusMeshDraft ink, CampusMeshDraft brass,
            CampusMeshDraft crystal, float x, float z, float height)
        {
            stone.Box(new Vector3(x, height * .49f, z), new Vector3(.40f, height, .55f));
            ink.Box(new Vector3(x, height * .56f, z + .283f), new Vector3(.221f, height * .69f, .019f));
            brass.Box(new Vector3(x, height + .028f, z), new Vector3(.49f, .064f, .67f));
            brass.Box(new Vector3(x, .14f, z + .29f), new Vector3(.325f, .027f, .040f));
            crystal.Rock(new Vector3(x, height + .123f, z), new Vector3(.105f, .16f, .106f), .5f);
        }

        private static void DrawTideArch(CampusMeshDraft draft, Vector3 center, float inner, float outer,
            float depth, int segments, float gap)
        {
            for (int i = 0; i < segments; i++)
            {
                float a = Mathf.PI * (i + gap * .5f) / segments;
                float b = Mathf.PI * (i + 1 - gap * .5f) / segments;
                Vector3 first = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                Vector3 last = new Vector3(Mathf.Cos(b), Mathf.Sin(b), 0);
                Vector3 c0 = center + first * inner, c1 = center + first * outer;
                Vector3 c2 = center + last * outer, c3 = center + last * inner;
                Vector3 extrusion = Vector3.back * depth;
                draft.Quad(c0, c1, c2, c3);
                draft.Quad(c3, c2, c2 + extrusion, c3 + extrusion);
                draft.Quad(c1, c0, c0 + extrusion, c1 + extrusion);
                draft.Quad(c0, c3, c3 + extrusion, c0 + extrusion);
                draft.Quad(c2, c1, c1 + extrusion, c2 + extrusion);
            }
        }
    }
}
