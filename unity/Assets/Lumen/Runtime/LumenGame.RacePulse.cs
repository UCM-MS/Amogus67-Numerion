using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class LumenGame
    {
        private const float PulseRange = 9f;
        private const float PulseHalfWidth = 1.15f;
        private const float MagnetRange = 8f;
        private const float MagnetSideRatio = .66f;

        private static bool InRacePulse(Vector3 origin, Vector3 forward, Vector3 target, out float distance)
        {
            Vector3 offset = target - origin;
            distance = Vector3.Dot(offset, forward);
            float side = Vector3.Dot(offset, Vector3.Cross(Vector3.up, forward));
            return distance >= .5f && distance <= PulseRange && Mathf.Abs(side) <= PulseHalfWidth && Mathf.Abs(offset.y) < .9f;
        }

        private void FireRacePulse(int shooter, Vector3 origin, Vector3 facing)
        {
            Vector3 direction = Vector3.ProjectOnPlane(facing, Vector3.up).normalized;
            float nearest = PulseRange;
            int victim = -2;
            if (shooter != LocalRider && offline && !RaceRescueInProgress &&
                InRacePulse(origin, direction, offline.transform.position, out float playerDistance))
            {
                nearest = playerDistance;
                victim = LocalRider;
            }
            for (int i = 0; i < raceBots.Length; i++)
            {
                var bot = raceBots[i];
                if (i == shooter || bot == null || bot.Finish > 0 || !bot.Kart.gameObject.activeSelf) continue;
                if (InRacePulse(origin, direction, RaceBotPosition(bot, i), out float distance) &&
                    (victim == -2 || distance < nearest))
                {
                    nearest = distance;
                    victim = i;
                }
            }
            Vector3 endpoint = victim == LocalRider ? offline.transform.position
                : victim < 0 ? origin + direction * PulseRange
                : RaceBotPosition(raceBots[victim], victim);
            Vector3 offset = Vector3.ProjectOnPlane(endpoint - origin, Vector3.up);
            ShowRacePulse(raceStage.Root.transform, origin, offset.normalized, offset.magnitude, RaceReducedMotion);
            if (victim == LocalRider)
            {
                if (raceShield > 0) { ConsumeRaceShield(ref raceShield, ref raceShieldCharges); OnRaceTrapBlocked(); Notify("Štít zachytil Pulz"); }
                else { raceSlow = TrapSlowSeconds; OnRaceTrapHit(true); Notify("Zasiahol ťa Pulz"); }
            }
            else if (victim >= 0)
            {
                var bot = raceBots[victim];
                if (bot.Shield > 0)
                {
                    ConsumeRaceShield(ref bot.Shield, ref bot.ShieldCharges);
                    PresentOpponentBlock(bot.Kart, bot.ShieldVisual);
                }
                else
                {
                    bot.Slow = TrapSlowSeconds; bot.Boost = 0; bot.Speed *= .57f;
                    PresentOpponentHit(bot.Kart, true);
                }
            }
        }

        private static bool CanStealRaceItem(RaceItem item) => item > RaceItem.None && item <= RaceItem.DoubleShield && item != RaceItem.Magnet;

        private static bool InRaceMagnet(Vector3 origin, Vector3 forward, Vector3 target, out float distanceSquared)
        {
            Vector3 offset = target - origin;
            float ahead = Vector3.Dot(offset, forward);
            float side = Vector3.Dot(offset, Vector3.Cross(Vector3.up, forward));
            distanceSquared = offset.x * offset.x + offset.z * offset.z;
            return ahead >= .5f && distanceSquared <= MagnetRange * MagnetRange
                && Mathf.Abs(side) <= ahead * MagnetSideRatio && Mathf.Abs(offset.y) < .9f;
        }

        private RaceItem FireRaceMagnet(int shooter, Vector3 origin, Vector3 facing, bool showOnMiss)
        {
            Vector3 direction = Vector3.ProjectOnPlane(facing, Vector3.up).normalized;
            const int noTarget = -2;
            int victim = noTarget;
            float nearest = float.PositiveInfinity;
            if (shooter != LocalRider && offline && !RaceRescueInProgress && raceShield <= 0 && CanStealRaceItem(raceItem)
                && InRaceMagnet(origin, direction, offline.transform.position, out float distance))
            {
                victim = LocalRider;
                nearest = distance;
            }
            for (int i = 0; i < raceBots.Length; i++)
            {
                var bot = raceBots[i];
                if (i == shooter || bot == null || bot.Finish > 0 || !bot.Kart || !bot.Kart.gameObject.activeSelf
                    || bot.Shield > 0 || !CanStealRaceItem(bot.HeldItem)) continue;
                if (!InRaceMagnet(origin, direction, RaceBotPosition(bot, i), out float botDistance)
                    || botDistance >= nearest) continue;
                victim = i;
                nearest = botDistance;
            }

            if (showOnMiss || victim != noTarget)
            {
                Vector3 endpoint = victim == LocalRider ? offline.transform.position
                    : victim == noTarget ? origin + direction * MagnetRange
                    : RaceBotPosition(raceBots[victim], victim);
                Vector3 offset = Vector3.ProjectOnPlane(endpoint - origin, Vector3.up);
                ShowRaceMagnet(raceStage.Root.transform, origin, offset.normalized, offset.magnitude, RaceReducedMotion);
            }
            if (victim == LocalRider)
            {
                var item = raceItem;
                raceItem = RaceItem.None;
                PresentRaceTheft();
                return item;
            }
            if (victim == noTarget) return RaceItem.None;
            var target = raceBots[victim];
            var stolen = target.HeldItem;
            target.HeldItem = RaceItem.None;
            target.HeldFor = 0;
            RaceKartItemAccent.Show(target.Kart, RaceKartItemAccent.Kind.Theft, RaceReducedMotion);
            return stolen;
        }

        private static void ShowRacePulse(Transform stage, Vector3 origin, Vector3 direction,
            float length = PulseRange, bool reducedMotion = false) =>
            ShowRaceItemCast(stage, origin, direction, length, false, reducedMotion);

        private static void ShowRaceMagnet(Transform stage, Vector3 origin, Vector3 direction,
            float length = MagnetRange, bool reducedMotion = false) =>
            ShowRaceItemCast(stage, origin, direction, length, true, reducedMotion);
    }
}
