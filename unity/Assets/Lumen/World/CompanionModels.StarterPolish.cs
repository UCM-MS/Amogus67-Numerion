using UnityEngine;

namespace Lumen.World
{
    public static partial class CompanionModels
    {
        private static Mesh foxEar, foxEarPin, foxRuff, foxTail, foxBrush;
        private static Mesh slimeBody, slimeCrestLeaf;

        private static void SculptFox(Transform rig, CompanionModelMotion motion, Color fur)
        {
            if (!foxEar)
            {
                foxEar = RaisedContour("Iskra / swept ear", new[]
                {
                    new Vector3(-.118f, -.065f, .027f), new Vector3(.112f, -.071f, .020f),
                    new Vector3(.115f, .083f, .005f), new Vector3(.060f, .276f, -.045f),
                    new Vector3(-.028f, .197f, -.006f), new Vector3(-.100f, .080f, .018f)
                }, new Vector3(.006f, .077f, .093f), new Vector3(.014f, .063f, -.059f));
                foxEarPin = RaisedContour("Iskra / ear lining", new[]
                {
                    new Vector3(-.077f, -.031f, .071f), new Vector3(.073f, -.037f, .070f),
                    new Vector3(.076f, .088f, .054f), new Vector3(.046f, .205f, .004f),
                    new Vector3(-.035f, .133f, .045f), new Vector3(-.066f, .065f, .067f)
                }, new Vector3(.005f, .068f, .106f), new Vector3(.009f, .060f, .070f));
                foxRuff = RaisedContour("Iskra / sculpted ruff", new[]
                {
                    new Vector3(-.228f, -.082f, .244f), new Vector3(-.146f, -.114f, .308f),
                    new Vector3(-.119f, -.177f, .309f), new Vector3(-.052f, -.151f, .338f),
                    new Vector3(.010f, -.263f, .281f), new Vector3(.087f, -.165f, .335f),
                    new Vector3(.149f, -.189f, .281f), new Vector3(.162f, -.121f, .296f),
                    new Vector3(.230f, -.075f, .243f), new Vector3(.176f, .075f, .310f),
                    new Vector3(.083f, .090f, .333f), new Vector3(-.084f, .086f, .331f),
                    new Vector3(-.167f, .058f, .311f)
                }, new Vector3(.002f, -.045f, .366f), new Vector3(0, -.048f, .242f));
                foxTail = ProfileVolume("Iskra / flame tail", 18, false,
                    new StarterSection(0, .005f, .052f, .083f, .077f),
                    new StarterSection(-.022f, .025f, -.081f, .107f, .094f),
                    new StarterSection(-.045f, .069f, -.200f, .144f, .121f),
                    new StarterSection(-.028f, .134f, -.323f, .184f, .153f, .018f),
                    new StarterSection(.024f, .195f, -.424f, .171f, .141f, .021f),
                    new StarterSection(.055f, .217f, -.485f, .113f, .089f, .010f));
                foxBrush = ProfileVolume("Iskra / cream tail brush", 18, false,
                    new StarterSection(-.030f, -.022f, .075f, .120f, .090f),
                    new StarterSection(.007f, .009f, .038f, .153f, .118f, .015f),
                    new StarterSection(.048f, .045f, -.034f, .135f, .106f, .018f),
                    new StarterSection(.084f, .087f, -.102f, .090f, .073f, .013f),
                    new StarterSection(.127f, .135f, -.169f, .025f, .025f),
                    new StarterSection(.139f, .154f, -.199f, .005f, .005f));
            }

            var earOutside = LumenMaterials.Get("iskra-fired-russet", new Color(.68f, .24f, .12f), 0, .31f);
            var earInside = LumenMaterials.Get("iskra-peach-ear", new Color(1f, .66f, .38f), 0, .32f);
            var creamFur = LumenMaterials.Get("iskra-warm-ivory", Cream, 0, .32f);
            for (int side = -1; side <= 1; side += 2)
            {
                var ear = Pivot("Fox swept ear pivot", rig, side * .225f, .425f, .225f);
                ear.localRotation = Quaternion.Euler(-11, side * 11, -side * 20);
                StarterMesh("Ear outer shell", ear, foxEar, earOutside);
                StarterMesh("Ear inner fold", ear, foxEarPin, earInside);
                motion.Sway(ear, Vector3.forward, 7, 2.12f, side * 1.2f);
            }
            StarterMesh("Fox split chest ruff", rig, foxRuff, creamFur);
            var tail = Pivot("Fox tail pivot", rig, 0, 0, -.34f);
            StarterMesh("Sculpted flame tail", tail, foxTail, LumenMaterials.Get("iskra-coat", fur, 0, .37f));
            var brush = Pivot("Fox tail tip bend", tail, .024f, .195f, -.424f);
            StarterMesh("Sculpted cream brush", brush, foxBrush, creamFur);
            motion.Sway(tail, Vector3.up, 21, 1.65f, 0);
            motion.Sway(brush, new Vector3(.29f, .96f, 0), 11, 2.0f, -1.05f);
        }

        private static void SculptSlime(Transform rig, CompanionModelMotion motion)
        {
            if (!slimeBody)
            {
                slimeBody = ProfileVolume("Zlomko / pooled gel", 32, true,
                    new StarterSection(0, -.403f, 0, .252f, .235f, .027f),
                    new StarterSection(.012f, -.369f, 0, .396f, .352f, .062f),
                    new StarterSection(.009f, -.306f, .005f, .413f, .364f, .047f),
                    new StarterSection(.006f, -.215f, .005f, .390f, .363f, .020f),
                    new StarterSection(.005f, -.098f, -.006f, .371f, .357f),
                    new StarterSection(0, .010f, -.013f, .342f, .334f),
                    new StarterSection(-.025f, .118f, -.019f, .281f, .287f),
                    new StarterSection(-.035f, .192f, -.052f, .192f, .211f),
                    new StarterSection(-.053f, .229f, -.075f, .095f, .123f),
                    new StarterSection(-.053f, .236f, -.080f, .016f, .024f));
                slimeCrestLeaf = RaisedContour("Zlomko / tidal leaf", new[]
                {
                    new Vector3(-.043f, -.024f, .005f), new Vector3(.036f, -.031f, .002f),
                    new Vector3(.077f, .052f, .011f), new Vector3(.067f, .110f, -.004f),
                    new Vector3(.026f, .205f, -.028f), new Vector3(-.022f, .125f, -.007f),
                    new Vector3(-.072f, .048f, .009f)
                }, new Vector3(.006f, .058f, .053f), new Vector3(.004f, .058f, -.025f));
            }

            // Opaque gel avoids sort conflicts with both the fitted gear and the battle target.
            Color jade = new Color(.10f, .66f, .50f);
            Color foam = new Color(.62f, 1f, .81f);
            var body = StarterMesh("Slime rounded body", rig, slimeBody, LumenMaterials.Get("zlomko-polished-jade", jade, .05f, .81f));
            var crest = Pivot("Slime crystal pivot", body, -.030f, .205f, -.093f);
            var frond = LumenMaterials.Get("zlomko-tidal-leaf", new Color(.38f, .88f, .58f), 0, .42f);
            for (int side = -1; side <= 1; side += 2)
            {
                var leaf = StarterMesh("Framing tidal leaf", crest, slimeCrestLeaf, frond);
                leaf.localPosition = new Vector3(side * .084f, -.055f, -.02f);
                leaf.localRotation = Quaternion.Euler(11, 9 * side, -43 * side);
                motion.Sway(leaf, Vector3.forward, 9, 2.3f, side * .6f);
            }
            D("Floating ice-clear prism", crest, .026f, .151f, 0, .143f, .267f, .14f, foam);
            D("Gold prism satellite", crest, .142f, .075f, -.019f, .07f, .131f, .07f, Gold);
            motion.Sway(crest, Vector3.forward, 11, 1.8f, .76f);

            var badge = Pivot("Slime fraction marking", rig, -.203f, .104f, .225f);
            badge.localRotation = Quaternion.Euler(-18, -37, 0);
            P("Fraction bar", PrimitiveType.Cube, badge, 0, 0, .029f, .144f, .021f, .019f, Cream);
            P("Fraction numerator", PrimitiveType.Sphere, badge, 0, .047f, .021f, .041f, .045f, .017f, Cream);
            for (int side = -1; side <= 1; side += 2)
                P("Fraction denominator", PrimitiveType.Sphere, badge, side * .039f, -.041f, .029f, .033f, .037f, .018f, Cream);
            var gleam = P("Slime gel highlight", PrimitiveType.Sphere, rig, .234f, .058f, .234f, .041f, .108f, .018f, foam);
            gleam.localRotation = Quaternion.Euler(-18, 36, -17);
        }

        private static Transform StarterMesh(string name, Transform parent, Mesh mesh, Material material)
        {
            var part = Pivot(name, parent, 0, 0, 0);
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
            return part;
        }

        private static Mesh RaisedContour(string name, Vector3[] outline, Vector3 front, Vector3 back)
        {
            int count = outline.Length;
            var vertices = new Vector3[count + 2];
            outline.CopyTo(vertices, 0);
            vertices[count] = front;
            vertices[count + 1] = back;
            var indices = new int[count * 6];
            for (int index = 0; index < count; index++)
            {
                int offset = index * 6;
                int next = (index + 1) % count;
                indices[offset] = count;
                indices[offset + 1] = index;
                indices[offset + 2] = next;
                indices[offset + 3] = count + 1;
                indices[offset + 4] = next;
                indices[offset + 5] = index;
            }
            return FinishStarterMesh(name, vertices, indices);
        }

        private readonly struct StarterSection
        {
            public readonly Vector3 Center;
            public readonly float Width, Depth, Ridges;

            public StarterSection(float x, float y, float z, float width, float depth, float ridges = 0)
            {
                Center = new Vector3(x, y, z);
                Width = width;
                Depth = depth;
                Ridges = ridges;
            }
        }

        private static Mesh ProfileVolume(string name, int sides, bool upright, params StarterSection[] sections)
        {
            int ringLength = sections.Length * sides;
            var vertices = new Vector3[ringLength + 2];
            var indices = new int[ringLength * 6];
            Vector3 radialSecondAxis = upright ? Vector3.forward : Vector3.up;
            int triangle = 0;
            for (int ring = 0; ring < sections.Length; ring++)
            {
                var section = sections[ring];
                for (int side = 0; side < sides; side++)
                {
                    float angle = side * (2f * Mathf.PI / sides);
                    float ridge = section.Ridges * Mathf.Cos(angle * (upright ? 5 : 4) + .91f);
                    int index = ring * sides + side;
                    vertices[index] = section.Center
                        + Vector3.right * (Mathf.Cos(angle) * (section.Width + ridge))
                        + radialSecondAxis * (Mathf.Sin(angle) * (section.Depth + ridge));
                    if (ring == sections.Length - 1) continue;
                    int neighbor = ring * sides + (side + 1) % sides;
                    indices[triangle++] = index;
                    indices[triangle++] = index + sides;
                    indices[triangle++] = neighbor;
                    indices[triangle++] = neighbor;
                    indices[triangle++] = index + sides;
                    indices[triangle++] = neighbor + sides;
                }
            }
            vertices[ringLength] = sections[0].Center;
            vertices[ringLength + 1] = sections[sections.Length - 1].Center;
            int finalRing = ringLength - sides;
            for (int side = 0; side < sides; side++)
            {
                int neighbor = (side + 1) % sides;
                indices[triangle++] = ringLength;
                indices[triangle++] = side;
                indices[triangle++] = neighbor;
                indices[triangle++] = ringLength + 1;
                indices[triangle++] = finalRing + neighbor;
                indices[triangle++] = finalRing + side;
            }
            return FinishStarterMesh(name, vertices, indices);
        }

        private static Mesh FinishStarterMesh(string name, Vector3[] vertices, int[] indices)
        {
            var mesh = new Mesh { name = name, vertices = vertices, triangles = indices };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
