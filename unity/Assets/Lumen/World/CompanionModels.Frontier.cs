using UnityEngine;

namespace Lumen.World
{
    public static partial class CompanionModels
    {
        private static Mesh frontierHull, frontierBolt, frontierLeftAntler, frontierRightAntler;
        private static Mesh frontierLeaf, frontierGillFan, frontierGillRibs, frontierShard;

        private static Transform FrontierOval(string name, Transform parent, Vector3 position, Vector3 size,
            Color color, float metal = 0f, float glow = 0f, float smoothness = .5f)
        {
            if (!frontierHull) frontierHull = BuildFrontierHull();
            return FrontierMesh(name, parent, frontierHull, position, size, color, metal, glow, smoothness);
        }

        private static Transform FrontierMesh(string name, Transform parent, Mesh mesh, Vector3 position,
            Vector3 size, Color color, float metal = 0f, float glow = 0f, float smoothness = .5f)
        {
            var part = Pivot(name, parent, position.x, position.y, position.z);
            part.localScale = size;
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.gameObject.AddComponent<MeshRenderer>().sharedMaterial = LumenMaterials.Get(
                "frontier companion " + ColorUtility.ToHtmlStringRGB(color) + "/" + metal + "/" + glow + "/" + smoothness,
                color, metal, smoothness, glow);
            return part;
        }

        private static Mesh BuildFrontierHull()
        {
            const int rings = 7;
            const int sides = 16;
            var vertices = new Vector3[(rings - 1) * sides + 2];
            var triangles = new int[6 * sides * (rings - 1)];
            int tip = vertices.Length - 1;
            vertices[0] = Vector3.up * .5f;
            vertices[tip] = Vector3.down * .5f;
            for (int ring = 1; ring < rings; ring++)
            {
                float pitch = ring * Mathf.PI / rings;
                float radius = Mathf.Sin(pitch) * .5f;
                float y = Mathf.Cos(pitch) * .5f;
                for (int side = 0; side < sides; side++)
                {
                    float angle = side * Mathf.PI * 2f / sides;
                    vertices[1 + (ring - 1) * sides + side] = new Vector3(Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius);
                }
            }

            int offset = 0;
            for (int side = 0; side < sides; side++)
            {
                int next = (side + 1) % sides;
                triangles[offset++] = 0;
                triangles[offset++] = next + 1;
                triangles[offset++] = side + 1;
                for (int ring = 0; ring < rings - 2; ring++)
                {
                    int baseIndex = 1 + ring * sides;
                    int a = baseIndex + side, b = baseIndex + next;
                    triangles[offset++] = a;
                    triangles[offset++] = b;
                    triangles[offset++] = a + sides;
                    triangles[offset++] = b;
                    triangles[offset++] = b + sides;
                    triangles[offset++] = a + sides;
                }
                int lowest = 1 + (rings - 2) * sides;
                triangles[offset++] = lowest + side;
                triangles[offset++] = lowest + next;
                triangles[offset++] = tip;
            }

            var mesh = new Mesh { name = "Numerion / hand-shaped frontier companion hull", vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void Machor(Transform rig, CompanionModelMotion motion)
        {
            var shadow = new Color(.12f, .29f, .26f);
            var hide = new Color(.29f, .47f, .33f);
            var leaf = new Color(.44f, .66f, .30f);
            var shoot = new Color(.73f, .81f, .41f);
            var bark = new Color(.63f, .38f, .20f);
            var antler = new Color(.89f, .64f, .30f);
            var blossom = new Color(1f, .61f, .36f);

            FrontierOval("Machor breathing body", rig, new Vector3(0, -.04f, -.12f), new Vector3(.63f, .55f, .83f), hide);
            FrontierOval("Machor belly fur", rig, new Vector3(0, -.13f, .085f), new Vector3(.48f, .34f, .47f), shadow);
            FrontierOval("Machor lichen saddle", rig, new Vector3(0, .17f, -.17f), new Vector3(.58f, .24f, .64f), leaf, smoothness: .24f);
            FrontierOval("Machor head", rig, new Vector3(0, .22f, .255f), new Vector3(.58f, .46f, .51f), hide);
            FrontierOval("Machor muzzle", rig, new Vector3(0, .115f, .47f), new Vector3(.39f, .21f, .25f), Cream);
            FrontierOval("Machor nose", rig, new Vector3(0, .156f, .585f), new Vector3(.111f, .071f, .07f), bark);
            Eyes(rig, .147f, .256f, .478f, .081f, shadow);
            D("Machor forehead leaf mark", rig, 0, .345f, .47f, .099f, .137f, .035f, shoot)
                .localRotation = Quaternion.Euler(-39f, 0, -12f);
            FrontierMouth(rig, .075f, .582f, shadow);

            if (!frontierLeftAntler) frontierLeftAntler = BuildMachorAntler(-1);
            if (!frontierRightAntler) frontierRightAntler = BuildMachorAntler(1);
            for (int side = -1; side <= 1; side += 2)
            {
                var ears = Pivot("Machor ear hinge", rig, side * .251f, .326f, .235f);
                D("Machor pointed ear", ears, side * .068f, .047f, 0, .22f, .155f, .105f, shadow).localRotation = Quaternion.Euler(0, 0, side * -28f);
                D("Machor leaf lining", ears, side * .07f, .045f, .052f, .14f, .09f, .07f, shoot).localRotation = Quaternion.Euler(0, 0, side * -28f);
                motion.Sway(ears, Vector3.forward, 6f, 2.1f, side);
                var horn = Pivot("Machor antler horn hinge", rig, side * .159f, .373f, .23f);
                FrontierMesh("Machor branched horn", horn, side < 0 ? frontierLeftAntler : frontierRightAntler,
                    Vector3.zero, Vector3.one, antler, smoothness: .28f);
                FrontierOval("Machor horn base", horn, Vector3.up * .015f, new Vector3(.105f, .076f, .11f), bark, smoothness: .31f);
                FrontierOval("Machor horn bud", horn, new Vector3(side * .24f, .365f, -.029f), new Vector3(.044f, .061f, .047f), blossom)
                    .localRotation = Quaternion.Euler(0, 0, -side * 29f);
                motion.Sway(horn, Vector3.forward, 1.7f, 1.55f, side * .85f);

                var mantle = Pivot("Machor fern mantle", rig, side * .08f, .248f, -.02f);
                for (int frond = 0; frond < 3; frond++)
                    FrontierFoliage("Machor shingled frond", mantle,
                        new Vector3(side * (.025f + frond * .022f), -.008f - frond * .015f, -.094f * frond),
                        new Vector3(.147f, .296f - .03f * frond, .12f), frond % 2 == 0 ? shoot : leaf,
                        Quaternion.Euler(-81f, -side * (32f + frond * 8f), 0));
                motion.Sway(mantle, Vector3.forward, 3.2f, 2.14f, side * 1.3f);
            }
            FrontierFeet(rig, "Machor", shadow, leaf, .196f, -.27f, .23f, .156f, .235f);
            var tail = Pivot("Machor leaf tail", rig, 0, .10f, -.46f);
            FrontierFoliage("Machor tail leaf", tail, Vector3.zero, new Vector3(.247f, .31f, .23f), shoot,
                Quaternion.Euler(-67f, 0, 0));
            motion.Sway(tail, Vector3.up, 14f, 1.38f, .8f);
        }

        private static void FrontierFoliage(string name, Transform parent, Vector3 position, Vector3 size, Color color, Quaternion rotation)
        {
            if (!frontierLeaf)
            {
                var surface = new CampusMeshDraft();
                var root = Vector3.zero;
                var left = new Vector3(-.47f, .38f, -.075f);
                var right = new Vector3(.46f, .36f, -.06f);
                var shoulder = new Vector3(-.31f, .65f, -.065f);
                var edge = new Vector3(.27f, .68f, -.089f);
                var tip = new Vector3(.06f, 1f, -.18f);
                var ridge = new Vector3(0, .53f, .29f);
                surface.Triangle(root, left, ridge, true);
                surface.Triangle(left, shoulder, ridge, true);
                surface.Triangle(shoulder, tip, ridge, true);
                surface.Triangle(tip, edge, ridge, true);
                surface.Triangle(edge, right, ridge, true);
                surface.Triangle(right, root, ridge, true);
                frontierLeaf = surface.ToMesh("folded moss-runner foliage");
            }
            FrontierMesh(name, parent, frontierLeaf, position, size, color, smoothness: .29f).localRotation = rotation;
        }

        private static Mesh BuildMachorAntler(int side)
        {
            var branch = new CampusMeshDraft();
            Vector3 root = Vector3.zero;
            Vector3 stalk = new Vector3(side * .069f, .196f, -.035f);
            Vector3 elbow = new Vector3(side * .137f, .31f, -.024f);
            AntlerSection(branch, root, stalk, .042f, .034f);
            AntlerSection(branch, stalk, elbow, .034f, .027f);
            AntlerSection(branch, elbow, new Vector3(side * .178f, .434f, .012f), .027f, .005f);
            AntlerSection(branch, elbow, new Vector3(side * .26f, .382f, -.035f), .023f, .004f);
            var forwardTine = new Vector3(side * .025f, .238f, .087f);
            AntlerSection(branch, stalk, forwardTine, .024f, .016f);
            AntlerSection(branch, forwardTine, new Vector3(side * .028f, .338f, .101f), .016f, .004f);
            return branch.ToMesh("branching moss-runner antler");
        }

        private static void AntlerSection(CampusMeshDraft branch, Vector3 bottom, Vector3 top, float baseWidth, float topWidth)
        {
            Vector3 direction = (top - bottom).normalized;
            Vector3 tangent = Vector3.Cross(direction, Vector3.forward).normalized;
            Vector3 bitangent = Vector3.Cross(direction, tangent);
            for (int side = 0; side < 6; side++)
            {
                float a = side * Mathf.PI / 3f, b = (side + 1) * Mathf.PI / 3f;
                Vector3 first = tangent * Mathf.Cos(a) + bitangent * Mathf.Sin(a);
                Vector3 second = tangent * Mathf.Cos(b) + bitangent * Mathf.Sin(b);
                branch.Quad(bottom + first * baseWidth, bottom + second * baseWidth,
                    top + second * topWidth, top + first * topWidth);
                branch.Triangle(top + first * topWidth, top + second * topWidth, top);
            }
        }

        private static void Kvapka(Transform rig, CompanionModelMotion motion)
        {
            var lagoon = new Color(.27f, .73f, .83f);
            var aqua = new Color(.51f, .88f, .91f);
            var coast = new Color(.71f, .95f, .95f);
            var shade = new Color(.18f, .50f, .67f);
            var coral = new Color(.99f, .51f, .49f);
            var coralTip = new Color(1f, .71f, .58f);

            FrontierOval("Kvapka breathing body", rig, new Vector3(0, -.08f, -.103f), new Vector3(.55f, .40f, .75f), lagoon, smoothness: .74f);
            FrontierOval("Kvapka belly", rig, new Vector3(0, -.147f, .07f), new Vector3(.455f, .28f, .55f), coast, smoothness: .61f);
            FrontierOval("Kvapka head", rig, new Vector3(0, .107f, .28f), new Vector3(.64f, .44f, .49f), aqua, smoothness: .68f);
            FrontierOval("Kvapka muzzle", rig, new Vector3(0, .018f, .48f), new Vector3(.478f, .231f, .186f), coast, smoothness: .63f);
            Eyes(rig, .144f, .158f, .496f, .101f, Ink);
            D("Kvapka forehead water mark", rig, 0, .227f, .483f, .079f, .116f, .036f, coast)
                .localRotation = Quaternion.Euler(-33f, 0, 0);
            FrontierMouth(rig, .008f, .576f, shade);

            if (!frontierGillFan) BuildKvapkaFins();
            for (int side = -1; side <= 1; side += 2)
            {
                var gill = Pivot("Kvapka gill ear hinge", rig, side * .247f, .12f, .195f);
                gill.localRotation = Quaternion.Euler(-9f, side * -20f, 0);
                var orientation = new Vector3(side, 1, 1);
                FrontierMesh("Kvapka ruffled gill membranes", gill, frontierGillFan, Vector3.zero,
                    orientation, coral, smoothness: .47f);
                FrontierMesh("Kvapka clear gill ridges", gill, frontierGillRibs, Vector3.zero,
                    orientation, coralTip, glow: .13f, smoothness: .69f);
                motion.Sway(gill, Vector3.forward, 10.5f, 3.15f, side * 1.35f);
                for (int spot = 0; spot < 3; spot++)
                    FrontierOval("Kvapka cheek speckle", rig,
                        new Vector3(side * (.218f + spot * .022f), .072f + .026f * (spot % 2), .496f - .017f * spot),
                        new Vector3(.021f, .019f, .014f), coral);
            }

            FrontierFeet(rig, "Kvapka", shade, aqua, .198f, -.28f, .204f, .155f, .245f);
            var tail = Pivot("Kvapka paddle tail", rig, 0, -.063f, -.395f);
            FrontierOval("Kvapka tail stalk", tail, new Vector3(0, 0, -.155f), new Vector3(.19f, .16f, .40f), lagoon, smoothness: .64f);
            var paddle = Pivot("Kvapka outer paddle bend", tail, 0, .032f, -.303f);
            for (int side = -1; side <= 1; side += 2)
                FrontierOval("Kvapka paddle lobe", paddle, new Vector3(side * .083f, .023f, -.093f),
                    new Vector3(.188f, .106f, .247f), aqua, smoothness: .73f).localRotation = Quaternion.Euler(-16f, -side * 33f, side * 15f);
            D("Kvapka fan keel", paddle, 0, .070f, -.051f, .041f, .037f, .181f, coast);
            motion.Sway(tail, Vector3.up, 25f, 2.6f, .4f);
            motion.Sway(paddle, Vector3.right, 10f, 2.6f, -.55f);
        }

        private static void BuildKvapkaFins()
        {
            var fan = new CampusMeshDraft();
            var ribs = new CampusMeshDraft();
            for (int lobe = 0; lobe < 3; lobe++)
            {
                float angle = (15f + lobe * 26f) * Mathf.Deg2Rad;
                var root = new Vector3(.014f, .019f + .007f * lobe, 0);
                Vector3 direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
                Vector3 across = new Vector3(-direction.y, direction.x, 0);
                float length = .318f - .021f * lobe;
                Vector3 crest = root + direction * (length * .63f) + Vector3.forward * .03f;
                Vector3 tip = root + direction * length + across * .018f - Vector3.forward * .025f;
                Vector3 shoulder = root + direction * (length * .31f) + across * .034f;
                Vector3 notch = root + direction * (length * .42f) - across * .042f;
                Vector3 edge = root + direction * (length * .81f) + across * .052f - Vector3.forward * .02f;
                Vector3 fringe = root + direction * (length * .84f) - across * .04f - Vector3.forward * .025f;
                fan.Triangle(root, shoulder, crest, true);
                fan.Triangle(root, crest, notch, true);
                fan.Quad(shoulder, edge, tip, crest, true);
                fan.Quad(crest, tip, fringe, notch, true);

                Vector3 bead = crest + Vector3.forward * .009f;
                ribs.Quad(root + Vector3.forward * .005f + across * .009f,
                    bead + across * .011f, bead - across * .011f, root + Vector3.forward * .005f - across * .009f, true);
                ribs.Triangle(bead + across * .011f, tip + Vector3.forward * .008f, bead - across * .011f, true);
            }
            frontierGillFan = fan.ToMesh("three-lobed lagoon gill frills");
            frontierGillRibs = ribs.ToMesh("raised lagoon gill ribs");
        }

        private static void Iskrovec(Transform rig, CompanionModelMotion motion)
        {
            var copper = new Color(.70f, .36f, .15f);
            var basalt = new Color(.32f, .23f, .18f);
            var amber = new Color(.97f, .57f, .16f);
            var gold = new Color(1f, .83f, .36f);
            var ember = new Color(1f, .87f, .48f);
            var cooled = new Color(.24f, .18f, .24f);

            FrontierOval("Iskrovec breathing body", rig, new Vector3(0, -.074f, -.126f), new Vector3(.485f, .404f, .81f), copper, smoothness: .32f);
            FrontierOval("Iskrovec golden breast", rig, new Vector3(0, -.14f, .09f), new Vector3(.37f, .319f, .48f), amber, .10f);
            FrontierOval("Iskrovec head", rig, new Vector3(0, .112f, .238f), new Vector3(.522f, .412f, .509f), copper);
            FrontierOval("Iskrovec snout", rig, new Vector3(0, .025f, .485f), new Vector3(.34f, .198f, .219f), gold);
            Eyes(rig, .138f, .17f, .463f, .086f, Ink);
            D("Iskrovec forehead ember mark", rig, 0, .229f, .449f, .082f, .13f, .039f, gold)
                .localRotation = Quaternion.Euler(-35f, 0, 0);
            FrontierMouth(rig, -.002f, .592f, basalt);
            for (int side = -1; side <= 1; side += 2)
            {
                var brow = P("Iskrovec plated brow", PrimitiveType.Cube, rig, side * .14f, .23f, .459f, .13f, .035f, .063f, basalt);
                brow.localRotation = Quaternion.Euler(0, side * 7f, side * -12f);
                D("Iskrovec cheek scale", rig, side * .223f, .103f, .382f, .098f, .097f, .171f, amber);
                for (int plate = 0; plate < 3; plate++)
                {
                    var scale = D("Iskrovec layered flank plate", rig, side * (.192f - plate * .01f),
                        .006f - plate * .012f, .048f - plate * .15f,
                        .179f - plate * .013f, .165f, .225f, plate == 1 ? copper : cooled);
                    scale.localRotation = Quaternion.Euler(11f, side * -12f, side * -42f);
                }
                FrontierOval("Iskrovec glowing cheek vent", rig, new Vector3(side * .235f, .115f, .435f),
                    new Vector3(.047f, .025f, .074f), ember, .17f, .55f, .63f)
                    .localRotation = Quaternion.Euler(0, side * 29f, side * 18f);
            }

            if (!frontierBolt) frontierBolt = BuildFrontierBolt();
            var dorsal = Pivot("Iskrovec dorsal flex", rig, 0, .085f, .06f);
            for (int i = 0; i < 3; i++)
            {
                var crest = FrontierMesh("Iskrovec forged lightning spine", dorsal, frontierBolt, Vector3.back * (i * .18f),
                    new Vector3(.213f - i * .018f, .38f - i * .053f, .095f), i == 1 ? gold : ember, .26f, .36f, .66f);
                crest.localRotation = Quaternion.Euler(-13f + 4f * i, 90f, 0);
            }
            motion.Sway(dorsal, Vector3.forward, 3.1f, 2.45f, .75f);
            FrontierFeet(rig, "Iskrovec", basalt, gold, .178f, -.278f, .241f, .141f, .205f);
            var tail = Pivot("Iskrovec stone tail", rig, 0, -.055f, -.424f);
            FrontierOval("Iskrovec tail curve", tail, new Vector3(0, .04f, -.203f), new Vector3(.195f, .166f, .47f), copper).localRotation
                = Quaternion.Euler(20f, 5f, 0);
            var tip = Pivot("Iskrovec charged vane hinge", tail, 0, .066f, -.38f);
            FrontierMesh("Iskrovec charged tip", tip, frontierBolt, Vector3.zero, new Vector3(.169f, .248f, .107f),
                ember, .27f, .56f, .64f).localRotation = Quaternion.Euler(16f, 90f, 0);
            motion.Sway(tail, Vector3.up, 20f, 2.13f, 1.2f);
            motion.Sway(tip, Vector3.right, 8.5f, 2.13f, -.2f);
        }

        private static Mesh BuildFrontierBolt()
        {
            var blade = new CampusMeshDraft();
            var outline = new[]
            {
                new Vector3(-.36f, 0, 0), new Vector3(-.09f, .26f, 0), new Vector3(-.46f, .26f, 0),
                new Vector3(.41f, .94f, 0), new Vector3(.18f, .51f, 0), new Vector3(.49f, .51f, 0),
                new Vector3(-.12f, 0, 0)
            };

            Vector3 Face(int index, float side)
            {
                Vector3 point = outline[index];
                point.z = side * Mathf.Lerp(.43f, .075f, point.y);
                return point;
            }

            Vector3 a = Face(0, 1), b = Face(1, 1), c = Face(2, 1), d = Face(3, 1);
            Vector3 e = Face(4, 1), f = Face(5, 1), g = Face(6, 1);
            blade.Triangle(g, b, a);
            blade.Quad(f, e, b, g);
            blade.Quad(e, d, c, b);
            a = Face(0, -1); b = Face(1, -1); c = Face(2, -1); d = Face(3, -1);
            e = Face(4, -1); f = Face(5, -1); g = Face(6, -1);
            blade.Triangle(a, b, g);
            blade.Quad(g, b, e, f);
            blade.Quad(b, c, d, e);
            for (int i = 0; i < outline.Length; i++)
            {
                int next = (i + 1) % outline.Length;
                blade.Quad(Face(i, -1), Face(i, 1), Face(next, 1), Face(next, -1));
            }
            return blade.ToMesh("forged amber lightning fin");
        }

        private static void Krysolit(Transform rig, CompanionModelMotion motion)
        {
            var plum = new Color(.46f, .34f, .68f);
            var lilac = new Color(.67f, .54f, .83f);
            var night = new Color(.26f, .27f, .47f);
            var crystal = new Color(.46f, .82f, .93f);
            var frost = new Color(.74f, .94f, .97f);
            var lavender = new Color(.88f, .79f, .96f);
            var mineralVein = new Color(.28f, .51f, .77f);

            FrontierOval("Krysolit breathing body", rig, new Vector3(0, -.08f, -.103f), new Vector3(.572f, .434f, .76f), plum, smoothness: .38f);
            FrontierOval("Krysolit belly", rig, new Vector3(0, -.143f, .091f), new Vector3(.447f, .29f, .47f), lilac);
            FrontierOval("Krysolit head", rig, new Vector3(0, .156f, .274f), new Vector3(.578f, .423f, .494f), lilac);
            FrontierOval("Krysolit muzzle", rig, new Vector3(0, .086f, .469f), new Vector3(.367f, .194f, .252f), lavender);
            FrontierOval("Krysolit nose", rig, new Vector3(0, .12f, .581f), new Vector3(.089f, .045f, .060f), night);
            Eyes(rig, .145f, .199f, .494f, .086f, night);
            D("Krysolit forehead geode mark", rig, 0, .276f, .48f, .083f, .113f, .034f, lavender)
                .localRotation = Quaternion.Euler(-34f, 0, 0);
            FrontierMouth(rig, .051f, .591f, night);

            if (!frontierShard) frontierShard = BuildKrysolitShard();
            for (int side = -1; side <= 1; side += 2)
            {
                var ear = Pivot("Krysolit crystal ear", rig, side * .198f, .343f, .212f);
                FrontierMesh("Krysolit amethyst horn", ear, frontierShard, new Vector3(side * .021f, -.024f, .002f),
                    new Vector3(.16f, .282f, .135f), plum, .2f, 0, .64f).localRotation = Quaternion.Euler(-10f, side * 12f, side * -21f);
                FrontierMesh("Krysolit horn inlay", ear, frontierShard, new Vector3(side * .054f, .033f, .07f),
                    new Vector3(.061f, .15f, .049f), crystal, .11f, .32f, .72f).localRotation = Quaternion.Euler(-6f, side * 19f, side * -18f);
                motion.Sway(ear, Vector3.forward, 5f, 1.85f, side);
                D("Krysolit cheek facet", rig, side * .246f, .113f, .374f, .10f, .098f, .139f, frost);
                var saddle = Pivot("Krysolit rocking geode plate", rig, side * .139f, .079f, -.14f);
                var shell = D("Krysolit split back shield", saddle, 0, 0, 0, .326f, .324f, .633f, night);
                shell.localRotation = Quaternion.Euler(3f, side * -11f, side * 25f);
                var seam = D("Krysolit shield seam", saddle, side * .061f, .057f, -.005f, .154f, .178f, .434f, mineralVein);
                seam.localRotation = shell.localRotation;
                for (int i = 0; i < 3; i++)
                {
                    var mineral = FrontierMesh("Krysolit split-tip crystal", saddle, frontierShard,
                        new Vector3(side * (-.063f + i * .031f), .077f - i * .027f, .158f - i * .155f),
                        new Vector3(.143f - i * .009f, .304f - i * .051f, .122f),
                        (i + (side + 1) / 2) % 2 == 0 ? crystal : frost, .12f, .15f, .73f);
                    mineral.localRotation = Quaternion.Euler(-24f - i * 7f, side * (15f + 28f * i), side * (-16f - i * 9f));
                }
                motion.Sway(saddle, Vector3.forward, 3.4f, 1.53f, side * .96f);
            }
            FrontierFeet(rig, "Krysolit", night, lilac, .204f, -.274f, .18f, .164f, .207f);
            var tail = Pivot("Krysolit crystal tail", rig, 0, -.055f, -.391f);
            FrontierOval("Krysolit armored tail", tail, new Vector3(0, .015f, -.176f), new Vector3(.185f, .17f, .427f), plum).localRotation
                = Quaternion.Euler(12f, 0, 0);
            var jewel = Pivot("Krysolit geode tip hinge", tail, 0, .025f, -.371f);
            FrontierMesh("Krysolit tail jewel", jewel, frontierShard, Vector3.zero, new Vector3(.164f, .245f, .174f),
                crystal, .12f, .22f, .72f).localRotation = Quaternion.Euler(-33f, 18f, 0);
            motion.Sway(tail, Vector3.up, 22f, 1.95f, 1.26f);
            motion.Sway(jewel, Vector3.right, 6.4f, 1.95f, .14f);
        }

        private static Mesh BuildKrysolitShard()
        {
            const int facets = 6;
            var shard = new CampusMeshDraft();
            var peak = new Vector3(-.13f, 1f, .13f);
            for (int facet = 0; facet < facets; facet++)
            {
                Vector3 first = CrystalRadius(facet);
                Vector3 second = CrystalRadius(facet + 1);
                Vector3 baseA = first * .46f;
                Vector3 baseB = second * .46f;
                Vector3 midA = first + Vector3.up * .21f;
                Vector3 midB = second + Vector3.up * .21f;
                Vector3 shoulderA = first * .71f + Vector3.up * (.66f + first.x * .19f);
                Vector3 shoulderB = second * .71f + Vector3.up * (.66f + second.x * .19f);
                shard.Triangle(Vector3.zero, baseA, baseB);
                shard.Quad(baseA, midA, midB, baseB);
                shard.Quad(midA, shoulderA, shoulderB, midB);
                shard.Triangle(shoulderA, peak, shoulderB);
            }
            return shard.ToMesh("asymmetric six-face geode crystals");

            Vector3 CrystalRadius(int facet)
            {
                float angle = facet * (Mathf.PI * 2f / facets);
                return new Vector3(Mathf.Cos(angle) * .5f, 0, Mathf.Sin(angle) * .5f);
            }
        }

        private static void FrontierFeet(Transform rig, string species, Color shade, Color toe, float x, float y,
            float z, float width, float reach)
        {
            for (int side = -1; side <= 1; side += 2)
                for (int fore = -1; fore <= 1; fore += 2)
                {
                    var paw = FrontierOval(species + " paw", rig, new Vector3(side * x, y, fore * z - .03f),
                        new Vector3(width, .214f, reach), shade);
                    paw.localRotation = Quaternion.Euler(fore * -12f, side * 5f, 0);
                    for (int index = -1; index <= 1; index++)
                        D(species + " toe", paw, index * .237f, -.22f, .348f, .177f, .235f, .279f, toe);
                }
        }

        private static void FrontierMouth(Transform rig, float height, float front, Color color)
        {
            var line = Pivot("Companion crafted mouth pivot", rig, 0, height, front);
            D("Frontier companion smile", line, 0, 0, 0, .129f, .021f, .013f, color);
        }
    }
}
