using System.Collections.Generic;
using UnityEngine;

namespace Lumen.World
{
    // The first circuit keeps its original entry points for map and tutorial callers.
    public static class CloudRaceCourse
    {
        public const string Name = "Oblačný okruh";
        public const int LapCount = 2;
        public const float IslandRadius = 36.5f;
        public const float RoadHalfWidth = 3.1f;
        public static readonly Vector3 Island = RaceTracks.Get(0).Island;
        public static readonly Mark[] Line = RaceTracks.Get(0).Line;
        public static readonly Mark[] Gates = RaceTracks.Get(0).Gates;
        public static readonly Mark[] Pads = RaceTracks.Get(0).Pads;

        public static bool OnRoad(Vector3 worldPosition) => RaceTracks.Get(0).OnRoad(worldPosition);

        public readonly struct Mark
        {
            public readonly Vector3 Position, Forward;
            public Vector3 Right => Vector3.Cross(Vector3.up, Forward);
            private readonly float gateHalfWidth;

            public Mark(Vector3 position, Vector3 forward, float halfWidth = RoadHalfWidth)
            {
                Position = position;
                Forward = forward;
                gateHalfWidth = halfWidth;
            }

            public bool CrossedForward(Vector3 before, Vector3 after)
            {
                float a = Vector3.Dot(before - Position, Forward), b = Vector3.Dot(after - Position, Forward);
                if (a >= 0 || b < 0) return false;
                Vector3 crossing = Vector3.LerpUnclamped(before, after, -a / (b - a)) - Position;
                return Mathf.Abs(Vector3.Dot(crossing, Right)) <= gateHalfWidth && Mathf.Abs(crossing.y) < 1.5f;
            }

            public bool OnPad(Vector3 point)
            {
                Vector3 offset = point - Position;
                return Mathf.Abs(Vector3.Dot(offset, Forward)) <= 1.2f && Mathf.Abs(Vector3.Dot(offset, Right)) <= .95f
                    && Mathf.Abs(offset.y) < 1.5f;
            }
        }

    }

    // The same authored center line defines the road, directed checkpoints, bot lanes and recovery.
    public sealed class RaceTrack
    {
        public const int ItemLanesPerRow = 3;
        public const float ItemLaneSpacing = 1.4f;
        public const float ItemPickupHalfWidth = .60f;
        private const int Subdivisions = 7;
        private readonly float[] segmentStarts;
        private readonly Vector2[] bends;
        public readonly int Index, LapCount, LayoutVersion;
        public readonly string Name, Description;
        public readonly Vector3 Island;
        public readonly float IslandRadius, RoadHalfWidth, Length;
        internal readonly float SceneryScale;
        public readonly CloudRaceCourse.Mark[] Line, Gates, Pads, Items;
        public IReadOnlyList<RaceShortcut> Shortcuts { get; }
        public IReadOnlyList<RaceRamp> Ramps { get; }
        public IReadOnlyList<RaceObstacle> Obstacles { get; }

        internal RaceTrack(int index, string name, string description, Vector3 island, float radius, float width,
            float routeScale, Vector2[] path, int[] gateBends, (int bend, float offset)[] padBends,
            int layoutVersion = RaceTracks.FeatureLayoutVersion)
        {
            Index = index;
            LayoutVersion = layoutVersion;
            Name = name;
            Description = description;
            Island = island;
            IslandRadius = radius;
            RoadHalfWidth = width;
            SceneryScale = routeScale;
            LapCount = CloudRaceCourse.LapCount;
            bends = path;
            if (routeScale != 1)
                for (int i = 0; i < path.Length; i++) bends[i] *= routeScale;
            Line = new CloudRaceCourse.Mark[path.Length * Subdivisions];
            segmentStarts = new float[Line.Length + 1];
            for (int i = 0; i < Line.Length; i++)
            {
                float t = i / (float)Subdivisions;
                Line[i] = new CloudRaceCourse.Mark(Sample(t), (Sample(t + .015f) - Sample(t - .015f)).normalized, width);
            }
            for (int i = 0; i < Line.Length; i++)
                segmentStarts[i + 1] = segmentStarts[i] + Vector3.Distance(Line[i].Position, Line[(i + 1) % Line.Length].Position);
            Length = segmentStarts[Line.Length];
            Gates = new CloudRaceCourse.Mark[gateBends.Length];
            for (int i = 0; i < Gates.Length; i++) Gates[i] = Line[gateBends[i] * Subdivisions];
            Pads = OffsetMarks(padBends);
            Items = new[] { Gates[1], Gates[2] };
            Shortcuts = System.Array.AsReadOnly(RaceShortcut.ForCircuit(this, segmentStarts));
            Ramps = System.Array.AsReadOnly(RaceTrackFeatures.RampsFor(this, segmentStarts));
            Obstacles = System.Array.AsReadOnly(RaceTrackFeatures.ObstaclesFor(this, segmentStarts));
        }

        public int ItemBoxCount => Items.Length * ItemLanesPerRow;

        public CloudRaceCourse.Mark ItemBox(int index)
        {
            var row = Items[index / ItemLanesPerRow];
            float offset = (index % ItemLanesPerRow - 1) * ItemLaneSpacing;
            return new CloudRaceCourse.Mark(row.Position + row.Right * offset, row.Forward, ItemPickupHalfWidth);
        }

        private CloudRaceCourse.Mark[] OffsetMarks((int bend, float offset)[] placements)
        {
            var marks = new CloudRaceCourse.Mark[placements.Length];
            for (int i = 0; i < marks.Length; i++)
            {
                var pad = placements[i];
                var mark = Line[pad.bend * Subdivisions + 2];
                marks[i] = new CloudRaceCourse.Mark(mark.Position + mark.Right * pad.offset, mark.Forward, RoadHalfWidth);
            }
            return marks;
        }

        private Vector3 Sample(float t)
        {
            int i = Mathf.FloorToInt(t), n = bends.Length;
            Vector2 a = bends[(i - 1 + n) % n], b = bends[(i + n) % n];
            Vector2 c = bends[(i + 1 + n) % n], d = bends[(i + 2 + n) % n];
            float x = t - i, x2 = x * x, x3 = x2 * x;
            Vector2 point = .5f * (2 * b + (c - a) * x + (2 * a - 5 * b + 4 * c - d) * x2 + (-a + 3 * b - 3 * c + d) * x3);
            return Island + new Vector3(point.x, 0, point.y);
        }

        public CloudRaceCourse.Mark SampleDistance(float distance)
        {
            if (!float.IsFinite(distance)) return Line[0];
            float wrapped = Mathf.Repeat(distance, Length);
            int lower = 0, upper = Line.Length;
            while (upper - lower > 1)
            {
                int mid = (lower + upper) / 2;
                if (segmentStarts[mid] <= wrapped) lower = mid;
                else upper = mid;
            }
            var a = Line[lower];
            var b = Line[(lower + 1) % Line.Length];
            float t = Mathf.InverseLerp(segmentStarts[lower], segmentStarts[lower + 1], wrapped);
            return new CloudRaceCourse.Mark(Vector3.Lerp(a.Position, b.Position, t),
                Vector3.Lerp(a.Forward, b.Forward, t).normalized, RoadHalfWidth);
        }

        public bool OnRoad(Vector3 worldPosition) =>
            NearestDistance(worldPosition, out _) <= RoadHalfWidth * RoadHalfWidth || NearShortcut(worldPosition, 0);

        public bool NearShortcut(Vector3 worldPosition, float margin)
        {
            for (int i = 0; i < Shortcuts.Count; i++)
                if (Shortcuts[i].TryProject(worldPosition, margin, out _, out _)) return true;
            return false;
        }

        public float DistanceAlong(Vector3 worldPosition, int nextGate = -1)
        {
            float nearest = NearestDistance(worldPosition, out float distance);
            for (int i = 0; i < Shortcuts.Count; i++)
            {
                var route = Shortcuts[i];
                if (nextGate >= 0 && route.NextGate != nextGate) continue;
                if (!route.TryProject(worldPosition, 0, out float candidate, out float progress) || candidate >= nearest) continue;
                nearest = candidate;
                distance = progress;
            }
            return distance < Length ? distance : 0;
        }

        internal float MainLineDistanceSquared(Vector3 worldPosition) => NearestDistance(worldPosition, out _);

        private float NearestDistance(Vector3 worldPosition, out float along)
        {
            along = 0;
            if (!float.IsFinite(worldPosition.sqrMagnitude)) return float.PositiveInfinity;
            worldPosition.y = Island.y;
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < Line.Length; i++)
            {
                Vector3 start = Line[i].Position, segment = Line[(i + 1) % Line.Length].Position - start;
                float t = Mathf.Clamp01(Vector3.Dot(worldPosition - start, segment) / segment.sqrMagnitude);
                float distance = (start + segment * t - worldPosition).sqrMagnitude;
                if (distance >= nearest) continue;
                nearest = distance;
                along = Mathf.Lerp(segmentStarts[i], segmentStarts[i + 1], t);
            }
            return nearest;
        }
    }

    public static class RaceTracks
    {
        public const int LegacyLayoutVersion = 36;
        public const int FeatureLayoutVersion = 48;
        public const int CanyonLayoutVersion = 49;

        private static readonly RaceTrack[] Tracks =
        {
            new RaceTrack(0, CloudRaceCourse.Name, "Široké oblúky na prvú jazdu.", new Vector3(72, .55f, -102),
                CloudRaceCourse.IslandRadius, CloudRaceCourse.RoadHalfWidth, 1.60f, new Vector2[]
                {
                    new Vector2(0,-10.5f), new Vector2(8,-10.5f), new Vector2(14,-8.5f), new Vector2(17,-4.5f),
                    new Vector2(17.4f,.5f), new Vector2(14.5f,5.5f), new Vector2(9,7.5f), new Vector2(4,10.1f),
                    new Vector2(-3,10.8f), new Vector2(-8,8.1f), new Vector2(-13,5.8f), new Vector2(-16.5f,2),
                    new Vector2(-17,-3), new Vector2(-14,-7.7f), new Vector2(-8,-10), new Vector2(-4,-10.5f)
                }, new[] { 0, 4, 8, 12 }, new[] { (1, .8f), (6, -.85f), (11, .85f), (14, -.65f) }),
            new RaceTrack(1, "Prílivový priesmyk", "Pobrežná rovinka a séria prepojených zákrut.", new Vector3(183, .65f, -81),
                48.5f, 3.5f, 1.95f, new Vector2[]
                {
                    new Vector2(0,-10.5f), new Vector2(10,-10.5f), new Vector2(17,-9), new Vector2(20,-4),
                    new Vector2(19,2), new Vector2(14,5), new Vector2(8,4), new Vector2(4,6),
                    new Vector2(1,11), new Vector2(-7,13), new Vector2(-16,10), new Vector2(-20,4),
                    new Vector2(-20,-4), new Vector2(-16,-10), new Vector2(-8,-11), new Vector2(-4,-10.5f)
                }, new[] { 0, 4, 8, 12 }, new[] { (1, .55f), (5, .85f), (9, -.75f), (13, .55f) }),
            new RaceTrack(2, "Krištáľový hrebeň", "Užšia trať s esíčkami medzi žilami kryštálov.", new Vector3(-164, 1.05f, -97),
                46.5f, 3.05f, 2.00f, new Vector2[]
                {
                    new Vector2(0,-14), new Vector2(-7,-14), new Vector2(-13,-11), new Vector2(-16,-7),
                    new Vector2(-17,-2), new Vector2(-15,1.5f), new Vector2(-12,4), new Vector2(-11,7.5f),
                    new Vector2(-10,11), new Vector2(-4,15), new Vector2(4,16), new Vector2(11,13),
                    new Vector2(15,7), new Vector2(18,1), new Vector2(15,-5), new Vector2(9,-8), new Vector2(6,-12)
                }, new[] { 0, 4, 8, 13 }, new[] { (1, -.58f), (6, .60f), (10, -.7f), (15, .85f) }),
            new RaceTrack(3, "Veterný kaňon", "Dlhá rovinka, tesné esíčko a návrat pod veternými zberačmi.", new Vector3(-180, 1.1f, 110),
                56f, 3.4f, 1.85f, new Vector2[]
                {
                    new Vector2(0,-17), new Vector2(9,-17), new Vector2(18,-16), new Vector2(24,-12),
                    new Vector2(24,-4), new Vector2(21,2), new Vector2(16,3), new Vector2(13,0),
                    new Vector2(9,2), new Vector2(9,8), new Vector2(15,14), new Vector2(16,20),
                    new Vector2(10,24), new Vector2(1,24), new Vector2(-6,20), new Vector2(-9,15),
                    new Vector2(-16,15), new Vector2(-23,11), new Vector2(-26,5), new Vector2(-25,-3),
                    new Vector2(-21,-11), new Vector2(-14,-15), new Vector2(-7,-17)
                }, new[] { 0, 5, 11, 18 }, new[] { (1, .65f), (7, -.9f), (13, .8f), (19, -.82f) }, CanyonLayoutVersion)
        };

        public static int Count => Tracks.Length;
        public static RaceTrack Get(int index) => Tracks[index >= 0 && index < Tracks.Length ? index : 0];
    }
}
