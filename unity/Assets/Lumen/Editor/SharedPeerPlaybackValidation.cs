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
                CheckStopAndEmote(avatar); CheckOrderingAndBounds(avatar); CheckYawAndSmoothing(avatar);
                CheckJitterAndLoss(avatar, 85, 1.3f); CheckJitterAndLoss(avatar, 105, 1.3f); CheckJitterAndLoss(avatar, 150, 1.6f);
                CheckJitterAndLoss(avatar, 230, 2.3f, .045f);
                CheckTeleport(avatar); CheckReceiverCleanup(); CheckLocalAcknowledgements();
                CheckRealtimePlayback(avatar);
                Debug.Log("NUMERION_SHARED_PEER_PLAYBACK_PASSED: " + checks + " checks; emotes, packet ordering, 85/105/150/230 ms snapshots, relay fallback, portal snap and submitted-pose acknowledgements.");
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
            Require(!playback.IsMoving(1.3f) && avatar.ActiveEmote == "wave", "Lost movement snapshots expire instead of walking or cancelling gestures indefinitely.");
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
            Require(!playback.IsMoving(.86f), "Replayed duplicates cannot extend the movement lifetime.");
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
                "Buffered playback settles to the same approved position and rotation after loss at 20fps and 100fps.");
        }
        private static void CheckJitterAndLoss(AvatarVisual avatar, int periodMs, float maximumLag, float minimumStep = .065f)
        {
            var playback = new SharedPeerPlayback();
            float[] delays = { 0, .015f, .045f, .005f, .035f, .020f };
            int next = 0;
            float smallestStep = float.PositiveInfinity, largestStep = 0, furthestBehind = 0;
            const float frameTime = 1f / 60;
            for (int frame = 0; frame <= 150; frame++)
            {
                float now = frame * frameTime;
                while (next * (periodMs / 1000f) + delays[next % delays.Length] <= now)
                {
                    playback.TryReceive(Peer(10000 + next * periodMs, next * periodMs * .006f), now);
                    next++;
                }
                float previousX = avatar.transform.position.x;
                playback.Advance(avatar, frameTime, now, false);
                if (frame <= 30) continue;
                float step = avatar.transform.position.x - previousX;
                smallestStep = Mathf.Min(smallestStep, step); largestStep = Mathf.Max(largestStep, step);
                furthestBehind = Mathf.Max(furthestBehind, now * 6 - avatar.transform.position.x);
            }
            Require(smallestStep > minimumStep && largestStep < .145f && furthestBehind < maximumLag,
                $"A 6 m/s peer advances smoothly with {periodMs} ms snapshots and up to 45 ms of arrival jitter.");
            float lastApprovedX = playback.TargetPosition.x, furthest = avatar.transform.position.x, smallestLossStep = 0;
            for (int frame = 151; frame <= 220; frame++)
            {
                float previousX = avatar.transform.position.x;
                playback.Advance(avatar, frameTime, frame * frameTime, false);
                furthest = Mathf.Max(furthest, avatar.transform.position.x);
                smallestLossStep = Mathf.Min(smallestLossStep, avatar.transform.position.x - previousX);
            }
            Require(furthest <= lastApprovedX + .001f && smallestLossStep >= -.001f
                && Mathf.Abs(avatar.transform.position.x - lastApprovedX) < .002f,
                "During packet loss, the avatar settles to the last approved pose without overshooting or rewinding.");
            Require(!playback.IsMoving(3f), "A prolonged transport gap cannot leave the avatar walking.");
            Require(playback.TryReceive(Peer(13750, lastApprovedX + 7.5f), 3.75f) && !playback.PendingSnap,
                "Ordinary motion resumes after a gap without a teleport.");
            playback.Advance(avatar, frameTime, 3.75f + frameTime, false);
            Require(playback.IsMoving(3.75f + frameTime) && avatar.transform.position.x > lastApprovedX
                && avatar.transform.position.x <= lastApprovedX + .201f, "A large post-gap update blends forward at a bounded speed.");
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
        private static void CheckRealtimePlayback(AvatarVisual avatar)
        {
            var playback = new SharedPeerPlayback();
            var receive = typeof(SharedPeerPlayback).GetMethod("TryReceiveRealtime", Private);
            bool Relay(Vector3 position, long stamp, float now, bool wild = false)
                => (bool)receive.Invoke(playback, new object[] { position, 15f, stamp, now, wild });

            var start = new Vector3(0, .15f, 12);
            Require(!Relay(start, 8020, .02f), "A relay pose cannot create an avatar before the HTTP roster admits it.");
            playback.TryReceive(Peer(8000), 0);
            playback.ApplyPendingSnap(avatar);
            for (int frame = 1; frame <= 10; frame++)
            {
                Require(Relay(start + Vector3.right * (frame * .12f), 8000 + frame * 20, frame * .02f),
                    "An ordered 50 Hz pose in the approved Academy region can drive presentation.");
                playback.Advance(avatar, .02f, frame * .02f, false);
            }
            Require(avatar.transform.position.x > .6f && avatar.transform.position.x < 1.201f
                && playback.TargetPosition == start && playback.LastSeenAt == 8000,
                "Relay movement is rendered before the next HTTP response while preserving its authoritative timestamp and pose.");
            Require(!Relay(start, 8200, .21f) && !Relay(start, 8180, .21f) && !Relay(start, 8220, .21f, true)
                && !Relay(start + Vector3.right * 13, 8220, .21f),
                "Duplicates, out-of-order poses, other regions and unconfirmed teleports cannot extend or replace the relay motion.");
            playback.TryReceive(Peer(8270, 1.6f), .28f);
            for (int frame = 11; frame <= 40; frame++) playback.Advance(avatar, .02f, frame * .02f, false);
            Require(Mathf.Abs(avatar.transform.position.x - 1.6f) < .002f,
                "When the relay becomes stale, HTTP playback continues toward the newest confirmed pose.");

            var wildStart = new Vector3(-95.3f, .15f, 0);
            var wildPeer = Peer(9000);
            wildPeer.wild = new OnlineWildPose { x = wildStart.x, y = wildStart.y, z = wildStart.z };
            Require(playback.TryReceive(wildPeer, 1, true) && playback.LastSampleTeleported, "HTTP confirms entry into the Wild region.");
            playback.ApplyPendingSnap(avatar);
            Require(!Relay(wildStart, 9000, 1, true) && !Relay(wildStart, 9020, 1.02f)
                && !Relay(wildStart + Vector3.up * 4, 9020, 1.02f, true)
                && Relay(wildStart + Vector3.right, 9020, 1.02f, true),
                "After a portal, the Wild relay needs a newer sample and uses Wild bounds beyond the Academy boundary.");
            playback.Advance(avatar, .02f, 1.02f, false);
            Require(avatar.transform.position.x > wildStart.x && playback.TargetPosition == wildStart,
                "A fresh pose in the approved Wild region remains presentation-only.");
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
                var styledPeer = Peer(6100); styledPeer.accessory = 7;
                receive.Invoke(game, new object[] { new OnlineRoom { code = "ROOMAA", players = new[] { styledPeer } } });
                Require(avatars["actual-peer"] == real && real.Appearance.Accessory == 7,
                    "The actual shared-room receiver maps a premium appearance into the existing peer model without replacing its root.");
                receive.Invoke(game, new object[] { new OnlineRoom { code = "ROOMAA", players = new[] { Peer(6200, float.NaN) } } });
                Require(avatars["actual-peer"] == real && targets["actual-peer"].seenAt == 6100 && oldPlayback.LastSeenAt == 6100 && real.Appearance.Accessory == 7,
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
        private static void CheckLocalAcknowledgements()
        {
            var method = typeof(LumenGame).GetMethod("SharedWalkerNeedsCorrection", BindingFlags.Static | BindingFlags.NonPublic);
            var shouldCorrect = (Func<Vector3?, Vector3, long, long, float, bool>)method.CreateDelegate(
                typeof(Func<Vector3?, Vector3, long, long, float, bool>));
            var approved = new Vector3(2, .15f, 12);
            var rejected = approved + Vector3.right * 4;
            Require(!shouldCorrect(approved, approved, 1000, 1000, 2.5f),
                "A late acknowledgement of the position actually sent never rewinds the local walk.");
            Require(!shouldCorrect(null, approved, 1000, 1000, 2.5f) && !shouldCorrect(rejected, approved, 920, 1000, 2.5f),
                "A command snapshot or skipped presence update cannot be mistaken for a rejection.");
            Require(shouldCorrect(rejected, approved, 1000, 1000, 2.5f)
                && shouldCorrect(rejected, approved, 1000, 1000, 2.7f),
                "A confirmed material rejection still corrects the walker in the academy, Divočina or arena.");
        }
        private static void Require(bool pass, string message) { checks++; if (!pass) throw new InvalidOperationException("Shared peer playback: " + message); }
    }
}
#endif
