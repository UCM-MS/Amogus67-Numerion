using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class LumenGame
    {
        private const float RaceRescueDuration = 1.12f;
        private RaceRescueDrone raceRescueDrone;
        private Vector3 raceRescueOrigin;
        private Quaternion raceRescueHeading;
        private float raceRescueElapsed, raceRescueAckUntil;
        private int raceRescueAckCount, raceRescuePlacedGate;
        private bool raceRescueFlying;
        private bool RaceRescueInProgress => raceRescueFlying || raceRescueAckCount > 0;

        private void BeginRaceRescue()
        {
            if (RaceRescueInProgress) return;
            raceRescueFlying = true;
            raceRescueElapsed = 0;
            raceRescueOrigin = offline.transform.position;
            raceRescueOrigin.y = Mathf.Max(raceRescueOrigin.y, SelectedTrack.Island.y - .85f);
            raceRescueHeading = offline.transform.rotation;
            raceSpeed = raceBoost = raceDrift = raceThrottle = raceSteering = 0;
            raceDriftCharge.Reset();
            raceDriftBoostUntil = 0;
            raceKart.localRotation = Quaternion.identity;
            offlineController.enabled = false;
            if (raceRescueDrone == null || !raceRescueDrone.Exists)
                raceRescueDrone = AcademyWorld.BuildRaceRescueDrone(offline.transform);
        }

        private void UpdateRaceRescue(float deltaTime)
        {
            if (raceRescueAckCount > 0)
            {
                if (FindLocalRacePlayer(Online?.Race)?.recovery >= raceRescueAckCount || Time.unscaledTime >= raceRescueAckUntil)
                    raceRescueAckCount = 0;
                else if (raceRescuePlacedGate != lastRaceGate)
                {
                    // A final pre-rescue pose may confirm a gate while the request is in flight.
                    // Resend the corrected placement without incrementing the recovery counter.
                    raceRescuePlacedGate = lastRaceGate;
                    PlaceRaceKart(SelectedTrack.Gates[lastRaceGate]);
                    UpdateOnlineRacePose();
                }
            }
            if (!raceRescueFlying || ModalOpen || !Application.isFocused) return;
            raceRescueElapsed += Mathf.Min(deltaTime, .08f);
            float progress = Mathf.Clamp01(raceRescueElapsed / RaceRescueDuration);
            var gate = SelectedTrack.Gates[lastRaceGate];
            Vector3 landing = gate.Position + gate.Forward * .75f + Vector3.up * .12f;
            bool reduced = Save.Options.ReduceMotion;
            Vector3 point = RaceRescuePath(raceRescueOrigin, landing, progress, reduced);
            var heading = Quaternion.Slerp(raceRescueHeading, Quaternion.LookRotation(gate.Forward),
                Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.34f, .90f, progress)));
            offline.transform.SetPositionAndRotation(point, heading);
            raceRescueDrone.Present(point, heading, progress, reduced);
            if (progress < 1) return;

            raceRescueFlying = false;
            raceRescueDrone.Hide();
            if (RaceOnlineActive)
            {
                raceRescueAckCount = (FindLocalRacePlayer(Online.Race)?.recovery ?? 0) + 1;
                raceRescueAckUntil = Time.unscaledTime + 2;
                raceRescuePlacedGate = lastRaceGate;
            }
            RecoverRaceKart();
        }

        private static Vector3 RaceRescuePath(Vector3 start, Vector3 landing, float progress, bool reducedMotion)
        {
            float travel = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.31f, .88f, progress));
            float lift = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.14f, .43f, progress));
            float lower = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.78f, 1, progress));
            Vector3 point = Vector3.Lerp(start, landing, travel);
            point.y += (reducedMotion ? .58f : 1.45f) * lift * (1 - lower);
            return point;
        }

        private void ClearRaceRescue()
        {
            if (raceRescueFlying && offlineController) offlineController.enabled = true;
            raceRescueFlying = false;
            raceRescueAckCount = 0;
            raceRescueDrone?.Hide();
        }
    }
}
