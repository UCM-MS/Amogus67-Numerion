using System.Collections.Generic;
using UnityEngine;

namespace Lumen.World
{
    public sealed class RaceShortcut
    {
        private readonly struct Plan
        {
            public readonly string Name;
            public readonly int Entry, Exit, NextGate;
            public readonly float Handle, Turn, HalfWidth;

            public Plan(string name, int entry, int exit, int nextGate, float handle, float turn, float halfWidth)
            {
                Name = name;
                Entry = entry;
                Exit = exit;
                NextGate = nextGate;
                Handle = handle;
                Turn = turn;
                HalfWidth = halfWidth;
            }
        }

        private readonly float[] sampleDistances;
        private readonly float minX, maxX, minZ, maxZ;
        public string Name { get; }
        public int NextGate { get; }
        public float EntryDistance { get; }
        public float ExitDistance { get; }
        public float Length { get; }
        public float HalfWidth { get; }
        public float SavedDistance => ExitDistance - EntryDistance - Length;
        public IReadOnlyList<CloudRaceCourse.Mark> Line { get; }

        internal CloudRaceCourse.Mark SampleDistance(float distance)
        {
            distance = Mathf.Clamp(distance, 0, Length);
            int start = 0, end = sampleDistances.Length - 1;
            while (end - start > 1)
            {
                int middle = (start + end) / 2;
                if (sampleDistances[middle] <= distance) start = middle;
                else end = middle;
            }
            float progress = Mathf.InverseLerp(sampleDistances[start], sampleDistances[end], distance);
            var a = Line[start];
            var b = Line[end];
            return new CloudRaceCourse.Mark(Vector3.Lerp(a.Position, b.Position, progress),
                Vector3.Lerp(a.Forward, b.Forward, progress).normalized, HalfWidth);
        }

        private RaceShortcut(Plan plan, RaceTrack track, float[] mainDistances)
        {
            Name = plan.Name;
            NextGate = plan.NextGate;
            EntryDistance = mainDistances[plan.Entry];
            ExitDistance = mainDistances[plan.Exit];
            HalfWidth = plan.HalfWidth;

            CloudRaceCourse.Mark entry = track.Line[plan.Entry], exit = track.Line[plan.Exit];
            Vector3 from = entry.Position, to = exit.Position;
            Vector3 chord = to - from;
            Vector3 direction = chord.normalized;
            float handleLength = chord.magnitude * plan.Handle;
            Vector3 startHandle = from + Vector3.Lerp(entry.Forward, direction, plan.Turn).normalized * handleLength;
            Vector3 endHandle = to - Vector3.Lerp(exit.Forward, direction, plan.Turn).normalized * handleLength;
            int segments = Mathf.Clamp(Mathf.CeilToInt((ExitDistance - EntryDistance) / 1.10f), 14, 64);
            var points = new CloudRaceCourse.Mark[segments + 1];
            sampleDistances = new float[points.Length];
            minX = maxX = from.x;
            minZ = maxZ = from.z;
            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments, u = 1 - t;
                Vector3 p = u * u * u * from + 3 * u * u * t * startHandle + 3 * u * t * t * endHandle + t * t * t * to;
                Vector3 tangent = u * u * (startHandle - from) + 2 * u * t * (endHandle - startHandle) + t * t * (to - endHandle);
                points[i] = new CloudRaceCourse.Mark(p, tangent.normalized, HalfWidth);
                if (i > 0) sampleDistances[i] = sampleDistances[i - 1] + Vector3.Distance(points[i - 1].Position, p);
                minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x);
                minZ = Mathf.Min(minZ, p.z); maxZ = Mathf.Max(maxZ, p.z);
            }
            Length = sampleDistances[segments];
            Line = System.Array.AsReadOnly(points);
        }

        internal static RaceShortcut[] ForCircuit(RaceTrack track, float[] mainDistances)
        {
            // Indices address the sampled course line. A branch always rejoins before the same next official gate.
            Plan[] plans = track.Index switch
            {
                0 => new[] { new Plan("Terasa pod oblakmi", 1, 26, 1, .24f, .60f, 1.60f) },
                1 => new[] {
                    new Plan("Mólový priechod", 3, 25, 1, .24f, 0, 1.35f),
                    new Plan("Cesta po hrádzi", 59, 81, 3, .24f, 0, 1.27f)
                },
                2 => new[] {
                    new Plan("Brúsený chodník", 1, 27, 1, .24f, .60f, 1.40f),
                    new Plan("Priechod pod žilou", 57, 90, 3, .24f, .60f, 1.24f)
                },
                3 => new[] {
                    new Plan("Medený traverz", 3, 32, 1, .24f, 0, 1.38f),
                    new Plan("Veterná lávka", 38, 74, 2, .32f, 0, 1.22f),
                    new Plan("Horná vyhliadka", 80, 109, 3, .24f, 0, 1.34f)
                },
                _ => System.Array.Empty<Plan>()
            };
            var shortcuts = new RaceShortcut[plans.Length];
            for (int i = 0; i < plans.Length; i++) shortcuts[i] = new RaceShortcut(plans[i], track, mainDistances);
            return shortcuts;
        }

        internal bool TryProject(Vector3 position, float margin, out float nearest, out float progress)
        {
            nearest = float.PositiveInfinity;
            progress = EntryDistance;
            float width = HalfWidth + Mathf.Max(0, margin);
            if (position.x < minX - width || position.x > maxX + width
                || position.z < minZ - width || position.z > maxZ + width) return false;
            position.y = Line[0].Position.y;
            float along = 0;
            for (int i = 0; i + 1 < Line.Count; i++)
            {
                Vector3 point = Line[i].Position, segment = Line[i + 1].Position - point;
                float time = Mathf.Clamp01(Vector3.Dot(position - point, segment) / segment.sqrMagnitude);
                float distance = (point + time * segment - position).sqrMagnitude;
                if (distance >= nearest) continue;
                nearest = distance;
                along = Mathf.Lerp(sampleDistances[i], sampleDistances[i + 1], time);
            }
            if (!(nearest <= width * width)) return false;
            progress = Mathf.Lerp(EntryDistance, ExitDistance, along / Length);
            return true;
        }
    }
}
