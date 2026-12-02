#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using Lumen.Core;
using Lumen.Runtime;
using Lumen.World;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Lumen.Editor
{
    /// <summary>Real avatar gesture playback and real shared-room receiver; no live HTTP/session claim.</summary>
    public static class SharedPeerPlaybackValidation
    {
        private static int checks;
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        [MenuItem("Numerion/Validate Shared Peer Playback")]
        public static void Run()
        {
            checks = 0; bool frozen = WorldAnimation.Frozen; AvatarVisual avatar = null;
            try
            {
                WorldAnimation.Frozen = false; avatar = AvatarFactory.Create("Actual remote playback fixture");
                CheckStopAndEmote(avatar); CheckOrderingAndBounds(avatar); CheckYawAndSmoothing(avatar); CheckTeleport(avatar); CheckReceiverCleanup();
                Debug.Log("NUMERION_SHARED_PEER_PLAYBACK_PASSED: " + checks + " checks; actual remote avatar emote survives stop-snapshot interpolation residual, genuine new motion cancels it, bounded lost-update expiry, duplicate/out-of-order/nonfinite/world-bound rejection, bounded same-millisecond command ordering, shortest yaw and equal-time exp12 smoothing, invalid delta guards, actual portal snap/emote-bubble cleanup and production room/removal cleanup. Isolated production playback, no live multiplayer or collision prediction claim.");
            }
            finally { WorldAnimation.Frozen = frozen; if (avatar) Object.DestroyImmediate(avatar.gameObject); }
        }
        private static OnlinePeer Peer(long seenAt, float x = 0, float z = 12, float yaw = 0)
            => new OnlinePeer { id = "actual-peer", name = "Spoluhráč", pet = "", seenAt = seenAt, x = x, y = .15f, z = z, yaw = yaw, grade = 7 };
        private static void CheckStopAndEmote(AvatarVisual avatar)
        {
            var playback = new SharedPeerPlayback();
            Require(playback.TryReceive(Peer(1000), 0), "The first approved peer snapshot establishes a baseline."); playback.ApplyPendingSnap(avatar);
            Require(!playback.IsMoving(0), "Initial placement never invents a previous walking segment.");
            Require(playback.TryReceive(Peer(1200, 1.2f), .2f), "A later approved displacement is accepted."); playback.Advance(avatar, .016f, .216f, true);
            Require(playback.IsMoving(.216f) && Vector3.Distance(avatar.transform.position, playback.TargetPosition) > .5f,
                "A real new movement sample leaves a deliberately visible interpolation residual in this fixture.");
            Require(playback.TryReceive(Peer(1400, 1.2f), .4f), "A new timestamp at the unchanged position is an explicit real stop.");
            Require(avatar.PlayEmote("wave"), "The actual remote avatar can start its received original wave."); playback.Advance(avatar, .016f, .416f, true);
            Require(avatar.ActiveEmote == "wave" && avatar.EmoteTime > 0 && Vector3.Distance(avatar.transform.position, playback.TargetPosition) > .05f,
                "The real wave survives a stop snapshot even while its old rendered-position residual is still smoothing.");
            Require(playback.TryReceive(Peer(1600, 1.4f), .6f), "A genuinely new movement is accepted after stopping."); playback.Advance(avatar, .016f, .616f, true);
            Require(avatar.ActiveEmote == "", "Only real new movement cancels the actual received body gesture.");
            avatar.PlayEmote("wave"); playback.Advance(avatar, .016f, 1.3f, true);
            Require(!playback.IsMoving(1.3f) && avatar.ActiveEmote == "wave", "Lost movement snapshots expire after650ms instead of walking/cancelling gestures indefinitely.");
            Vector3 position = avatar.transform.position; Quaternion rotation = avatar.transform.rotation; float emote = avatar.EmoteTime;
            foreach (float dt in new[] { 0, -1, float.NaN, float.PositiveInfinity }) playback.Advance(avatar, dt, 1.4f, true);
            playback.Advance(avatar, .02f, float.NaN, true);
            Require(avatar.transform.position == position && avatar.transform.rotation == rotation && avatar.EmoteTime == emote,
                "Zero/negative/nonfinite frame deltas and nonfinite local time cannot corrupt or advance the real avatar.");
        }
        private static void CheckOrderingAndBounds(AvatarVisual avatar)
        {
            var playback = new SharedPeerPlayback(); Require(playback.TryReceive(Peer(2000), 0), "Ordering baseline accepted."); playback.ApplyPendingSnap(avatar);
            Require(playback.TryReceive(Peer(2200, 1), .2f), "Newer movement accepted.");
            Require(!playback.TryReceive(Peer(2100, -4), .3f) && !playback.TryReceive(Peer(2200, 1), .4f), "Older snapshots and identical duplicates cannot rewind or renew a target.");
            Require(!playback.IsMoving(.86f), "Replayed duplicates cannot extend the650ms movement lifetime.");
            Require(playback.TryReceive(Peer(2200, 1, 12, 10), .9f) && !playback.IsMoving(.9f), "A real same-millisecond yaw command is accepted without inventing a walking displacement.");
            Require(!playback.TryReceive(Peer(2200, 1), 1), "The bounded same-millisecond signature history prevents A-to-B-to-old-A rewind.");
            Require(playback.TryReceive(Peer(2200, 1.2f, 12, 10), 1.1f) && playback.TryReceive(Peer(2200, 1.3f, 12, 10), 1.2f)
                && !playback.TryReceive(Peer(2200, 1.4f, 12, 10), 1.3f), "At most four unique approved poses in one DB millisecond are retained; further same-time churn fails closed.");
            Vector3 goal = playback.TargetPosition; long stamp = playback.LastSeenAt;
            foreach (var poisoned in new[] { Peer(2400, float.NaN), Peer(2400, float.PositiveInfinity), Peer(2400, 85), Peer(2400, 0, -85), Peer(2400, 0, 12, float.NaN) })
                Require(!playback.TryReceive(poisoned, 1.4f), "Nonfinite or out-of-world position/yaw is rejected before replacing an approved target.");
            var high = Peer(2400); high.y = 41; Require(!playback.TryReceive(high, 1.4f), "The real server upper-Y bound is enforced.");
            high.y = -13; Require(!playback.TryReceive(high, 1.4f), "The real server lower-Y bound is enforced.");
            Require(!playback.TryReceive(Peer(2400), float.NaN) && !playback.TryReceive(Peer(0), 1.4f)
                && playback.TargetPosition == goal && playback.LastSeenAt == stamp, "Poisoned timestamp/local time cannot mutate the last valid presentation state.");
            Require(playback.TryReceive(Peer(2500, 1.3f), 1.5f) && !playback.IsMoving(1.5f), "A newer unchanged pose clears the gait after rejected/duplicated packets.");
            playback.Reset(); Require(!playback.HasSnapshot && playback.LastSeenAt == 0 && !playback.IsMoving(1.6f) && !playback.PendingSnap,
                "Removing a peer resets all transient playback/order/snap state without a saved record or retained avatar reference.");
        }
        private static void CheckYawAndSmoothing(AvatarVisual avatar)
        {
            var yaw = new SharedPeerPlayback(); yaw.TryReceive(Peer(3000, 0, 12, 350), 0); yaw.ApplyPendingSnap(avatar);
            yaw.TryReceive(Peer(3200, 0, 12, 10), .2f); yaw.Advance(avatar, .05f, .25f, false);
            float traversed = Mathf.DeltaAngle(350, avatar.transform.eulerAngles.y);
            Require(traversed > 0 && traversed < 20 && !yaw.IsMoving(.25f), "Actual yaw350-to10 interpolation follows the shortest positive20-degree turn without a walking gait.");
            var slow = new SharedPeerPlayback(); slow.TryReceive(Peer(4000), 0); slow.ApplyPendingSnap(avatar); slow.TryReceive(Peer(4200, 3, 12, 60), .2f);
            for (int frame = 1; frame <= 20; frame++) slow.Advance(avatar, .05f, .2f + frame * .05f, false);
            Vector3 position = avatar.transform.position; Quaternion rotation = avatar.transform.rotation;
            var fast = new SharedPeerPlayback(); fast.TryReceive(Peer(4000), 0); fast.ApplyPendingSnap(avatar); fast.TryReceive(Peer(4200, 3, 12, 60), .2f);
            for (int frame = 1; frame <= 100; frame++) fast.Advance(avatar, .01f, .2f + frame * .01f, false);
            Require(Vector3.Distance(position, avatar.transform.position) < .0002f && Quaternion.Angle(rotation, avatar.transform.rotation) < .05f,
                "Actual approved-target smoothing reaches the same position/rotation over one second at20fps and100fps; no prediction is added.");
        }
        private static void CheckTeleport(AvatarVisual avatar)
        {
            var playback = new SharedPeerPlayback(); playback.TryReceive(Peer(5000), 0); playback.ApplyPendingSnap(avatar);
            avatar.PlayEmote("wave"); LumenEmoteBubble.Show(avatar.transform, "wave", false);
            var bubble = avatar.GetComponent<LumenEmoteBubble>(); Require(bubble && bubble.enabled, "The real previous-location room reaction is visible before the portal snapshot.");
            Require(playback.TryReceive(Peer(5200, 70, 58, 170), .2f) && playback.PendingSnap && playback.LastSampleTeleported, "A confirmed portal-scale jump requests a snap rather than a travelling interpolation segment.");
            playback.ApplyPendingSnap(avatar);
            Require(avatar.transform.position == playback.TargetPosition && Quaternion.Angle(avatar.transform.rotation, playback.TargetRotation) < .001f
                && avatar.ActiveEmote == "" && !bubble.enabled, "The actual approved portal jump snaps directly to its destination and clears old-location body/bubble reactions.");
            playback.Advance(avatar, .016f, .216f, true);
            Require(avatar.transform.position == playback.TargetPosition && !playback.IsMoving(.216f), "No intermediate void position or fake walking segment is emitted after the portal snap.");
        }
        private static void CheckReceiverCleanup()
        {
            GameObject owner = null; LumenGame game = null;
            try
            {
                owner = new GameObject("Inactive shared-room production receiver fixture"); owner.SetActive(false); game = owner.AddComponent<LumenGame>();
                typeof(LumenGame).GetProperty("Save").SetValue(game, new GameSave());
                var receive = typeof(LumenGame).GetMethod("ReceiveSharedRoom", Private);
                var avatars = (Dictionary<string, AvatarVisual>)typeof(LumenGame).GetField("sharedAvatars", Private).GetValue(game);
                var targets = (Dictionary<string, OnlinePeer>)typeof(LumenGame).GetField("sharedTargets", Private).GetValue(game);
                var playback = (Dictionary<string, SharedPeerPlayback>)typeof(LumenGame).GetField("sharedPlayback", Private).GetValue(game);
                receive.Invoke(game, new object[] { new OnlineRoom { code = "ROOMAA", players = new[] { Peer(6000), null } } });
                Require(avatars.Count == 1 && targets.Count == 1 && playback.Count == 1, "The production receiver creates one real peer/avatar/playback and safely ignores null roster entries.");
                var real = avatars["actual-peer"]; var oldPlayback = playback["actual-peer"];
                receive.Invoke(game, new object[] { new OnlineRoom { code = "ROOMAA", players = new[] { Peer(6200, float.NaN) } } });
                Require(avatars["actual-peer"] == real && targets["actual-peer"].seenAt == 6000 && oldPlayback.LastSeenAt == 6000,
                    "The actual room receiver retains its last valid peer/appearance when a poisoned newer pose arrives.");
                receive.Invoke(game, new object[] { new OnlineRoom { code = "ROOMAA", players = null } });
                Require(!real && avatars.Count == 0 && targets.Count == 0 && playback.Count == 0 && !oldPlayback.HasSnapshot,
                    "A real null/empty roster removes the avatar and all transient targets/playback, without a leaked movement timer or bubble.");
                receive.Invoke(game, new object[] { new OnlineRoom { code = "ROOMAA", players = new[] { Peer(6400) } } });
                real = avatars["actual-peer"]; oldPlayback = playback["actual-peer"];
                receive.Invoke(game, new object[] { null });
                Require(!real && avatars.Count == 0 && playback.Count == 0 && !oldPlayback.HasSnapshot, "Leaving a room runs the actual cross-room cleanup boundary.");
            }
            finally
            {
                if (game) { typeof(LumenGame).GetMethod("ClearSharedPeers", Private).Invoke(game, null); typeof(LumenGame).GetProperty("Save").SetValue(game, null); }
                if (owner) Object.DestroyImmediate(owner);
            }
        }
        private static void Require(bool pass, string message) { checks++; if (!pass) throw new InvalidOperationException("Shared peer playback: " + message); }
    }
}
#endif
