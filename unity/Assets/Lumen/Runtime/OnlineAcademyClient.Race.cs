using System;
using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    [Serializable]
    public sealed class OnlineRace
    {
        public string id, status, hostId;
        public int track, revision, layoutVersion, itemRulesVersion;
        public long startAt, deadline;
        public OnlineRacePlayer[] players = Array.Empty<OnlineRacePlayer>();
        public OnlineRaceTrap[] traps = Array.Empty<OnlineRaceTrap>();
        public long[] boxReadyAt = Array.Empty<long>();
    }

    [Serializable]
    public sealed class OnlineRacePlayer
    {
        public string id, name;
        public int kart, lap, nextGate, grid, recovery, item, itemUsed, lastItem;
        public int trapHits, trapBlocks, pulseHits, pulseBlocks, kartBumps, courseHits;
        public int itemSerial, shieldCharges;
        public float x, y, z, yaw, bumpX, bumpZ;
        public long finishedAt, timeMs, penaltyMs, poseAt;
        public long shieldUntil, slowUntil, bumpUntil;
        public bool abandoned;
    }

    [Serializable]
    public sealed class OnlineRaceTrap
    {
        public int id;
        public string ownerId;
        public float x, y, z;
        public long armedAt, expiresAt;
    }

    public sealed partial class OnlineAcademyClient
    {
        [Serializable]
        private sealed class OnlineRacePose
        {
            public string raceId;
            public float x, y, z, yaw;
            public int recovery, itemUse, itemSerial, layoutVersion;
        }

        private OnlineRacePose racePose;
        private const int RaceItemRulesVersion = 1;
        private double raceClockOffsetMs;
        private double raceClockBestRttMs, raceClockLastGoodSampleAtMs;
        private long lastRaceClockRead;

        public OnlineRace Race
        {
            get
            {
                var race = Room?.race;
                return race != null && race.track >= 0 && race.track < RaceTracks.Count
                    && race.layoutVersion == RaceTracks.Get(race.track).LayoutVersion ? race : null;
            }
        }

        public long RaceNowMs
        {
            get
            {
                if (Room == null) return 0;
                long estimated = (long)(raceClockOffsetMs + Time.realtimeSinceStartupAsDouble * 1000);
                lastRaceClockRead = Math.Max(lastRaceClockRead, estimated);
                return lastRaceClockRead;
            }
        }

        private float RoomPulseInterval => (Race?.status == "running" && IsRaceRider(Race)) ||
            (Arena?.status == "running" && LocalArenaPlayer != null) ? .090f : .105f;

        public void CreateRace(int track, int kart)
        {
            if (track < 0 || track >= RaceTracks.Count) return;
            RoomCommand("race/create", new RequestBody { track = track, kart = kart,
                layoutVersion = RaceTracks.Get(track).LayoutVersion, itemRulesVersion = RaceItemRulesVersion });
        }
        public void JoinRace(int kart)
        {
            var race = Race;
            if (race != null) RoomCommand("race/join", new RequestBody { raceId = race.id, kart = kart,
                layoutVersion = race.layoutVersion, itemRulesVersion = RaceItemRulesVersion });
        }
        public void StartRace()
        {
            var race = Race;
            if (race != null) RoomCommand("race/start", new RequestBody { raceId = race.id,
                layoutVersion = race.layoutVersion, itemRulesVersion = RaceItemRulesVersion });
        }
        public void LeaveRace()
        {
            if (Race != null && Room != null)
                StartCoroutine(Command("race/leave", new RequestBody { code = Room.code, raceId = Race.id }));
        }

        // Recovery is a cumulative event so a later pose or a lost pulse cannot erase it.
        public void SetRacePose(Vector3 position, float yaw, bool recovering = false)
        {
            var current = Race;
            var rider = current?.status == "running" ? FindLocalRaceRider(current) : null;
            if (rider == null) return;
            if (racePose == null || racePose.raceId != current.id)
                racePose = new OnlineRacePose { raceId = current.id, layoutVersion = current.layoutVersion, recovery = rider.recovery };
            racePose.x = position.x; racePose.y = position.y; racePose.z = position.z; racePose.yaw = yaw;
            if (recovering)
            {
                racePose.recovery++;
                PrioritizeRoomPulse();
            }
        }

        public void ClearRacePose() => racePose = null;

        public void RequestRaceItem()
        {
            var current = Race;
            if (racePose == null || current?.status != "running" || current.id != racePose.raceId || current.players == null) return;
            foreach (var rider in current.players)
                if (rider != null && rider.id == IdentityId && rider.item > 0 && !rider.abandoned && rider.finishedAt == 0)
                {
                    int use = rider.itemUsed + 1;
                    if (racePose.itemUse == use && racePose.itemSerial == rider.itemSerial) return;
                    racePose.itemUse = use;
                    racePose.itemSerial = rider.itemSerial;
                    PrioritizeRoomPulse();
                    return;
                }
        }

        private bool IsRaceRider(OnlineRace race) => FindLocalRaceRider(race) != null;

        private OnlineRacePlayer FindLocalRaceRider(OnlineRace race)
        {
            foreach (var rider in race?.players ?? Array.Empty<OnlineRacePlayer>())
                if (rider != null && rider.id == IdentityId && !rider.abandoned) return rider;
            return null;
        }

        private void ObserveRaceClock(OnlineRoom room, double roundTripMs)
        {
            bool newRoom = Room == null || Room.code != room.code;
            double realtimeMs = Time.realtimeSinceStartupAsDouble * 1000;
            bool timed = double.IsFinite(roundTripMs) && roundTripMs > 0;
            double observed = room.serverTime - realtimeMs + (timed ? Math.Min(400, roundTripMs * .5) : 0);
            if (newRoom)
            {
                lastRaceClockRead = 0;
                raceClockOffsetMs = observed;
                raceClockBestRttMs = timed ? roundTripMs : double.PositiveInfinity;
                raceClockLastGoodSampleAtMs = realtimeMs;
                return;
            }
            if (!timed) return;
            // A slow request widens the interval in which the worker timestamp could have been taken.
            // Prefer recent fast samples so a single stalled response cannot move a match countdown.
            bool reacquire = realtimeMs - raceClockLastGoodSampleAtMs >= 5000;
            if (!reacquire && roundTripMs > raceClockBestRttMs + 40) return;
            if (reacquire || roundTripMs < raceClockBestRttMs) raceClockBestRttMs = roundTripMs;
            raceClockLastGoodSampleAtMs = realtimeMs;
            raceClockOffsetMs = raceClockOffsetMs * .75 + observed * .25;
        }
    }
}
