using System;
using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    /// <summary>Bounded client-only presentation of approved HTTP snapshots. No extrapolation, gameplay collision or saved state.</summary>
    public sealed class SharedPeerPlayback
    {
        public const float MovementThreshold = .05f, MovementExpiry = .65f, TeleportDistance = 12;
        private readonly Vector4[] sameMillisecond = new Vector4[4];
        private int signatureCount;
        private Vector3 targetPosition;
        private Quaternion targetRotation = Quaternion.identity;
        private long seenAt;
        private float receivedAt;
        private bool positioned, moving, pendingSnap, pendingTeleport;
        public bool HasSnapshot => positioned;
        public long LastSeenAt => seenAt;
        public Vector3 TargetPosition => targetPosition;
        public Quaternion TargetRotation => targetRotation;
        public bool PendingSnap => pendingSnap;
        public bool LastSampleTeleported { get; private set; }

        public static bool IsValidSnapshot(OnlinePeer peer)
        {
            if (peer == null || string.IsNullOrWhiteSpace(peer.id) || peer.id.Length > 128 || peer.seenAt <= 0) return false;
            // Identical to the existing server's approved academy bounds; this does not invent a new protocol.
            return Finite(peer.x) && Finite(peer.y) && Finite(peer.z) && Finite(peer.yaw)
                && Mathf.Abs(peer.x) <= 84 && Mathf.Abs(peer.z) <= 84 && peer.y >= -12 && peer.y <= 40;
        }
        public bool TryReceive(OnlinePeer peer, float localReceivedAt)
        {
            if (!IsValidSnapshot(peer) || !Finite(localReceivedAt) || localReceivedAt < 0 || positioned && localReceivedAt < receivedAt) return false;
            if (positioned && peer.seenAt < seenAt) return false;
            float yaw = Mathf.Repeat(peer.yaw, 360); if (!Finite(yaw)) return false;
            var signature = new Vector4(peer.x, peer.y, peer.z, yaw);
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
            var position = new Vector3(peer.x, peer.y, peer.z);
            float displacement = positioned ? Vector3.Distance(position, targetPosition) : 0;
            LastSampleTeleported = positioned && displacement > TeleportDistance;
            pendingTeleport |= LastSampleTeleported;
            pendingSnap |= !positioned || LastSampleTeleported;
            moving = positioned && !LastSampleTeleported && displacement > MovementThreshold;
            targetPosition = position; targetRotation = Quaternion.Euler(0, yaw, 0);
            seenAt = peer.seenAt; receivedAt = localReceivedAt; positioned = true; return true;
        }
        public bool IsMoving(float localNow) => positioned && moving && Finite(localNow)
            && localNow >= receivedAt && localNow - receivedAt <= MovementExpiry;

        /// <summary>Initial placement and confirmed long jumps never interpolate through empty space or carry a previous-location reaction.</summary>
        public void ApplyPendingSnap(AvatarVisual avatar)
        {
            if (!positioned || !pendingSnap || !avatar) return;
            avatar.transform.SetPositionAndRotation(targetPosition, targetRotation);
            if (pendingTeleport) { avatar.CancelEmote(); LumenEmoteBubble.Clear(avatar.transform); }
            pendingSnap = pendingTeleport = false;
        }
        public void Advance(AvatarVisual avatar, float dt, float localNow, bool animate)
        {
            if (!positioned || !avatar || !Finite(dt) || dt <= 0 || !Finite(localNow) || localNow < 0) return;
            ApplyPendingSnap(avatar);
            float blend = 1 - Mathf.Exp(-12 * dt);
            if (!Finite(avatar.transform.position)) avatar.transform.SetPositionAndRotation(targetPosition, targetRotation);
            else
            {
                avatar.transform.position = Vector3.Lerp(avatar.transform.position, targetPosition, blend);
                avatar.transform.rotation = Quaternion.Slerp(avatar.transform.rotation, targetRotation, blend);
            }
            // The interpolation residual is deliberately irrelevant: a real unchanged stop snapshot preserves a received gesture.
            if (animate) avatar.Tick(dt, IsMoving(localNow));
        }
        public void Reset()
        {
            positioned = moving = pendingSnap = pendingTeleport = LastSampleTeleported = false;
            signatureCount = 0; seenAt = 0; receivedAt = 0; targetPosition = Vector3.zero; targetRotation = Quaternion.identity;
        }
        private static bool Finite(float value) => float.IsFinite(value);
        private static bool Finite(Vector3 value) => Finite(value.x) && Finite(value.y) && Finite(value.z);
    }
}
