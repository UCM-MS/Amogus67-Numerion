using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        private string shownPulseLobby = "";
        private float pulseLobbyRefreshAt;
        private Text pulseLobbyStatus;

        public void ShowPulseArenaOnline()
        {
            if (game.PulseArenaActive) { ShowPulseArenaPause(); return; }
            onlineCommandControls.Clear();
            Open("Aréna s priateľmi", "");
            FeaturePanel = "PULSE-ONLINE";
            var match = game.SharedConnected ? game.Online.Arena : null;
            shownPulseLobby = PulseLobbySignature(match);
            pulseLobbyStatus = CompactLabel(body, "", 15, Muted);
            RefreshPulseLobbyStatus();

            if (!game.SharedConnected)
            {
                CompactLabel(body, "Vytvor spoločnú miestnosť alebo zadaj kód od kamaráta. Potom sa obaja pripojte do arény.", 16, Ink);
                CompactButton(body, "Miestnosti a kód", ShowMultiplayer, Lime, 18);
            }
            else
            {
                var room = CompactCard(body, Mint);
                CompactLabel(room, "MIESTNOSŤ  " + game.Online.Room.code, 15, Brass);
                if (match == null || match.status == "cancelled")
                {
                    CompactLabel(room, PulseMapName(game.PulseArenaMapIndex) + " · " + PulseModeName(game.PulseArenaMode), 18, Ink);
                    TrackOnlineCommand(CompactButton(body, "Vytvoriť zápas", game.CreateOnlinePulseArena, Lime, 18),
                        () => game.CanPlayOnlinePulseArena);
                    CompactButton(body, "Nastavenia zápasu", () => ShowPulseArenaSetup(true), Lavender, 16);
                }
                else
                {
                    CompactLabel(room, PulseMapName(match.map) + " · " + PulseModeName(match.mode), 18, Ink);
                    BuildPulseLobby(match);
                }
            }
            CompactButton(body, "Späť k výberu arény", ShowPulseArena, Lavender, 16);
            ApplyViewportLayout(true);
        }

        internal void RefreshPulseArenaOnline()
        {
            if (FeaturePanel != "PULSE-ONLINE" || !ModalOpen || Time.unscaledTime < pulseLobbyRefreshAt) return;
            pulseLobbyRefreshAt = Time.unscaledTime + .16f;
            var match = game.SharedConnected ? game.Online.Arena : null;
            if (shownPulseLobby != PulseLobbySignature(match)) { ShowPulseArenaOnline(); return; }
            RefreshOnlineCommands();
            RefreshPulseLobbyStatus();
        }

        private void RefreshPulseLobbyStatus()
        {
            if (!pulseLobbyStatus) return;
            var online = game.Online;
            string message = online != null && online.Busy ? "Pracujem na pripojení…" : online?.LastError;
            Put(pulseLobbyStatus, message ?? "");
            pulseLobbyStatus.gameObject.SetActive(!string.IsNullOrEmpty(message));
        }

        private string PulseLobbySignature(OnlineArenaMatch match) =>
            (game.SharedConnected ? game.Online.Room.code : "") + "|" + match?.id + "|" + match?.status + "|" + match?.hostId
            + "|" + match?.map + "|" + match?.mode + "|" + match?.round + "|" + match?.roundPhase + "|" + match?.teamScoreA + "|" + match?.teamScoreB
            + "|" + game.CanPlayOnlinePulseArena + "|" + string.Join("|", PulseArenaRoster(match)
                .Select(p => $"{p.id}:{p.name}:{p.ready}:{p.score}:{p.abandoned}:{p.team}:{p.weapon}:{p.eliminated}"));

        private void BuildPulseLobby(OnlineArenaMatch match)
        {
            var players = PulseArenaRoster(match);
            string identity = game.Online.IdentityId;
            var self = players.FirstOrDefault(p => p.id == identity && !p.abandoned);
            var roster = CompactCard(body, Cream);
            if (match.status == "finished")
            {
                CompactLabel(roster, "Výsledky posledného zápasu", 20, Ink);
                BuildPulseMatchStandings(roster, match, identity);
                TrackOnlineCommand(CompactButton(body, "Nový zápas", game.CreateOnlinePulseArena, Lime, 18),
                    () => game.CanPlayOnlinePulseArena);
                CompactButton(body, "Nastavenia zápasu", () => ShowPulseArenaSetup(true), Lavender, 16);
                return;
            }

            var active = players.Where(p => !p.abandoned).ToArray();
            bool lobby = match.status == "lobby";
            bool teamMode = match.mode == 1;
            int ready = active.Count(p => p.ready);
            CompactLabel(roster, lobby ? $"{ready}/{(teamMode ? 4 : active.Length)} pripravených" : "Zápas prebieha", 21, Ink);
            if (!lobby)
            {
                BuildPulseMatchStandings(roster, match, identity);
                if (self != null)
                    TrackOnlineCommand(CompactButton(body, "Odísť zo zápasu", game.LeaveOnlinePulseArena, Lavender, 16));
                return;
            }

            foreach (var player in active)
            {
                string role = player.id == identity ? " · ty" : "";
                if (player.id == match.hostId) role += " · organizátor";
                CompactLabel(roster, (player.name ?? "Hráč") + role + (player.ready ? " · pripravený" : " · čaká"),
                    16, player.ready ? Chalk : Muted);
                if (teamMode) CompactLabel(roster, PulseTeamName(player.team) + " · " + PulseWeaponName(player.weapon), 15,
                    player.team == 0 ? PulseShieldColor : Brass);
            }

            if (self == null)
            {
                CompactLabel(body, "Tvoj vysielač · " + PulseWeaponName(Mathf.Min(game.PulseArenaWeaponIndex, game.Online.ArenaWeaponCount - 1)), 16, Muted);
                TrackOnlineCommand(CompactButton(body, "Pridať sa do zápasu", game.JoinOnlinePulseArena, Lime, 18),
                    () => game.CanPlayOnlinePulseArena);
                return;
            }

            var loadout = CompactCard(body, Mint);
            int selected = PulseChoiceIndex(self.weapon, PulseWeapons.Length);
            CompactLabel(loadout, "Tvoj vysielač · " + PulseWeaponName(selected), 18, Ink);
            CompactLabel(loadout, DescribePulseWeapon(selected), 15, Muted);
            TrackOnlineCommand(CompactButton(loadout, "Zmeniť vysielač", () => game.SelectPulseArenaWeapon((selected + 1) % game.Online.ArenaWeaponCount),
                Lavender, 16), () => game.CanPlayOnlinePulseArena);
            if (self.ready) CompactLabel(loadout, "Zmenou vysielača zrušíš pripravenosť.", 15, Muted);

            TrackOnlineCommand(CompactButton(body, self.ready ? "Zrušiť pripravenosť" : "Som pripravený",
                () => game.SetOnlinePulseArenaReady(!self.ready), self.ready ? Lavender : Lime, 18),
                () => game.CanPlayOnlinePulseArena);
            if (match.hostId == identity)
            {
                bool canStart = (teamMode ? active.Length == 4 : active.Length >= 2) && ready == active.Length;
                TrackOnlineCommand(CompactButton(body, "Spustiť zápas", game.StartOnlinePulseArena, canStart ? Lime : Lavender, 18),
                    () => game.CanPlayOnlinePulseArena && canStart);
                if (!canStart)
                    CompactLabel(body, teamMode ? "Na 2 na 2 treba štyroch pripravených hráčov."
                        : "Na štart treba aspoň dvoch hráčov a všetci musia byť pripravení.", 15, Muted);
            }
            else if (self.ready) CompactLabel(body, "Počkaj na štart od organizátora.", 15, Muted);
            TrackOnlineCommand(CompactButton(body, "Odísť z čakárne", game.LeaveOnlinePulseArena, Lavender, 16));
        }

        public void ShowOnlinePulseArenaResults(OnlineArenaMatch match)
        {
            var players = PulseArenaRoster(match);
            string identity = game.Online?.IdentityId;
            var self = players.FirstOrDefault(p => p.id == identity && !p.abandoned);
            Open(PulseOnlineResultHeading(match, self, players), "PULZNÁ ARÉNA");
            FeaturePanel = "PULSE-ONLINE-RESULTS";
            var result = CompactCard(body, Mint);
            CompactLabel(result, "Konečné poradie", 20, Ink);
            BuildPulseMatchStandings(result, match, identity);
            if (self != null) CompactLabel(result, $"Tvoje zásahy {self.hits}/{self.shots}", 15, Brass);
            CompactButton(body, "Späť do čakárne", ShowPulseArenaOnline, Lime, 18);
            CompactButton(body, "Späť do akadémie", CloseModal, Lavender, 16);
            ApplyViewportLayout(true);
        }

        private static string PulseOnlineResultHeading(OnlineArenaMatch match, OnlineArenaPlayer self, OnlineArenaPlayer[] players)
        {
            if (match?.status == "cancelled") return "Zápas skončil";
            if (self == null) return "Výsledky zápasu";
            if (match.mode == 1)
            {
                if (match.winnerTeam < 0) return "Remíza";
                return self.team == match.winnerTeam ? "Víťazstvo tímu" : "Koniec zápasu";
            }
            int rival = players.Where(p => p.id != self.id && !p.abandoned).Select(p => p.score).DefaultIfEmpty(-1).Max();
            return self.score > rival ? "Víťazstvo" : self.score == rival ? "Remíza" : "Koniec zápasu";
        }

        private static OnlineArenaPlayer[] PulseArenaRoster(OnlineArenaMatch match) =>
            (match?.players ?? Array.Empty<OnlineArenaPlayer>()).Where(p => p != null).ToArray();

        private void BuildPulseMatchStandings(RectTransform parent, OnlineArenaMatch match, string identity)
        {
            var players = PulseArenaRoster(match);
            if (match?.mode != 1)
            {
                BuildPulseStandings(parent, players, identity);
                return;
            }

            if (match.status == "running")
                CompactLabel(parent, $"Kolo {match.round}", 16, Muted);
            for (int team = 0; team < 2; team++)
            {
                int side = team;
                int wins = team == 0 ? match.teamScoreA : match.teamScoreB;
                Color accent = team == 0 ? PulseShieldColor : Brass;
                CompactLabel(parent, $"{PulseTeamName(team)} · vyhrané kolá {wins}", 18, accent);
                foreach (var player in players.Where(p => p.team == side).OrderBy(p => p.abandoned).ThenByDescending(p => p.score))
                {
                    string who = (player.name ?? "Hráč") + (player.id == identity ? " · ty" : "");
                    string state = player.abandoned ? " · odišiel" : match.status == "running" && player.eliminated ? " · mimo kola" : "";
                    CompactLabel(parent, $"{who} · {player.score} b.{state}", 16, player.id == identity ? accent : Chalk);
                }
            }
        }

        private void BuildPulseStandings(RectTransform parent, OnlineArenaPlayer[] players, string identity)
        {
            int previous = int.MinValue, rank = 0, position = 0;
            foreach (var player in players.OrderBy(p => p.abandoned).ThenByDescending(p => p.score))
            {
                position++;
                if (player.score != previous) rank = position;
                previous = player.score;
                string who = (player.name ?? "Hráč") + (player.id == identity ? " · ty" : "");
                CompactLabel(parent, player.abandoned ? who + " · odišiel" : $"{rank}. {who} · {player.score} b.",
                    16, player.id == identity ? Brass : Chalk);
            }
        }
    }
}
