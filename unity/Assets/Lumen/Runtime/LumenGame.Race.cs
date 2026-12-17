using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class LumenGame
    {
        public bool RaceActive { get; private set; }
        public bool CanDriveRace => offlineController != null && !Connected && !(VR != null && VR.Active);
        public bool CanStartRace => CanDriveRace && !SharedConnected;
        public bool RaceOnlineActive => RaceActive && !string.IsNullOrEmpty(onlineRaceId);
        public bool RaceKartAirborne => RaceActive && raceJump.Airborne;
        public float RaceBest => raceBests[selectedTrack, selectedKart];
        public KartSpec SelectedKart => KartCatalog.Get(selectedKart);
        public RaceTrack SelectedTrack => RaceTracks.Get(selectedTrack);
        public string RaceObjective
        {
            get
            {
                if (raceCountdown > 0) return "Štart o " + Mathf.CeilToInt(raceCountdown);
                if (RaceRescueInProgress) return "Záchranný dron · návrat k bráne";
                if (raceClock < .65f) return "ŠTART!";
                string gate = nextRaceGate == 0 ? "Cieľová brána" : $"Bod {nextRaceGate}/{SelectedTrack.Gates.Length - 1}";
                string effect = raceSlow > 0 || raceObstacleSlow > 0 ? " · Spomalenie" : raceShield > 0 ? " · Štít" :
                    raceBoost > 0 ? " · TURBO" : raceDrift > 0 ? " · DRIFT" : raceOffRoad > .25f ? " · Späť na cestu" : "";
                return $"Kolo {raceLap}/{SelectedTrack.LapCount} · {RaceTime(raceClock)} · {gate}{effect}{RacePositionLabel()}";
            }
        }

        private CloudRaceStage raceStage;
        private readonly CloudRaceStage[] raceStages = new CloudRaceStage[RaceTracks.Count];
        private RaceAmbience raceAmbience;
        private KartRaceScore raceScore;
        private readonly Transform[] raceKarts = new Transform[KartCatalog.Count];
        private readonly float[,] raceBests = new float[RaceTracks.Count, KartCatalog.Count];
        private int selectedKart, selectedTrack;
        private Transform raceKart;
        private Transform kartTurbo, kartDrift;
        private KartRaceAudio raceAudio;
        private Vector3 raceReturn;
        private Quaternion raceReturnFacing;
        private float raceClock, raceCountdown, raceSpeed, raceHeading, raceBoost, raceDrift, raceOffRoad;
        private float raceReturnYaw, raceReturnPitch, raceReturnZoom;
        private float raceThrottle, raceFirstLap, raceSteering;
        private int raceLap, nextRaceGate, lastRaceGate, racePads;
        private RaceJumpMotion raceJump;
        private RaceDriftCharge raceDriftCharge;
        private float raceDriftBoostUntil;
        private float raceFeatureLift, raceObstacleSlow;
        private int raceRampBoosts, raceRampBoostLap;
        private const float ResetPenalty = 2f;
        private const float KartCameraDistance = 7.6f;

        public void SelectRaceKart(int direction)
        {
            if (RaceActive) return;
            raceAudio?.StopPreview();
            selectedKart = (selectedKart + (direction < 0 ? KartCatalog.Count - 1 : 1)) % KartCatalog.Count;
        }

        public void SelectRaceTrack(int direction)
        {
            if (RaceActive) return;
            raceAudio?.StopPreview();
            selectedTrack = (selectedTrack + (direction < 0 ? RaceTracks.Count - 1 : 1)) % RaceTracks.Count;
        }

        public void PreviewRaceKart()
        {
            if (!CanDriveRace || RaceActive) return;
            RaceAudio().Preview(SelectedKart.Index, Save.Options.EffectsVolume);
        }

        public void StopRacePreview() => raceAudio?.StopPreview();

        private KartRaceAudio RaceAudio()
        {
            if (!raceAudio) raceAudio = offline.AddComponent<KartRaceAudio>();
            return raceAudio;
        }

        public void StartRace() => StartLocalRace(false);
        public void StartRaceWithBots() => StartLocalRace(true);

        private void StartLocalRace(bool bots)
        {
            if (RaceActive || !CanStartRace || !Save.HasCreatedProfile) return;
            BeginRace(bots, null);
        }

        private void BeginRace(bool bots, OnlineRacePlayer onlinePlayer)
        {
            justAwardedRaceMemento = -1;
            raceReturn = CourseActive ? world.SpawnPosition : offline.transform.position;
            raceReturnFacing = offline.transform.rotation;
            raceReturnYaw = yaw; raceReturnPitch = pitch; raceReturnZoom = cameraDistance;
            CourseActive = false;
            if (raceStages[selectedTrack] == null)
            {
                raceStages[selectedTrack] = AcademyWorld.BuildCloudRace(world.Root.transform, selectedTrack);
                var ambience = raceStages[selectedTrack].Root.AddComponent<RaceAmbience>();
                ambience.Configure(SelectedTrack);
            }
            raceStage = raceStages[selectedTrack];
            raceAmbience = raceStage.Root.GetComponent<RaceAmbience>();
            if (!raceKarts[selectedKart]) raceKarts[selectedKart] = AcademyWorld.BuildCloudKart(offlineVisualRoot, selectedKart);
            raceKart = raceKarts[selectedKart];
            kartTurbo = raceKart.Find("Turbo wake");
            kartDrift = raceKart.Find("Drift sparks");
            RaceAudio().ConfigureEngine(SelectedKart.Index);
            if (!raceScore) raceScore = offline.AddComponent<KartRaceScore>();
            raceStage.Root.SetActive(true); raceKart.gameObject.SetActive(true);
            RaceActive = true; offlineAvatar.SetVisible(false);
            raceClock = raceThrottle = raceFirstLap = 0; raceCountdown = 3f;
            raceLap = onlinePlayer == null ? 1 : Mathf.Clamp(onlinePlayer.lap, 1, SelectedTrack.LapCount);
            nextRaceGate = onlinePlayer == null ? 1 : Mathf.Clamp(onlinePlayer.nextGate, 0, SelectedTrack.Gates.Length - 1);
            lastRaceGate = (nextRaceGate + SelectedTrack.Gates.Length - 1) % SelectedTrack.Gates.Length;
            racePads = 0;
            raceRampBoosts = 0; raceRampBoostLap = raceLap;
            raceStage.ShowGate(nextRaceGate);
            pitch = 27; cameraDistance = KartCameraDistance;
            raceAudio.Silence();
            ClearRaceRescue();
            PlaceRaceKart(SelectedTrack.Gates[0], bots ? 1.45f : 0);
            if (onlinePlayer != null) PlaceOnlineGrid(onlinePlayer);
            PrepareRaceItems();
            if (onlinePlayer != null)
            {
                PrimeRaceItemHistory(onlinePlayer);
                SyncOnlineRaceBoxes(Online.Race, Online.RaceNowMs, false);
            }
            StartRaceBots(bots);
            BeginTrialPursuit(!bots && onlinePlayer == null);
            Hud.CloseModal();
            raceScore.Begin(SelectedTrack.Index);
            Notify("");
            PlayRaceCue(KartRaceCue.Countdown);
        }

        public void ReturnRaceKart()
        {
            if (!RaceActive) return;
            if (!RaceRescueInProgress) RecoverRaceKart();
            Hud.CloseModal();
        }

        public void LeaveRace()
        {
            if (!RaceActive) return;
            if (RaceOnlineActive) { LeaveOnlineTrack(); return; }
            RestoreAfterRace();
            Hud.ShowRaceHub();
        }

        private void RaceFrame()
        {
            UpdateOnlineRace();
            if (!RaceActive) return;
            if (!CanDriveRace || (!RaceOnlineActive && SharedConnected)) { RestoreAfterRace(); return; }

            float dt = Time.unscaledDeltaTime;
            UpdateRaceRescue(dt);
            raceStage?.PresentStartLights(raceCountdown);
            raceStage?.PresentTrackFeatures(raceClock, RaceReducedMotion);
            bool boost = raceBoost > 0, drift = raceDrift > 0;
            bool audible = !ModalOpen && Application.isFocused;
            raceAudio.Tick(dt, audible, raceSpeed, raceThrottle, boost, drift,
                raceOffRoad > 0, Save.Options.EffectsVolume, Save.Options.AmbienceVolume);
            raceScore.Tick(dt, audible, raceThrottle, drift, boost, raceLap == SelectedTrack.LapCount, Save.Options.MusicVolume);
            raceAmbience.Tick(offline.transform.position, dt, audible, Save.Options.AmbienceVolume);
            UpdateRacePassengers(dt);
            PresentRaceBots(dt);
            if (ModalOpen) return;
            PresentTrialGhost();
            bool reduced = Save.Options.ReduceMotion;
            if (kartDrift.gameObject.activeSelf != drift) kartDrift.gameObject.SetActive(drift);
            RaceKartThrusters.Tick(raceKart, kartTurbo, raceBoost, raceSpeed, drift, reduced, raceSteering, RaceKartAirborne,
                raceDriftCharge.Progress);
            cameraDistance = reduced ? KartCameraDistance : Mathf.Lerp(cameraDistance,
                boost ? KartCameraDistance + .55f : KartCameraDistance, 1 - Mathf.Exp(-8 * dt));
        }

        private void PlayRaceCue(KartRaceCue cue) => raceAudio?.Play(cue, Save.Options.EffectsVolume);

        private void RaceFixedTick(Vector2 input, bool driftPressed)
        {
            if (ModalOpen || !Application.isFocused) return;
            float dt = Time.fixedDeltaTime;
            raceSteering = input.x;
            raceThrottle = Mathf.Clamp01(Mathf.Abs(input.y));
            if (raceCountdown > 0)
            {
                int before = Mathf.CeilToInt(raceCountdown);
                raceCountdown = RaceOnlineActive ? OnlineCountdown() : Mathf.Max(0, raceCountdown - dt);
                if (raceCountdown == 0) PlayRaceCue(KartRaceCue.Go);
                else if (before != Mathf.CeilToInt(raceCountdown)) PlayRaceCue(KartRaceCue.Countdown);
                return;
            }
            raceClock = RaceOnlineActive ? OnlineElapsed() : raceClock + dt;
            StepRaceItems(dt);
            UpdateRaceBots(dt);
            if (RaceRescueInProgress) { raceSteering = raceThrottle = 0; return; }
            Vector3 beforeMove = offline.transform.position;
            bool onRoad = SelectedTrack.OnRoad(beforeMove);
            raceOffRoad = onRoad ? 0 : raceOffRoad + dt;
            if (SelectedTrack.HasFallenBelowIsland(beforeMove))
            {
                BeginRaceRescue();
                return;
            }

            raceBoost = Mathf.Max(0, raceBoost - dt);
            bool driftFinished = raceDrift > 0 && raceDrift <= dt;
            raceDrift = Mathf.Max(0, raceDrift - dt);
            raceObstacleSlow = Mathf.Max(0, raceObstacleSlow - dt);
            var kart = SelectedKart;
            if (driftPressed && !raceJump.Airborne && raceSpeed > RaceTrackFeatures.MinLaunchSpeed && raceDrift == 0 && !driftFinished)
            {
                if (Mathf.Abs(input.x) >= RaceDriftCharge.MinimumSteer)
                {
                    raceDrift = .47f * kart.DriftScale;
                    raceDriftCharge.Begin(input.x, raceDrift);
                }
                else if (onRoad)
                {
                    raceJump.Begin(RaceTrackFeatures.GroundHopSpeed, raceFeatureLift);
                    PresentRaceFeatureCue(RaceTrackFeedback.Launch);
                }
            }
            float turn = (raceDrift > 0 ? 154 : Mathf.Lerp(130, 104, Mathf.InverseLerp(0, 16, Mathf.Abs(raceSpeed)))) * kart.SteeringScale;
            if (raceJump.Airborne) turn *= .65f;
            raceHeading += input.x * turn * dt * (raceSpeed < -.15f ? -1 : 1);
            float topSpeed = onRoad ? raceBoost > 0 ? kart.BoostSpeed : kart.TopSpeed
                : raceTraction > 0 ? kart.TopSpeed * .76f : kart.OffRoadSpeed;
            if (raceDrift > 0) topSpeed *= .74f;
            bool slowed = raceSlow > 0 || raceObstacleSlow > 0;
            if (slowed) topSpeed *= RaceTrackFeatures.ObstacleSpeedFactor;
            if (raceBump > 0) topSpeed *= .78f;
            // Horizontal stick movement eases off the throttle so sharp turns are possible with one thumb.
            float target = input.y > .12f ? Mathf.Lerp(3, topSpeed, input.y) : input.y < -.12f ? -3.6f : 0;
            float response = input.y < -.12f ? 22 : target == 0 ? 8 : 11 * kart.AccelerationScale;
            raceSpeed = Mathf.MoveTowards(raceSpeed, target, response * dt);
            Quaternion facing = Quaternion.Euler(0, raceHeading, 0);
            offline.transform.rotation = facing;
            yaw = Mathf.LerpAngle(yaw, raceHeading, 1f - Mathf.Exp(-12 * dt));
            Vector3 bumpVelocity = raceBumpDirection * Mathf.Clamp01(raceBump / .38f) * 1.2f;
            Vector3 horizontalStep = (facing * Vector3.forward * raceSpeed + bumpVelocity) * dt;
            CollisionFlags contacts = MoveRaceKartWithFeatures(beforeMove, horizontalStep, dt);
            float bank = Save.Options.ReduceMotion ? 0 : -input.x * Mathf.InverseLerp(0, 12, Mathf.Abs(raceSpeed)) * (raceDrift > 0 ? 13 : 6);
            float nose = Save.Options.ReduceMotion ? 0 : raceJump.Airborne
                ? Mathf.Clamp(-raceJump.Velocity * 2.3f, -12, 12) : raceFeatureLift > 0 ? -5 : 0;
            raceKart.localRotation = Quaternion.Slerp(raceKart.localRotation, Quaternion.Euler(nose, 0, bank), 1f - Mathf.Exp(-13 * dt));
            Vector3 afterMove = offline.transform.position;
            RecordTrialPose();
            UpdateOnlineRacePose();
            if (!RaceOnlineActive && ResolveRaceTrap(LocalRider, beforeMove, afterMove, ref raceShield)) raceSlow = TrapSlowSeconds;
            TestRaceTrackObstacles(beforeMove, afterMove);
            if (raceSpeed > 1 && onRoad && !raceJump.Airborne && raceSlow <= 0 && raceObstacleSlow <= 0) TestRacePads(afterMove);
            if (raceDrift > 0 || driftFinished)
            {
                bool cleanDrift = onRoad && SelectedTrack.OnRoad(afterMove) && !raceJump.Airborne
                    && (contacts & CollisionFlags.Sides) == 0 && raceSlow <= 0 && raceObstacleSlow <= 0 && raceBump <= 0
                    && input.y > .12f;
                bool wasCharged = raceDriftCharge.Progress >= 1f;
                if (raceDriftCharge.Advance(input.x, dt, cleanDrift, driftFinished))
                    ReleaseRaceDriftBoost(kart);
                else if (!wasCharged && raceDriftCharge.Progress >= 1f)
                    PlayRaceCue(KartRaceCue.DriftReady);
            }
            if (onRoad && SelectedTrack.Gates[nextRaceGate].CrossedForward(beforeMove, afterMove))
            {
                TryCollectRaceItem(beforeMove, afterMove);
                AdvanceRaceGate();
            }
            UpdateRaceRank();
        }

        private void ReleaseRaceDriftBoost(KartSpec kart)
        {
            float duration = Mathf.Min(RaceDriftCharge.MaximumBoostSeconds, kart.BoostDuration * .30f);
            if (raceBoost > 0) return;
            raceBoost = duration;
            raceDriftBoostUntil = raceClock + duration;
            raceSpeed = Mathf.Min(kart.BoostSpeed, raceSpeed + 2.15f * kart.AccelerationScale);
            PresentRaceUtility(raceKart, RaceItem.Turbo, RaceReducedMotion);
            PlayRaceCue(KartRaceCue.DriftRelease);
        }

        private CollisionFlags MoveRaceKartWithFeatures(Vector3 before, Vector3 horizontalStep, float dt)
        {
            var ramps = SelectedTrack.Ramps;
            Vector3 planarTarget = before + horizontalStep;
            bool wasAirborne = raceJump.Airborne;
            bool landed = raceJump.Advance(dt);
            float lift = raceJump.Height;
            if (!wasAirborne)
            {
                for (int i = 0; i < ramps.Count; i++)
                {
                    var ramp = ramps[i];
                    float rampLift = raceSpeed >= RaceTrackFeatures.MinLaunchSpeed && ramp.CrossedForward(before, planarTarget)
                        ? ramp.DeckHeight : ramp.DeckLiftAt(planarTarget);
                    lift = Mathf.Max(lift, rampLift);
                }
            }

            float verticalStep = lift - raceFeatureLift;
            if (!wasAirborne && lift <= 0 && raceFeatureLift <= 0) verticalStep = -3 * dt;
            CollisionFlags contacts = offlineController.Move(horizontalStep + Vector3.up * verticalStep);
            raceFeatureLift = lift;
            if (raceJump.Airborne && (contacts & CollisionFlags.Above) != 0)
            {
                raceFeatureLift = Mathf.Max(0, offline.transform.position.y - SelectedTrack.Island.y);
                raceJump.Reset();
            }
            if (landed) PresentRaceFeatureCue(RaceTrackFeedback.Landing);
            if (wasAirborne || raceSpeed < RaceTrackFeatures.MinLaunchSpeed) return contacts;
            Vector3 after = offline.transform.position;
            for (int i = 0; i < ramps.Count; i++)
            {
                var ramp = ramps[i];
                if (!ramp.CrossedForward(before, after)) continue;
                raceJump.Begin(ramp.LaunchSpeed, raceFeatureLift);
                raceDrift = 0;
                raceDriftCharge.Reset();
                if (raceRampBoostLap != raceLap)
                {
                    raceRampBoosts = 0;
                    raceRampBoostLap = raceLap;
                }
                int bit = 1 << ramp.Id;
                bool boost = ramp.Boost && (raceRampBoosts & bit) == 0 && raceSlow <= 0 && raceObstacleSlow <= 0;
                if (boost)
                {
                    raceRampBoosts |= bit;
                    raceBoost = Mathf.Max(raceBoost, SelectedKart.BoostDuration);
                    raceSpeed = Mathf.Max(raceSpeed, Mathf.Lerp(SelectedKart.TopSpeed, SelectedKart.BoostSpeed, .30f));
                }
                PresentRaceFeatureCue(boost ? RaceTrackFeedback.BoostLaunch : RaceTrackFeedback.Launch);
                break;
            }
            return contacts;
        }

        private void TestRaceTrackObstacles(Vector3 before, Vector3 after)
        {
            if (raceObstacleSlow > 0) return;
            var obstacles = SelectedTrack.Obstacles;
            for (int i = 0; i < obstacles.Count; i++)
            {
                var obstacle = obstacles[i];
                if (!obstacle.Crossed(before, after, raceClock)) continue;
                raceObstacleSlow = obstacle.SlowSeconds;
                raceSpeed *= .72f;
                raceBoost = raceDrift = 0;
                raceDriftCharge.Reset();
                PresentRaceFeatureCue(RaceTrackFeedback.Obstacle);
                Notify(obstacle.Name + " · spomalenie");
                break;
            }
        }

        private void TestRacePads(Vector3 position)
        {
            for (int i = 0; i < SelectedTrack.Pads.Length; i++)
            {
                int bit = 1 << i;
                if ((racePads & bit) != 0 || !SelectedTrack.Pads[i].OnPad(position)) continue;
                racePads |= bit;
                raceBoost = SelectedKart.BoostDuration;
                raceSpeed = Mathf.Max(raceSpeed, Mathf.Lerp(SelectedKart.TopSpeed, SelectedKart.BoostSpeed, .22f));
                PresentRaceUtility(raceKart, RaceItem.Turbo, RaceReducedMotion);
                PlayRaceCue(KartRaceCue.Turbo);
                return;
            }
        }

        private void AdvanceRaceGate()
        {
            if (RaceOnlineActive) return; // The shared snapshot confirms the ordered gate.
            TrialGateCrossed(nextRaceGate);
            lastRaceGate = nextRaceGate;
            nextRaceGate = (nextRaceGate + 1) % SelectedTrack.Gates.Length;
            if (lastRaceGate == 0)
            {
                if (raceLap == SelectedTrack.LapCount) { FinishRace(); return; }
                raceFirstLap = raceClock;
                raceLap++; racePads = 0;
                PlayRaceCue(raceLap == SelectedTrack.LapCount ? KartRaceCue.FinalLap : KartRaceCue.Lap);
            }
            else PlayRaceCue(KartRaceCue.Gate);
            raceStage.ShowGate(nextRaceGate);
            RefreshRaceCrates();
        }

        private void RecoverRaceKart()
        {
            if (raceCountdown <= 0 && !RaceOnlineActive) raceClock += ResetPenalty;
            PlaceRaceKart(SelectedTrack.Gates[lastRaceGate]);
            RecordTrialPose(true, true);
            UpdateOnlineRacePose(true);
            Notify(raceCountdown <= 0 ? "Návrat k bráne · +2 s" : "Pripravený na štart");
            PlayRaceCue(KartRaceCue.Reset);
        }

        private void PlaceRaceKart(CloudRaceCourse.Mark mark, float lane = 0)
        {
            TeleportOffline(mark.Position + mark.Forward * .75f + mark.Right * lane + Vector3.up * .12f);
            raceHeading = Mathf.Atan2(mark.Forward.x, mark.Forward.z) * Mathf.Rad2Deg;
            offline.transform.rotation = Quaternion.Euler(0, raceHeading, 0);
            yaw = raceHeading; raceSpeed = raceBoost = raceDrift = raceOffRoad = raceThrottle = 0;
            raceFeatureLift = raceObstacleSlow = 0;
            raceJump.Reset();
            raceDriftCharge.Reset();
            raceDriftBoostUntil = 0;
            raceAudio?.ResetDrive();
            raceTraction = 0;
            raceSteering = 0;
            raceKart.localRotation = Quaternion.identity;
        }

        private void FinishRace()
        {
            float result = raceClock;
            bool best = RaceBest <= 0 || result < RaceBest;
            if (best) raceBests[selectedTrack, selectedKart] = result;
            string podium = RaceBotResult(result);
            AwardRaceMemento(selectedTrack);
            RestoreAfterRace();
            PlayRaceCue(JustAwardedRaceMemento(selectedTrack) ? KartRaceCue.LicenceUp : KartRaceCue.Finish);
            Hud.ShowRaceResult(result, raceFirstLap, best, podium);
        }

        private void RestoreAfterRace()
        {
            RaceActive = false;
            EndTrialPursuit();
            ClearRaceRescue();
            StopRaceBots();
            ClearOnlineRaceVisuals();
            raceAudio?.Silence();
            ClearRaceItems();
            raceScore?.End();
            raceAmbience?.Silence();
            if (raceKart) raceKart.gameObject.SetActive(false);
            if (raceStage?.Root) raceStage.Root.SetActive(false);
            offlineAvatar?.SetVisible(!(VR != null && VR.Active));
            TeleportOffline(raceReturn);
            offline.transform.rotation = raceReturnFacing;
            yaw = raceReturnYaw; pitch = raceReturnPitch; cameraDistance = raceReturnZoom;
            tutorialLastPosition = raceReturn;
            jumpQueued = false;
            Notify("");
        }

        public static string RaceTime(float seconds)
        {
            int ms = Mathf.Max(0, Mathf.FloorToInt(seconds * 100));
            return $"{ms / 6000:00}:{ms / 100 % 60:00}.{ms % 100:00}";
        }

        public static string RaceMedal(float seconds) => seconds <= 20 ? "Zlato" : seconds <= 28 ? "Striebro" : seconds <= 40 ? "Bronz" : "Dokončené";

        public string RaceMedalForTrack(float seconds) => RaceMedal(seconds * (90.77f / SelectedTrack.Length));
    }
}
