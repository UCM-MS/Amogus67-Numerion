using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        private sealed partial class Builder
        {
            private void AcademyLivingCampus()
            {
                if (!headless) LivingCampusArt.Attach(root);
            }
        }
    }

    /// <summary>
    /// A visual layer, deliberately separate from the server's physical academy. Botanical meshes
    /// are combined by material and island, so close detail does not add one renderer per flower.
    /// </summary>
    public static class LivingCampusArt
    {
        public const int MaximumNewRenderers = 52;
        public const int MaximumMovingPieces = 64;
        public const string RootName = "Numerion / living campus";
        private static readonly Color Foliage = new Color(.24f, .55f, .37f);
        private static readonly Color Flowers = new Color(.92f, .49f, .56f);
        private static readonly Color Soil = new Color(.27f, .27f, .22f);
        private static readonly Color Border = new Color(.58f, .58f, .48f);

        public static CampusAmbientMotion Attach(Transform academy)
        {
            if (!academy) throw new ArgumentNullException(nameof(academy));
            var group = new GameObject(RootName).transform;
            group.SetParent(academy, false);
            var motion = group.gameObject.AddComponent<CampusAmbientMotion>();
            bool light = Application.isMobilePlatform || Application.platform == RuntimePlatform.WebGLPlayer;
            for (int area = 0; area < 7; area++)
            {
                Vector3 center = area == 0 ? Vector3.zero : AcademyWorld.SectionPositions[area - 1];
                var island = new GameObject(area == 0 ? "Commons botanical borders" : "Pavilion botanical borders / " + area).transform;
                island.SetParent(group, false); island.localPosition = center;
                var leaves = new CampusMeshDraft(); var petals = new CampusMeshDraft();
                var soil = new CampusMeshDraft(); var stones = new CampusMeshDraft();
                int beds = area == 0 ? 6 : 2;
                for (int bed = 0; bed < beds; bed++)
                {
                    if (area == 0 && AcademyWorld.IsTideCourtBed(bed)) continue;
                    Vector3 position = BedCenter(area, bed);
                    int seed = area * 97 + bed * 13;
                    AddBed(leaves, petals, soil, stones, position, seed, light ? 9 : 14, area);
                }
                if (area > 0)
                {
                    int flowersPerShoulder = light ? 6 : 10;
                    bool hasSurveyCourt = SurveyorCampusCraft.HasSurveyCourt(area - 1);
                    AddShoreWildflowers(leaves, petals, area - 1, hasSurveyCourt ? flowersPerShoulder / 2 : flowersPerShoulder);
                    if (hasSurveyCourt) AddSurveyCourtFlowers(leaves, petals, flowersPerShoulder);
                }
                Color leafTint = area % 3 == 0 ? Foliage : area % 3 == 1 ? new Color(.43f, .62f, .29f) : new Color(.22f, .52f, .45f);
                Color flowerTint = area == 0 ? Flowers : Color.Lerp(AcademyWorld.SectionAccent(area - 1), new Color(1, .92f, .78f), .20f);
                CreateMesh("Waxy leaves and bent meadow grasses", island, leaves, LumenMaterials.Get("campus-leaves-" + area % 3, leafTint, 0, .28f), motion);
                CreateMesh("Five-petal botanical flowers", island, petals, LumenMaterials.Get("campus-flower-" + ColorUtility.ToHtmlStringRGB(flowerTint), flowerTint, 0, .32f), motion);
                CreateMesh("Irregular shaded soil and mineral grit", island, soil, LumenMaterials.GetSurface("stone", Soil, 1, 0, .18f), motion);
                CreateMesh("Dressed garden border stones", island, stones, LumenMaterials.GetSurface("stone", Border, 1, 0, .26f), motion);
                AddApproachCraft(island, motion, area);
            }
            AddFountain(group, motion);
            AddRestGrove(group, motion);
            BindExistingWind(academy, motion);
            return motion;
        }

        public static Vector3 BedCenter(int area, int bed)
        {
            if (area == 0)
            {
                if (bed == 1) return new Vector3(16.5f, .035f, 2);
                float a = (30 + bed * 60) * Mathf.Deg2Rad;
                return new Vector3(Mathf.Sin(a) * 15.2f, .035f, Mathf.Cos(a) * 15.2f);
            }
            return new Vector3(bed == 0 ? -10.8f : 10.8f, .035f, -3.2f);
        }

        private static void AddRestGrove(Transform parent, CampusAmbientMotion motion)
        {
            var garden = new GameObject("Pet rest grove / shade seating and stepping trail").transform;
            garden.SetParent(parent, false); garden.localPosition = AcademyWorld.PetRestGardenPosition;
            var stone = new CampusMeshDraft(); var wood = new CampusMeshDraft(); var canvas = new CampusMeshDraft(); var copper = new CampusMeshDraft();
            stone.Fan(new Vector3(0, .048f, 0), 2.05f, .94f, 41);
            for (int side = -1; side <= 1; side += 2)
            {
                wood.Box(new Vector3(side * .8f, .46f, side * 1.4f), new Vector3(1.6f, .14f, .5f));
                wood.Box(new Vector3(side * .8f, .75f, side * 1.63f), new Vector3(1.6f, .48f, .09f));
                for (int foot = -1; foot <= 1; foot += 2)
                    copper.Box(new Vector3(side * .8f + foot * .55f, .22f, side * 1.4f), new Vector3(.1f, .44f, .4f));
                wood.Stem(new Vector3(1.7f, 0, side * 1.5f), 2.9f, .045f);
                stone.Rock(new Vector3(1.12f, .08f, side * .62f), new Vector3(.38f, .13f, .32f), side);
                copper.Fan(new Vector3(1.1f, .22f, side * .62f), .25f, 1, 3);
            }
            // An overhead canvas sail creates an identifiable place without extra lights or textures.
            canvas.Triangle(new Vector3(-1.7f, 2.65f, 0), new Vector3(1.7f, 2.9f, 1.5f), new Vector3(1.7f, 2.9f, -1.5f), true);
            for (int i = 0; i < 6; i++)
                stone.Rock(new Vector3(-3.2f + i * .43f, .045f, Mathf.Sin(i * .7f) * .08f), new Vector3(.18f, .015f, .24f), i * .2f);
            CreateMesh("Rest grove / worn limestone circle and path", garden, stone,
                LumenMaterials.GetSurface("stone", new Color(.58f, .58f, .49f), 1, 0, .25f), motion);
            CreateMesh("Rest grove / warm wooden seating", garden, wood,
                LumenMaterials.GetSurface("wood", new Color(.40f, .32f, .23f), 1, 0, .3f), motion);
            var sail = CreateMesh("Rest grove / linen shade sail", garden, canvas,
                LumenMaterials.Get("campus-rest-linen", new Color(.70f, .69f, .53f), 0, .23f), motion);
            CreateMesh("Rest grove / patinated bronze pet dishes", garden, copper,
                LumenMaterials.Get("campus-rest-copper", new Color(.44f, .39f, .26f), .5f, .4f), motion);
            motion.AddWind(sail.transform, 2.3f, .45f);
        }

        private static void AddBed(CampusMeshDraft leaves, CampusMeshDraft petals, CampusMeshDraft soil,
            CampusMeshDraft stones, Vector3 position, int seed, int count, int area)
        {
            const float radius = 1.25f;
            soil.Fan(position, radius * 1.12f, .76f, seed);
            for (int rock = 0; rock < 9; rock++)
            {
                float a = rock * Mathf.PI * 2 / 9;
                Vector3 p = position + new Vector3(Mathf.Cos(a) * radius * 1.05f, .06f, Mathf.Sin(a) * radius * .72f);
                stones.Rock(p, new Vector3(.21f + (rock % 2) * .055f, .14f, .17f), a);
            }
            for (int i = 0; i < count; i++)
            {
                float a = (i * 2.39996f + seed * .17f), r = Mathf.Sqrt((i + .5f) / count) * radius * .83f;
                Vector3 p = position + new Vector3(Mathf.Sin(a) * r, .015f, Mathf.Cos(a) * r * .72f);
                float height = .35f + (i % 4) * .115f;
                leaves.Stem(p, height, .013f);
                for (int leaf = 0; leaf < 3; leaf++)
                {
                    float angle = a + leaf * 2.1f;
                    Vector3 axis = new Vector3(Mathf.Sin(angle), .38f, Mathf.Cos(angle));
                    leaves.Leaf(p + Vector3.up * (height * (.22f + leaf * .19f)), axis * .29f, .085f);
                }
                // A mix of flower heads and seed grasses avoids a repeated ball-shaped hedge.
                if ((i + area) % 3 != 0)
                    petals.Flower(p + Vector3.up * height, .085f + i % 2 * .025f, a);
                else
                    for (int blade = 0; blade < 3; blade++)
                    {
                        float angle = a + blade * 2.1f;
                        leaves.Leaf(p, new Vector3(Mathf.Sin(angle) * .19f, height * 1.4f, Mathf.Cos(angle) * .19f), .027f);
                    }
            }
            for (int pebble = 0; pebble < 7; pebble++)
            {
                float a = pebble * 2.4f + seed;
                stones.Rock(position + new Vector3(Mathf.Sin(a) * 1.45f, .015f, Mathf.Cos(a) * .98f), new Vector3(.055f, .035f, .04f), a);
            }
        }

        private static void AddShoreWildflowers(CampusMeshDraft leaves, CampusMeshDraft petals, int section, int count)
        {
            Vector3 inward = -AcademyWorld.SectionPositions[section].normalized;
            Vector3 across = Vector3.Cross(Vector3.up, inward);
            // Low planting sits outside both the flagstone path and the paired exhibits.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 center = inward * 13.85f + across * (side * 6.5f) + Vector3.up * .024f;
                for (int flower = 0; flower < count; flower++)
                {
                    float angle = flower * 2.4f + section * .73f + side;
                    float radius = Mathf.Sqrt((flower + .5f) / count);
                    Vector3 offset = across * (Mathf.Cos(angle) * .65f) + inward * (Mathf.Sin(angle) * .42f);
                    Vector3 stem = center + offset * radius;
                    float height = .18f + (flower + section) % 4 * .065f;
                    leaves.Stem(stem, height, .01f);
                    leaves.Leaf(stem + Vector3.up * height * .3f, across * (.15f * Mathf.Sin(angle)) + Vector3.up * .12f, .045f);
                    petals.Flower(stem + Vector3.up * height, .065f + flower % 2 * .02f, angle);
                }
            }
        }

        private static void AddApproachCraft(Transform island, CampusAmbientMotion motion, int area)
        {
            var inset = new CampusMeshDraft();
            if (area == 0)
            {
                for (int gate = 0; gate < 6; gate++)
                {
                    Vector3 direction = AcademyWorld.SectionPositions[gate].normalized;
                    Vector3 across = Vector3.Cross(Vector3.up, direction);
                    for (int side = -1; side <= 1; side += 2)
                        for (int tile = 0; tile < 7; tile++)
                        {
                            Vector3 p = direction * (12.7f + tile * .72f) + across * (side * 2.25f) + Vector3.up * .051f;
                            inset.Rock(p, new Vector3(.13f, .012f, .20f), gate * .9f + tile * .3f);
                        }
                }
            }
            else
            {
                // Fine, shallow ruler marks at the exhibit apron give the plaza a human scale.
                for (int i = 0; i < 11; i++)
                {
                    Vector3 p = new Vector3((i - 5) * .4f, .105f, 6.8f);
                    inset.Box(p, new Vector3(.025f, .008f, i % 5 == 0 ? .35f : .16f));
                }
            }
            CreateMesh("Worn approach cobbles and measuring inlay", island, inset,
                LumenMaterials.GetSurface("stone", new Color(.53f, .53f, .45f), 1, 0, .31f), motion);
        }

        private static void AddSurveyCourtFlowers(CampusMeshDraft leaves, CampusMeshDraft petals, int count)
        {
            for (int flower = 0; flower < count; flower++)
            {
                // Plant the outside shoulder of the mosaic and leave its approach open.
                float angle = Mathf.Lerp(-.85f, .85f, (float)flower / (count - 1));
                Vector3 direction = new Vector3(-Mathf.Cos(angle), 0, Mathf.Sin(angle));
                Vector3 stem = SurveyorCampusCraft.SurveyCourtCenter + direction * (1.46f + flower % 2 * .17f);
                float height = .28f + flower % 3 * .09f;
                leaves.Stem(stem, height, .011f);
                leaves.Leaf(stem + Vector3.up * (height * .42f), direction * .16f + Vector3.up * .12f, .05f);
                petals.Flower(stem + Vector3.up * height, .076f + flower % 2 * .018f, flower * 2.4f);
            }
        }

        private static void AddFountain(Transform parent, CampusAmbientMotion motion)
        {
            Vector3 basin = AcademyWorld.FountainPosition;
            var water = new CampusMeshDraft();
            // This animated surface is the only lower water layer. Leave room for its full wave range.
            const int rings = 7, slices = 40;
            const float innerRadius = .30f, ringWidth = .292f, waterline = .073f;
            for (int ring = 0; ring < rings; ring++)
                for (int slice = 0; slice < slices; slice++)
                {
                    float a = slice * Mathf.PI * 2 / slices, b = (slice + 1) * Mathf.PI * 2 / slices;
                    float inner = innerRadius + ring * ringWidth, outer = inner + ringWidth;
                    Vector3 p0 = basin + new Vector3(Mathf.Sin(a) * inner, waterline, Mathf.Cos(a) * inner);
                    Vector3 p1 = basin + new Vector3(Mathf.Sin(b) * inner, waterline, Mathf.Cos(b) * inner);
                    Vector3 p2 = basin + new Vector3(Mathf.Sin(b) * outer, waterline, Mathf.Cos(b) * outer);
                    Vector3 p3 = basin + new Vector3(Mathf.Sin(a) * outer, waterline, Mathf.Cos(a) * outer);
                    water.Quad(p0, p3, p2, p1);
                }
            var surface = CreateMesh("Fountain / moving water surface", parent, water,
                LumenMaterials.Get("campus-fountain-deep-water", new Color(.16f, .67f, .73f), .13f, .88f, .045f), motion);
            motion.SetWater(surface.GetComponent<MeshFilter>().sharedMesh, surface.transform);
            var streams = new CampusMeshDraft();
            const int spouts = 6, segments = 10;
            for (int spout = 0; spout < spouts; spout++)
            {
                float a = spout * Mathf.PI * 2 / spouts + .44f;
                Vector3 radial = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                Vector3 side = Vector3.Cross(Vector3.up, radial);
                for (int step = 0; step < segments; step++)
                {
                    float t = step / (float)segments, next = (step + 1) / (float)segments;
                    Vector3 p = basin + FountainStream(radial, t);
                    Vector3 q = basin + FountainStream(radial, next);
                    Vector3 pEdge = side * Mathf.Lerp(.078f, .046f, t);
                    Vector3 qEdge = side * Mathf.Lerp(.078f, .046f, next);
                    streams.Quad(p - pEdge, q - qEdge, q + qEdge, p + pEdge, true);
                }
            }
            CreateMesh("Fountain / six curved overflow ribbons", parent, streams,
                LumenMaterials.Get("campus-fountain-stream", new Color(.36f, .83f, .88f), .05f, .82f, .15f), motion);
            var ringMesh = CampusMeshDraft.RippleMesh();
            for (int i = 0; i < 3; i++)
            {
                var ring = new GameObject("Fountain / quiet expanding ripple").transform;
                ring.SetParent(parent, false);
                ring.localPosition = basin + Vector3.up * (.099f + i * .002f);
                ring.localScale = Vector3.one * (.75f + i * .57f);
                ring.gameObject.AddComponent<MeshFilter>().sharedMesh = ringMesh;
                ring.gameObject.AddComponent<MeshRenderer>().sharedMaterial = LumenMaterials.Get("campus-fountain-foam",
                    new Color(.57f, .83f, .80f), 0, .65f, .13f);
                SetRenderer(ring.GetComponent<MeshRenderer>());
                motion.AddRipple(ring, i * 1.7f);
            }
            motion.OwnMesh(ringMesh);
        }

        private static Vector3 FountainStream(Vector3 radial, float t)
        {
            return Vector3.up * (1.195f + .65f * t - 1.748f * t * t) + radial * (.91f + t * 1.08f);
        }

        private static void BindExistingWind(Transform academy, CampusAmbientMotion motion)
        {
            // Bind once. No per-frame hierarchy searches or mutations of static-batched expedition art.
            foreach (var renderer in academy.GetComponentsInChildren<MeshRenderer>())
            {
                if (renderer.isPartOfStaticBatch) continue;
                var item = renderer.transform;
                if (item.name == "Academy fabric pennant")
                {
                    var pivot = new GameObject("Pennant / wind hinge").transform;
                    pivot.SetParent(item.parent, false);
                    pivot.localPosition = item.localPosition + new Vector3(-.5f, .9f, 0);
                    var siblings = new List<Transform>();
                    foreach (Transform candidate in item.parent)
                        if (candidate == item || ((candidate.name == "Pennant gold embroidery" || candidate.name == "Pennant discovery emblem")
                            && Vector3.Distance(candidate.localPosition, item.localPosition) < 1.1f)) siblings.Add(candidate);
                    foreach (var sibling in siblings) sibling.SetParent(pivot, true);
                    motion.AddWind(pivot, motion.MovingCount * .53f, 2.5f);
                    motion.AddCloth(item.GetComponent<MeshFilter>(), motion.MovingCount * .71f);
                }
                else if (item.name == "Faceted canopy")
                {
                    Transform hinge = item.parent && item.parent.name == "Crown / wind hinge" ? item.parent : item;
                    motion.AddWind(hinge, hinge.position.x * .13f + hinge.position.z * .2f, 1.15f);
                }
                else if (item.name == "Still reflective water")
                    renderer.sharedMaterial = LumenMaterials.Get("campus-fountain-underwater", new Color(.24f, .45f, .45f), .08f, .82f);
            }
        }

        private static GameObject CreateMesh(string name, Transform parent, CampusMeshDraft draft, Material material, CampusAmbientMotion motion)
        {
            var item = new GameObject(name); item.transform.SetParent(parent, false);
            Mesh mesh = draft.ToMesh(name); motion.OwnMesh(mesh);
            item.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = item.AddComponent<MeshRenderer>(); renderer.sharedMaterial = material; SetRenderer(renderer);
            return item;
        }

        private static void SetRenderer(MeshRenderer renderer)
        {
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = true;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }
    }

    /// <summary>Small original geometry library; all generated vertices are CPU-readable for validation.</summary>
    public sealed class CampusMeshDraft
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Vector2> uv = new List<Vector2>();
        private readonly List<int> triangles = new List<int>();
        public void Triangle(Vector3 a, Vector3 b, Vector3 c, bool twoSided = false)
        {
            int start = vertices.Count; vertices.Add(a); vertices.Add(b); vertices.Add(c);
            uv.Add(new Vector2(a.x, a.z)); uv.Add(new Vector2(b.x, b.z)); uv.Add(new Vector2(c.x, c.z));
            triangles.Add(start); triangles.Add(start + 1); triangles.Add(start + 2);
            // Back faces need their own vertices: shared reversed indices cancel calculated normals.
            if (twoSided) Triangle(c, b, a);
        }
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, bool twoSided = false)
        { Triangle(a, b, c, twoSided); Triangle(a, c, d, twoSided); }
        public void Box(Vector3 p, Vector3 size)
        {
            Vector3 a = p + new Vector3(-size.x, size.y, -size.z) * .5f, b = p + new Vector3(size.x, size.y, -size.z) * .5f;
            Vector3 c = p + new Vector3(size.x, size.y, size.z) * .5f, d = p + new Vector3(-size.x, size.y, size.z) * .5f;
            Quad(a, d, c, b);
            Vector3 down = Vector3.down * size.y;
            Quad(a, b, b + down, a + down); Quad(b, c, c + down, b + down);
            Quad(c, d, d + down, c + down); Quad(d, a, a + down, d + down);
        }
        public void Fan(Vector3 p, float radius, float depth, int seed)
        {
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6, b = (i + 1) * Mathf.PI / 6;
                float ar = radius * (.94f + .06f * Mathf.Sin(seed + i * 1.4f)), br = radius * (.94f + .06f * Mathf.Sin(seed + (i + 1) * 1.4f));
                Triangle(p, p + new Vector3(Mathf.Sin(a) * ar, 0, Mathf.Cos(a) * ar * depth), p + new Vector3(Mathf.Sin(b) * br, 0, Mathf.Cos(b) * br * depth));
            }
        }
        public void Rock(Vector3 p, Vector3 size, float angle)
        {
            Quaternion q = Quaternion.Euler(0, angle * Mathf.Rad2Deg, 0);
            Vector3 x = q * Vector3.right * size.x, z = q * Vector3.forward * size.z;
            Vector3 top = p + Vector3.up * size.y, bottom = p - Vector3.up * size.y * .25f;
            Triangle(p - x, p + z, top); Triangle(p + z, p + x, top); Triangle(p + x, p - z, top); Triangle(p - z, p - x, top);
            Triangle(p + z, p - x, bottom); Triangle(p + x, p + z, bottom); Triangle(p - z, p + x, bottom); Triangle(p - x, p - z, bottom);
        }
        public void Stem(Vector3 p, float height, float radius)
        {
            for (int side = 0; side < 3; side++)
            {
                float a = side * Mathf.PI * 2 / 3, b = (side + 1) * Mathf.PI * 2 / 3;
                Vector3 x = p + new Vector3(Mathf.Sin(a) * radius, 0, Mathf.Cos(a) * radius), y = p + new Vector3(Mathf.Sin(b) * radius, 0, Mathf.Cos(b) * radius);
                Quad(x, y, y + Vector3.up * height, x + Vector3.up * height);
            }
        }
        public void Leaf(Vector3 p, Vector3 axis, float width)
        {
            Vector3 across = Vector3.Cross(axis.normalized, Vector3.up).normalized * width;
            if (across.sqrMagnitude < .0001f) across = Vector3.right * width;
            Vector3 mid = p + axis * .48f + Vector3.up * .025f;
            Triangle(p, mid - across, p + axis, true); Triangle(p, p + axis, mid + across, true);
        }
        public void Flower(Vector3 p, float radius, float phase)
        {
            for (int i = 0; i < 5; i++)
            {
                float angle = phase + i * Mathf.PI * 2 / 5;
                Vector3 d = new Vector3(Mathf.Sin(angle), .25f, Mathf.Cos(angle)), s = Vector3.Cross(Vector3.up, d) * radius * .47f;
                Quad(p, p + d * radius * .55f - s, p + d * radius * 1.25f, p + d * radius * .55f + s, true);
            }
        }
        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = "Numerion campus / " + name };
            if (vertices.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(vertices); mesh.SetUVs(0, uv); mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); mesh.RecalculateTangents(); return mesh;
        }
        public static Mesh RippleMesh()
        {
            var draft = new CampusMeshDraft();
            for (int i = 0; i < 48; i++)
            {
                float a = i * Mathf.PI / 24, b = (i + 1) * Mathf.PI / 24;
                draft.Quad(new Vector3(Mathf.Sin(a) * .99f, 0, Mathf.Cos(a) * .99f), new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)),
                    new Vector3(Mathf.Sin(b), 0, Mathf.Cos(b)), new Vector3(Mathf.Sin(b) * .99f, 0, Mathf.Cos(b) * .99f));
            }
            return draft.ToMesh("thin concentric water ripple");
        }
    }
}
