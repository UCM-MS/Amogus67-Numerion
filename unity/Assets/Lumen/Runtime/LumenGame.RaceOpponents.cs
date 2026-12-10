using Lumen.Core;
using Lumen.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lumen.Runtime
{
    public sealed partial class LumenGame
    {
        public readonly struct RaceNpcEntry
        {
            internal readonly CampusResidents.Resident Resident;
            internal readonly int PetVisual;
            internal readonly float Pace, Lane;
            public readonly int KartIndex;
            public string Name => Resident.Name;
            public string PetName { get; }

            internal RaceNpcEntry(string id, int kartIndex, float pace, float lane)
            {
                Resident = CampusResidents.Find(id);
                int visual = ResidentCompanion.StyleFor(id);
                PetVisual = visual;
                PetName = System.Array.Find(CompanionRules.Species, species => species.Visual == visual)?.Name ?? "";
                KartIndex = kartIndex;
                Pace = pace;
                Lane = lane;
            }
        }

        private sealed class RaceBot
        {
            public Transform Kart;
            public RacePassengers Passengers;
            public Transform Turbo, ShieldVisual;
            public float Distance, PreviousDistance, Speed, Finish, Boost, Grip, Shield, Slow, HeldFor, ItemPulse;
            public float Lane, PreviousLane, Height, PreviousHeight;
            public int ShieldCharges, RecentObstacle;
            public RaceItem HeldItem;
            public RaceJumpMotion Jump;
        }

        private static readonly RaceNpcEntry[] raceNpcRoster =
        {
            new RaceNpcEntry("npc-nela", 1, 8.5f, -1.45f),
            new RaceNpcEntry("npc-klara", 2, 9.33f, .18f),
            new RaceNpcEntry("npc-viktor", 3, 10.16f, -1.12f)
        };

        public static int RaceNpcCount => raceNpcRoster.Length;
        public static RaceNpcEntry GetRaceNpc(int index) => raceNpcRoster[index];
        public float RaceNpcFinishTime(int index) => raceBots[index]?.Finish ?? 0;

        private readonly RaceBot[] raceBots = new RaceBot[RaceNpcCount];
        private bool raceAgainstBots;
        private int raceRank = 1;
        private float nextRaceRankCheck;

        private void StartRaceBots(bool enabled)
        {
            raceAgainstBots = enabled;
            raceRank = 1;
            nextRaceRankCheck = 0;
            if (!enabled) return;
            for (int i = 0; i < raceBots.Length; i++)
            {
                var roster = raceNpcRoster[i];
                var bot = raceBots[i] ??= BuildRaceBot(world.Root.transform, roster);
                bot.PreviousDistance = bot.Distance = i == 0 ? .75f : -.95f;
                bot.Speed = bot.Finish = bot.Boost = bot.Grip = bot.Shield = bot.Slow = bot.HeldFor = bot.ItemPulse = 0;
                bot.PreviousLane = bot.Lane = RouteLane(i, bot.Distance);
                bot.PreviousHeight = bot.Height = .1f;
                bot.Jump.Reset();
                bot.RecentObstacle = -1;
                bot.ShieldCharges = 0;
                bot.HeldItem = RaceItem.None;
                bot.Turbo.gameObject.SetActive(false);
                ResetRaceShieldVisual(bot.ShieldVisual);
                bot.Passengers.SetItemActive(0);
                bot.Passengers.SetDriverName(roster.Name, Save.Options.ShowNames);
                PositionRaceBot(bot, i, bot.Distance, bot.Lane, bot.Height, 0);
                bot.Kart.gameObject.SetActive(true);
            }
        }

        private static RaceBot BuildRaceBot(Transform parent, RaceNpcEntry roster)
        {
            var kart = AcademyWorld.BuildCloudKart(parent, roster.KartIndex);
            var look = roster.Resident.Appearance.Copy();
            look.PetGear = ResidentCompanion.CampusGear;
            var passengers = RacePassengers.Create(kart, look, roster.PetVisual);
            passengers.SetDriverName(roster.Name);
            foreach (var renderer in passengers.GetComponentsInChildren<Renderer>(true))
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            return new RaceBot
            {
                Kart = kart, Passengers = passengers, Turbo = kart.Find("Turbo wake"), ShieldVisual = GetRaceShieldVisual(kart),
                Lane = roster.Lane, PreviousLane = roster.Lane, Height = .1f, PreviousHeight = .1f
            };
        }

        private void UpdateRaceBots(float dt)
        {
            if (!raceAgainstBots) return;
            var track = SelectedTrack;
            float finish = track.Length * track.LapCount;
            for (int i = 0; i < raceBots.Length; i++)
            {
                var bot = raceBots[i];
                if (bot.Distance > finish + 6) continue;
                var mark = RaceBotDriving.Sample(track, i, bot.Distance, out float laneWeight);
                var position = RaceBotDriving.Position(mark, bot.Lane, laneWeight) + Vector3.up * bot.Height;
                float turn = Vector3.Angle(mark.Forward, RaceBotDriving.Sample(track, i, bot.Distance + 5, out _).Forward);
                UpdateRaceBotItems(bot, i, dt, turn, position, mark.Forward);
                float variation = Mathf.Sin(bot.Distance * .14f + i * 2f) * .36f;
                float cornerPenalty = Mathf.Min(2.3f, turn * (bot.Grip > 0 ? .022f : .045f));
                float target = bot.Finish > 0 ? 3f : raceNpcRoster[i].Pace + variation - cornerPenalty + (bot.Boost > 0 ? 1.6f : 0);
                if (bot.Slow > 0) target *= .57f;
                bot.PreviousLane = bot.Lane;
                bot.PreviousHeight = bot.Height;
                if (bot.Finish <= 0)
                {
                    float lane = RaceBotDriving.PlanLane(track, i, bot.Distance, raceClock, bot.Speed,
                        RouteLane(i, bot.Distance), out float speedScale);
                    bot.Lane = Mathf.MoveTowards(bot.Lane, lane, (bot.Jump.Airborne ? 1.15f : 3.7f) * dt);
                    target *= speedScale;
                }
                bot.Speed = Mathf.MoveTowards(bot.Speed, target, dt * 8f);
                bot.PreviousDistance = bot.Distance;
                bot.Distance = RaceBotDriving.Advance(track, i, bot.Distance, bot.Speed * dt);
                if (bot.Finish <= 0) UpdateRaceBotFeatures(track, bot, i, position, dt);
                var after = RaceBotPosition(bot, i);
                if (bot.Finish <= 0 && bot.Height < .52f && ResolveRaceTrap(i, position, after, ref bot.Shield))
                {
                    bot.Slow = TrapSlowSeconds;
                    bot.Speed *= .57f;
                    bot.Boost = 0;
                }
                if (bot.Finish <= 0 && bot.HeldItem == RaceItem.None)
                {
                    for (int row = 0; row < track.Items.Length; row++)
                    {
                        bot.HeldItem = TryTakeRaceBox(row, position, after);
                        if (bot.HeldItem == RaceItem.None) continue;
                        RaceKartItemAccent.Show(bot.Kart, RaceKartItemAccent.Kind.Pickup, RaceReducedMotion);
                        PlayNearbyRaceCue(KartRaceCue.ItemPickup, after);
                        break;
                    }
                }
                if (bot.Finish <= 0 && bot.Distance >= finish) bot.Finish = raceClock;
                if (bot.Distance > finish + 6) bot.Kart.gameObject.SetActive(false);
            }
        }

        private void UpdateRaceBotFeatures(RaceTrack track, RaceBot bot, int slot, Vector3 before, float dt)
        {
            var mark = RaceBotDriving.Sample(track, slot, bot.Distance, out float weight);
            var ground = RaceBotDriving.Position(mark, bot.Lane, weight) + Vector3.up * .1f;
            var contact = RaceBotDriving.UseFeatures(track, slot, bot.Distance, raceClock, bot.Speed, before, ground,
                dt, ref bot.Jump, ref bot.RecentObstacle);
            bot.Height = .1f + contact.Lift;

            if (contact.Launched)
            {
                if (contact.Boosted)
                {
                    var kart = KartCatalog.Get(raceNpcRoster[slot].KartIndex);
                    bot.Boost = Mathf.Max(bot.Boost, kart.BoostDuration * .8f);
                    bot.Speed = Mathf.Max(bot.Speed, Mathf.Min(kart.BoostSpeed, raceNpcRoster[slot].Pace + 1.6f));
                }
                PresentNearbyRaceFeatureCue(contact.Boosted ? RaceTrackFeedback.BoostLaunch : RaceTrackFeedback.Launch, bot.Kart);
            }
            if (contact.Landed) PresentNearbyRaceFeatureCue(RaceTrackFeedback.Landing, bot.Kart);
            if (contact.SlowSeconds > 0)
            {
                bot.Slow = Mathf.Max(bot.Slow, contact.SlowSeconds);
                bot.Boost = 0;
                bot.Speed *= RaceTrackFeatures.ObstacleSpeedFactor;
                PresentNearbyRaceFeatureCue(RaceTrackFeedback.Obstacle, bot.Kart);
            }
        }

        private void UpdateRaceBotItems(RaceBot bot, int slot, float dt, float turn, Vector3 position, Vector3 forward)
        {
            bot.Boost = Mathf.Max(0, bot.Boost - dt);
            bot.Grip = Mathf.Max(0, bot.Grip - dt);
            bot.Shield = Mathf.Max(0, bot.Shield - dt);
            if (bot.Shield <= 0) bot.ShieldCharges = 0;
            bot.Slow = Mathf.Max(0, bot.Slow - dt);
            bot.ItemPulse = Mathf.Max(0, bot.ItemPulse - dt);
            if (bot.Finish > 0 || bot.HeldItem == RaceItem.None) return;
            bot.HeldFor += dt;
            var used = bot.HeldItem;
            switch (used)
            {
                case RaceItem.Turbo when bot.Slow <= 0 && (turn < 23 || bot.HeldFor > 3):
                    bot.Boost = KartCatalog.Get(raceNpcRoster[slot].KartIndex).BoostDuration;
                    break;
                case RaceItem.Grip when turn >= 12 || bot.HeldFor > 3.5f:
                    bot.Grip = 2.4f;
                    break;
                case RaceItem.Shield when bot.HeldFor > 3.2f || RaceBotApproachesTrap(slot, position, forward):
                case RaceItem.DoubleShield when bot.HeldFor > 3.2f || RaceBotApproachesTrap(slot, position, forward):
                    bot.Shield = ShieldSeconds;
                    bot.ShieldCharges = used == RaceItem.DoubleShield ? 2 : 1;
                    break;
                case RaceItem.Spring when bot.Slow > 0 || bot.HeldFor > 4:
                    bot.Slow = 0;
                    break;
                case RaceItem.Trap when bot.HeldFor > 4 || RaceBotHasChaser(slot, position, forward):
                    DropRaceTrap(slot, position, forward);
                    break;
                case RaceItem.Pulse when bot.HeldFor > 4 || RaceBotHasTarget(slot, position, forward):
                    FireRacePulse(slot, position, forward);
                    break;
                case RaceItem.Magnet:
                    bool discard = bot.HeldFor > 4;
                    RaceItem stolen = FireRaceMagnet(slot, position, forward, discard);
                    if (stolen == RaceItem.None && !discard) return;
                    bot.HeldItem = stolen;
                    bot.HeldFor = 0;
                    bot.ItemPulse = .65f;
                    PlayNearbyRaceCue(KartRaceCue.Magnet, position);
                    return;
                default: return;
            }
            bot.HeldItem = RaceItem.None;
            bot.HeldFor = 0;
            bot.ItemPulse = .65f;
            PresentRaceUtility(bot.Kart, used, RaceReducedMotion);
            PlayNearbyRaceCue(ItemCue(used), position);
        }

        private bool RaceBotApproachesTrap(int slot, Vector3 position, Vector3 forward)
        {
            Vector3 ahead = position + forward * 9f;
            foreach (var trap in localRaceTraps)
                if (trap.Owner != slot && CrossesRaceTrap(position, ahead, trap.Position)) return true;
            return false;
        }

        private bool RaceBotHasChaser(int slot, Vector3 position, Vector3 forward)
        {
            if (BehindKart(offline.transform.position, position, forward)) return true;
            for (int i = 0; i < raceBots.Length; i++)
            {
                var other = raceBots[i];
                if (i == slot || other == null || other.Finish > 0) continue;
                if (BehindKart(RaceBotPosition(other, i), position, forward)) return true;
            }
            return false;
        }

        private bool RaceBotHasTarget(int slot, Vector3 position, Vector3 forward)
        {
            if (offline && !RaceRescueInProgress && InRacePulse(position, forward, offline.transform.position, out _)) return true;
            for (int i = 0; i < raceBots.Length; i++)
            {
                var other = raceBots[i];
                if (i == slot || other == null || other.Finish > 0) continue;
                if (InRacePulse(position, forward, RaceBotPosition(other, i), out _)) return true;
            }
            return false;
        }

        private static bool BehindKart(Vector3 target, Vector3 position, Vector3 forward)
        {
            Vector3 offset = target - position;
            return offset.sqrMagnitude < 18 * 18 && Vector3.Dot(offset, forward) < -2f;
        }

        private void PresentRaceBots(float dt)
        {
            if (!raceAgainstBots || ModalOpen) return;
            float alpha = Mathf.Clamp01((float)((Time.timeAsDouble - Time.fixedTimeAsDouble) / Time.fixedDeltaTime));
            bool reduceMotion = Save.Options.ReduceMotion;
            for (int i = 0; i < raceBots.Length; i++)
            {
                var bot = raceBots[i];
                if (!bot.Kart.gameObject.activeSelf) continue;
                float distance = Mathf.Lerp(bot.PreviousDistance, bot.Distance, alpha);
                var mark = PositionRaceBot(bot, i, distance, Mathf.Lerp(bot.PreviousLane, bot.Lane, alpha),
                    Mathf.Lerp(bot.PreviousHeight, bot.Height, alpha), dt);
                bool boosting = bot.Finish <= 0 && bot.Boost > 0;
                SetRaceShieldVisible(bot.ShieldVisual, bot.Finish <= 0 && bot.Shield > 0, reduceMotion, bot.ShieldCharges);
                bot.Passengers.SetItemActive(bot.ItemPulse / .65f);
                bool nearby = (bot.Kart.position - offline.transform.position).sqrMagnitude < 900;
                var ahead = RaceBotDriving.Sample(SelectedTrack, i, distance + 3, out _);
                float steering = Vector3.SignedAngle(mark.Forward, ahead.Forward, Vector3.up) / 30;
                bool drifting = bot.Speed > 6.6f && bot.Height < .3f && Mathf.Abs(steering) > (i == 0 ? .95f : .68f);
                RaceKartThrusters.Tick(bot.Kart, bot.Turbo, boosting ? bot.Boost : 0, bot.Speed, drifting,
                    reduceMotion || !nearby, steering, bot.Jump.Airborne);
                if (!nearby) continue;
                bot.Passengers.Tick(dt, steering, reduceMotion);
            }
        }

        private CloudRaceCourse.Mark PositionRaceBot(RaceBot bot, int slot, float distance, float lane, float height, float dt)
        {
            var mark = RaceBotDriving.Sample(SelectedTrack, slot, distance, out float laneWeight);
            float pitch = Save.Options.ReduceMotion || !bot.Jump.Airborne ? 0f
                : -Mathf.Clamp(Mathf.Atan2(bot.Jump.Velocity, Mathf.Max(4f, bot.Speed)) * Mathf.Rad2Deg, -14f, 16f);
            var rotation = Quaternion.LookRotation(mark.Forward) * Quaternion.Euler(pitch, 0, 0);
            if (dt > 0) rotation = Quaternion.Slerp(bot.Kart.rotation, rotation, 1f - Mathf.Exp(-18 * dt));
            bot.Kart.SetPositionAndRotation(RaceBotDriving.Position(mark, lane, laneWeight) + Vector3.up * height, rotation);
            return mark;
        }

        private Vector3 RaceBotPosition(RaceBot bot, int slot)
        {
            var mark = RaceBotDriving.Sample(SelectedTrack, slot, bot.Distance, out float laneWeight);
            return RaceBotDriving.Position(mark, bot.Lane, laneWeight) + Vector3.up * bot.Height;
        }

        private static float RouteLane(int slot, float distance)
            => raceNpcRoster[slot].Lane + Mathf.Sin(distance * .076f + slot) * .36f;

        private float RaceProgress(Vector3 position, int lap, int gate)
        {
            var track = SelectedTrack;
            float along = track.DistanceAlong(position, gate);
            if (gate == 1 && along > track.Length * .85f) along = 0;
            if (gate == 0 && along < track.Length * .15f) along = track.Length;
            return Mathf.Max(0, lap - 1) * track.Length + along;
        }

        private void UpdateRaceRank()
        {
            if (!raceAgainstBots || Time.unscaledTime < nextRaceRankCheck) return;
            nextRaceRankCheck = Time.unscaledTime + .17f;
            float progress = RaceProgress(offline.transform.position, raceLap, nextRaceGate);
            int position = 1;
            foreach (var bot in raceBots) if (bot.Distance > progress + .3f) position++;
            if (position != raceRank && raceClock > 1f) PlayRaceCue(KartRaceCue.Position);
            raceRank = position;
        }

        private string RacePositionLabel()
        {
            if (RaceOnlineActive) return OnlineRacePositionLabel();
            return raceAgainstBots ? $" · {raceRank}/{raceBots.Length + 1}" : "";
        }

        private string RaceBotResult(float time)
        {
            if (!raceAgainstBots) return null;
            int position = 1;
            foreach (var bot in raceBots) if (bot.Finish > 0 && bot.Finish < time) position++;
            return $"{position}. miesto zo {raceBots.Length + 1}";
        }

        private void StopRaceBots()
        {
            raceAgainstBots = false;
            foreach (var bot in raceBots) if (bot != null && bot.Kart) bot.Kart.gameObject.SetActive(false);
        }
    }
}
