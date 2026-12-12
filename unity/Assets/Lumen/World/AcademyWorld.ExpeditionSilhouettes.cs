using UnityEngine;
using UnityEngine.Rendering;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        private sealed partial class Builder
        {
            private static readonly Mesh[,] expeditionVistaMeshes = new Mesh[3, 5];
            private static readonly string[] expeditionVistaNames = { "Tidal mill", "Broken survey aqueduct", "Observatory signal crown" };
            private static readonly Color VistaBrass = new Color(.77f, .55f, .29f);
            private static readonly Color[] VistaRock =
            {
                new Color(.29f, .47f, .47f), new Color(.57f, .48f, .39f), new Color(.34f, .39f, .52f)
            };
            private static readonly Color[] VistaStone =
            {
                new Color(.74f, .83f, .73f), new Color(.87f, .76f, .55f), new Color(.74f, .79f, .81f)
            };
            private static readonly Color[] VistaGlaze =
            {
                new Color(.34f, .78f, .74f), new Color(.81f, .56f, .32f), new Color(.48f, .76f, .91f)
            };

            private static void BuildExpeditionVista(Transform island, int index)
            {
                if (!expeditionVistaMeshes[index, 0]) DraftExpeditionVista(index);
                Transform vista = MathGroup("Expedition vista / " + expeditionVistaNames[index], island,
                    new Vector3(0, 0, index == 2 ? -16.35f : 16.10f));
                if (index == 2) vista.localRotation = Quaternion.Euler(0, 180, 0);

                AddVistaMesh(vista, index, 0, "Faceted offshore terraces", VistaRock[index], 0, .18f);
                AddVistaMesh(vista, index, 1, "Limestone and structural bands", VistaStone[index], 0, .30f);
                AddVistaMesh(vista, index, 2, "Bronze joinery and weathered ribs", VistaBrass, .26f, .38f);
                AddVistaMesh(vista, index, 3, "Glazed highlights", VistaGlaze[index], .08f, .53f, .08f);
                if (index != 1)
                {
                    var rotor = AddVistaMesh(vista, index, 4, "Turning instrument", index == 0 ? VistaBrass : VistaGlaze[index],
                        .18f, .49f, .10f);
                    rotor.localPosition = index == 0 ? new Vector3(-.60f, 4.10f, -.08f) : new Vector3(-3.2f, 5.5f, -.65f);
                    rotor.gameObject.AddComponent<ExpeditionInstrumentMotion>().DegreesPerSecond = index == 0 ? 13 : -4;
                }
            }

            private static Transform AddVistaMesh(Transform parent, int index, int piece, string name, Color tint,
                float metallic, float smoothness, float glow = 0)
            {
                var part = MathGroup(name, parent, Vector3.zero);
                part.gameObject.AddComponent<MeshFilter>().sharedMesh = expeditionVistaMeshes[index, piece];
                var renderer = part.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = LumenMaterials.Get("expedition-vista-" + index + "-" + piece, tint, metallic, smoothness, glow);
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                return part;
            }

            private static void DraftExpeditionVista(int index)
            {
                var rock = new CampusMeshDraft();
                var stone = new CampusMeshDraft();
                var metal = new CampusMeshDraft();
                var glaze = new CampusMeshDraft();
                var rotor = new CampusMeshDraft();
                switch (index)
                {
                    case 0: DraftTidalMill(rock, stone, metal, glaze, rotor); break;
                    case 1: DraftSurveyAqueduct(rock, stone, metal, glaze); break;
                    case 2: DraftSignalCrown(rock, stone, metal, glaze, rotor); break;
                }
                expeditionVistaMeshes[index, 0] = rock.ToMesh("Offshore rock " + index);
                expeditionVistaMeshes[index, 1] = stone.ToMesh("Vista stone " + index);
                expeditionVistaMeshes[index, 2] = metal.ToMesh("Vista brass " + index);
                expeditionVistaMeshes[index, 3] = glaze.ToMesh("Vista enamel " + index);
                if (index != 1) expeditionVistaMeshes[index, 4] = rotor.ToMesh("Vista rotor " + index);
            }

            private static void DraftTidalMill(CampusMeshDraft rock, CampusMeshDraft stone, CampusMeshDraft metal,
                CampusMeshDraft glaze, CampusMeshDraft rotor)
            {
                // Sculpted reefs are beyond the walkable shore. The opening stays legible through the wheel.
                VistaStack(rock, new Vector3(-2.92f, 0, .13f), new Vector2(2.7f, 2.35f), -11, 1.55f, .52f, 1);
                VistaStack(rock, new Vector3(2.3f, 0, .68f), new Vector2(2.7f, 2.3f), -10.4f, .94f, .57f, 2);
                VistaStack(rock, new Vector3(5.25f, 0, 2.4f), new Vector2(2.2f, 1.93f), -11.8f, -1.8f, .47f, 7);
                VistaStack(stone, new Vector3(-.60f, 0, .06f), new Vector2(4.0f, 1.75f), -.45f, .85f, .80f, 3);

                for (int side = -1; side <= 1; side += 2)
                {
                    float x = -.60f + side * 2.22f;
                    VistaStack(stone, new Vector3(x, 0, .34f), new Vector2(.66f, .86f), .80f, 5.85f, .57f, side + 3);
                    stone.Box(new Vector3(x, 5.82f, .34f), new Vector3(1.05f, .25f, 1.40f));
                    metal.Box(new Vector3(x, 5.96f, .34f), new Vector3(1.12f, .08f, 1.44f));
                    glaze.Box(new Vector3(x, 5.15f, -.207f), new Vector3(.21f, .62f, .07f));
                    VistaRib(metal, new Vector3(x, 2.1f, -.3f), new Vector3(x, 4.85f, -.17f), .085f, .10f);
                    VistaRib(metal, new Vector3(x, 4.10f, -.12f), new Vector3(-.60f, 4.10f, -.10f), .17f, .29f);
                }
                Vector3 center = new Vector3(-.60f, 4.10f, -.17f);
                VistaBand(glaze, center, 1.88f, 1.97f, 0, 24);
                VistaBand(rotor, Vector3.zero, 1.16f, 1.32f, 0, 24);
                VistaBand(rotor, new Vector3(0, 0, -.05f), 1.64f, 1.83f, 0, 24);
                VistaBand(rotor, new Vector3(0, 0, -.06f), .19f, .36f, 0, 12);
                for (int part = 0; part < 8; part++)
                {
                    float yaw = part * Mathf.PI / 4;
                    Vector3 radial = new Vector3(Mathf.Sin(yaw), Mathf.Cos(yaw), 0);
                    VistaRib(rotor, radial * .29f, radial * 1.68f, .115f, .14f);
                    Vector3 paddle = radial * 1.79f;
                    Vector3 tangent = new Vector3(radial.y, -radial.x, 0) * .21f;
                    VistaRib(rotor, paddle - tangent, paddle + tangent, .24f, .24f);
                }

                // Variant-height falls distinguish open channels from masonry at a distance.
                for (int fall = 0; fall < 3; fall++)
                {
                    float x = .42f + fall * .46f;
                    float end = -6.15f - fall * .95f;
                    float z = -1.86f - fall * .017f;
                    glaze.Quad(new Vector3(x - .12f, .90f, z), new Vector3(x + .17f, .90f, z),
                        new Vector3(x + .29f, end, z - .98f), new Vector3(x - .035f, end, z - .98f), true);
                }
            }

            private static void DraftSurveyAqueduct(CampusMeshDraft rock, CampusMeshDraft stone, CampusMeshDraft metal,
                CampusMeshDraft glaze)
            {
                VistaStack(rock, new Vector3(-5.4f, 0, -.18f), new Vector2(3.6f, 2.42f), -12, 2.16f, .52f, 4);
                VistaStack(rock, new Vector3(5.05f, 0, .63f), new Vector2(3.3f, 2.57f), -12.2f, 1.15f, .62f, 8);
                VistaStack(rock, new Vector3(7.5f, 0, 3.75f), new Vector2(3.0f, 2.95f), -11.5f, -1.0f, .59f, 5);

                Vector3 leftFoot = new Vector3(-5.4f, 2.05f, -.35f);
                Vector3 rightFoot = new Vector3(5.02f, 1.05f, -.12f);
                Vector3 keystone = new Vector3(.28f, 8.05f, .15f);
                VistaRib(stone, leftFoot, keystone, .92f, 1.52f);
                VistaRib(stone, rightFoot, new Vector3(1.35f, 6.47f, .15f), .92f, 1.52f);
                VistaRib(metal, leftFoot + new Vector3(.63f, .18f, -.81f),
                    keystone + new Vector3(-.12f, -.28f, -.81f), .10f, .07f);
                VistaRib(metal, rightFoot + new Vector3(-.50f, .32f, -.81f),
                    new Vector3(1.37f, 6.31f, -.66f), .10f, .07f);
                VistaRib(stone, new Vector3(-6.8f, -.12f, 1.28f), new Vector3(-4.46f, 5.99f, 1.36f), .60f, .96f);
                VistaRib(stone, new Vector3(6.35f, -.65f, 2.1f), new Vector3(3.94f, 4.35f, 2.4f), .64f, 1.20f);

                for (int block = 0; block < 5; block++)
                {
                    float t = (block + 1f) / 6;
                    Vector3 at = Vector3.Lerp(leftFoot, keystone, t) + new Vector3(.1f, .18f, -.80f);
                    VistaRib(metal, at - new Vector3(.23f, .28f, 0), at + new Vector3(.23f, .28f, 0), .064f, .15f);
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 footing = side < 0 ? leftFoot : rightFoot;
                    glaze.Rock(footing + new Vector3(-side * .59f, .15f, -.65f), new Vector3(.33f, .87f, .37f), side * .57f);
                    glaze.Rock(footing + new Vector3(side * 1.03f, -.12f, -.58f), new Vector3(.23f, .54f, .26f), side * .76f);
                }
                glaze.Rock(keystone + new Vector3(-.18f, .04f, -.68f), new Vector3(.38f, .65f, .31f), .26f);
            }

            private static void DraftSignalCrown(CampusMeshDraft rock, CampusMeshDraft stone, CampusMeshDraft metal,
                CampusMeshDraft glaze, CampusMeshDraft rotor)
            {
                VistaStack(rock, new Vector3(-3.2f, 0, -.30f), new Vector2(4.1f, 2.7f), -12.6f, 1.25f, .56f, 6);
                VistaStack(rock, new Vector3(2.3f, 0, 1.83f), new Vector2(3.15f, 2.45f), -11.1f, .05f, .48f, 3);
                VistaStack(rock, new Vector3(6.45f, 0, 3.2f), new Vector2(2.5f, 1.83f), -8, -2.25f, .51f, 4);

                Vector3 crown = new Vector3(-3.2f, 0, -.65f);
                VistaStack(stone, crown, new Vector2(1.88f, 1.10f), .10f, 3.00f, .61f, 0);
                VistaStack(metal, crown, new Vector2(1.66f, 1.17f), 2.96f, 3.25f, .82f, 0);
                VistaStack(stone, crown, new Vector2(1.32f, 1.22f), 3.18f, 3.72f, .71f, 0);
                VistaStack(stone, new Vector3(2.15f, 0, 1.80f), new Vector2(1.46f, 1.24f), -.42f, 3.0f, .51f, 8);
                Vector3 hub = crown + Vector3.up * 5.5f;
                VistaRib(metal, crown + new Vector3(-1.30f, 2.95f, -.20f), hub + new Vector3(-.23f, -.21f, .055f), .14f, .23f);
                VistaRib(metal, crown + new Vector3(1.30f, 2.95f, -.20f), hub + new Vector3(.23f, -.21f, .055f), .14f, .23f);
                VistaBand(metal, hub, 1.72f, 1.98f, 0, 32);
                VistaBand(rotor, Vector3.back * .10f, 1.42f, 1.56f, 0, 24);
                VistaBand(rotor, Vector3.back * .115f, .61f, .66f, 0, 16);
                for (int i = 0; i < 6; i++)
                {
                    float a = Mathf.PI * i / 3;
                    Vector3 mark = new Vector3(Mathf.Sin(a), Mathf.Cos(a), -.025f);
                    VistaRib(rotor, mark * .66f, mark * 1.42f, .07f, .08f);
                    VistaRib(glaze, hub + mark * 1.80f, hub + mark * 2.08f, .105f, .12f);
                }
                glaze.Rock(hub - Vector3.forward * .12f, new Vector3(.33f, .55f, .34f), .38f);
                stone.Box(new Vector3(2.10f, 2.6f, 1.52f), new Vector3(1.60f, .34f, 1.2f));
                glaze.Box(new Vector3(2.1f, 2.73f, .888f), new Vector3(.94f, .32f, .069f));
                VistaRib(metal, new Vector3(2.08f, 2.85f, 1.55f), new Vector3(2.9f, 4.85f, 1.82f), .20f, .32f);
            }

            private static void VistaStack(CampusMeshDraft draft, Vector3 p, Vector2 width, float low, float high, float taper, int seed)
            {
                const int sides = 8;
                Vector3 Ring(int edge, float y, float scale)
                {
                    float phase = Mathf.PI * 2 * edge / sides;
                    float wobble = 1 + .12f * Mathf.Sin(seed + (edge % sides) * 2.4f);
                    return p + new Vector3(width.x * Mathf.Cos(phase) * scale * wobble + (scale - 1) * width.x * .17f, y,
                        width.y * Mathf.Sin(phase) * scale * wobble);
                }
                float shoulder = Mathf.Lerp(low, high, .71f);
                for (int i = 0; i < sides; i++)
                {
                    Vector3 foot = Ring(i, low, .58f), nextFoot = Ring(i + 1, low, .58f);
                    Vector3 rim = Ring(i, shoulder, 1), nextRim = Ring(i + 1, shoulder, 1);
                    Vector3 top = Ring(i, high, taper), nextTop = Ring(i + 1, high, taper);
                    draft.Quad(foot, rim, nextRim, nextFoot);
                    draft.Quad(rim, top, nextTop, nextRim);
                    draft.Triangle(p + Vector3.up * high, nextTop, top);
                }
            }

            private static void VistaRib(CampusMeshDraft draft, Vector3 from, Vector3 to, float width, float depth)
            {
                Vector3 span = to - from;
                Vector3 edge = new Vector3(-span.y, span.x, 0).normalized * (width * .5f);
                Vector3 thick = Vector3.forward * (depth * .5f);
                Vector3 a = from - edge - thick, b = from + edge - thick;
                Vector3 c = to + edge - thick, d = to - edge - thick;
                draft.Quad(a, b, c, d);
                draft.Quad(d + thick * 2, c + thick * 2, b + thick * 2, a + thick * 2);
                draft.Quad(a, d, d + thick * 2, a + thick * 2);
                draft.Quad(b, b + thick * 2, c + thick * 2, c);
                draft.Quad(a, a + thick * 2, b + thick * 2, b);
                draft.Quad(d, c, c + thick * 2, d + thick * 2);
            }

            private static void VistaBand(CampusMeshDraft draft, Vector3 center, float inner, float outer, float offset, int segments)
            {
                for (int i = 0; i < segments; i++)
                {
                    float a = offset + 2 * Mathf.PI * i / segments;
                    float b = offset + 2 * Mathf.PI * (i + 1) / segments;
                    var from = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0);
                    var to = new Vector3(Mathf.Sin(b), Mathf.Cos(b), 0);
                    draft.Quad(center + from * inner, center + from * outer, center + to * outer, center + to * inner, true);
                }
            }
        }
    }

    public sealed class ExpeditionInstrumentMotion : MonoBehaviour
    {
        public float DegreesPerSecond { get; set; }

        private void Update()
        {
            if (WorldAnimation.Frozen) return;
            transform.Rotate(0, 0, DegreesPerSecond * Mathf.Min(Time.deltaTime, .05f), Space.Self);
        }
    }
}
