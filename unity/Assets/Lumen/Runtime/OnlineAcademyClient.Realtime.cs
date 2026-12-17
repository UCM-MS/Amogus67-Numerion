using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace Lumen.Runtime
{
    [Serializable]
    internal sealed class OnlineRealtimePose
    {
        public string id;
        public int epoch;
        public float x, y, z, yaw;
        public long poseAt;
        public Vector3 Position => new Vector3(x, y, z);
    }

    public sealed partial class OnlineAcademyClient
    {
        private const double RealtimePoseInterval = 1d / 60;
        private const double RealtimeFreshness = .35;
        private const double RealtimeIdleSend = .75;
        private const double RealtimeRenewAfter = 8;
        private const string RealtimeAcademy = "academy", RealtimeWild = "wild", RealtimeRace = "race", RealtimeArena = "arena";

        private readonly struct RealtimeScope
        {
            public readonly string Code, Mode, ActivityId;
            public readonly int Epoch;
            public bool IsValid => !string.IsNullOrEmpty(Code);

            public RealtimeScope(string code, string mode, string activityId = "", int epoch = 0)
            { Code = code; Mode = mode; ActivityId = activityId; Epoch = epoch; }

            public bool Matches(RealtimeScope other) => Code == other.Code && Matches(other.Mode, other.ActivityId, other.Epoch);
            public bool Matches(string mode, string activityId, int epoch) => Mode == mode && ActivityId == (activityId ?? "") && Epoch == epoch;
            public bool MatchesActivity(string mode, string activityId) => Mode == mode && ActivityId == (activityId ?? "");
        }

        [Serializable]
        private sealed class RealtimeTicketRequest { public string code, realtimeMode; }

        [Serializable]
        private sealed class RealtimeTicket
        {
            public bool ok;
            public string url, ticket, mode, activityId;
            public int epoch;
            public long expiresAt;
        }

        [Serializable]
        private sealed class RealtimeControl { public string type, ticket; }

        [Serializable]
        private sealed class RealtimeFrame
        {
            public string type, mode, activityId;
            public int epoch, sequence;
            public long serverTime, expiresAt;
            public OnlineRealtimePose[] players;
        }

        [Serializable]
        private sealed class RealtimeInput
        {
            public string type = "pose";
            public int sequence;
            public float x, y, z, yaw;
        }

        private readonly struct RealtimeSample
        {
            public readonly OnlineRealtimePose Pose;
            public readonly double ReceivedAt;
            public RealtimeSample(OnlineRealtimePose pose, double receivedAt) { Pose = pose; ReceivedAt = receivedAt; }
        }

        private readonly Dictionary<string, RealtimeSample> realtimePoses = new Dictionary<string, RealtimeSample>(16);
        private readonly RealtimeInput realtimeInput = new RealtimeInput();
        private RealtimeScope realtimeScope;
        private NumerionRoomSocket realtimeSocket;
        private UnityWebRequest realtimeTicketRequest;
        private string realtimeControl;
        private bool realtimeAuthenticated, realtimeAwaitingRenew, realtimeWasMoving;
        private int realtimeAttempt, realtimeFailureCount, realtimeSequence;
        private long realtimeFrameTime;
        private double realtimeRetryAt, realtimeUnavailableUntil, realtimeOpenUntil, realtimeLeaseUntil, realtimeRenewAt;
        private double realtimeNextSend, realtimeLastSend, realtimeLastMotion;
        private Vector3 realtimeLastPosition;
        private float realtimeLastYaw;

        internal bool TryGetRealtimePose(string mode, string activityId, string playerId, int version, out OnlineRealtimePose pose)
        {
            pose = null;
            if (!realtimeAuthenticated || realtimeSocket == null || !realtimeSocket.IsOpen || realtimeScope.Code != RoomCode ||
                !realtimeScope.MatchesActivity(mode, activityId) || Time.realtimeSinceStartupAsDouble >= realtimeLeaseUntil ||
                string.IsNullOrEmpty(playerId) || !realtimePoses.TryGetValue(playerId, out var sample) || sample.Pose.epoch != version ||
                Time.realtimeSinceStartupAsDouble - sample.ReceivedAt > RealtimeFreshness ||
                sample.Pose.poseAt < RaceNowMs - 850) return false;
            pose = sample.Pose;
            return true;
        }

        private RealtimeScope SelectRealtimeScope()
        {
            if (Room == null || string.IsNullOrEmpty(IdentityId) || string.IsNullOrEmpty(identityToken)) return default;
            var arena = Arena;
            var fighter = arena?.status == "running" ? LocalArenaPlayer : null;
            if (fighter != null)
                return new RealtimeScope(Room.code, RealtimeArena, arena.id, fighter.respawn);
            var race = Race;
            var rider = race?.status == "running" ? FindLocalRaceRider(race) : null;
            if (rider != null && rider.finishedAt == 0)
                return new RealtimeScope(Room.code, RealtimeRace, race.id, rider.recovery);
            foreach (var peer in Room.players ?? Array.Empty<OnlinePeer>())
                if (peer?.id == IdentityId)
                    return new RealtimeScope(Room.code, OnlineWildPose.IsValid(peer.wild) ? RealtimeWild : RealtimeAcademy);
            return default;
        }

        private void UpdateRealtime()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            var scope = SelectRealtimeScope();
            if (!scope.IsValid)
            {
                if (realtimeScope.IsValid) ResetRealtime();
                return;
            }
            if (!realtimeScope.Matches(scope))
            {
                ResetRealtime();
                realtimeScope = scope;
                realtimeRetryAt = now;
                realtimeFailureCount = 0;
            }
            if (realtimeSocket == null)
            {
                if (!relocating && realtimeTicketRequest == null && now >= Math.Max(realtimeRetryAt, realtimeUnavailableUntil))
                    StartCoroutine(RequestRealtimeTicket(scope, false));
                return;
            }
            if (realtimeSocket.IsClosed || !realtimeAuthenticated && now >= realtimeOpenUntil ||
                realtimeAuthenticated && now >= realtimeLeaseUntil)
            {
                RetryRealtime(now);
                return;
            }
            if (!realtimeSocket.IsOpen) return;
            if (realtimeControl != null && realtimeSocket.TrySend(realtimeControl)) realtimeControl = null;
            for (int i = 0; i < 8 && realtimeSocket.TryRead(out var message); i++)
                ReadRealtimeFrame(message, now);
            if (!realtimeAuthenticated) return;
            if (!relocating && !realtimeAwaitingRenew && realtimeTicketRequest == null && now >= realtimeRenewAt)
                StartCoroutine(RequestRealtimeTicket(scope, true));
            if (!relocating) PublishRealtimePose(now);
        }

        private IEnumerator RequestRealtimeTicket(RealtimeScope scope, bool renew)
        {
            if (!ValidOrigin(BaseUrl)) yield break;
            int attempt = realtimeAttempt;
            using (var request = new UnityWebRequest(BaseUrl.TrimEnd('/') + "/api/unity/rooms/realtime-ticket", "POST"))
            {
                realtimeTicketRequest = request;
                var body = new RealtimeTicketRequest { code = scope.Code, realtimeMode = scope.Mode };
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(body)));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.timeout = 4;
                request.SetRequestHeader("Content-Type", "application/json");
                request.SetRequestHeader("Authorization", "Bearer " + identityToken);
                yield return request.SendWebRequest();
                if (attempt != realtimeAttempt) yield break;
                realtimeTicketRequest = null;
                if (!scope.Matches(SelectRealtimeScope())) yield break;
                double now = Time.realtimeSinceStartupAsDouble;
                RealtimeTicket ticket = null;
                if (request.result == UnityWebRequest.Result.Success)
                    try { ticket = JsonUtility.FromJson<RealtimeTicket>(request.downloadHandler.text); } catch (ArgumentException) { }
                if (ticket == null || !ticket.ok || !scope.Matches(ticket.mode, ticket.activityId, ticket.epoch) ||
                    ticket.expiresAt <= 0 || string.IsNullOrEmpty(ticket.ticket) || ticket.ticket.Length > 4096 ||
                    !IsAllowedRealtimeUrl(ticket.url, scope.Code))
                {
                    // A game host may only provide HTTP. Relay failure must not alter the room or profile status.
                    if (request.responseCode == 404 || request.responseCode == 405 || request.responseCode == 503)
                        realtimeUnavailableUntil = now + 60;
                    RetryRealtime(now);
                    yield break;
                }
                if (renew)
                {
                    if (!realtimeAuthenticated || realtimeSocket == null) yield break;
                    realtimeAwaitingRenew = true;
                }
                else
                {
                    realtimeSocket = new NumerionRoomSocket();
                    realtimeOpenUntil = now + 5;
                    realtimeSocket.Open(ticket.url, BaseUrl);
                }
                realtimeControl = JsonUtility.ToJson(new RealtimeControl { type = renew ? "renew" : "hello", ticket = ticket.ticket });
            }
        }

        private bool IsAllowedRealtimeUrl(string value, string code)
        {
            if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) || string.IsNullOrEmpty(uri.Host) ||
                uri.UserInfo.Length != 0 || uri.Query.Length != 0 || uri.Fragment.Length != 0 ||
                uri.AbsolutePath != "/v1/rooms/" + code) return false;
            return AllowsRealtimeTransport(uri, BaseUrl);
        }

        internal static bool AllowsRealtimeTransport(Uri uri, string serviceOrigin)
        {
            if (uri.Scheme == "wss") return true;
            if (uri.Scheme != "ws" || !ValidOrigin(serviceOrigin) ||
                !Uri.TryCreate(serviceOrigin, UriKind.Absolute, out var origin) || origin.Scheme != "http") return false;
            return uri.IsLoopback && origin.IsLoopback ||
                uri.Host.Equals(origin.Host, StringComparison.OrdinalIgnoreCase) && uri.Port == origin.Port;
        }

        private void ReadRealtimeFrame(string message, double now)
        {
            if (string.IsNullOrEmpty(message)) return;
            RealtimeFrame frame;
            try { frame = JsonUtility.FromJson<RealtimeFrame>(message); } catch (ArgumentException) { return; }
            if (frame == null || frame.serverTime <= 0 || !realtimeScope.MatchesActivity(frame.mode, frame.activityId)) return;
            if (frame.type == "welcome" || frame.type == "renewed")
            {
                if (!realtimeScope.Matches(frame.mode, frame.activityId, frame.epoch) ||
                    (frame.type == "welcome" ? realtimeAuthenticated : !realtimeAwaitingRenew) ||
                    frame.sequence < 0 || frame.expiresAt <= frame.serverTime || frame.expiresAt - frame.serverTime > 20000) return;
                if (!realtimeAuthenticated)
                {
                    realtimeSequence = frame.sequence;
                    realtimeNextSend = now;
                    realtimeLastSend = double.NegativeInfinity;
                    realtimeWasMoving = false;
                }
                realtimeAuthenticated = true;
                realtimeAwaitingRenew = false;
                realtimeFailureCount = 0;
                realtimeLeaseUntil = now + (frame.expiresAt - frame.serverTime) / 1000d;
                realtimeRenewAt = now + RealtimeRenewAfter;
                return;
            }
            if (!realtimeAuthenticated || frame.type != "snapshot" || frame.serverTime <= realtimeFrameTime ||
                frame.players == null || frame.players.Length > 16 || Math.Abs(frame.serverTime - RaceNowMs) > 850) return;
            realtimeFrameTime = frame.serverTime;
            foreach (var pose in frame.players)
            {
                if (pose == null || pose.id == IdentityId || pose.id?.Length != 36 || pose.epoch < 0 ||
                    pose.poseAt <= 0 || pose.poseAt > frame.serverTime || frame.serverTime - pose.poseAt > 550 ||
                    !FiniteRealtimePosition(pose.Position, pose.yaw)) continue;
                if (realtimePoses.TryGetValue(pose.id, out var prior))
                {
                    if (pose.epoch < prior.Pose.epoch || pose.epoch == prior.Pose.epoch && pose.poseAt <= prior.Pose.poseAt) continue;
                }
                else if (realtimePoses.Count >= 32) realtimePoses.Clear();
                realtimePoses[pose.id] = new RealtimeSample(pose, now);
            }
        }

        private void PublishRealtimePose(double now)
        {
            if (now + .001 < realtimeNextSend || !TryLocalRealtimePosition(out var position, out float yaw) ||
                !FiniteRealtimePosition(position, yaw)) return;
            realtimeNextSend = Math.Max(realtimeNextSend + RealtimePoseInterval, now);
            bool moving = double.IsFinite(realtimeLastSend) && ((position - realtimeLastPosition).sqrMagnitude >= .0004f ||
                Mathf.Abs(Mathf.DeltaAngle(yaw, realtimeLastYaw)) >= .5f);
            if (moving) realtimeLastMotion = now;
            bool stopped = realtimeWasMoving && !moving && now - realtimeLastMotion >= .05;
            if (!moving && !stopped && now - realtimeLastSend < RealtimeIdleSend) return;
            realtimeInput.sequence = realtimeSequence + 1;
            realtimeInput.x = position.x;
            realtimeInput.y = position.y;
            realtimeInput.z = position.z;
            realtimeInput.yaw = yaw;
            if (!realtimeSocket.TrySend(JsonUtility.ToJson(realtimeInput))) return;
            realtimeSequence = realtimeInput.sequence;
            realtimeLastPosition = position;
            realtimeLastYaw = yaw;
            realtimeLastSend = now;
            realtimeWasMoving = moving;
        }

        private bool TryLocalRealtimePosition(out Vector3 position, out float yaw)
        {
            position = default; yaw = 0;
            switch (realtimeScope.Mode)
            {
                case RealtimeArena:
                    var fighter = LocalArenaPlayer;
                    if (fighter == null || fighter.eliminated || fighter.outUntil > RaceNowMs || Arena?.roundPhase != "active" ||
                        arenaPose?.arenaId != realtimeScope.ActivityId || arenaPose.presentationEpoch != realtimeScope.Epoch) return false;
                    position = new Vector3(arenaPose.x, arenaPose.y, arenaPose.z);
                    yaw = arenaPose.yaw;
                    return true;
                case RealtimeRace:
                    if (racePose?.raceId != realtimeScope.ActivityId || racePose.recovery != realtimeScope.Epoch ||
                        Race?.startAt > RaceNowMs) return false;
                    position = new Vector3(racePose.x, racePose.y, racePose.z);
                    yaw = racePose.yaw;
                    return true;
                case RealtimeWild:
                    if (wildResetPending) return false;
                    var wild = wildPresence?.Invoke();
                    if (!OnlineWildPose.IsValid(wild)) return false;
                    position = wild.Position;
                    yaw = wild.yaw;
                    return true;
                case RealtimeAcademy:
                    var current = Presence();
                    position = new Vector3(current.x, current.y, current.z);
                    yaw = current.yaw;
                    return true;
                default: return false;
            }
        }

        private static bool FiniteRealtimePosition(Vector3 position, float yaw) =>
            float.IsFinite(position.x) && float.IsFinite(position.y) && float.IsFinite(position.z) && float.IsFinite(yaw) &&
            Mathf.Abs(position.x) <= 4096 && Mathf.Abs(position.y) <= 1024 && Mathf.Abs(position.z) <= 4096;

        private void RetryRealtime(double now)
        {
            ResetRealtime();
            realtimeFailureCount = Math.Min(realtimeFailureCount + 1, 5);
            realtimeRetryAt = now + Math.Min(20, 1 << realtimeFailureCount);
            realtimeScope = SelectRealtimeScope();
        }

        private void ResetRealtime()
        {
            realtimeAttempt++;
            realtimeTicketRequest?.Abort();
            realtimeTicketRequest = null;
            realtimeSocket?.Dispose();
            realtimeSocket = null;
            realtimeScope = default;
            realtimeControl = null;
            realtimeAuthenticated = realtimeAwaitingRenew = false;
            realtimeFrameTime = 0;
            realtimePoses.Clear();
        }
    }
}
