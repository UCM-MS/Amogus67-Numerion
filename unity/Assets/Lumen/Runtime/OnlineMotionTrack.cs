using System;
using UnityEngine;

namespace Lumen.Runtime
{
    /// <summary>Render samples follow server time while tolerating irregular room-pulse arrivals.</summary>
    internal sealed class OnlineMotionTrack
    {
        private readonly struct Pose
        {
            public readonly Vector3 Position;
            public readonly Quaternion Facing;
            public readonly long At;
            public Pose(Vector3 position, Quaternion facing, long at)
            { Position = position; Facing = facing; At = at; }
        }

        private readonly Pose[] history = new Pose[8];
        private readonly float speedLimit, jumpSquared;
        private readonly int predictionMs;
        private double cadenceMs, jitterMs, cursor;
        private int count, spawn;
        public float YawSpeed { get; private set; }
        public Vector3 Latest => count > 0 ? history[count - 1].Position : Vector3.zero;

        public OnlineMotionTrack(float speedLimit, float jumpDistance, int predictionMs)
        { this.speedLimit = speedLimit; jumpSquared = jumpDistance * jumpDistance; this.predictionMs = predictionMs; }

        public float PresentationBlend(Vector3 rendered, Vector3 target, float dt)
        {
            float threshold = .065f * speedLimit;
            float correction = Mathf.InverseLerp(threshold * threshold, 4 * threshold * threshold, (rendered - target).sqrMagnitude);
            return 1 - Mathf.Exp(-Mathf.Lerp(38f, 17f, correction) * Mathf.Min(.1f, dt));
        }

        // True means this is a confirmed spawn/teleport and should be shown immediately.
        public bool Receive(Vector3 position, Quaternion facing, long stamp, int spawnVersion)
        {
            if (count == 0 || spawnVersion > spawn ||
                (spawnVersion == spawn && stamp > history[count - 1].At && (position - Latest).sqrMagnitude > jumpSquared))
            {
                history[0] = new Pose(position, facing, stamp);
                count = 1; spawn = spawnVersion; cursor = stamp; cadenceMs = 105; jitterMs = 0; YawSpeed = 0;
                return true;
            }
            var last = history[count - 1];
            if (spawnVersion != spawn || stamp <= last.At) return false;
            long gap = stamp - last.At;
            if (gap <= 520)
            {
                double spacing = Math.Clamp(gap, 45, 250);
                jitterMs += (Math.Min(65, Math.Abs(spacing - cadenceMs)) - jitterMs) * .18;
                cadenceMs += (spacing - cadenceMs) * .20;
            }
            YawSpeed = gap <= 520 ? Mathf.DeltaAngle(last.Facing.eulerAngles.y, facing.eulerAngles.y) * (1000f / gap) : 0;
            if (gap > 650)
            {
                // Resume from the new server position without interpolating a long stale segment.
                count = 0;
                cursor = stamp;
                jitterMs = 0;
            }
            else if (count == history.Length)
            {
                Array.Copy(history, 1, history, 0, count - 1);
                count--;
            }
            history[count++] = new Pose(position, facing, stamp);
            return false;
        }

        public void Sample(long now, float dt, out Vector3 position, out Quaternion facing)
        {
            if (count == 0) { position = default; facing = Quaternion.identity; return; }
            var last = history[count - 1];
            position = last.Position; facing = last.Facing;
            if (count == 1) return;
            // Keep room for jitter, but spend the bounded prediction window instead of
            // deliberately rendering a full extra packet behind the accepted positions.
            double aim = now - Math.Clamp(cadenceMs * .55 + 20 + jitterMs * .85, 65, 155);
            double step = Mathf.Clamp(dt, 0, .1f) * 1000.0;
            double pace = Math.Clamp(1 + (aim - cursor - step) * .008, .68, 1.5);
            // Ease into the end of prediction if the next packet is late, so a kart
            // decelerates progressively instead of hitting a hard visual stop.
            double remaining = Math.Max(0, last.At + predictionMs - cursor);
            double advance = Math.Min(step * pace, remaining * (1 - Math.Exp(-step / 40)));
            cursor = Math.Max(history[0].At, cursor + advance);
            for (int i = 1; i < count; i++)
            {
                var after = history[i];
                if (after.At < cursor) continue;
                var before = history[i - 1];
                float fraction = (float)((cursor - before.At) / (after.At - before.At));
                position = Vector3.LerpUnclamped(before.Position, after.Position, fraction);
                facing = Quaternion.SlerpUnclamped(before.Facing, after.Facing, fraction);
                return;
            }
            var prior = history[count - 2];
            long gap = last.At - prior.At;
            if (gap <= 520)
            {
                var velocity = Vector3.ClampMagnitude((last.Position - prior.Position) * (1000f / gap), speedLimit);
                position += velocity * (float)((cursor - last.At) * .001);
            }
        }
    }
}
