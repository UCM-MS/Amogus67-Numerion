using System.Collections.Generic;
using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class LumenGame
    {
        private enum RaceItem { None, Turbo, Grip, Shield, Trap, Pulse, Magnet, Spring, DoubleShield }
        private const float ShieldSeconds = 6f;
        private const float BoxRespawnSeconds = 3.5f;
        private const float TrapSlowSeconds = 1.65f;
        private const float TrapArmSeconds = .4f;
        private const float TrapLifeSeconds = 12f;
        private const float TrapRadius = 1.15f;
        private const float TrapDropDistance = 1.35f;
        private const int MaxRaceTraps = 16;
        private const int LocalRider = -1;

        private sealed class RaceTrap
        {
            public Vector3 Position;
            public int Owner;
            public float ArmedAt, ExpiresAt;
            public RaceTrapMarker Marker;
        }

        private readonly List<RaceTrap> localRaceTraps = new List<RaceTrap>(MaxRaceTraps);
        private readonly Dictionary<int, RaceTrapMarker> onlineRaceTraps = new Dictionary<int, RaceTrapMarker>();
        private readonly List<int> hiddenRaceTraps = new List<int>(MaxRaceTraps);
        private readonly float[] raceBoxReady = new float[6];
        private readonly long[] onlineRaceBoxReady = new long[6];
        private RacePassengers racePassengers;
        private Transform raceShieldVisual;
        private RaceItem raceItem;
        private int lastOnlineItemUse, lastOnlineTrapHits, lastOnlineTrapBlocks;
        private int lastOnlinePulseHits, lastOnlinePulseBlocks, lastOnlineBumps;
        private int raceShieldCharges;
        private bool RaceReducedMotion => Save?.Options?.ReduceMotion ?? false;
        private float raceTraction, petItemPulse, raceShield, raceSlow, raceItemClock, raceBump;
        private Vector3 raceBumpDirection;
        public bool HasRaceItem => RaceActive && raceItem != RaceItem.None;
        public string RaceItemName => raceItem switch
        {
            RaceItem.Turbo => "Turbo",
            RaceItem.Grip => "Priľnavosť",
            RaceItem.Shield => "Štít",
            RaceItem.Trap => "Pasca",
            RaceItem.Pulse => "Pulz",
            RaceItem.Magnet => "Magnet",
            RaceItem.Spring => "Pružina",
            RaceItem.DoubleShield => "Dvojitý štít",
            _ => ""
        };
        public bool RaceHasCompanion => Save?.Companions?.Equipped != null;

        private bool ModernRaceItems => !RaceOnlineActive || Online.Race?.itemRulesVersion == 1;
        private int MaxOnlineRaceItem => (int)(ModernRaceItems ? RaceItem.DoubleShield :
            SelectedTrack.LayoutVersion == RaceTracks.CanyonLayoutVersion ? RaceItem.Magnet : RaceItem.Pulse);
        private static RaceItem RollRaceItem() => (RaceItem)Random.Range((int)RaceItem.Turbo, (int)RaceItem.DoubleShield + 1);

        private void PrepareRaceItems()
        {
            raceItem = RaceItem.None;
            lastOnlineItemUse = lastOnlineTrapHits = lastOnlineTrapBlocks = 0;
            lastOnlinePulseHits = lastOnlinePulseBlocks = lastOnlineBumps = 0;
            raceTraction = petItemPulse = raceShield = raceSlow = raceItemClock = raceBump = 0;
            raceShieldCharges = 0;
            System.Array.Clear(raceBoxReady, 0, raceBoxReady.Length);
            System.Array.Clear(onlineRaceBoxReady, 0, onlineRaceBoxReady.Length);
            raceBumpDirection = Vector3.zero;
            var look = Appearance();
            racePassengers = RacePassengers.Create(raceKart, look, look.Pet);
            raceShieldVisual = GetRaceShieldVisual(raceKart);
            ResetRaceShieldVisual(raceShieldVisual);
            RefreshRaceCrates();
        }

        private void RefreshRaceCrates()
        {
            if (ModernRaceItems)
            {
                long now = RaceOnlineActive ? Online.RaceNowMs : 0;
                for (int i = 0; i < SelectedTrack.ItemBoxCount; i++)
                    raceStage.SetItemVisible(i, RaceOnlineActive ? onlineRaceBoxReady[i] <= now : raceBoxReady[i] <= raceItemClock, RaceReducedMotion);
                return;
            }
            for (int i = 0; i < SelectedTrack.ItemBoxCount; i++)
                raceStage.SetItemVisible(i, nextRaceGate > 0 && nextRaceGate <= i / RaceTrack.ItemLanesPerRow + 1, RaceReducedMotion);
        }

        private void TryCollectRaceItem(Vector3 before, Vector3 after)
        {
            if (RaceOnlineActive || HasRaceItem || nextRaceGate < 1 || nextRaceGate > SelectedTrack.Items.Length) return;
            raceItem = TryTakeRaceBox(nextRaceGate - 1, before, after);
            if (raceItem != RaceItem.None) PresentRacePickup();
        }

        private static int CrossedRaceBox(RaceTrack track, int row, Vector3 before, Vector3 after)
        {
            var mark = track.Items[row];
            float enter = Vector3.Dot(before - mark.Position, mark.Forward);
            float leave = Vector3.Dot(after - mark.Position, mark.Forward);
            if (enter >= 0 || leave < 0) return -1;
            var crossing = Vector3.LerpUnclamped(before, after, -enter / (leave - enter));
            if (Mathf.Abs(crossing.y - mark.Position.y) >= 1.5f) return -1;
            float lateral = Vector3.Dot(crossing - mark.Position, mark.Right);
            int lane = Mathf.RoundToInt(lateral / RaceTrack.ItemLaneSpacing) + 1;
            if (lane < 0 || lane >= RaceTrack.ItemLanesPerRow
                || Mathf.Abs(lateral - (lane - 1) * RaceTrack.ItemLaneSpacing) > RaceTrack.ItemPickupHalfWidth) return -1;
            return row * RaceTrack.ItemLanesPerRow + lane;
        }

        private RaceItem TryTakeRaceBox(int row, Vector3 before, Vector3 after)
        {
            int box = CrossedRaceBox(SelectedTrack, row, before, after);
            if (box < 0 || raceBoxReady[box] > raceItemClock) return RaceItem.None;
            raceBoxReady[box] = raceItemClock + BoxRespawnSeconds;
            raceStage.CollectItem(box, RaceReducedMotion);
            return RollRaceItem();
        }

        public void UseRaceItem()
        {
            if (!HasRaceItem || raceCountdown > 0 || ModalOpen || RaceRescueInProgress) return;
            if (RaceOnlineActive) { Online.RequestRaceItem(); return; }
            var item = raceItem;
            raceItem = RaceItem.None;
            ActivateRaceItem(item);
        }

        private void ActivateRaceItem(RaceItem item)
        {
            if (item == RaceItem.None) return;
            petItemPulse = .8f;
            switch (item)
            {
                case RaceItem.Turbo:
                    raceBoost = Mathf.Max(raceBoost, SelectedKart.BoostDuration);
                    if (raceSlow <= 0)
                        raceSpeed = Mathf.Max(raceSpeed, Mathf.Lerp(SelectedKart.TopSpeed, SelectedKart.BoostSpeed, .22f));
                    break;
                case RaceItem.Grip:
                    raceTraction = 2.4f;
                    raceOffRoad = 0;
                    break;
                case RaceItem.Shield:
                case RaceItem.DoubleShield:
                    if (!RaceOnlineActive)
                    {
                        raceShield = ShieldSeconds;
                        raceShieldCharges = item == RaceItem.DoubleShield ? 2 : 1;
                    }
                    break;
                case RaceItem.Trap:
                    if (!RaceOnlineActive) DropRaceTrap(LocalRider, offline.transform.position, offline.transform.forward);
                    break;
                case RaceItem.Pulse:
                    if (RaceOnlineActive) ShowRacePulse(raceStage.Root.transform, offline.transform.position, offline.transform.forward, reducedMotion: Save.Options.ReduceMotion);
                    else FireRacePulse(LocalRider, offline.transform.position, offline.transform.forward);
                    break;
                case RaceItem.Magnet:
                    if (RaceOnlineActive) ShowRaceMagnet(raceStage.Root.transform, offline.transform.position, offline.transform.forward, reducedMotion: Save.Options.ReduceMotion);
                    else raceItem = FireRaceMagnet(LocalRider, offline.transform.position, offline.transform.forward, true);
                    Notify(raceItem == RaceItem.None ? "Magnet · nikto s predmetom v dosahu" : "Magnet získal: " + RaceItemName);
                    break;
                case RaceItem.Spring:
                    raceSlow = 0;
                    break;
            }
            PresentRaceUtility(raceKart, item, Save.Options.ReduceMotion);
            PlayRaceCue(ItemCue(item));
        }

        private static KartRaceCue ItemCue(RaceItem item) => item switch
        {
            RaceItem.Turbo => KartRaceCue.Turbo,
            RaceItem.Grip => KartRaceCue.Grip,
            RaceItem.Shield => KartRaceCue.Shield,
            RaceItem.DoubleShield => KartRaceCue.DoubleShield,
            RaceItem.Spring => KartRaceCue.Spring,
            RaceItem.Trap => KartRaceCue.TrapDrop,
            RaceItem.Pulse => KartRaceCue.Pulse,
            RaceItem.Magnet => KartRaceCue.Magnet,
            _ => KartRaceCue.ItemUse
        };

        private void StepRaceItems(float dt)
        {
            raceTraction = Mathf.Max(0, raceTraction - dt);
            if (RaceOnlineActive) return;
            raceItemClock += dt;
            raceShield = Mathf.Max(0, raceShield - dt);
            if (raceShield <= 0) raceShieldCharges = 0;
            raceSlow = Mathf.Max(0, raceSlow - dt);
            for (int i = 0; i < raceBoxReady.Length; i++)
            {
                if (raceBoxReady[i] <= 0 || raceBoxReady[i] > raceItemClock) continue;
                raceBoxReady[i] = 0;
                raceStage.SetItemVisible(i, true);
            }
            for (int i = localRaceTraps.Count - 1; i >= 0; i--)
            {
                var trap = localRaceTraps[i];
                if (trap.ExpiresAt <= raceItemClock) RemoveRaceTrap(i);
                else trap.Marker.SetArmed(trap.ArmedAt <= raceItemClock);
            }
        }

        private void DropRaceTrap(int owner, Vector3 position, Vector3 forward)
        {
            Vector3 island = SelectedTrack.Island;
            Vector3 drop = position - Vector3.ProjectOnPlane(forward, Vector3.up).normalized * TrapDropDistance;
            drop.y = island.y;
            float inset = SelectedTrack.IslandRadius - .55f;
            drop = island + Vector3.ClampMagnitude(drop - island, inset);
            drop.y += .12f;
            if (localRaceTraps.Count >= MaxRaceTraps) RemoveRaceTrap(0);
            localRaceTraps.Add(new RaceTrap
            {
                Owner = owner, Position = drop, ArmedAt = raceItemClock + TrapArmSeconds,
                ExpiresAt = raceItemClock + TrapLifeSeconds, Marker = CreateRaceTrapMarker(raceStage.Root.transform, drop, RaceReducedMotion)
            });
        }

        private void RemoveRaceTrap(int index)
        {
            DestroyRaceTrapMarker(localRaceTraps[index].Marker);
            localRaceTraps.RemoveAt(index);
        }

        private bool ResolveRaceTrap(int rider, Vector3 from, Vector3 to, ref float shield)
        {
            bool blocked = false, hit = false;
            for (int i = localRaceTraps.Count - 1; i >= 0; i--)
            {
                var trap = localRaceTraps[i];
                if (trap.Owner == rider || trap.ArmedAt > raceItemClock || !CrossesRaceTrap(from, to, trap.Position)) continue;
                RemoveRaceTrap(i);
                if (shield > 0)
                {
                    if (rider == LocalRider) ConsumeRaceShield(ref shield, ref raceShieldCharges);
                    else ConsumeRaceShield(ref shield, ref raceBots[rider].ShieldCharges);
                    blocked = true;
                }
                else hit = true;
            }
            if (rider == LocalRider)
            {
                if (blocked) OnRaceTrapBlocked();
                if (hit) OnRaceTrapHit();
            }
            else
            {
                var bot = raceBots[rider];
                if (blocked) PresentOpponentBlock(bot.Kart, bot.ShieldVisual);
                if (hit) PresentOpponentHit(bot.Kart, false);
            }
            return hit;
        }

        private static bool CrossesRaceTrap(Vector3 from, Vector3 to, Vector3 trap)
        {
            Vector2 start = new Vector2(from.x - trap.x, from.z - trap.z);
            Vector2 delta = new Vector2(to.x - from.x, to.z - from.z);
            float fraction = delta.sqrMagnitude > .0001f ? Mathf.Clamp01(-Vector2.Dot(start, delta) / delta.sqrMagnitude) : 0;
            return (start + delta * fraction).sqrMagnitude <= TrapRadius * TrapRadius
                && Mathf.Abs(Mathf.Lerp(from.y, to.y, fraction) - trap.y) < .9f;
        }

        private static void ConsumeRaceShield(ref float shield, ref int charges)
        {
            charges = Mathf.Max(0, charges - 1);
            if (charges == 0) shield = 0;
        }

        private void OnRaceTrapHit(bool pulse = false)
        {
            raceSpeed *= .57f;
            raceBoost = 0;
            ShowRaceItemImpact(raceKart, pulse, RaceReducedMotion);
            PlayRaceCue(pulse ? KartRaceCue.PulseHit : KartRaceCue.TrapHit);
        }

        private void OnRaceTrapBlocked()
        {
            ShowRaceShieldBlock(raceShieldVisual, RaceReducedMotion);
            PlayRaceCue(KartRaceCue.ShieldBlock);
        }

        private void PresentRacePickup()
        {
            RaceKartItemAccent.Show(raceKart, RaceKartItemAccent.Kind.Pickup, Save.Options.ReduceMotion);
            PlayRaceCue(KartRaceCue.ItemPickup);
        }

        private void PresentRaceTheft()
        {
            RaceKartItemAccent.Show(raceKart, RaceKartItemAccent.Kind.Theft, Save.Options.ReduceMotion);
            PlayRaceCue(KartRaceCue.MagnetStolen);
            Notify("Súper ti magnetom vzal predmet");
        }

        private void PresentOpponentBlock(Transform kart, Transform shield)
        {
            ShowRaceShieldBlock(shield, RaceReducedMotion);
            PlayNearbyRaceCue(KartRaceCue.ShieldBlock, kart.position);
        }

        private void PresentOpponentHit(Transform kart, bool pulse)
        {
            ShowRaceItemImpact(kart, pulse, RaceReducedMotion);
            PlayNearbyRaceCue(pulse ? KartRaceCue.PulseHit : KartRaceCue.TrapHit, kart.position);
        }

        private static void PresentRaceUtility(Transform kart, RaceItem item, bool reduced)
        {
            if (item == RaceItem.Grip) RaceKartItemAccent.Show(kart, RaceKartItemAccent.Kind.Grip, reduced);
            if (item == RaceItem.Turbo) RaceKartItemAccent.Show(kart, RaceKartItemAccent.Kind.Turbo, reduced);
            if (item == RaceItem.Spring) RaceKartItemAccent.Show(kart, RaceKartItemAccent.Kind.Spring, reduced);
        }

        private void PlayNearbyRaceCue(KartRaceCue cue, Vector3 position)
        {
            if (offline && !ModalOpen && Application.isFocused)
                raceAudio?.PlayNearby(cue, Save.Options.EffectsVolume, (offline.transform.position - position).sqrMagnitude);
        }

        private void PrimeRaceItemHistory(OnlineRacePlayer player)
        {
            raceItem = (RaceItem)Mathf.Clamp(player.item, (int)RaceItem.None, MaxOnlineRaceItem);
            lastOnlineItemUse = player.itemUsed;
            lastOnlineTrapBlocks = player.trapBlocks;
            lastOnlineTrapHits = player.trapHits;
            lastOnlinePulseHits = player.pulseHits;
            lastOnlinePulseBlocks = player.pulseBlocks;
            lastOnlineBumps = player.kartBumps;
        }

        private void SyncOnlineRaceItems(OnlineRace race, OnlineRacePlayer player)
        {
            long now = Online.RaceNowMs;
            raceShield = Mathf.Max(0, (player.shieldUntil - now) / 1000f);
            raceShieldCharges = raceShield <= 0 ? 0 : race.itemRulesVersion == 1 ? player.shieldCharges : 1;
            raceSlow = Mathf.Max(0, (player.slowUntil - now) / 1000f);
            raceBump = Mathf.Max(0, (player.bumpUntil - now) / 1000f);
            var item = (RaceItem)Mathf.Clamp(player.item, (int)RaceItem.None, MaxOnlineRaceItem);
            bool used = player.itemUsed > lastOnlineItemUse;
            if ((ModernRaceItems || SelectedTrack.LayoutVersion == RaceTracks.CanyonLayoutVersion)
                && item == RaceItem.None && raceItem != RaceItem.None && !used)
                PresentRaceTheft();
            if (item != RaceItem.None && item != raceItem && !used) PresentRacePickup();
            raceItem = item;
            if (used)
            {
                lastOnlineItemUse = player.itemUsed;
                ActivateRaceItem((RaceItem)player.lastItem);
            }
            if (player.trapBlocks > lastOnlineTrapBlocks || player.pulseBlocks > lastOnlinePulseBlocks)
            {
                OnRaceTrapBlocked();
                Notify("Štít zachytil zásah");
            }
            if (raceSlow > 0 && (player.trapHits > lastOnlineTrapHits || player.pulseHits > lastOnlinePulseHits))
            {
                bool pulse = player.pulseHits > lastOnlinePulseHits;
                OnRaceTrapHit(pulse);
                Notify(pulse ? "Zasiahol ťa Pulz" : "Pasca ťa spomalila");
            }
            if (raceBump > 0 && player.kartBumps > lastOnlineBumps)
            {
                raceSpeed *= .87f;
                var normal = new Vector3(player.bumpX, 0, player.bumpZ);
                raceBumpDirection = float.IsFinite(normal.sqrMagnitude) ? Vector3.ClampMagnitude(normal, 1f) : Vector3.zero;
                PlayRaceCue(KartRaceCue.Bump);
            }
            lastOnlineTrapBlocks = player.trapBlocks;
            lastOnlineTrapHits = player.trapHits;
            lastOnlinePulseBlocks = player.pulseBlocks;
            lastOnlinePulseHits = player.pulseHits;
            lastOnlineBumps = player.kartBumps;
            SyncOnlineRaceTraps(race.traps, now);
            SyncOnlineRaceBoxes(race, now, true);
        }

        private void SyncOnlineRaceBoxes(OnlineRace race, long now, bool animate)
        {
            if (race?.itemRulesVersion != 1 || race.boxReadyAt == null || race.boxReadyAt.Length != onlineRaceBoxReady.Length) return;
            for (int i = 0; i < onlineRaceBoxReady.Length; i++)
            {
                long deadline = race.boxReadyAt[i];
                if (deadline > now && animate && deadline > onlineRaceBoxReady[i])
                    raceStage.CollectItem(i, RaceReducedMotion);
                onlineRaceBoxReady[i] = deadline;
                raceStage.SetItemVisible(i, deadline <= now, RaceReducedMotion);
            }
        }

        private void SyncOnlineRaceTraps(OnlineRaceTrap[] traps, long now)
        {
            hiddenRaceTraps.Clear();
            foreach (var marker in onlineRaceTraps.Values) marker.Seen = false;
            if (traps != null)
            {
                foreach (var trap in traps)
                {
                    if (trap == null || trap.id <= 0 || trap.expiresAt <= now) continue;
                    var position = new Vector3(trap.x, trap.y, trap.z);
                    float distance = (position - SelectedTrack.Island).sqrMagnitude;
                    if (!float.IsFinite(distance) || distance > SelectedTrack.IslandRadius * SelectedTrack.IslandRadius) continue;
                    if (!onlineRaceTraps.TryGetValue(trap.id, out var marker))
                    {
                        if (onlineRaceTraps.Count >= MaxRaceTraps * 2) continue;
                        marker = CreateRaceTrapMarker(raceStage.Root.transform, position, RaceReducedMotion);
                        onlineRaceTraps.Add(trap.id, marker);
                    }
                    marker.Seen = true;
                    marker.SetArmed(trap.armedAt <= now);
                }
            }
            foreach (var entry in onlineRaceTraps)
                if (!entry.Value.Seen) hiddenRaceTraps.Add(entry.Key);
            foreach (int id in hiddenRaceTraps)
            {
                DestroyRaceTrapMarker(onlineRaceTraps[id]);
                onlineRaceTraps.Remove(id);
            }
        }

        private void ClearRaceItems()
        {
            for (int i = localRaceTraps.Count - 1; i >= 0; i--) RemoveRaceTrap(i);
            foreach (var marker in onlineRaceTraps.Values) DestroyRaceTrapMarker(marker);
            onlineRaceTraps.Clear();
            ResetRaceShieldVisual(raceShieldVisual);
            racePassengers?.SetItemActive(0);
        }

        private void UpdateRacePassengers(float dt)
        {
            SetRaceShieldVisible(raceShieldVisual, raceShield > 0, RaceReducedMotion, raceShieldCharges);
            if (ModalOpen) return;
            petItemPulse = Mathf.Max(0, petItemPulse - Mathf.Min(.1f, dt));
            racePassengers?.SetItemActive(petItemPulse / .8f);
            racePassengers?.Tick(dt, raceSteering, Save.Options.ReduceMotion);
        }
    }
}
