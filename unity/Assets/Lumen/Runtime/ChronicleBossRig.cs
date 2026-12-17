using System.Collections.Generic;
using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    /// <summary>Articulated original chapter models, driven by the same confirmed combat clock as the companion rig.</summary>
    internal sealed class ChronicleBossRig
    {
        private readonly Transform body, left, right, crest;
        private readonly int chapter;
        internal Transform Root { get; }

        private ChronicleBossRig(Transform parent, int chapter, string name, Vector3 wingAnchor, Vector3 crestAnchor)
        {
            this.chapter = chapter;
            Root = Joint(parent, name, Vector3.zero);
            body = Joint(Root, "Main articulated casing", Vector3.zero);
            left = Joint(body, "Left articulated panel", wingAnchor);
            right = Joint(body, "Right articulated panel", new Vector3(-wingAnchor.x, wingAnchor.y, wingAnchor.z));
            crest = Joint(body, "Articulated crest", crestAnchor);
        }

        internal static ChronicleBossRig Build(Transform parent, int chapter, string species, List<Mesh> ownedMeshes)
        {
            ChronicleBossRig rig = (chapter, species) switch
            {
                (2, "prizma") => new ChronicleBossRig(parent, chapter, "Strážca prahu – kryštálový obal", new Vector3(-.43f, .80f, 0), new Vector3(0, 1.12f, -.19f)),
                (3, "kvapka") => new ChronicleBossRig(parent, chapter, "Prílivník – Strážca priehrady", new Vector3(-.50f, .71f, 0), new Vector3(0, 1.39f, 0)),
                (4, "geora") => new ChronicleBossRig(parent, chapter, "Zrkadlový kartograf", new Vector3(-.48f, .88f, 0), new Vector3(0, .88f, -.20f)),
                (5, "datax") => new ChronicleBossRig(parent, chapter, "Počtár ozvien", new Vector3(-.45f, .70f, 0), new Vector3(0, 1.14f, 0)),
                _ => null,
            };
            if (rig == null) return null;
            switch (chapter)
            {
                case 2: rig.BuildThreshold(ownedMeshes); break;
                case 3: rig.BuildTide(ownedMeshes); break;
                case 4: rig.BuildMirror(ownedMeshes); break;
                case 5: rig.BuildSignal(ownedMeshes); break;
            }
            rig.Pose(0, 0, 0, 0, false, true);
            return rig;
        }

        internal void Pose(float time, float strike, float recoil, float brace, bool defeated, bool still)
        {
            float phase = still ? 0 : time;
            float pulse = still || defeated ? 0 : Mathf.Sin(phase * 2.20f);
            float motionStrike = still ? 0 : strike;
            float motionRecoil = still ? 0 : recoil;
            float motionBrace = still ? 0 : brace;
            body.localPosition = new Vector3(0, defeated ? -.12f : pulse * .028f + motionStrike * .09f, 0);
            body.localRotation = Quaternion.Euler(motionStrike * -14 + motionRecoil * 10, pulse * 2,
                defeated ? -18 : motionRecoil * -11);
            float spread = defeated ? -32 : motionStrike * 28 - motionBrace * 23;
            float flap = pulse * (chapter == 3 ? 7 : 4);
            left.localRotation = Quaternion.Euler(-motionStrike * 12, motionBrace * 12, -spread + flap);
            right.localRotation = Quaternion.Euler(-motionStrike * 12, -motionBrace * 12, spread - flap);
            crest.localRotation = chapter switch
            {
                2 => Quaternion.Euler(0, pulse * 12, phase * 35 + motionStrike * 20),
                3 => Quaternion.Euler(pulse * 6, phase * 24 + motionStrike * 58, 0),
                4 => Quaternion.Euler(pulse * 8, motionStrike * 78 - motionBrace * 32, phase * -31),
                _ => Quaternion.Euler(-motionStrike * 22, phase * 46 + motionBrace * 30, pulse * 6),
            };
        }

        private void BuildThreshold(List<Mesh> meshes)
        {
            var shell = Color("#403656"); var metal = Color("#E3A976"); var heart = Color("#FF91CE");
            var plating = new CampusMeshDraft();
            Diamond(plating, new Vector3(0, .63f, 0), .43f, .36f, .45f, .56f, 5, Mathf.PI / 5);
            Diamond(plating, new Vector3(0, 1.08f, -.04f), .31f, .28f, .44f, .22f, 5, Mathf.PI / 5);
            Put(body, "Obsidian crystal shell", plating, shell, meshes);

            var rivets = new CampusMeshDraft();
            Diamond(rivets, new Vector3(0, .91f, .34f), .19f, .045f, .20f, .20f, 4, Mathf.PI * .25f);
            for (int side = -1; side <= 1; side += 2)
                Diamond(rivets, new Vector3(side * .275f, .52f, .29f), .038f, .024f, .16f, .10f, 4, 0);
            Put(body, "Rose-gold clasps", rivets, metal, meshes, .34f);

            var jewel = new CampusMeshDraft();
            Diamond(jewel, new Vector3(0, .91f, .397f), .108f, .063f, .129f, .129f, 4, Mathf.PI * .25f);
            Put(body, "Glowing threshold sigil", jewel, heart, meshes, .1f, .65f);
            AddBlades(meshes, shell, metal, heart, .16f, .445f, .35f);
            var halo = new CampusMeshDraft();
            Arc(halo, .50f, .555f, 4, .77f, Mathf.PI / 4);
            Diamond(halo, new Vector3(0, .61f, 0), .050f, .06f, .086f, .07f, 4, 0);
            Put(crest, "Fractured keeper aureole", halo, heart, meshes, .23f, .43f);
        }

        private void BuildTide(List<Mesh> meshes)
        {
            var enamel = Color("#237D83"); var brass = Color("#DCA578"); var spray = Color("#9FF9DC");
            var hull = new CampusMeshDraft();
            Lathe(hull, Vector3.zero, 10, .74f, (.095f, .24f), (.19f, .43f), (.41f, .54f), (.90f, .56f),
                (1.13f, .47f), (1.31f, .29f), (1.38f, .16f));
            Put(body, "Glazed pressure vessel", hull, enamel, meshes, .18f);
            var rib = new CampusMeshDraft();
            Lathe(rib, Vector3.zero, 10, .77f, (.39f, .558f), (.445f, .564f), (.491f, .558f));
            Lathe(rib, Vector3.zero, 10, .76f, (1.14f, .466f), (1.18f, .461f), (1.212f, .436f));
            for (int slot = 0; slot < 3; slot++)
                rib.Box(new Vector3((slot - 1) * .108f, .53f, .404f), new Vector3(.058f, .20f, .025f));
            Put(body, "Cast brass bands and intake", rib, brass, meshes, .44f);
            var dial = new CampusMeshDraft();
            Diamond(dial, new Vector3(0, .89f, .410f), .187f, .073f, .21f, .19f, 6, 0);
            for (int side = -1; side <= 1; side += 2)
                Diamond(dial, new Vector3(side * .322f, .97f, .352f), .064f, .044f, .079f, .049f, 4, .43f);
            Put(body, "Water level lens", dial, spray, meshes, .17f, .53f);

            for (int side = -1; side <= 1; side += 2)
            {
                var pivot = side < 0 ? left : right;
                var paddle = new CampusMeshDraft();
                Diamond(paddle, new Vector3(side * .235f, -.11f, 0), .28f, .19f, .32f, .45f, 5, 0);
                Put(pivot, "Tidegate paddle", paddle, enamel, meshes, .25f);
                var edge = new CampusMeshDraft();
                Diamond(edge, new Vector3(side * .255f, -.08f, .165f), .145f, .038f, .23f, .32f, 4, .29f);
                Put(pivot, "Polished paddle face", edge, brass, meshes, .40f);
            }
            var valve = new CampusMeshDraft();
            Lathe(valve, Vector3.zero, 8, 1, (0, .153f), (.09f, .15f), (.12f, .29f), (.17f, .30f), (.19f, .23f));
            for (int i = 0; i < 4; i++)
            {
                float angle = Mathf.PI * .5f * i;
                var point = new Vector3(Mathf.Sin(angle) * .31f, .145f, Mathf.Cos(angle) * .31f);
                valve.Box(point, new Vector3(.089f, .11f, .089f));
            }
            Put(crest, "Pressure regulator wheel", valve, brass, meshes, .42f);
        }

        private void BuildMirror(List<Mesh> meshes)
        {
            var frame = Color("#7760AA"); var rim = Color("#F2CCA5"); var prism = Color("#C8BCFF");
            var casework = new CampusMeshDraft();
            Diamond(casework, new Vector3(0, .76f, -.025f), .32f, .28f, .77f, .69f, 4, .29f);
            Diamond(casework, new Vector3(0, .39f, -.12f), .41f, .25f, .26f, .32f, 4, .42f);
            Put(body, "Obelisk hinge", casework, frame, meshes, .23f);
            var setting = new CampusMeshDraft();
            Diamond(setting, new Vector3(0, .90f, .264f), .226f, .069f, .49f, .41f, 4, .31f);
            Put(body, "Burnished mirror frame", setting, rim, meshes, .43f);
            var glass = new CampusMeshDraft();
            Diamond(glass, new Vector3(0, .93f, .334f), .15f, .045f, .36f, .29f, 4, .31f);
            Put(body, "Surveying mirror lens", glass, prism, meshes, .21f, .57f);
            AddBlades(meshes, frame, rim, prism, .17f, .42f, .56f);

            var ring = new CampusMeshDraft();
            Arc(ring, .665f, .707f, 6, .73f, 0);
            for (int i = 0; i < 6; i++)
            {
                float angle = i * Mathf.PI / 3;
                Diamond(ring, new Vector3(Mathf.Cos(angle) * .716f, Mathf.Sin(angle) * .716f, 0), .052f, .047f, .067f, .062f, 4, .15f);
            }
            Put(crest, "Segmented meridian compass", ring, rim, meshes, .42f, .22f);
        }

        private void BuildSignal(List<Mesh> meshes)
        {
            var slate = Color("#303B45"); var copper = Color("#CC824D"); var light = Color("#D8FF83");
            var housing = new CampusMeshDraft();
            Lathe(housing, Vector3.zero, 8, .80f, (.10f, .28f), (.22f, .50f), (.45f, .52f), (.94f, .47f),
                (1.14f, .39f), (1.22f, .24f));
            Put(body, "Octagonal resonator body", housing, slate, meshes, .19f);
            var mount = new CampusMeshDraft();
            Lathe(mount, Vector3.zero, 8, .85f, (.20f, .492f), (.246f, .524f), (.29f, .523f));
            Lathe(mount, Vector3.zero, 8, .86f, (.96f, .469f), (1.011f, .456f), (1.047f, .445f));
            mount.Box(new Vector3(0, .621f, .398f), new Vector3(.57f, .36f, .049f));
            Put(body, "Copper coil rails", mount, copper, meshes, .40f);

            var indicators = new CampusMeshDraft();
            for (int i = 0; i < 4; i++)
                Diamond(indicators, new Vector3((i - 1.5f) * .136f, .64f, .429f), .047f, .08f, .086f, .082f, 4, 0);
            Put(body, "Four signal lenses", indicators, light, meshes, .1f, .66f);
            for (int side = -1; side <= 1; side += 2)
            {
                var pivot = side < 0 ? left : right;
                var fin = new CampusMeshDraft();
                Lathe(fin, new Vector3(side * .148f, 0, 0), 6, .85f,
                    (-.40f, .044f), (-.30f, .145f), (.06f, .155f), (.16f, .077f));
                Put(pivot, "Resonator side coil", fin, copper, meshes, .39f);
            }
            var transmitter = new CampusMeshDraft();
            Lathe(transmitter, Vector3.zero, 8, 1, (0, .12f), (.18f, .09f), (.24f, .39f), (.31f, .35f), (.34f, .18f));
            Put(crest, "Rising relay dish", transmitter, copper, meshes, .41f);
            var antenna = new CampusMeshDraft();
            Lathe(antenna, Vector3.zero, 6, 1, (.21f, .032f), (.46f, .036f), (.51f, .041f));
            Diamond(antenna, new Vector3(0, .54f, 0), .090f, .075f, .11f, .09f, 5, 0);
            Put(crest, "Aerial jewel", antenna, light, meshes, .12f, .68f);
        }

        private void AddBlades(List<Mesh> meshes, Color shell, Color metal, Color light,
            float bladeHalfWidth, float bladeTop, float bladeBottom)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                var pivot = side < 0 ? left : right;
                var blade = new CampusMeshDraft();
                Diamond(blade, new Vector3(side * .155f, 0, -.03f), bladeHalfWidth, .142f, bladeTop, bladeBottom, 4, .26f);
                Put(pivot, "Floating flank shard", blade, shell, meshes, .22f);
                var mounting = new CampusMeshDraft();
                Diamond(mounting, new Vector3(side * .164f, .018f, .10f), bladeHalfWidth * .71f, .039f,
                    bladeTop * .71f, bladeBottom * .73f, 4, .23f);
                Put(pivot, "Floating shard inlay", mounting, metal, meshes, .36f);
                var charged = new CampusMeshDraft();
                Diamond(charged, new Vector3(side * .176f, .047f, .145f), .038f, .027f,
                    bladeTop * .44f, bladeBottom * .49f, 4, .22f);
                Put(pivot, "Floating shard rune", charged, light, meshes, .11f, .60f);
            }
        }

        private void Put(Transform parent, string name, CampusMeshDraft draft, Color color, List<Mesh> owned,
            float metal = 0, float emission = 0)
        {
            Transform node = Joint(parent, name, Vector3.zero);
            Mesh mesh = draft.ToMesh(name);
            owned.Add(mesh);
            node.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            node.gameObject.AddComponent<MeshRenderer>().sharedMaterial =
                LumenMaterials.Get("chronicle-rig-" + chapter + "-" + name, color, metal, .39f, emission);
        }

        private static Transform Joint(Transform parent, string name, Vector3 position)
        {
            var part = new GameObject(name);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            return part.transform;
        }

        private static Color Color(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var result);
            return result;
        }

        private static void Diamond(CampusMeshDraft draft, Vector3 middle, float width, float depth, float top,
            float bottom, int sides, float rotation)
        {
            Vector3 peak = middle + Vector3.up * top;
            Vector3 foot = middle - Vector3.up * bottom;
            for (int i = 0; i < sides; i++)
            {
                float a = rotation + i * Mathf.PI * 2 / sides;
                float b = rotation + (i + 1) * Mathf.PI * 2 / sides;
                Vector3 from = middle + new Vector3(Mathf.Sin(a) * width, 0, Mathf.Cos(a) * depth);
                Vector3 to = middle + new Vector3(Mathf.Sin(b) * width, 0, Mathf.Cos(b) * depth);
                draft.Triangle(from, to, peak);
                draft.Triangle(to, from, foot);
            }
        }

        private static void Lathe(CampusMeshDraft draft, Vector3 origin, int sides, float depth,
            params (float Height, float Radius)[] profile)
        {
            Vector3 lower = origin + Vector3.up * profile[0].Height;
            Vector3 upper = origin + Vector3.up * profile[^1].Height;
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2 / sides;
                float b = (i + 1) * Mathf.PI * 2 / sides;
                Vector3 from = new Vector3(Mathf.Sin(a), 0, depth * Mathf.Cos(a));
                Vector3 to = new Vector3(Mathf.Sin(b), 0, depth * Mathf.Cos(b));
                draft.Triangle(lower, lower + to * profile[0].Radius, lower + from * profile[0].Radius);
                for (int band = 1; band < profile.Length; band++)
                {
                    var below = profile[band - 1];
                    var above = profile[band];
                    Vector3 bottom = origin + Vector3.up * below.Height;
                    Vector3 top = origin + Vector3.up * above.Height;
                    draft.Quad(bottom + from * below.Radius, bottom + to * below.Radius,
                        top + to * above.Radius, top + from * above.Radius);
                }
                draft.Triangle(upper, upper + from * profile[^1].Radius, upper + to * profile[^1].Radius);
            }
        }

        private static void Arc(CampusMeshDraft draft, float inner, float outer, int arcs, float length, float rotation)
        {
            const int partitions = 5;
            float spacing = 2 * Mathf.PI / arcs;
            for (int sector = 0; sector < arcs; sector++)
            {
                float start = rotation + sector * spacing;
                for (int piece = 0; piece < partitions; piece++)
                {
                    float a = start + piece * spacing * length / partitions;
                    float b = start + (piece + 1) * spacing * length / partitions;
                    var from = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                    var to = new Vector3(Mathf.Cos(b), Mathf.Sin(b), 0);
                    draft.Quad(from * inner, from * outer, to * outer, to * inner, true);
                }
            }
        }
    }
}
