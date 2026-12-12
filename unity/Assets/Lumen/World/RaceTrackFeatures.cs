using UnityEngine;

namespace Lumen.World
{
    public enum RaceObstacleKind { CloudBar, TideCrate, CrystalSpike, WindFan }

    public readonly struct RaceRamp
    {
        public readonly int Id, ShortcutIndex;
        public readonly string Name;
        public readonly CloudRaceCourse.Mark Mark;
        public readonly float Distance, HalfWidth, Length, DeckHeight, LaunchSpeed;
        public readonly bool Boost;

        internal RaceRamp(int id, int shortcutIndex, string name, CloudRaceCourse.Mark mark, float distance,
            float halfWidth, float length, float deckHeight, bool boost)
        {
            Id = id;
            ShortcutIndex = shortcutIndex;
            Name = name;
            Mark = mark;
            Distance = distance;
            HalfWidth = halfWidth;
            Length = length;
            DeckHeight = deckHeight;
            Boost = boost;
            LaunchSpeed = boost ? 5.15f : 4.85f;
        }

        public float DeckLiftAt(Vector3 point)
        {
            var offset = point - Mark.Position;
            float progress = Vector3.Dot(offset, Mark.Forward);
            if (progress < -Length || progress > 0 || Mathf.Abs(Vector3.Dot(offset, Mark.Right)) > HalfWidth) return 0;
            return (1 + progress / Length) * DeckHeight;
        }

        public bool CrossedForward(Vector3 before, Vector3 after)
        {
            var from = before - Mark.Position;
            var to = after - Mark.Position;
            float start = Vector3.Dot(from, Mark.Forward), end = Vector3.Dot(to, Mark.Forward);
            if (start >= 0 || end < 0) return false;
            Vector3 point = Vector3.LerpUnclamped(from, to, -start / (end - start));
            return Mathf.Abs(Vector3.Dot(point, Mark.Right)) <= HalfWidth && point.y < .56f;
        }
    }

    public readonly struct RaceObstacle
    {
        public readonly int Id;
        public readonly string Name;
        public readonly RaceObstacleKind Kind;
        public readonly CloudRaceCourse.Mark Mark;
        public readonly float Distance, HalfWidth, HalfLength, Clearance, Travel, Period, Phase, SlowSeconds;

        internal RaceObstacle(int id, string name, RaceObstacleKind kind, CloudRaceCourse.Mark mark, float distance,
            float halfWidth, float halfLength, float clearance, float travel, float period, float phase, float slowSeconds)
        {
            Id = id;
            Name = name;
            Kind = kind;
            Mark = mark;
            Distance = distance;
            HalfWidth = halfWidth;
            HalfLength = halfLength;
            Clearance = clearance;
            Travel = travel;
            Period = period;
            Phase = phase;
            SlowSeconds = slowSeconds;
        }

        public float OffsetAt(float seconds) => Period > 0
            ? Travel * Mathf.Sin(seconds * (2 * Mathf.PI / Period) + Phase)
            : 0;

        public Vector3 PositionAt(float seconds) => Mark.Position + Mark.Right * OffsetAt(seconds);

        public bool Crossed(Vector3 before, Vector3 after, float seconds)
        {
            Vector3 center = PositionAt(seconds);
            Vector3 from = before - center, to = after - center;
            float fromX = Vector3.Dot(from, Mark.Right), fromZ = Vector3.Dot(from, Mark.Forward);
            if (Mathf.Abs(fromX) <= HalfWidth && Mathf.Abs(fromZ) <= HalfLength) return false;
            float entry = 0, exit = 1;
            return Clip(fromX, Vector3.Dot(to, Mark.Right), HalfWidth, ref entry, ref exit)
                && Clip(fromZ, Vector3.Dot(to, Mark.Forward), HalfLength, ref entry, ref exit)
                && Mathf.LerpUnclamped(from.y, to.y, entry) < Clearance;
        }

        private static bool Clip(float start, float end, float radius, ref float entry, ref float exit)
        {
            float change = end - start;
            if (Mathf.Abs(change) < .00001f) return Mathf.Abs(start) <= radius;
            float near = (-radius - start) / change, far = (radius - start) / change;
            entry = Mathf.Max(entry, Mathf.Min(near, far));
            exit = Mathf.Min(exit, Mathf.Max(near, far));
            return entry <= exit;
        }
    }

    /// <summary>Fixed-step flight shared by the driving controller and bot simulation.</summary>
    public struct RaceJumpMotion
    {
        public float Height { get; private set; }
        public float Velocity { get; private set; }
        public bool Airborne { get; private set; }

        public void Begin(float launchSpeed, float startHeight = 0)
        {
            Height = Mathf.Max(0, startHeight);
            Velocity = Mathf.Max(0, launchSpeed);
            Airborne = Height > 0 || Velocity > 0;
        }

        public bool Advance(float dt)
        {
            if (!Airborne || dt <= 0) return false;
            Height += (Velocity - .5f * RaceTrackFeatures.Gravity * dt) * dt;
            Velocity -= RaceTrackFeatures.Gravity * dt;
            if (Height > 0) return false;
            Reset();
            return true;
        }

        public void Reset() => this = default;
    }

    /// <summary>A clean turn held through the drift earns one short turbo.</summary>
    public struct RaceDriftCharge
    {
        public const float MinimumSteer = .25f;
        public const float MaximumBoostSeconds = .56f;

        private float direction, chargeTime, elapsed;

        public float Progress => chargeTime > 0 ? Mathf.Clamp01(elapsed / chargeTime) : 0;

        public void Begin(float steering, float duration)
        {
            if (Mathf.Abs(steering) < MinimumSteer || duration <= 0)
            {
                Reset();
                return;
            }
            direction = Mathf.Sign(steering);
            chargeTime = duration * .72f;
            elapsed = 0;
        }

        public bool Advance(float steering, float dt, bool clean, bool finished)
        {
            if (chargeTime <= 0 || dt <= 0) return false;
            if (!clean || steering * direction < MinimumSteer)
            {
                Reset();
                return false;
            }

            elapsed += dt;
            if (!finished) return false;
            bool charged = elapsed >= chargeTime;
            Reset();
            return charged;
        }

        public void Reset() => this = default;
    }

    public static class RaceTrackFeatures
    {
        public const float Gravity = 19f;
        public const float GroundHopSpeed = 4.82f;
        public const float MinLaunchSpeed = 3.8f;
        public const float ObstacleSpeedFactor = .57f;

        internal static RaceRamp[] RampsFor(RaceTrack track, float[] distances)
        {
            var definition = track.Index switch
            {
                0 => (Line: 5, Lane: 0f, Main: "Oblačný odraz", Shortcut: "Skok z terasy"),
                1 => (Line: 14, Lane: -1.15f, Main: "Prílivový odraz", Shortcut: "Skok z móla"),
                2 => (Line: 14, Lane: .86f, Main: "Krištáľový odraz", Shortcut: "Banský odraz"),
                _ => (Line: 16, Lane: -.94f, Main: "Vzlet nad kaňonom", Shortcut: "Skok z traverzu")
            };
            var mark = track.Line[definition.Line];
            // The first circuit lets both front grid lanes reach the demonstration ramp by driving straight.
            float mainHalfWidth = track.Index == 0 ? 1.82f : 1.35f;
            var launch = new CloudRaceCourse.Mark(mark.Position + mark.Right * definition.Lane, mark.Forward, mainHalfWidth);
            var shortcut = track.Shortcuts[0];
            const float branchProgress = .43f;
            var branch = shortcut.SampleDistance(shortcut.Length * branchProgress);
            return new[]
            {
                new RaceRamp(0, -1, definition.Main, launch, distances[definition.Line], mainHalfWidth, 3.2f, .28f, true),
                new RaceRamp(1, 0, definition.Shortcut, branch,
                    Mathf.Lerp(shortcut.EntryDistance, shortcut.ExitDistance, branchProgress),
                    Mathf.Min(1.05f, shortcut.HalfWidth - .18f), 2.55f, .22f, false)
            };
        }

        internal static RaceObstacle[] ObstaclesFor(RaceTrack track, float[] distances)
        {
            var definition = track.Index switch
            {
                0 => (Line: 67, Lane: .76f, Name: "Nízka bariéra", Kind: RaceObstacleKind.CloudBar,
                    Width: 1.05f, Length: .42f, Clearance: .36f, Travel: 0f, Period: 0f, Phase: 0f, Penalty: .65f),
                1 => (Line: 42, Lane: 0f, Name: "Plávajúca debna", Kind: RaceObstacleKind.TideCrate,
                    Width: .65f, Length: .54f, Clearance: .50f, Travel: 1.35f, Period: 4.4f, Phase: .4f, Penalty: .85f),
                2 => (Line: 75, Lane: 0f, Name: "Blúdivý kryštál", Kind: RaceObstacleKind.CrystalSpike,
                    Width: .72f, Length: .45f, Clearance: .53f, Travel: .95f, Period: 3.8f, Phase: 1.9f, Penalty: .95f),
                _ => (Line: 96, Lane: 0f, Name: "Veterný rotor", Kind: RaceObstacleKind.WindFan,
                    Width: .78f, Length: .42f, Clearance: .46f, Travel: 1.55f, Period: 3.1f, Phase: 2.3f, Penalty: 1.05f)
            };
            var sample = track.Line[definition.Line];
            var mark = new CloudRaceCourse.Mark(sample.Position + sample.Right * definition.Lane, sample.Forward);
            return new[]
            {
                new RaceObstacle(0, definition.Name, definition.Kind, mark, distances[definition.Line],
                    definition.Width, definition.Length, definition.Clearance, definition.Travel,
                    definition.Period, definition.Phase, definition.Penalty)
            };
        }
    }
}
