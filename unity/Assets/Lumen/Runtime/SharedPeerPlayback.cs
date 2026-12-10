using System;
using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    /// <summary>Timestamp-buffered client presentation. It never changes gameplay collision or saved state.</summary>
    public sealed class SharedPeerPlayback
    {
        public const float MovementThreshold = .05f, MovementExpiry = .65f, TeleportDistance = 12;
        private const double InitialCadenceMs = 105, LongGapMs = 650;
        private const float MaxVisualHorizontalSpeed = 12, MaxVisualVerticalSpeed = 20;
        private const float RealtimeExpiry = .25f;
        private const double RealtimeDelayMs = 40;
        private readonly struct Pose
        {
            public readonly long Stamp;
            public readonly Vector3 Position;
            public readonly Quaternion Rotation;
            public Pose(long stamp, Vector3 position, Quaternion rotation)
            { Stamp = stamp; Position = position; Rotation = rotation; }
        }
        private readonly Pose[] history = new Pose[8];
        private readonly Pose[] realtimeHistory = new Pose[5];
        private readonly Vector4[] sameMillisecond = new Vector4[4];
        private int signatureCount, poseCount, realtimeCount;
        private Vector3 targetPosition;
        private Quaternion targetRotation = Quaternion.identity;
        private long seenAt, realtimeMinimumStamp;
        private float receivedAt, realtimeReceivedAt;
        private double playheadMs, cadenceMs = InitialCadenceMs, arrivalJitterMs;
        private double realtimePlayheadMs;
        private bool positioned, moving, pendingSnap, pendingTeleport;
        private bool wildSamples, realtimeMoving, wasUsingRealtime;
        public bool HasSnapshot => positioned;
        public long LastSeenAt => seenAt;
        public Vector3 TargetPosition => targetPosition;
        public Quaternion TargetRotation => targetRotation;
        public bool PendingSnap => pendingSnap;
        public bool LastSampleTeleported { get; private set; }

        public static bool IsValidSnapshot(OnlinePeer peer)
        {
            if (!IsValidPeerStamp(peer)) return false;
            // Identical to the existing server's approved academy bounds; this does not invent a new protocol.
            return ValidAcademyPosition(new Vector3(peer.x, peer.y, peer.z)) && Finite(peer.yaw);
        }
        public bool TryReceive(OnlinePeer peer, float localReceivedAt) => TryReceive(peer, localReceivedAt, false);

        public bool TryReceive(OnlinePeer peer, float localReceivedAt, bool wild)
        {
            bool valid = wild ? IsValidPeerStamp(peer) && OnlineWildPose.IsValid(peer.wild) : IsValidSnapshot(peer);
            if (!valid || !Finite(localReceivedAt) || localReceivedAt < 0 || positioned && localReceivedAt < receivedAt) return false;
            if (positioned && peer.seenAt < seenAt) return false;
            float yaw = Mathf.Repeat(wild ? peer.wild.yaw : peer.yaw, 360); if (!Finite(yaw)) return false;
            bool changedRegion = positioned && wildSamples != wild;
            if (changedRegion) Reset();
            wildSamples = wild;
            var position = wild ? peer.wild.Position : new Vector3(peer.x, peer.y, peer.z);
            var signature = new Vector4(position.x, position.y, position.z, yaw);
            bool sameStamp = positioned && peer.seenAt == seenAt;
            if (sameStamp)
            {
                // Commands/respawns can share a DB millisecond. Accept a genuinely changed sample once,
                // but never let a repeated earlier signature rewind it or renew a lost-update gait forever.
                for (int i = 0; i < signatureCount; i++) if (sameMillisecond[i] == signature) return false;
                if (signatureCount == sameMillisecond.Length) return false;
            }
            else signatureCount = 0;
            sameMillisecond[signatureCount++] = signature;
            float displacement = positioned ? Vector3.Distance(position, targetPosition) : 0;
            LastSampleTeleported = changedRegion || positioned && displacement > TeleportDistance;
            pendingTeleport |= LastSampleTeleported;
            pendingSnap |= !positioned || LastSampleTeleported;
            if (LastSampleTeleported)
            {
                realtimeCount = 0;
                realtimeMinimumStamp = peer.seenAt;
            }
            moving = positioned && !LastSampleTeleported && displacement > MovementThreshold;
            targetPosition = position; targetRotation = Quaternion.Euler(0, yaw, 0);
            double gap = positioned ? peer.seenAt - seenAt : 0;
            if (!positioned || LastSampleTeleported || gap > LongGapMs)
            {
                poseCount = 0;
                playheadMs = peer.seenAt;
                cadenceMs = InitialCadenceMs;
                arrivalJitterMs = 0;
            }
            else if (!sameStamp && gap >= 40)
            {
                // Include sustained slow delivery and changing transit time without following a single lost packet.
                double interval = Math.Clamp(gap, 75, 420);
                double arrivalGap = (localReceivedAt - receivedAt) * 1000.0;
                arrivalJitterMs += (Math.Clamp(Math.Abs(arrivalGap - gap), 0, 350) - arrivalJitterMs) * .22;
                cadenceMs += (interval - cadenceMs) * (interval > cadenceMs + 65 ? .44 : .22);
            }
            AppendPose(history, ref poseCount, new Pose(peer.seenAt, targetPosition, targetRotation));
            seenAt = peer.seenAt; receivedAt = localReceivedAt; positioned = true; return true;
        }

        internal bool TryReceiveRealtime(Vector3 position, float heading, long stamp, float localNow, bool wild)
        {
            // A relay sample can only refine an avatar the HTTP roster already approved in this region.
            if (!positioned || wildSamples != wild || stamp <= realtimeMinimumStamp || stamp < seenAt - 250
                || !Finite(localNow) || localNow < realtimeReceivedAt || !Finite(heading)
                || !ValidRealtimePosition(position, wild) || (position - targetPosition).sqrMagnitude > TeleportDistance * TeleportDistance)
                return false;

            if (realtimeCount > 0 && stamp <= realtimeHistory[realtimeCount - 1].Stamp) return false;
            if (localNow - realtimeReceivedAt > RealtimeExpiry) realtimeCount = 0;
            float yaw = Mathf.Repeat(heading, 360);
            if (!Finite(yaw)) return false;
            Vector3 previousPosition = realtimeCount > 0 ? realtimeHistory[realtimeCount - 1].Position : targetPosition;
            realtimeMoving = (position - previousPosition).sqrMagnitude > .015f * .015f;
            if (realtimeCount == 0) realtimePlayheadMs = stamp;
            AppendPose(realtimeHistory, ref realtimeCount, new Pose(stamp, position, Quaternion.Euler(0, yaw, 0)));
            realtimeReceivedAt = localNow;
            return true;
        }

        private static void AppendPose(Pose[] poses, ref int count, Pose pose)
        {
            if (count > 0 && poses[count - 1].Stamp == pose.Stamp)
            { poses[count - 1] = pose; return; }
            if (count == poses.Length)
            { Array.Copy(poses, 1, poses, 0, count - 1); count--; }
            poses[count++] = pose;
        }
        public bool IsMoving(float localNow) => positioned && moving && Finite(localNow)
            && localNow >= receivedAt && localNow - receivedAt <= Math.Clamp(cadenceMs * .0023 + .05, .30, MovementExpiry);

        /// <summary>Initial placement and confirmed long jumps never interpolate through empty space or carry a previous-location reaction.</summary>
        public void ApplyPendingSnap(AvatarVisual avatar)
        {
            if (!positioned || !pendingSnap || !avatar) return;
            avatar.transform.SetPositionAndRotation(targetPosition, targetRotation);
            if (pendingTeleport) { avatar.CancelEmote(); LumenEmoteBubble.Clear(avatar.transform); }
            pendingSnap = pendingTeleport = false;
        }
        public void Advance(AvatarVisual avatar, float dt, float localNow, bool animate, bool allowRealtime = true)
        {
            if (!positioned || !avatar || !Finite(dt) || dt <= 0 || !Finite(localNow) || localNow < 0) return;
            ApplyPendingSnap(avatar);
            float renderStep = Mathf.Min(dt, .10f);
            bool useRealtime = allowRealtime && realtimeCount > 0 && localNow >= realtimeReceivedAt
                && localNow - realtimeReceivedAt <= RealtimeExpiry;
            Vector3 position;
            Quaternion rotation;
            if (useRealtime) SampleRealtimePose(renderStep, localNow, out position, out rotation);
            else
            {
                // Resume at the newest HTTP sample after a gap instead of rewinding through its buffer.
                if (wasUsingRealtime) playheadMs = seenAt;
                SamplePose(renderStep, localNow, out position, out rotation);
            }
            wasUsingRealtime = useRealtime;
            // A small correction filter absorbs jitter-buffer retiming without chasing every packet directly.
            float blend = 1 - Mathf.Exp(-(useRealtime ? 34 : 24) * renderStep);
            if (!Finite(avatar.transform.position)) avatar.transform.SetPositionAndRotation(position, rotation);
            else
            {
                Vector3 delta = (position - avatar.transform.position) * blend;
                Vector2 horizontal = Vector2.ClampMagnitude(new Vector2(delta.x, delta.z), MaxVisualHorizontalSpeed * renderStep);
                float vertical = Mathf.Clamp(delta.y, -MaxVisualVerticalSpeed * renderStep, MaxVisualVerticalSpeed * renderStep);
                avatar.transform.position += new Vector3(horizontal.x, vertical, horizontal.y);
                avatar.transform.rotation = Quaternion.Slerp(avatar.transform.rotation, rotation, blend);
            }
            // The interpolation residual is deliberately irrelevant: a real unchanged stop snapshot preserves a received gesture.
            if (animate) avatar.Tick(dt, useRealtime ? realtimeMoving : IsMoving(localNow));
        }

        private void SamplePose(float dt, float localNow, out Vector3 position, out Quaternion rotation)
        {
            position = targetPosition; rotation = targetRotation;
            if (poseCount < 2) return;
            float age = Mathf.Max(0, localNow - receivedAt);
            double delay = Math.Clamp(cadenceMs + 30 + arrivalJitterMs * .55, 115, 470);
            double desired = seenAt + age * 1000.0 - delay;
            double dtMs = dt * 1000.0;
            // Small pace corrections follow transport jitter without jumping backwards when a packet is early.
            double pace = Math.Clamp(1 + (desired - (playheadMs + dtMs)) * .005, .64, 1.36);
            // Hold the newest approved pose through a transport gap. Predicting past it
            // would make the avatar walk backwards when the prediction expires.
            playheadMs = Math.Clamp(playheadMs + dtMs * pace, history[0].Stamp, seenAt);
            SampleHistory(history, poseCount, playheadMs, out position, out rotation);
        }

        private void SampleRealtimePose(float dt, float localNow, out Vector3 position, out Quaternion rotation)
        {
            long newest = realtimeHistory[realtimeCount - 1].Stamp;
            double desired = newest + (localNow - realtimeReceivedAt) * 1000.0 - RealtimeDelayMs;
            double dtMs = dt * 1000.0;
            double pace = Math.Clamp(1 + (desired - (realtimePlayheadMs + dtMs)) * .018, .55, 1.45);
            realtimePlayheadMs = Math.Clamp(realtimePlayheadMs + dtMs * pace, realtimeHistory[0].Stamp, newest);
            SampleHistory(realtimeHistory, realtimeCount, realtimePlayheadMs, out position, out rotation);
        }

        private static void SampleHistory(Pose[] poses, int count, double stamp, out Vector3 position, out Quaternion rotation)
        {
            position = poses[count - 1].Position;
            rotation = poses[count - 1].Rotation;
            for (int i = 1; i < count; i++)
            {
                var after = poses[i];
                if (after.Stamp < stamp) continue;
                var before = poses[i - 1];
                float t = Mathf.Clamp01((float)((stamp - before.Stamp) / (after.Stamp - before.Stamp)));
                position = Vector3.LerpUnclamped(before.Position, after.Position, t);
                rotation = Quaternion.SlerpUnclamped(before.Rotation, after.Rotation, t);
                return;
            }
        }
        public void Reset()
        {
            positioned = moving = pendingSnap = pendingTeleport = LastSampleTeleported = false;
            wildSamples = realtimeMoving = wasUsingRealtime = false;
            signatureCount = poseCount = 0; seenAt = 0; receivedAt = 0; playheadMs = arrivalJitterMs = 0; cadenceMs = InitialCadenceMs;
            realtimeCount = 0; realtimeMinimumStamp = 0; realtimeReceivedAt = 0; realtimePlayheadMs = 0;
            targetPosition = Vector3.zero; targetRotation = Quaternion.identity;
        }
        private static bool ValidRealtimePosition(Vector3 position, bool wild) => wild
            ? Finite(position) && position.y >= -12.2f && position.y <= 2.1f && AcademyWorld.IsInsideWildRegion(position.x, position.z)
            : ValidAcademyPosition(position);
        private static bool ValidAcademyPosition(Vector3 position) => Finite(position)
            && Mathf.Abs(position.x) <= 84 && Mathf.Abs(position.z) <= 84 && position.y >= -12 && position.y <= 40;
        private static bool Finite(float value) => float.IsFinite(value);
        private static bool Finite(Vector3 value) => Finite(value.x) && Finite(value.y) && Finite(value.z);
        private static bool IsValidPeerStamp(OnlinePeer peer) => peer != null && !string.IsNullOrWhiteSpace(peer.id)
            && peer.id.Length <= 128 && peer.seenAt > 0;
    }
}
