using System;
using System.Collections.Generic;
using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class LumenGame
    {
        private const float RealtimeArenaPoseRadius = 1.1f;

        private sealed class ArenaPeer
        {
            public AvatarVisual Avatar;
            public LineRenderer Bolt;
            public Quaternion Facing;
            public Vector3 AuthoritativePosition;
            public long ShotAt;
            public readonly OnlineMotionTrack Motion = new OnlineMotionTrack(8, 7, 100);
            public readonly OnlineMotionTrack RealtimeMotion = new OnlineMotionTrack(8, 7, 100);
            public int Weapon;
            public bool Present;
            public GameObject TeamMarker;
            public MeshRenderer SpawnHalo;
            public float BoltUntil;
        }

        private readonly Dictionary<string, ArenaPeer> pulsePeers = new Dictionary<string, ArenaPeer>();
        private readonly HashSet<string> pulseSeen = new HashSet<string>();
        private readonly List<string> pulseRemoved = new List<string>();
        private string pulseMatchId = "", pulseIgnoredMatch = "", pulseLeavingMatch = "";
        private int pulseServerRespawn = -1;
        private long pulseLastHit, pulseLastTagged, pulseLastPositionAck;
        private float pulseLocalNextShot;

        public bool PulseArenaOnlineActive => PulseArenaActive && !string.IsNullOrEmpty(pulseMatchId);
        public bool CanPlayOnlinePulseArena => SharedConnected && !Connected && !RaceActive &&
            !WildWorldActive && !PhotoMode && !(VR && (VR.Active || VR.OwnsCamera));
        public bool PulseArenaTeamMode => pulseSoloRounds != null || PulseArenaOnlineActive && Online?.Arena?.mode == 1;
        public int PulseArenaTeamScore => pulseSoloRounds != null ? pulseSoloRounds.BlueScore : !PulseArenaTeamMode ? 0 :
            Online.LocalArenaPlayer?.team == 1 ? Online.Arena.teamScoreB : Online.Arena.teamScoreA;
        public int PulseArenaOpponentTeamScore => pulseSoloRounds != null ? pulseSoloRounds.AmberScore : !PulseArenaTeamMode ? 0 :
            Online.LocalArenaPlayer?.team == 1 ? Online.Arena.teamScoreA : Online.Arena.teamScoreB;
        public string PulseArenaRoundHint
        {
            get
            {
                if (!PulseArenaTeamMode) return "";
                if (pulseSoloRounds != null)
                {
                    string soloRound = "Kolo " + pulseSoloRounds.Round;
                    return pulseSoloRounds.Phase switch
                    {
                        PulseTeamPhase.Countdown => soloRound + " · štart o " + Mathf.CeilToInt(PulseArenaTimeLeft),
                        PulseTeamPhase.Between when pulseSoloRounds.RoundWinner == 0 => "Tvoj tím vyhral kolo",
                        PulseTeamPhase.Between when pulseSoloRounds.RoundWinner == 1 => "Súperi vyhrali kolo",
                        PulseTeamPhase.Between => "Nerozhodné kolo",
                        _ => soloRound
                    };
                }
                var match = Online.Arena;
                string round = "Kolo " + match.round;
                if (match.roundPhase == "countdown") return round + " · štart o " + Mathf.CeilToInt(PulseArenaTimeLeft);
                if (match.roundPhase == "between") return round + " · koniec kola";
                return round;
            }
        }

        public void CreateOnlinePulseArena() { if (CanPlayOnlinePulseArena && !Online.Busy) Online.CreateArena(pulseMap, pulseMode, pulseWeapon); }
        public void JoinOnlinePulseArena() { if (CanPlayOnlinePulseArena && !Online.Busy) Online.JoinArena(pulseWeapon); }
        public void SetOnlinePulseArenaReady(bool ready) { if (CanPlayOnlinePulseArena && !Online.Busy) Online.SetArenaReady(ready); }
        public void StartOnlinePulseArena() { if (CanPlayOnlinePulseArena && !Online.Busy) Online.StartArena(); }

        public void LeaveOnlinePulseArena()
        {
            if (Online?.Arena != null)
            {
                if (Online.Busy) return;
                if (PulseArenaOnlineActive) pulseLeavingMatch = pulseMatchId;
                Online.LeaveArena();
                return;
            }
            if (PulseArenaOnlineActive) RestoreAfterPulseArena();
            Hud.ShowPulseArenaOnline();
        }

        private bool IsRemotePulseParticipant(string id) =>
            Online?.Arena?.status == "running" && Online.ArenaMember(id) != null;

        private void UpdateOnlinePulseArena(float dt)
        {
            if (Hud && Hud.FeaturePanel == "PULSE-ONLINE") Hud.RefreshPulseArenaOnline();
            var match = Online?.Arena;
            var self = Online?.LocalArenaPlayer;
            if (PulseArenaOnlineActive && (match == null || match.id != pulseMatchId || self == null || match.status != "running"))
            {
                bool leaving = pulseLeavingMatch == pulseMatchId;
                bool paused = Hud.FeaturePanel == "PULSE-PAUSE";
                if (!leaving && match?.id == pulseMatchId && match.status == "finished" && self != null)
                {
                    int result = match.mode == 1
                        ? match.winnerTeam < 0 ? 0 : self.team == match.winnerTeam ? 1 : -1
                        : self.score.CompareTo(OnlinePulseRivalScore());
                    Audio?.ArenaRoundResult(result);
                }
                pulseIgnoredMatch = pulseMatchId;
                RestoreAfterPulseArena();
                if (leaving) Hud.ShowPulseArenaOnline();
                else if (match?.status == "finished" && self != null) Hud.ShowOnlinePulseArenaResults(match);
                else if (paused) Hud.ShowPulseArenaOnline();
                else Notify("Zápas v aréne sa skončil.");
                return;
            }

            if (match?.status != "running" || self == null || match.id == pulseIgnoredMatch) return;
            if (!PulseArenaActive)
            {
                if (!CanPlayOnlinePulseArena) return;
                pulseMatchId = match.id;
                BeginPulseArena(false, match.map, match.mode == 1, self.weapon);
                pulseServerRespawn = -1;
                pulseLastPositionAck = 0;
                pulseLastHit = self.hitAt;
                pulseLastTagged = self.taggedAt;
                pulseLocalNextShot = 0;
            }
            if (!PulseArenaOnlineActive) return;

            long now = Online.RaceNowMs;
            pulseClock = (now - match.startAt) * .001f;
            bool outOfPlay = self.eliminated || self.outUntil > now;
            Vector3 approved = new Vector3(self.x, self.y, self.z);
            if (ValidPulsePosition(approved))
            {
                var room = Online.Room;
                if (pulseServerRespawn != self.respawn)
                {
                    TeleportOffline(approved);
                    yaw = self.yaw;
                    pitch = self.pitch;
                    offline.transform.rotation = Quaternion.Euler(0, yaw, 0);
                    pulseViewReady = false;
                    pulseShotQueued = false;
                    pulseLocalNextShot = 0;
                    pulseServerRespawn = self.respawn;
                    pulseLastPositionAck = room.serverTime;
                }
                else if (!outOfPlay && match.roundPhase == "active" && room.serverTime > pulseLastPositionAck
                    && self.poseAt > 0 && self.poseAt <= room.serverTime
                    && room.SentArenaId == match.id && room.SentArenaPosition.HasValue)
                {
                    pulseLastPositionAck = room.serverTime;
                    // A committed room pulse may retain the previous arena pose if the proposed move failed validation.
                    ReconcileSharedWalker(room, FindRacePeer(self.id), room.SentArenaPosition, approved, 2.7f);
                }
            }

            bool brokeOpponentShield = self.score > pulsePlayer.Score;
            bool shieldBroken = pulsePlayer.Shield > 0 && self.shield == 0;
            pulsePlayer.Score = self.score;
            pulsePlayer.Shield = self.shield;
            pulsePlayer.Charge = self.charge;
            pulsePlayer.SafeUntil = self.safeUntil > now ? pulseClock + (self.safeUntil - now) * .001f : pulseClock;
            pulsePlayer.Eliminated = self.eliminated;
            pulsePlayer.RecoverAt = self.outUntil > now ? Mathf.Max(.001f, pulseClock + (self.outUntil - now) * .001f) : 0;
            pulsePlayer.ReloadAt = self.reloadUntil > now ? pulseClock + (self.reloadUntil - now) * .001f : 0;
            int count = match.roundPhase == "countdown" ? Mathf.CeilToInt((match.roundStartsAt - now) * .001f) : 0;
            PresentPulseAudio(match.round, count, match.roundPhase == "active", pulsePlayer.ReloadAt > 0);
            if (match.mode == 1 && match.roundPhase == "between" && pulseAudioResultRound != match.round)
            {
                pulseAudioResultRound = match.round;
                Audio?.ArenaRoundResult(match.lastRoundWinner < 0 ? 0 : self.team == match.lastRoundWinner ? 1 : -1);
            }
            if (offlineController.enabled == outOfPlay) offlineController.enabled = !outOfPlay;
            if (self.hitAt > pulseLastHit)
            {
                pulseLastHit = self.hitAt;
                PresentPulseTag(false, brokeOpponentShield);
                if (self.shotAt == self.hitAt)
                {
                    Vector3 contact = GetOnlineContactPoint(self);
                    if (pulseStage.Contains(contact))
                        PresentPulseContact(contact, (pulsePlayer.Chest - contact).normalized,
                            brokeOpponentShield ? PulseContact.Break : PulseContact.Shield);
                }
            }
            if (self.taggedAt > pulseLastTagged)
            {
                pulseLastTagged = self.taggedAt;
                var source = GetConfirmedPulseSource(match, self);
                Vector3? bearingSource = null;
                if (source != null)
                {
                    var position = new Vector3(source.x, source.y, source.z);
                    if (pulseStage.Contains(position)) bearingSource = position;
                }
                PresentPulseTag(true, shieldBroken, bearingSource);
            }

            if (pulsePlayer.Bolt.enabled && pulsePlayer.BoltUntil <= pulseClock) pulsePlayer.Bolt.enabled = false;
            Online.SetArenaPose(offline.transform.position, yaw, pitch);
            PresentPulsePeers(match, now, dt);
        }

        private float OnlinePulseSecondsLeft()
        {
            var match = Online?.Arena;
            if (match == null) return 0;
            long deadline = match.mode == 1
                ? (match.roundPhase == "countdown" ? match.roundStartsAt : match.roundEndsAt)
                : match.deadline;
            return Mathf.Max(0, (deadline - Online.RaceNowMs) * .001f);
        }

        private bool ValidPulsePosition(Vector3 position) => pulseStage.Contains(position) && Mathf.Abs(position.y - pulseStage.FloorY) < 5;

        private void PresentPulsePeers(OnlineArenaMatch match, long now, float dt)
        {
            pulseSeen.Clear();
            foreach (var member in match.players ?? Array.Empty<OnlineArenaPlayer>())
            {
                if (member == null || member.abandoned || string.IsNullOrEmpty(member.id) || member.id == Online.IdentityId) continue;
                Vector3 target = new Vector3(member.x, member.y, member.z);
                if (!ValidPulsePosition(target) || !float.IsFinite(member.yaw) || pulseSeen.Count >= 7) continue;
                pulseSeen.Add(member.id);
                if (!pulsePeers.TryGetValue(member.id, out var view))
                {
                    var roomPeer = FindRacePeer(member.id);
                    var avatar = AvatarFactory.Create(member.name, roomPeer == null ? null : RaceLook(roomPeer));
                    avatar.transform.SetParent(pulseStage.Root.transform, false);
                    avatar.transform.position = target;
                    avatar.SetNameVisible(Save.Options.ShowNames);
                    view = new ArenaPeer { Avatar = avatar, Bolt = BuildPulseBolt(PulseEmitter.Get(member.weapon).Color),
                        SpawnHalo = BuildPulseSpawnHalo(avatar.transform),
                        ShotAt = member.shotAt, Weapon = member.weapon };
                    StylePulseBolt(view.Bolt, view.Weapon);
                    if (match.mode == 1)
                        view.TeamMarker = CreatePulseTeamMarker(avatar.transform, member.team == Online.LocalArenaPlayer.team);
                    pulsePeers.Add(member.id, view);
                }

                view.AuthoritativePosition = target;
                view.Facing = Quaternion.Euler(0, member.yaw, 0);
                if (view.Motion.Receive(target, view.Facing, member.poseAt, member.respawn))
                    view.Avatar.transform.SetPositionAndRotation(target, view.Facing);
                bool present = !member.eliminated && member.outUntil <= now;
                view.Present = present;
                view.Avatar.SetVisible(present);
                ShowPulseSpawnHalo(view.SpawnHalo, present ? (member.safeUntil - now) * .001f : 0f, Save.Options.ReduceMotion);
                if (view.TeamMarker) view.TeamMarker.SetActive(present);
                if (present)
                {
                    view.Motion.Sample(now, dt, out var position, out var facing);
                    var displayedMotion = view.Motion;
                    if (match.roundPhase == "active" && Online.TryGetRealtimePose("arena", match.id, member.id, member.respawn, out var visual)
                        && visual.poseAt > member.poseAt)
                    {
                        var visualPosition = new Vector3(visual.x, visual.y, visual.z);
                        if (ValidPulsePosition(visualPosition) && float.IsFinite(visual.yaw)
                            && (visualPosition - target).sqrMagnitude <= RealtimeArenaPoseRadius * RealtimeArenaPoseRadius
                            && !pulseStage.BlocksWalk(target, visualPosition, .2f))
                        {
                            view.RealtimeMotion.Receive(visualPosition, Quaternion.Euler(0, visual.yaw, 0), visual.poseAt, member.respawn);
                            view.RealtimeMotion.Sample(now, dt, out var preview, out var previewFacing);
                            preview = target + Vector3.ClampMagnitude(preview - target, RealtimeArenaPoseRadius);
                            if (ValidPulsePosition(preview) && !pulseStage.BlocksWalk(target, preview, .2f))
                            {
                                position = preview;
                                facing = previewFacing;
                                displayedMotion = view.RealtimeMotion;
                            }
                        }
                    }
                    var actor = view.Avatar.transform;
                    float blend = displayedMotion.PresentationBlend(actor.position, position, dt);
                    Vector3 movement = Vector3.Lerp(actor.position, position, blend) - actor.position;
                    actor.SetPositionAndRotation(actor.position + movement, Quaternion.Slerp(actor.rotation, facing, blend));
                    view.Avatar.TickTravel(dt, dt > .001f ? movement.magnitude / dt : 0, true, 0, 0);
                }

                if (member.shotAt > view.ShotAt)
                {
                    view.ShotAt = member.shotAt;
                    Vector3 end = new Vector3(member.impactX, member.impactY, member.impactZ);
                    Vector3 muzzle = target + Vector3.up * 1.16f + view.Facing * Vector3.right * .35f;
                    if (present && float.IsFinite((end - muzzle).sqrMagnitude) && (end - muzzle).sqrMagnitude < 42 * 42)
                    {
                        if (member.hitAt != member.shotAt) TracePulseContact(muzzle, ref end, PulseSurfaceTolerance);
                        view.Bolt.SetPosition(0, muzzle);
                        view.Bolt.SetPosition(1, end);
                        view.Bolt.enabled = true;
                        view.BoltUntil = Time.unscaledTime + .14f;
                        if ((target - PlayerPosition).sqrMagnitude < 196) Audio?.ArenaPulse(false, view.Weapon);
                    }
                }
                if (view.Bolt.enabled && Time.unscaledTime >= view.BoltUntil) view.Bolt.enabled = false;
            }

            pulseRemoved.Clear();
            foreach (var id in pulsePeers.Keys) if (!pulseSeen.Contains(id)) pulseRemoved.Add(id);
            foreach (var id in pulseRemoved) RemovePulsePeer(id);
        }

        private static GameObject CreatePulseTeamMarker(Transform parent, bool ally) =>
            WorldLabels.Create(parent, ally ? "SPOLUHRÁČ" : "SÚPER", Vector3.up * 2.32f, .29f,
                ally ? new Color(.50f, 1, .81f) : new Color(1, .69f, .50f)).gameObject;

        private void RemovePulsePeer(string id)
        {
            var view = pulsePeers[id];
            view.Avatar.gameObject.SetActive(false);
            view.Bolt.gameObject.SetActive(false);
            Destroy(view.Avatar.gameObject);
            Destroy(view.Bolt.gameObject);
            pulsePeers.Remove(id);
        }

        private void ClearOnlinePulseArena()
        {
            Online?.ClearArenaPose();
            pulseRemoved.Clear();
            pulseRemoved.AddRange(pulsePeers.Keys);
            foreach (var id in pulseRemoved) RemovePulsePeer(id);
            pulseMatchId = "";
            pulseLeavingMatch = "";
        }

        private int OnlinePulseRivalScore()
        {
            int high = 0;
            foreach (var player in Online?.Arena?.players ?? Array.Empty<OnlineArenaPlayer>())
                if (player != null && !player.abandoned && player.id != Online.IdentityId) high = Mathf.Max(high, player.score);
            return high;
        }
    }
}
