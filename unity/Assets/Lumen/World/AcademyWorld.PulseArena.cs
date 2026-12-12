using System.Collections.Generic;
using UnityEngine;

namespace Lumen.World
{
    /// <summary>Shared arena dimensions and cover silhouettes for physics, aiming, and bot navigation.</summary>
    public sealed class PulseArenaStage
    {
        public const float HalfWidth = 20f;
        public const float HalfDepth = 18f;
        public const float IslandRadius = 30f;
        public const int MapCount = 3;
        internal const float WallHeight = 2.25f;
        internal const float WallThickness = .48f;
        public static readonly Vector3 IslandCenter = new Vector3(115, .55f, 88);

        internal readonly struct Cover
        {
            internal readonly Vector3 Position, Size;

            internal Cover(float x, float z, float width, float depth, float height)
            {
                Position = new Vector3(x, height * .5f, z);
                Size = new Vector3(width, height, depth);
            }

            internal Bounds Bounds(float margin = 0) =>
                new Bounds(IslandCenter + Position, Size + new Vector3(margin * 2, 0, margin * 2));
        }

        internal static readonly Cover[] Covers =
        {
            new Cover(0, 0, 5.8f, 2.3f, 2.5f),
            new Cover(-10.5f, -5.5f, 4.8f, 2.3f, 2.1f),
            new Cover(10.5f, 5.5f, 4.8f, 2.3f, 2.1f),
            new Cover(-9, 5.8f, 2.1f, 4.2f, 2.25f),
            new Cover(9, -5.8f, 2.1f, 4.2f, 2.25f),
            new Cover(-15, 0, 2.5f, 3.5f, 1.2f),
            new Cover(15, 0, 2.5f, 3.5f, 1.2f)
        };

        private static readonly Cover[][] Layouts =
        {
            Covers,
            new[] {
                new Cover(-7.8f,-7,4.6f,2.4f,2.2f), new Cover(7.8f,7,4.6f,2.4f,2.2f),
                new Cover(0,-3,2.3f,4,2.45f), new Cover(0,6,2.3f,3.2f,2.45f),
                new Cover(-13,3,2.2f,5,2.1f), new Cover(13,-3,2.2f,5,2.1f),
                new Cover(-5,2.5f,2.7f,2.4f,1.25f), new Cover(5,-2.5f,2.7f,2.4f,1.25f) },
            new[] {
                new Cover(-10,-6,2.3f,4.5f,2.3f), new Cover(10,6,2.3f,4.5f,2.3f),
                new Cover(-5.5f,6,5,2.2f,2.1f), new Cover(5.5f,-6,5,2.2f,2.1f),
                new Cover(0,0,4,3,2.6f), new Cover(-13,7.8f,3,2,1.3f),
                new Cover(13,-7.8f,3,2,1.3f), new Cover(-8.5f,0,2,2,1.25f), new Cover(8.5f,0,2,2,1.25f) }
        };

        private static readonly Vector3[] SpawnOffsets =
        {
            new Vector3(0, .12f, -13.3f), new Vector3(-15.5f, .12f, 12.3f),
            new Vector3(15.5f, .12f, 12.3f), new Vector3(0, .12f, 13.3f)
        };

        private static readonly Vector3[] TeamSpawnOffsets =
        {
            new Vector3(-8,.12f,-14), new Vector3(-8,.12f,14),
            new Vector3(8,.12f,-14), new Vector3(8,.12f,14)
        };

        private static readonly Vector2[] WaypointOffsets =
        {
            new Vector2(-17.5f,-12), new Vector2(-17.5f,0), new Vector2(-17.5f,12),
            new Vector2(17.5f,12), new Vector2(17.5f,0), new Vector2(17.5f,-12),
            new Vector2(-6,-11.5f), new Vector2(-5,-2), new Vector2(-5,2), new Vector2(-6,11.5f),
            new Vector2(6,11.5f), new Vector2(5,2), new Vector2(5,-2), new Vector2(6,-11.5f),
            new Vector2(0,-6), new Vector2(0,6)
        };

        public readonly GameObject Root;
        public readonly int Map;
        public readonly bool TeamMode;
        private readonly List<(Transform Part, Quaternion BaseRotation, float Speed)> movingScenery = new List<(Transform, Quaternion, float)>();
        private float sceneryPhase;
        internal Cover[] Layout => Layouts[Map];

        internal void AddMotion(Transform part, float speed) => movingScenery.Add((part, part.localRotation, speed));

        public void PresentScenery(float dt, bool reduced)
        {
            if (reduced)
            {
                if (sceneryPhase == 0) return;
                sceneryPhase = 0;
            }
            else sceneryPhase = (sceneryPhase + dt) % 360;
            foreach (var (part, rest, speed) in movingScenery)
                part.localRotation = rest * Quaternion.AngleAxis(sceneryPhase * speed, Vector3.up);
        }
        public readonly Vector3[] BotSpawns;
        public readonly Vector3[] Waypoints;
        public Vector3 Center => IslandCenter;
        public float FloorY => IslandCenter.y;
        public Vector3 PlayerSpawn => SafeSpawn(0);
        public Bounds PlayableBounds => new Bounds(Center + Vector3.up * 1.5f,
            new Vector3(HalfWidth * 2, 3, HalfDepth * 2));

        internal PulseArenaStage(GameObject root, int map, bool teams)
        {
            Root = root;
            Map = Mathf.Clamp(map, 0, MapCount - 1);
            TeamMode = teams;
            BotSpawns = new[] { SafeSpawn(1), SafeSpawn(2), SafeSpawn(3) };
            var waypoints = new List<Vector3>(WaypointOffsets.Length + 15);
            foreach (var offset in WaypointOffsets) AddClearWaypoint(waypoints, offset.x, offset.y);
            if (Map > 0)
                for (int x = -2; x <= 2; x++)
                    for (int z = -1; z <= 1; z++)
                        AddClearWaypoint(waypoints, x * 6.5f, z * 9f);
            Waypoints = waypoints.ToArray();
        }

        private void AddClearWaypoint(List<Vector3> waypoints, float x, float z)
        {
            var position = Center + new Vector3(x, .02f, z);
            if (!BlocksWalk(position, position)) waypoints.Add(position);
        }

        public Vector3 SafeSpawn(int slot) =>
            Center + (TeamMode ? TeamSpawnOffsets : SpawnOffsets)[Mathf.Clamp(slot, 0, SpawnOffsets.Length - 1)];

        public bool Contains(Vector3 position, float margin = 0)
        {
            Vector3 local = position - Center;
            return Finite(local) && Mathf.Abs(local.x) <= HalfWidth - margin && Mathf.Abs(local.z) <= HalfDepth - margin;
        }

        public Vector3 ClampToFloor(Vector3 position, float margin = .55f)
        {
            if (!Finite(position)) return PlayerSpawn;
            margin = Mathf.Clamp(margin, 0, HalfDepth);
            Vector3 local = position - Center;
            local.x = Mathf.Clamp(local.x, -HalfWidth + margin, HalfWidth - margin);
            local.y = .02f;
            local.z = Mathf.Clamp(local.z, -HalfDepth + margin, HalfDepth - margin);
            return Center + local;
        }

        public bool BlocksSegment(Vector3 from, Vector3 to) => Blocks(from, to, 0);

        public bool TryPulseSurface(Ray ray, float maximum, out float distance, out Vector3 normal)
        {
            distance = maximum;
            normal = Vector3.zero;
            foreach (var cover in Layout) Consider(cover.Bounds(), ray, ref distance, ref normal);

            Vector3 wallCenter = Center + Vector3.up * (WallHeight * .5f);
            float wallOffset = WallThickness * .5f;
            var side = new Vector3(WallThickness, WallHeight, (HalfDepth + WallThickness) * 2);
            var end = new Vector3(HalfWidth * 2, WallHeight, WallThickness);
            Consider(new Bounds(wallCenter + Vector3.right * (HalfWidth + wallOffset), side), ray, ref distance, ref normal);
            Consider(new Bounds(wallCenter + Vector3.left * (HalfWidth + wallOffset), side), ray, ref distance, ref normal);
            Consider(new Bounds(wallCenter + Vector3.forward * (HalfDepth + wallOffset), end), ray, ref distance, ref normal);
            Consider(new Bounds(wallCenter + Vector3.back * (HalfDepth + wallOffset), end), ray, ref distance, ref normal);

            if (ray.direction.y < -.001f)
            {
                float candidate = (FloorY - ray.origin.y) / ray.direction.y;
                if (candidate >= 0 && candidate <= distance && Contains(ray.GetPoint(candidate)))
                {
                    distance = candidate;
                    normal = Vector3.up;
                }
            }
            return normal != Vector3.zero;
        }

        private static void Consider(Bounds bounds, Ray ray, ref float nearest, ref Vector3 normal)
        {
            if (bounds.Contains(ray.origin) || !bounds.IntersectRay(ray, out float candidate) ||
                !float.IsFinite(candidate) || candidate > nearest) return;
            Vector3 face = ray.GetPoint(candidate) - bounds.center;
            Vector3 span = bounds.extents;
            float x = Mathf.Abs(face.x) / span.x;
            float y = Mathf.Abs(face.y) / span.y;
            float z = Mathf.Abs(face.z) / span.z;
            normal = x >= y && x >= z ? Vector3.right * Mathf.Sign(face.x) :
                y >= z ? Vector3.up * Mathf.Sign(face.y) : Vector3.forward * Mathf.Sign(face.z);
            nearest = candidate;
        }

        public bool BlocksWalk(Vector3 from, Vector3 to, float margin = .4f)
        {
            if (!Contains(from) || !Contains(to, margin)) return true;
            from.y = to.y = FloorY + .55f;
            return Blocks(from, to, Mathf.Max(0, margin));
        }

        private bool Blocks(Vector3 from, Vector3 to, float margin)
        {
            Vector3 delta = to - from;
            if (!Finite(from) || !Finite(delta)) return true;
            float length = delta.magnitude;
            var ray = new Ray(from, length > .001f ? delta / length : Vector3.forward);
            foreach (var cover in Layout)
            {
                var bounds = cover.Bounds(margin);
                if (bounds.Contains(from) || bounds.IntersectRay(ray, out float distance) && distance <= length) return true;
            }
            return false;
        }

        private static bool Finite(Vector3 position) =>
            float.IsFinite(position.x) && float.IsFinite(position.y) && float.IsFinite(position.z);
    }

    public static partial class AcademyWorld
    {
        public static PulseArenaStage BuildPulseArena(Transform parent, int map = 0, bool teams = false) =>
            new Builder(false).BuildPulseArenaStage(parent, map, teams);

        private sealed partial class Builder
        {
            private Color ArenaInk = new Color(.13f, .22f, .28f);
            private Color ArenaStone = new Color(.43f, .56f, .57f);
            private Color ArenaSand = new Color(.71f, .61f, .45f);
            private Color ArenaMint = new Color(.34f, .92f, .83f);
            private Color ArenaGold = new Color(.99f, .66f, .33f);
            private static readonly Mesh[,] ArenaMarkings = new Mesh[2, 2];

            public PulseArenaStage BuildPulseArenaStage(Transform parent, int map, bool teams)
            {
                map = Mathf.Clamp(map, 0, PulseArenaStage.MapCount - 1);
                string name = map == 1 ? "Prílivová stanica" : map == 2 ? "Kryštálová baňa" : "Pulzná aréna";
                var group = new GameObject("Numerion / " + name);
                group.SetActive(false);
                group.transform.SetParent(parent, false);
                group.transform.position = PulseArenaStage.IslandCenter;
                Transform area = group.transform;
                var stage = new PulseArenaStage(group, map, teams);
                if (map == 1)
                {
                    ArenaInk = new Color(.085f, .24f, .32f); ArenaStone = new Color(.25f, .45f, .53f);
                    ArenaSand = new Color(.64f, .78f, .77f); ArenaMint = new Color(.32f, .94f, 1f);
                    ArenaGold = new Color(1f, .63f, .34f);
                }
                else if (map == 2)
                {
                    ArenaInk = new Color(.17f, .13f, .27f); ArenaStone = new Color(.39f, .32f, .50f);
                    ArenaSand = new Color(.57f, .47f, .63f); ArenaMint = new Color(.46f, .99f, .84f);
                    ArenaGold = new Color(1f, .69f, .45f);
                }

                Disc("Meadow", area, Vector3.down * .12f, PulseArenaStage.IslandRadius, 1.13f,
                    map == 1 ? new Color(.25f, .52f, .53f) : map == 2 ? new Color(.36f, .30f, .48f) : new Color(.37f, .59f, .47f), true);
                IslandStonework(area, PulseArenaStage.IslandRadius, ArenaMint);
                ArenaBox("Arena floor / dressed stone", area, new Vector3(0, -.32f, 0),
                    new Vector3(PulseArenaStage.HalfWidth * 2 + 1, .64f, PulseArenaStage.HalfDepth * 2 + 1), ArenaStone, true);
                DressArenaCourt(area, stage);
                BuildArenaBoundary(area);
                for (int i = 0; i < stage.Layout.Length; i++)
                    DressArenaCover(area, stage.Layout[i], i, map);
                BuildArenaCrest(area, name.ToUpperInvariant(), stage);
                DressArenaLandmarks(area, stage);
                DressArenaVista(area, stage);
                return stage;
            }

            private void DressArenaCourt(Transform area, PulseArenaStage stage)
            {
                ArenaBox("Central inlay", area, new Vector3(0, .012f, 0), new Vector3(10, .02f, 27), ArenaInk);
                for (int side = -1; side <= 1; side += 2)
                {
                    ArenaBox("Circuit wing inlay", area, new Vector3(side * 15.1f, .013f, 0), new Vector3(8.7f, .02f, 30), ArenaSand);
                    ArenaBox("Cross-lane inlay", area, new Vector3(0, .024f, side * 10.2f), new Vector3(28.8f, .016f, 2.4f), ArenaStone);
                }
                for (int i = 0; i < 4; i++)
                {
                    Vector3 local = stage.SafeSpawn(i) - stage.Center;
                    Disc("Launch pad", area, new Vector3(local.x, .04f, local.z), 1.45f, .026f, ArenaInk, false, .15f);
                }

                int mode = stage.TeamMode ? 1 : 0;
                if (!ArenaMarkings[mode, 0] || !ArenaMarkings[mode, 1])
                {
                    var mint = new CampusMeshDraft();
                    var gold = new CampusMeshDraft();
                    for (int i = 0; i < 4; i++)
                    {
                        Vector3 local = stage.SafeSpawn(i) - stage.Center;
                        var draft = (stage.TeamMode ? i % 2 == 0 : i == 0) ? mint : gold;
                        var pad = new Vector3(local.x, .049f, local.z);
                        FloorRing(draft, pad, 1.21f, 1.29f);
                        Vector3 direction = local.z > 0 ? Vector3.back : Vector3.forward;
                        Vector3 arrow = pad + direction * .52f;
                        draft.Triangle(arrow, pad - direction * .26f + Vector3.right * .43f,
                            pad - direction * .26f - Vector3.right * .43f, true);
                    }
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var draft = side < 0 ? mint : gold;
                        FloorStrip(draft, side * 5.1f, -13.3f, .08f, 26.6f);
                        FloorStrip(draft, side * 18.75f, -14.8f, .12f, 29.6f);
                        for (int i = -3; i <= 3; i++) FloorStrip(draft, side * 16.65f, i * 4f - .5f, .18f, 1);
                    }
                    ArenaMarkings[mode, 0] = mint.ToMesh("Pulse arena / mint course markings");
                    ArenaMarkings[mode, 1] = gold.ToMesh("Pulse arena / copper course markings");
                }

                RaceMesh(area, "Mint launch and route markings", ArenaMarkings[mode, 0],
                    LumenMaterials.Get("pulse arena mint markings " + stage.Map, ArenaMint, .05f, .42f, .22f));
                RaceMesh(area, "Amber launch and route markings", ArenaMarkings[mode, 1],
                    LumenMaterials.Get("pulse arena amber markings " + stage.Map, ArenaGold, .05f, .42f, .22f));
            }

            private void BuildArenaBoundary(Transform area)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * (PulseArenaStage.HalfWidth + .24f);
                    float z = side * (PulseArenaStage.HalfDepth + .24f);
                    ArenaBox("Long safety wall", area, new Vector3(x, PulseArenaStage.WallHeight * .5f, 0),
                        new Vector3(PulseArenaStage.WallThickness, PulseArenaStage.WallHeight, 36.96f), ArenaInk, true);
                    ArenaBox("End safety wall", area, new Vector3(0, PulseArenaStage.WallHeight * .5f, z),
                        new Vector3(40, PulseArenaStage.WallHeight, PulseArenaStage.WallThickness), ArenaInk, true);
                    Color glow = side < 0 ? ArenaMint : ArenaGold;
                    ArenaBox("Long cap", area, new Vector3(x, 2.26f, 0), new Vector3(.56f, .08f, 36.96f), ArenaSand);
                    ArenaBox("End cap", area, new Vector3(0, 2.26f, z), new Vector3(40, .08f, .56f), ArenaSand);
                    for (int panel = -2; panel <= 2; panel++)
                    {
                        ArenaBox("Edge wall signal", area, new Vector3(x - side * .246f, 1.71f, panel * 5.9f),
                            new Vector3(.02f, .10f, 2.6f), glow, glow: .42f);
                        ArenaBox("End wall signal", area, new Vector3(panel * 6.6f, 1.71f, z - side * .246f),
                            new Vector3(2.9f, .10f, .02f), glow, glow: .42f);
                    }
                }

                for (int x = -1; x <= 1; x += 2)
                    for (int z = -1; z <= 1; z += 2)
                        ArenaPylon(area, new Vector3(x * 20.7f, 0, z * 18.8f), z < 0 ? ArenaMint : ArenaGold);
            }

            private void ArenaPylon(Transform area, Vector3 at, Color glow)
            {
                ArenaBox("Signal foot", area, at + Vector3.up * .37f, new Vector3(1.28f, .74f, 1.28f), ArenaSand);
                ArenaBox("Signal mast", area, at + Vector3.up * 1.85f, new Vector3(.48f, 3.25f, .48f), ArenaInk);
                ArenaBox("Signal lantern", area, at + Vector3.up * 3.2f, new Vector3(.71f, .74f, .71f), glow, glow: .56f);
                ArenaBox("Signal roof", area, at + Vector3.up * 3.62f, new Vector3(1.03f, .16f, 1.03f), ArenaSand);
            }

            private void DressArenaCover(Transform area, PulseArenaStage.Cover cover, int index, int map)
            {
                Vector3 at = cover.Position;
                Vector3 size = cover.Size;
                Color signal = at.z <= 0 ? ArenaMint : ArenaGold;
                ArenaBox("Pulse cover " + (index + 1), area, at, size, ArenaInk, true);
                ArenaBox("Stone cap", area, at + Vector3.up * (size.y * .5f - .065f),
                    new Vector3(size.x + .06f, .14f, size.z + .06f), ArenaStone);
                for (int side = -1; side <= 1; side += 2)
                {
                    ArenaBox("Cover rib", area, at + new Vector3(side * (size.x * .5f + .017f), 0, 0),
                        new Vector3(.036f, size.y * .75f, size.z * .80f), ArenaSand);
                    ArenaBox("Cover face signal", area, at + new Vector3(0, size.y * .20f, side * (size.z * .5f + .011f)),
                        new Vector3(size.x * .66f, .105f, .025f), signal, glow: .5f);
                    if (map == 0) continue;
                    int count = map == 1 ? 5 : 3;
                    for (int rib = 0; rib < count; rib++)
                    {
                        float x = size.x * Mathf.Lerp(-.34f, .34f, rib / (count - 1f));
                        var piece = ArenaBox(map == 1 ? "Storm shutter slat" : "Ore seam", area,
                            at + new Vector3(x, -size.y * .13f, side * (size.z * .5f + .016f)),
                            new Vector3(map == 1 ? .095f : .035f, size.y * .36f, .035f), map == 1 ? ArenaStone : signal,
                            glow: map == 1 ? 0 : .26f);
                        if (map == 2) piece.transform.localRotation = Quaternion.Euler(0, 0, -24 + rib * 17);
                    }
                }
            }

            private void BuildArenaCrest(Transform area, string name, PulseArenaStage stage)
            {
                var ring = Torus("Arena crest / orbit", area, new Vector3(0, 4.35f, 0), 1.22f, .06f,
                    ArenaGold, new Vector3(64, 0, 0));
                ring.GetComponent<Renderer>().sharedMaterial = LumenMaterials.Get("pulse crest orbit " + name, ArenaGold, .45f, .59f, .26f);
                var core = Shape("Arena crest / pulse prism", PrimitiveType.Cube, area, new Vector3(0, 4.35f, 0),
                    Vector3.one * .67f, ArenaMint, false, .16f, .6f, .68f);
                core.transform.localRotation = Quaternion.Euler(35, 45, 35);
                stage.AddMotion(core.transform, 19);
                WorldLabels.Create(area, name, new Vector3(0, 3.15f, 17.4f), 1.15f, cream);
                WorldLabels.Create(area, "NUMERION · TRÉNING", new Vector3(0, 3.15f, -17.4f), 1.02f, cream);
            }

            private void DressArenaLandmarks(Transform area, PulseArenaStage stage)
            {
                int map = stage.Map;
                for (int side = -1; side <= 1; side += 2)
                {
                    var glow = side < 0 ? ArenaMint : ArenaGold;
                    if (map == 1)
                    {
                        for (int tower = -1; tower <= 1; tower++)
                        {
                            Vector3 at = new Vector3(side * 23.1f, 0, tower * 8.6f);
                            Shape("Tide intake tower", PrimitiveType.Cylinder, area, at + Vector3.up * 1.95f,
                                new Vector3(2.35f, 1.95f, 2.35f), ArenaInk, false, .30f, .57f);
                            for (int ring = 0; ring < 3; ring++)
                                Shape("Water gauge band", PrimitiveType.Cylinder, area, at + Vector3.up * (1 + ring * 1.22f),
                                    new Vector3(2.51f, .065f, 2.51f), ring == 1 ? glow : ArenaSand, false, .38f, .54f, ring == 1 ? .52f : 0);
                            var rotor = Shape("Tide intake rotor", PrimitiveType.Cylinder, area, at + Vector3.up * 4.10f,
                                new Vector3(.46f, .18f, .46f), ArenaSand, false, .41f, .47f);
                            // Keep rotor fins in world scale and clear of the arena collision.
                            var pivot = new GameObject("Tide rotor blades").transform;
                            pivot.SetParent(area, false);
                            pivot.localPosition = rotor.transform.localPosition;
                            for (int blade = 0; blade < 3; blade++)
                            {
                                Quaternion turn = Quaternion.Euler(0, blade * 120, 0);
                                var fin = ArenaBox("Tide rotor fin", pivot, turn * Vector3.forward * .66f, new Vector3(.22f, .09f, .92f), glow);
                                fin.transform.localRotation = turn;
                            }
                            stage.AddMotion(pivot, side * (52 + tower * 10));
                        }
                        var pipe = Shape("Tide return pipe", PrimitiveType.Cylinder, area, new Vector3(side * 23.1f, 3, 0),
                            new Vector3(.94f, 9.3f, .94f), ArenaStone, false, .35f, .60f);
                        pipe.transform.localRotation = Quaternion.Euler(90, 0, 0);
                    }
                    else if (map == 2)
                    {
                        for (int vein = 0; vein < 4; vein++)
                            for (int shard = 0; shard < 3; shard++)
                            {
                                float height = 2.2f + ((vein + shard * 2) % 4) * .75f;
                                var crystal = Shape("Luminous crystal seam", PrimitiveType.Cube, area,
                                    new Vector3(side * (22.3f + shard * .91f), height * .36f, (vein - 1.5f) * 5.4f + (shard - 1) * .85f),
                                    new Vector3(.61f, height, .61f), Color.Lerp(glow, ArenaStone, shard * .17f),
                                    false, .31f, .67f, shard == 0 ? .46f : .18f);
                                crystal.transform.localRotation = Quaternion.Euler((shard - 1) * 18, 45 + vein * 17, -side * (8 + shard * 13));
                            }
                        for (int rail = -1; rail <= 1; rail += 2)
                            ArenaBox("Service rail", area, new Vector3(side * 21.24f + rail * .24f, .12f, 0),
                                new Vector3(.10f, .12f, 28), ArenaSand);
                        for (int pillar = -1; pillar <= 1; pillar++)
                        {
                            var at = new Vector3(side * 21.5f, 3.4f, pillar * 8.7f);
                            ArenaBox("Mine warning mast", area, at - Vector3.up * 1.55f, new Vector3(.16f, 3.1f, .18f), ArenaInk);
                            var lantern = ArenaBox("Mine signal crystal", area, at, new Vector3(.36f, .52f, .36f), glow, glow: .42f);
                            lantern.transform.localRotation = Quaternion.Euler(25, 45, 0);
                            stage.AddMotion(lantern.transform, side * 22);
                        }
                    }
                    else
                    {
                        for (int marker = -1; marker <= 1; marker++)
                        {
                            var mast = new Vector3(marker * 5.9f, 3.55f, side * 19.8f);
                            ArenaBox("Tournament mast", area, mast, new Vector3(.12f, 7.1f, .12f), ArenaSand);
                            ArenaBox("Academy pennant", area, mast + new Vector3(.56f, 2.3f, 0),
                                new Vector3(1.08f, 1.61f, .08f), glow, glow: .16f);
                        }
                    }
                }
            }

            private GameObject ArenaBox(string name, Transform area, Vector3 position, Vector3 size,
                Color color, bool solid = false, float glow = 0) =>
                Shape(name, PrimitiveType.Cube, area, position, size, color, solid, 0, .4f, glow);

            private static void FloorStrip(CampusMeshDraft draft, float x, float z, float width, float length)
            {
                var start = new Vector3(x - width * .5f, .043f, z);
                draft.Quad(start, start + Vector3.forward * length,
                    start + new Vector3(width, 0, length), start + Vector3.right * width);
            }

            private static void FloorRing(CampusMeshDraft draft, Vector3 center, float inner, float outer)
            {
                const int segments = 32;
                for (int i = 0; i < segments; i++)
                {
                    float a = i * Mathf.PI * 2 / segments, b = (i + 1) * Mathf.PI * 2 / segments;
                    var from = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    var to = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b));
                    draft.Quad(center + from * inner, center + to * inner, center + to * outer, center + from * outer, true);
                }
            }
        }
    }
}
