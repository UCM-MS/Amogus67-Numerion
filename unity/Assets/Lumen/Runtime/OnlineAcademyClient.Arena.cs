using System;
using UnityEngine;

namespace Lumen.Runtime
{
    [Serializable] public sealed class OnlineArenaMatch
    {
        public string id, status, hostId, roundPhase;
        public int layoutVersion, revision, map, mode, round, teamScoreA, teamScoreB, winnerTeam, lastRoundWinner, arsenalVersion;
        public long startAt, deadline, roundStartsAt, roundEndsAt;
        public OnlineArenaPlayer[] players = Array.Empty<OnlineArenaPlayer>();
    }

    [Serializable] public sealed class OnlineArenaPlayer
    {
        public string id, name;
        public int slot, score, shield, charge, shots, hits, shot, reload, respawn, team, weapon;
        public bool abandoned, ready, eliminated;
        public float x, y, z, yaw, pitch, impactX, impactY, impactZ;
        public long poseAt, shotAt, hitAt, taggedAt, outUntil, safeUntil, reloadUntil;
    }

    public sealed partial class OnlineAcademyClient
    {
        private const int ArenaLayoutVersion = 2;
        private const int ArenaArsenalVersion = 2;

        [Serializable] private sealed class OnlineArenaPose
        {
            public string arenaId;
            public int layoutVersion, shot, reload;
            public float x, y, z, yaw, pitch, shotYaw, shotPitch;
            [NonSerialized] public int presentationEpoch;
        }

        private OnlineArenaPose arenaPose;
        public OnlineArenaMatch Arena => Room?.arena?.layoutVersion == ArenaLayoutVersion ? Room.arena : null;
        public int ArenaWeaponCount => Arena?.arsenalVersion >= ArenaArsenalVersion ? PulseEmitter.Count : 3;
        public OnlineArenaPlayer LocalArenaPlayer => ArenaMember(IdentityId);

        public OnlineArenaPlayer ArenaMember(string id)
        {
            if (Arena?.players == null || string.IsNullOrEmpty(id)) return null;
            foreach (var player in Arena.players)
                if (player != null && player.id == id && !player.abandoned) return player;
            return null;
        }

        public void CreateArena(int map, int mode, int weapon) => RoomCommand("arena/create",
            new RequestBody { layoutVersion = ArenaLayoutVersion, arsenalVersion = ArenaArsenalVersion, map = map, mode = mode, weapon = weapon });
        public void JoinArena(int weapon) => ArenaCommand("arena/join", weapon: Mathf.Clamp(weapon, 0, ArenaWeaponCount - 1));
        public void SetArenaLoadout(int weapon) => ArenaCommand("arena/loadout", weapon: Mathf.Clamp(weapon, 0, ArenaWeaponCount - 1));
        public void SetArenaReady(bool ready) => ArenaCommand("arena/ready", ready);
        public void StartArena() => ArenaCommand("arena/start");
        public void LeaveArena() => ArenaCommand("arena/leave");

        private void ArenaCommand(string path, bool ready = false, int weapon = 0)
        {
            if (Arena == null) return;
            RoomCommand(path, new RequestBody { arenaId = Arena.id, layoutVersion = ArenaLayoutVersion,
                arsenalVersion = ArenaArsenalVersion, ready = ready, weapon = weapon });
        }

        public void SetArenaPose(Vector3 position, float yaw, float pitch)
        {
            var self = LocalArenaPlayer;
            if (Arena?.status != "running" || self == null) return;
            if (arenaPose == null || arenaPose.arenaId != Arena.id)
                arenaPose = new OnlineArenaPose { arenaId = Arena.id, layoutVersion = ArenaLayoutVersion, shot = self.shot, reload = self.reload };
            arenaPose.x = position.x;
            arenaPose.y = position.y;
            arenaPose.z = position.z;
            arenaPose.yaw = yaw;
            arenaPose.pitch = pitch;
            arenaPose.presentationEpoch = self.respawn;
        }

        public bool RequestArenaShot(float heading, float elevation)
        {
            var self = LocalArenaPlayer;
            if (arenaPose == null || self == null || arenaPose.shot > self.shot || self.charge <= 0 ||
                self.eliminated || self.outUntil > RaceNowMs || self.reloadUntil > RaceNowMs) return false;
            arenaPose.shot = self.shot + 1;
            arenaPose.shotYaw = heading;
            arenaPose.shotPitch = elevation;
            PrioritizeRoomPulse();
            return true;
        }

        public bool RequestArenaReload()
        {
            var self = LocalArenaPlayer;
            if (arenaPose == null || self == null || arenaPose.reload > self.reload ||
                self.charge >= PulseEmitter.Get(self.weapon).Capacity || self.eliminated ||
                self.outUntil > RaceNowMs || self.reloadUntil > RaceNowMs) return false;
            arenaPose.reload = self.reload + 1;
            PrioritizeRoomPulse();
            return true;
        }

        public void ClearArenaPose() => arenaPose = null;
    }
}
