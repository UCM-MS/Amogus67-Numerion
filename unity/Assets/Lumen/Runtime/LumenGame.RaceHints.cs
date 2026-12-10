using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    internal enum RaceDrivingState { Clear, Turbo, Drift, Slow, OffRoad, Rescue }

    public sealed partial class LumenGame
    {
        internal int RaceLapNumber => raceLap;
        internal int RaceNextGate => nextRaceGate;
        internal float RaceLapClock => raceClock;
        internal int RaceHudSpeed => Mathf.RoundToInt(Mathf.Abs(raceSpeed) * 3.6f);
        internal float RaceSpeedRatio => Mathf.Clamp01(Mathf.Abs(raceSpeed) / SelectedKart.BoostSpeed);
        internal float RaceStartSeconds => raceCountdown;
        internal int RaceHudItem => HasRaceItem ? (int)raceItem : 0;
        internal int RaceHudShieldCharges => raceShield > 0 ? raceShieldCharges : 0;
        internal bool RaceDriftBoost => raceBoost is > 0 and <= RaceDriftCharge.MaximumBoostSeconds && raceClock < raceDriftBoostUntil;
        internal bool RaceObstacleHit => raceObstacleSlow > 0;
        internal int RaceDriftPercent => Mathf.FloorToInt(raceDriftCharge.Progress * 100);
        internal RaceDrivingState RaceHudDriving => RaceRescueInProgress ? RaceDrivingState.Rescue
            : raceSlow > 0 || raceObstacleSlow > 0 ? RaceDrivingState.Slow
            : raceOffRoad > .25f ? RaceDrivingState.OffRoad
            : raceDrift > 0 ? RaceDrivingState.Drift
            : raceBoost > 0 ? RaceDrivingState.Turbo : RaceDrivingState.Clear;

        internal (int Place, int Riders) RaceHudStanding()
        {
            if (RaceOnlineActive) return OnlineRaceStanding();
            return raceAgainstBots ? (raceRank, raceBots.Length + 1) : (0, 0);
        }

        internal string RacePickupHint
        {
            get
            {
                if (!RaceActive || HasRaceItem) return "";
                if (raceCountdown > 0) return "Boxy pri bránach 1 a 2";
                return nextRaceGate switch
                {
                    1 => "Boxy · brána 1",
                    2 => "Boxy · brána 2",
                    _ => ""
                };
            }
        }

        internal string RaceShieldHud => raceShield > 0
            ? $"Štít · {raceShieldCharges}× · {Mathf.CeilToInt(raceShield)} s" : "";
    }
}
