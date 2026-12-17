using System;
using System.Collections.Generic;
using Lumen.Core;
using Lumen.Networking;
using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class LumenGame
    {
        private const float RealtimeRacePoseRadius = 4.5f;

        private sealed class RaceKartPlayback
        {
            public readonly Transform Model;
            private readonly OnlineMotionTrack motion = new OnlineMotionTrack(20, 11, 115);
            private readonly OnlineMotionTrack realtimeMotion = new OnlineMotionTrack(20, 11, 115);
            private RacePassengers passengers;
            private Transform shield;
            private Transform turbo;
            private OnlinePeer appearancePeer;
            private int itemUse, heldItem, trapHits, trapBlocks, pulseHits, pulseBlocks, courseHits;
            private float itemPulse, turboPulse, riderDt;
            private float speed, presentationYawSpeed;
            private bool renderRealtime, airborne;
            private Vector3 realtimeAnchor;

            public RaceKartPlayback(Transform model, Vector3 position, Quaternion facing, long timestamp, int recoveryCount)
            {
                Model = model;
                Receive(position, facing, timestamp, recoveryCount);
            }

            public void Receive(Vector3 position, Quaternion facing, long timestamp, int recoveryCount)
            {
                if (motion.Receive(position, facing, timestamp, recoveryCount)) Model.SetPositionAndRotation(position, facing);
            }

            public void ReceiveVisual(Vector3 position, Quaternion facing, long timestamp, int recoveryCount, Vector3 approved)
            {
                realtimeMotion.Receive(position, facing, timestamp, recoveryCount);
                realtimeAnchor = approved;
                renderRealtime = true;
            }

            public void Draw(long renderAt, float dt)
            {
                motion.Sample(renderAt, dt, out var position, out var facing);
                var displayedMotion = motion;
                if (renderRealtime)
                {
                    realtimeMotion.Sample(renderAt, dt, out position, out facing);
                    position = realtimeAnchor + Vector3.ClampMagnitude(position - realtimeAnchor, RealtimeRacePoseRadius);
                    displayedMotion = realtimeMotion;
                }
                renderRealtime = false;
                presentationYawSpeed = displayedMotion.YawSpeed;
                float blend = displayedMotion.PresentationBlend(Model.position, position, dt);
                Vector3 next = Vector3.Lerp(Model.position, position, blend);
                float velocity = (next - Model.position).magnitude / Mathf.Max(.001f, dt);
                speed = Mathf.Lerp(speed, Mathf.Min(25f, velocity), blend);
                Model.SetPositionAndRotation(next,
                    Quaternion.Slerp(Model.rotation, facing, blend));
            }

            public bool HasRiderLook(OnlinePeer peer) => appearancePeer != null
                && appearancePeer.skin == peer.skin && appearancePeer.outfit == peer.outfit
                && appearancePeer.hair == peer.hair && appearancePeer.accessory == peer.accessory
                && appearancePeer.petGear == peer.petGear && appearancePeer.pet == peer.pet;

            public void FitRider(OnlinePeer peer, AvatarAppearance look)
            {
                appearancePeer = peer;
                if (!passengers) passengers = RacePassengers.Create(Model, look, look.Pet);
                else passengers.ApplyAppearance(look, look.Pet);
            }

            public void SetItemBaseline(OnlineRacePlayer player)
            {
                itemUse = player.itemUsed;
                heldItem = player.item;
                trapHits = player.trapHits;
                trapBlocks = player.trapBlocks;
                pulseHits = player.pulseHits;
                pulseBlocks = player.pulseBlocks;
                courseHits = player.courseHits;
            }

            public void DrawRider(LumenGame game, string name, bool names, OnlineRacePlayer player, long now, float dt, bool reduced, bool nearby)
            {
                bool shielded = player.shieldUntil > now;
                bool blocked = player.trapBlocks > trapBlocks || player.pulseBlocks > pulseBlocks;
                bool used = player.itemUsed > itemUse;
                if ((shielded || blocked) && !shield) shield = GetRaceShieldVisual(Model);
                if (used)
                {
                    itemPulse = .8f;
                    var usedItem = (RaceItem)player.lastItem;
                    if (usedItem == RaceItem.Pulse)
                        ShowRacePulse(Model.parent, Model.position, Model.forward, reducedMotion: reduced);
                    else if (usedItem == RaceItem.Magnet)
                        ShowRaceMagnet(Model.parent, Model.position, Model.forward, reducedMotion: reduced);
                    if (usedItem == RaceItem.Turbo && player.slowUntil <= now)
                    {
                        if (!turbo) turbo = Model.Find("Turbo wake");
                        turboPulse = KartCatalog.Get(player.kart).BoostDuration;
                    }
                    PresentRaceUtility(Model, usedItem, reduced);
                    if (usedItem != RaceItem.None) game.PlayNearbyRaceCue(ItemCue(usedItem), Model.position);
                }
                else if ((game.ModernRaceItems || game.SelectedTrack.LayoutVersion == RaceTracks.CanyonLayoutVersion) && heldItem > 0 && player.item == 0)
                    RaceKartItemAccent.Show(Model, RaceKartItemAccent.Kind.Theft, reduced);
                else if (heldItem == 0 && player.item > 0)
                    RaceKartItemAccent.Show(Model, RaceKartItemAccent.Kind.Pickup, reduced);
                if (blocked) game.PresentOpponentBlock(Model, shield);
                if (player.slowUntil > now && (player.pulseHits > pulseHits || player.trapHits > trapHits))
                    game.PresentOpponentHit(Model, player.pulseHits > pulseHits);
                if (player.courseHits > courseHits && player.slowUntil > now)
                    game.PresentNearbyRaceFeatureCue(RaceTrackFeedback.Obstacle, Model);
                SetRaceShieldVisible(shield, shielded, reduced, game.ModernRaceItems ? player.shieldCharges : 1);
                SetItemBaseline(player);
                turboPulse = Mathf.Max(0, turboPulse - Mathf.Min(.1f, dt));
                PresentFlight(game);
                float steering = Mathf.Clamp(presentationYawSpeed / 115f, -1, 1);
                RaceKartThrusters.Tick(Model, turbo, player.slowUntil <= now ? turboPulse : 0, speed, false, reduced || !nearby, steering, airborne);
                if (!passengers) return;
                passengers.SetDriverName(name, names);
                itemPulse = Mathf.Max(0, itemPulse - Mathf.Min(.1f, dt));
                passengers.SetItemActive(itemPulse / .8f);
                if (!nearby) { riderDt = 0; return; }
                riderDt += Mathf.Min(.1f, dt);
                if (riderDt < 1f / 30) return;
                passengers.Tick(riderDt, steering, reduced);
                riderDt = 0;
            }

            private void PresentFlight(LumenGame game)
            {
                var track = game.SelectedTrack;
                float height = Model.position.y - track.Island.y;
                bool lifted = height > (airborne ? .28f : .47f);
                if (lifted == airborne) return;
                airborne = lifted;
                if (!lifted)
                {
                    game.PresentNearbyRaceFeatureCue(RaceTrackFeedback.Landing, Model);
                    return;
                }
                foreach (var ramp in track.Ramps)
                {
                    if (!ramp.Boost) continue;
                    var offset = Model.position - ramp.Mark.Position;
                    float forward = Vector3.Dot(offset, ramp.Mark.Forward);
                    if (forward < -.25f || forward > 5f ||
                        Mathf.Abs(Vector3.Dot(offset, ramp.Mark.Right)) > ramp.HalfWidth + .5f) continue;
                    turboPulse = Mathf.Max(turboPulse, .55f);
                    game.PresentNearbyRaceFeatureCue(RaceTrackFeedback.BoostLaunch, Model);
                    return;
                }
                game.PresentNearbyRaceFeatureCue(RaceTrackFeedback.Launch, Model);
            }

        }

        private readonly Dictionary<string, RaceKartPlayback> onlineRaceKarts = new Dictionary<string, RaceKartPlayback>(StringComparer.Ordinal);
        private readonly HashSet<string> currentOnlineRaceKarts = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<string> removedOnlineRaceKarts = new List<string>();
        private string onlineRaceId, closedOnlineRaceId;

        public OnlineRacePlayer FindLocalRacePlayer(OnlineRace race)
        {
            if (race?.players == null || Online == null) return null;
            foreach (var player in race.players)
                if (player != null && player.id == Online.IdentityId) return player;
            return null;
        }

        public OnlinePeer FindRacePeer(string riderId)
        {
            if (string.IsNullOrEmpty(riderId) || Online?.Room?.players == null) return null;
            foreach (var peer in Online.Room.players)
                if (peer != null && peer.id == riderId) return peer;
            return null;
        }

        private AvatarAppearance RaceLook(OnlinePeer peer)
        {
            var look = Appearance(new NetworkAppearance(peer.skin, peer.outfit, peer.hair, peer.accessory));
            look.Pet = CompanionRules.Find(peer.pet)?.Visual ?? 0;
            look.PetGear = look.Pet > 0 ? peer.petGear : 0;
            return look;
        }

        public void CreateOnlineRace() => Online?.CreateRace(SelectedTrack.Index, SelectedKart.Index);
        public void JoinOnlineRace() => Online?.JoinRace(SelectedKart.Index);
        public void StartOnlineRace() => Online?.StartRace();
        public void LeaveOnlineLobby() => Online?.LeaveRace();

        private void UpdateOnlineRace()
        {
            var race = SharedConnected ? Online.Race : null;
            var player = FindLocalRacePlayer(race);
            if (RaceOnlineActive)
            {
                if (race == null || race.id != onlineRaceId || player == null || player.abandoned || race.status == "cancelled")
                {
                    RestoreAfterRace();
                    Notify("Spoločné preteky sa skončili.");
                    return;
                }
                if (player.finishedAt > 0 || race.status == "finished")
                {
                    closedOnlineRaceId = race.id;
                    if (player.finishedAt > 0) AwardRaceMemento(race.track, race.id);
                    RestoreAfterRace();
                    if (player.finishedAt > 0)
                        PlayRaceCue(JustAwardedRaceMemento(race.track, race.id) ? KartRaceCue.LicenceUp : KartRaceCue.Finish);
                    Hud.ShowRaceOnline();
                    return;
                }
                SyncOnlineRaceItems(race, player);
                AcceptOnlineGate(player);
                PresentOnlineKarts(race);
                return;
            }
            if (!RaceActive && CanDriveRace && player != null && !player.abandoned && player.finishedAt == 0
                && race.status == "running" && !string.IsNullOrEmpty(race.id) && race.id != closedOnlineRaceId
                && Save.HasCreatedProfile)
            {
                selectedTrack = RaceTracks.Get(race.track).Index;
                selectedKart = KartCatalog.Get(player.kart).Index;
                onlineRaceId = race.id;
                BeginRace(false, player);
                raceCountdown = Mathf.Max(.001f, OnlineCountdown());
                PresentOnlineKarts(race);
                return;
            }
            if (Hud && Hud.FeaturePanel == "RACE-ONLINE") Hud.RefreshRaceOnline();
        }

        private void AcceptOnlineGate(OnlineRacePlayer player)
        {
            int gate = Mathf.Clamp(player.nextGate, 0, SelectedTrack.Gates.Length - 1);
            int lap = Mathf.Clamp(player.lap, 1, SelectedTrack.LapCount);
            if (gate == nextRaceGate && lap == raceLap) return;
            if (lap > raceLap)
            {
                raceFirstLap = OnlineElapsed();
                racePads = 0;
                PlayRaceCue(lap == SelectedTrack.LapCount ? KartRaceCue.FinalLap : KartRaceCue.Lap);
            }
            else PlayRaceCue(KartRaceCue.Gate);
            raceLap = lap;
            nextRaceGate = gate;
            lastRaceGate = (gate + SelectedTrack.Gates.Length - 1) % SelectedTrack.Gates.Length;
            raceStage.ShowGate(gate);
            RefreshRaceCrates();
        }

        private void PlaceOnlineGrid(OnlineRacePlayer player)
        {
            if (!ValidRacePose(player)) return;
            TeleportOffline(new Vector3(player.x, player.y, player.z));
            yaw = raceHeading = player.yaw;
            offline.transform.rotation = Quaternion.Euler(0, raceHeading, 0);
        }

        private void UpdateOnlineRacePose(bool recovering = false)
        {
            if (RaceOnlineActive) Online.SetRacePose(offline.transform.position, raceHeading, recovering);
        }

        private float OnlineCountdown() => Mathf.Max(0, (Online.Race.startAt - Online.RaceNowMs) / 1000f);
        private float OnlineElapsed() => Mathf.Max(0, (Online.RaceNowMs - Online.Race.startAt) / 1000f);

        private void LeaveOnlineTrack()
        {
            closedOnlineRaceId = onlineRaceId;
            Online.LeaveRace();
            RestoreAfterRace();
            Hud.ShowRaceOnline();
        }

        private void PresentOnlineKarts(OnlineRace race)
        {
            if (race.players == null) return;
            currentOnlineRaceKarts.Clear();
            long now = Online.RaceNowMs;
            float dt = Time.unscaledDeltaTime;
            foreach (var player in race.players)
            {
                if (player == null || string.IsNullOrEmpty(player.id) || player.id == Online.IdentityId
                    || player.abandoned || player.finishedAt > 0 || !ValidRacePose(player)) continue;
                if (currentOnlineRaceKarts.Count >= 7 || !currentOnlineRaceKarts.Add(player.id)) continue;
                var position = new Vector3(player.x, player.y, player.z);
                var rotation = Quaternion.Euler(0, player.yaw, 0);
                long poseAt = player.poseAt > 0 ? player.poseAt : race.startAt - 1000;
                var peer = FindRacePeer(player.id);
                if (!onlineRaceKarts.TryGetValue(player.id, out var kart) || !kart.Model)
                {
                    if (peer == null) continue;
                    var model = AcademyWorld.BuildCloudKart(raceStage.Root.transform, player.kart);
                    kart = new RaceKartPlayback(model, position, rotation, poseAt, player.recovery);
                    kart.SetItemBaseline(player);
                    onlineRaceKarts[player.id] = kart;
                }
                else kart.Receive(position, rotation, poseAt, player.recovery);
                if (now >= race.startAt && Online.TryGetRealtimePose("race", race.id, player.id, player.recovery, out var visual)
                    && visual.poseAt > poseAt)
                {
                    var visualPosition = new Vector3(visual.x, visual.y, visual.z);
                    if (ValidRacePose(visualPosition, visual.yaw)
                        && (visualPosition - position).sqrMagnitude <= RealtimeRacePoseRadius * RealtimeRacePoseRadius)
                        kart.ReceiveVisual(visualPosition, Quaternion.Euler(0, visual.yaw, 0), visual.poseAt, player.recovery, position);
                }
                if (peer != null && !kart.HasRiderLook(peer)) kart.FitRider(peer, RaceLook(peer));
                kart.Draw(now, dt);
                kart.DrawRider(this, peer?.name ?? player.name, Save.Options.ShowNames, player, now, dt, Save.Options.ReduceMotion,
                    (position - offline.transform.position).sqrMagnitude < 24 * 24);
            }
            removedOnlineRaceKarts.Clear();
            foreach (var entry in onlineRaceKarts)
                if (!currentOnlineRaceKarts.Contains(entry.Key)) removedOnlineRaceKarts.Add(entry.Key);
            foreach (string id in removedOnlineRaceKarts)
            {
                if (onlineRaceKarts[id].Model) Destroy(onlineRaceKarts[id].Model.gameObject);
                onlineRaceKarts.Remove(id);
            }
        }

        private bool ValidRacePose(OnlineRacePlayer player) => ValidRacePose(new Vector3(player.x, player.y, player.z), player.yaw);

        private bool ValidRacePose(Vector3 position, float heading)
        {
            float distance = (position - SelectedTrack.Island).sqrMagnitude;
            float radius = SelectedTrack.IslandRadius + 5;
            return float.IsFinite(distance) && distance <= radius * radius && float.IsFinite(heading);
        }

        private string OnlineRacePositionLabel()
        {
            var (rank, count) = OnlineRaceStanding();
            return count > 0 ? $" · {rank}/{count}" : "";
        }

        private (int Place, int Riders) OnlineRaceStanding()
        {
            var race = Online?.Race;
            var player = FindLocalRacePlayer(race);
            if (player == null || race.players == null) return (0, 0);
            int rank = 1, count = 0;
            float progress = RaceProgress(offline.transform.position, player.lap, player.nextGate);
            foreach (var other in race.players)
            {
                if (other == null || other.abandoned) continue;
                count++;
                if (other.id == player.id) continue;
                if (other.finishedAt > 0 || (ValidRacePose(other)
                    && RaceProgress(new Vector3(other.x, other.y, other.z), other.lap, other.nextGate) > progress + .3f)) rank++;
            }
            return (rank, count);
        }

        private void ClearOnlineRaceVisuals()
        {
            if (!string.IsNullOrEmpty(onlineRaceId)) Online?.ClearRacePose();
            onlineRaceId = null;
            foreach (var kart in onlineRaceKarts.Values) if (kart.Model) Destroy(kart.Model.gameObject);
            onlineRaceKarts.Clear();
        }
    }
}
