using Lumen.Networking;
using Lumen.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Lumen.Runtime
{
    public sealed partial class LumenGame
    {
        private const float PulseRoundSeconds = 90;
        private const int PulseWinScore = PulseArenaStage.FreeScoreGoal, PulseShield = 3;
        private const float PulseBoltTime = .17f;

        private sealed class PulseFighter
        {
            public string Name;
            public Transform Actor;
            public CharacterController Body;
            public AvatarVisual Avatar;
            public LineRenderer Bolt;
            public GameObject TeamMarker;
            public MeshRenderer SpawnHalo;
            public int Score, Shield, Charge, Slot, Weapon;
            public float RecoverAt, SafeUntil, ReadyAt, ReloadAt, BoltUntil, GuardUntil;
            public bool Eliminated;
            public bool IsOut => Eliminated || RecoverAt > 0;
            public PulseEmitter Emitter => PulseEmitter.Get(Weapon);
            public Vector3 Chest => Actor.position + Vector3.up * 1.16f;
        }

        private PulseArenaStage pulseStage;
        private PulseFighter[] pulseFighters;
        private PulseFighter pulsePlayer;
        private float pulseClock, pulseHitUntil, pulseTakenUntil, pulseBreakUntil;
        private int pulseShots, pulseHits;
        private bool pulseShotQueued;
        private int pulseMap, pulseMode, pulseSoloMode, pulseWeapon, pulseBotDifficulty = 1;
        private PulseTeamRounds pulseSoloRounds;
        private int pulseAudioCount, pulseAudioRound, pulseAudioResultRound;
        private bool pulseAudioReloading;
        private bool pulseFirstPerson = true;
        private Vector3 pulseReturnPosition;
        private Quaternion pulseReturnFacing;
        private Vector3 pulseReturnCamera;
        private float[] pulsePathCosts;
        private int[] pulseFirstStep;
        private bool[] pulseVisited;
        private bool[,] pulseWalkGraph;

        public bool PulseArenaActive { get; private set; }
        public bool CanStartPulseArena => !headless && offlineController && !Connected && !SharedConnected && !PulseArenaActive &&
            !RaceActive && !WildWorldActive && !PhotoMode && !(VR && (VR.Active || VR.OwnsCamera));
        public int PulseArenaPlayerScore => pulsePlayer?.Score ?? 0;
        public int PulseArenaLeaderScore => PulseArenaOnlineActive ? OnlinePulseRivalScore() : PulseLeader()?.Score ?? 0;
        public int PulseArenaMapIndex => pulseMap;
        public int PulseArenaMode => pulseMode;
        public int PulseArenaSoloMode => pulseSoloMode;
        public int PulseArenaWeaponIndex => pulseWeapon;
        public int PulseArenaBotDifficulty => pulseBotDifficulty;
        public bool PulseArenaFirstPerson => pulseFirstPerson;
        public int PulseArenaMaxCharge => PulseEmitter.Get(PulseArenaActive ? pulsePlayer.Weapon : pulseWeapon).Capacity;
        public int PulseArenaCharge => pulsePlayer?.Charge ?? PulseArenaMaxCharge;
        public int PulseArenaTagsRemaining => pulsePlayer?.Shield ?? PulseShield;
        public float PulseArenaTimeLeft => PulseArenaOnlineActive ? OnlinePulseSecondsLeft() :
            pulseSoloRounds != null ? Mathf.Max(0, pulseSoloRounds.Deadline - pulseClock) :
            Mathf.Max(0, PulseRoundSeconds - Mathf.Max(0, pulseClock));
        public float PulseArenaHitFlash => Mathf.Clamp01((pulseHitUntil - pulseClock) * 4);
        public float PulseArenaDamageFlash => Mathf.Clamp01((pulseTakenUntil - pulseClock) * 3);
        public float PulseArenaShieldBreakFlash => Mathf.Clamp01((pulseBreakUntil - pulseClock) * 3.4f);
        public float PulseArenaReloadProgress => pulsePlayer == null || pulsePlayer.ReloadAt <= 0 ? -1 :
            Mathf.Clamp01(1 - (pulsePlayer.ReloadAt - pulseClock) / pulsePlayer.Emitter.Reload);
        private bool PulseRoundPlayable => pulseClock >= 0 && (PulseArenaOnlineActive
            ? Online?.Arena?.roundPhase == "active" : pulseSoloRounds == null || pulseSoloRounds.Phase == PulseTeamPhase.Active);
        public string PulseArenaHint
        {
            get
            {
                if (!PulseArenaActive) return "";
                if (PulseArenaTeamMode && !PulseRoundPlayable) return "";
                if (PulseArenaTeamMode && pulsePlayer.Eliminated) return "Spoluhráč ešte bojuje";
                if (pulseClock < 0) return "Štart o " + Mathf.CeilToInt(-pulseClock);
                if (pulsePlayer.IsOut) return "Návrat o " + Mathf.CeilToInt(pulsePlayer.RecoverAt - pulseClock) + " s";
                if (pulseTakenUntil > pulseClock) return "Zásah do štítu";
                if (pulsePlayer.ReloadAt > 0) return "Dobíjanie pulzu";
                if (pulsePlayer.SafeUntil > pulseClock && PulseRoundPlayable) return "Ochrana po štarte";
                return "";
            }
        }

        public void SelectPulseArenaMap(int value) { if (!PulseArenaActive) pulseMap = Mathf.Clamp(value, 0, PulseArenaStage.MapCount - 1); }
        public void SelectPulseArenaMode(int value) { if (!PulseArenaActive) pulseMode = Mathf.Clamp(value, 0, 1); }
        public void SelectPulseArenaSoloMode(int value) { if (!PulseArenaActive) pulseSoloMode = Mathf.Clamp(value, 0, 1); }
        public void SelectPulseArenaBotDifficulty(int value) { if (!PulseArenaActive) pulseBotDifficulty = Mathf.Clamp(value, 0, 2); }
        public void SelectPulseArenaWeapon(int value)
        {
            if (PulseArenaActive) return;
            value = Mathf.Clamp(value, 0, PulseEmitter.Count - 1);
            var match = Online?.Arena;
            if (match?.status == "lobby" && Online.LocalArenaPlayer != null)
            {
                if (Online.Busy) return;
                value = Mathf.Min(value, Online.ArenaWeaponCount - 1);
                if (Online.LocalArenaPlayer.weapon != value) Online.SetArenaLoadout(value);
            }
            pulseWeapon = value;
        }

        public void TogglePulseArenaView()
        {
            pulseFirstPerson = !pulseFirstPerson;
            pulseViewReady = false;
            if (PulseArenaActive && pulsePlayer != null) offlineAvatar.SetVisible(!pulseFirstPerson && !pulsePlayer.IsOut);
        }

        public void StartPulseArena()
        {
            if (!CanStartPulseArena) return;
            BeginPulseArena(true, pulseMap, pulseSoloMode == 1, pulseWeapon);
        }

        private void BeginPulseArena(bool withBots, int map, bool teams, int weapon)
        {
            pulseReturnPosition = CourseActive ? world.SpawnPosition : offline.transform.position;
            pulseReturnFacing = offline.transform.rotation;
            pulseReturnCamera = new Vector3(yaw, pitch, cameraDistance);
            StopCourseForExpedition();
            if (pulseStage == null || !pulseStage.Root || pulseStage.Map != map || pulseStage.TeamMode != teams)
            {
                if (pulseStage != null && pulseStage.Root)
                {
                    pulseStage.Root.SetActive(false);
                    Destroy(pulseStage.Root);
                }
                pulseStage = AcademyWorld.BuildPulseArena(world.Root.transform, map, teams);
                BuildPulseFighters();
                PreparePulsePaths();
            }
            pulseStage.Root.SetActive(true);
            PulseArenaActive = true;
            pulseAudioCount = pulseAudioRound = pulseAudioResultRound = 0;
            pulseAudioReloading = false;
            Audio?.SetArenaAmbience(map);
            pulseClock = -3;
            pulseSoloRounds = withBots && teams ? new PulseTeamRounds() : null;
            pulseHitUntil = pulseTakenUntil = pulseBreakUntil = -3;
            ClearPulseContacts();
            pulseShots = pulseHits = 0;
            pulseShotQueued = jumpQueued = false;
            foreach (var fighter in pulseFighters)
            {
                fighter.Score = 0;
                fighter.Weapon = fighter.Slot == 0 ? weapon :
                    pulseBotDifficulty == 2 ? (fighter.Slot + map + 1) % PulseEmitter.Count : fighter.Slot - 1;
                StylePulseBolt(fighter.Bolt, fighter.Weapon);
                if (fighter.Slot > 0) fighter.Actor.gameObject.SetActive(withBots);
                if (fighter.Slot == 0 || withBots) PlacePulseFighter(fighter);
            }
            pulseStage.ShowCourtScore(0, teams ? 0 : PulseWinScore);
            if (withBots) ResetPulseBots();
            offlineAvatar.SetVisible(!pulseFirstPerson);
            pulseViewReady = false;
            pulseViewKick = pulseMuzzleUntil = 0;
            Hud.CloseModal();
            Notify("");
            UpdatePulseCursor(true);
        }

        public void LeavePulseArena()
        {
            if (!PulseArenaActive) return;
            if (PulseArenaOnlineActive) { LeaveOnlinePulseArena(); return; }
            RestoreAfterPulseArena();
            Hud.ShowPulseArena();
        }

        private void RestoreAfterPulseArena()
        {
            PulseArenaActive = false;
            pulseSoloRounds = null;
            Audio?.SetArenaAmbience(-1);
            ClearOnlinePulseArena();
            pulseShotQueued = jumpQueued = false;
            pulseStage.Root.SetActive(false);
            if (pulseViewEmitter) pulseViewEmitter.gameObject.SetActive(false);
            offlineAvatar.SetVisible(true);
            TeleportOffline(pulseReturnPosition);
            offline.transform.rotation = pulseReturnFacing;
            yaw = pulseReturnCamera.x;
            pitch = pulseReturnCamera.y;
            cameraDistance = pulseReturnCamera.z;
            tutorialLastPosition = pulseReturnPosition;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void FinishPulseArena()
        {
            var leader = PulseLeader();
            int score = pulsePlayer.Score, rival = leader?.Score ?? 0;
            Audio?.ArenaRoundResult(score.CompareTo(rival));
            RestoreAfterPulseArena();
            Hud.ShowPulseArenaResults(score, rival, leader?.Name ?? "Akadémia", pulseShots, pulseHits);
        }

        private bool AreSoloPulseTeammates(PulseFighter first, PulseFighter second) =>
            pulseSoloRounds != null && first.Slot % 2 == second.Slot % 2;

        private void UpdateSoloPulseRounds()
        {
            var rounds = pulseSoloRounds;
            int blueLiving = 0, amberLiving = 0, blueShield = 0, amberShield = 0;
            foreach (var fighter in pulseFighters)
            {
                if (fighter.IsOut) continue;
                if (fighter.Slot % 2 == 0) { blueLiving++; blueShield += fighter.Shield; }
                else { amberLiving++; amberShield += fighter.Shield; }
            }

            switch (rounds.Update(pulseClock, blueLiving, amberLiving, blueShield, amberShield))
            {
                case PulseTeamTransition.Scored:
                    Audio?.ArenaRoundResult(rounds.RoundWinner == 0 ? 1 : rounds.RoundWinner == 1 ? -1 : 0);
                    break;
                case PulseTeamTransition.NextRound:
                    foreach (var fighter in pulseFighters) PlacePulseFighter(fighter);
                    ResetPulseBots();
                    pulseShotQueued = jumpQueued = false;
                    pulseViewReady = false;
                    break;
                case PulseTeamTransition.Finished:
                    Audio?.ArenaRoundResult(rounds.Winner == 0 ? 1 : rounds.Winner == 1 ? -1 : 0);
                    RestoreAfterPulseArena();
                    Hud.ShowSoloPulseTeamResults(rounds.BlueScore, rounds.AmberScore, rounds.Winner,
                        pulseShots, pulseHits, pulseFighters[2].Name);
                    break;
            }
        }

        private PulseFighter PulseLeader()
        {
            if (pulseFighters == null) return null;
            var best = pulseFighters[1];
            for (int i = 2; i < pulseFighters.Length; i++)
                if (pulseFighters[i].Score > best.Score) best = pulseFighters[i];
            return best;
        }

        private void BuildPulseFighters()
        {
            BuildPulseContacts();
            pulseFighters = new PulseFighter[4];
            pulsePlayer = pulseFighters[0] = new PulseFighter { Name = Profile.DisplayName, Actor = offline.transform,
                Body = offlineController, Avatar = offlineAvatar, Slot = 0, Bolt = BuildPulseBolt(new Color(.32f, .85f, 1f)) };
            string[] roster = { "npc-nela", "npc-klara", "npc-viktor" };
            Color[] colors = { new Color(1f, .58f, .23f), new Color(.92f, .47f, .73f), new Color(.72f, .55f, 1f) };
            for (int i = 1; i < pulseFighters.Length; i++)
            {
                var resident = CampusResidents.Find(roster[i - 1]);
                var actor = new GameObject("Pulse rival / " + resident.Name);
                actor.transform.SetParent(pulseStage.Root.transform, false);
                var controller = actor.AddComponent<CharacterController>();
                ExplorerPhysics.Configure(controller);
                var avatar = AvatarFactory.Create(resident.Name, resident.Appearance.Copy());
                avatar.transform.SetParent(actor.transform, false);
                avatar.SetNameVisible(Save.Options.ShowNames);
                pulseFighters[i] = new PulseFighter { Name = resident.Name, Actor = actor.transform,
                    Body = controller, Avatar = avatar, Slot = i, Bolt = BuildPulseBolt(colors[i - 1]),
                    SpawnHalo = BuildPulseSpawnHalo(actor.transform),
                    TeamMarker = pulseStage.TeamMode ? CreatePulseTeamMarker(avatar.transform, i % 2 == 0) : null };
            }
        }

        private LineRenderer BuildPulseBolt(Color color)
        {
            var root = new GameObject("Pulse trail");
            root.transform.SetParent(pulseStage.Root.transform, false);
            var line = root.AddComponent<LineRenderer>();
            line.sharedMaterial = LumenMaterials.Get("arena pulse " + ColorUtility.ToHtmlStringRGB(color), color, 0, .65f, 1.5f);
            line.positionCount = 2;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.startWidth = .10f;
            line.endWidth = .045f;
            line.numCapVertices = 2;
            line.enabled = false;
            return line;
        }

        private static void StylePulseBolt(LineRenderer line, int weapon)
        {
            Color color = PulseEmitter.Get(weapon).Color;
            line.sharedMaterial = LumenMaterials.Get("arena pulse " + ColorUtility.ToHtmlStringRGB(color), color, 0, .65f, 1.5f);
            line.startWidth = weapon switch { 1 => .069f, 2 => .15f, 3 => .078f, 4 => .19f, _ => .10f };
            line.endWidth = line.startWidth * .45f;
        }

        private void PlacePulseFighter(PulseFighter fighter)
        {
            fighter.Shield = PulseShield;
            fighter.Charge = fighter.Emitter.Capacity;
            fighter.Eliminated = false;
            fighter.RecoverAt = fighter.ReloadAt = fighter.GuardUntil = 0;
            float start = pulseSoloRounds?.Phase == PulseTeamPhase.Countdown ? pulseSoloRounds.Deadline : Mathf.Max(0, pulseClock);
            fighter.SafeUntil = start + 1.25f;
            fighter.ReadyAt = start + (fighter.Slot == 0 ? 0 : .75f + fighter.Slot * .17f);
            var spawn = pulseStage.SafeSpawn(fighter.Slot);
            Vector3 heading = Vector3.ProjectOnPlane(pulseStage.Center - spawn, Vector3.up);
            Quaternion facing = Quaternion.LookRotation(heading);
            if (fighter == pulsePlayer)
            {
                TeleportOffline(spawn);
                yaw = facing.eulerAngles.y;
                pitch = 10;
                cameraDistance = 4.3f;
            }
            else
            {
                fighter.Body.enabled = false;
                fighter.Actor.position = spawn;
                fighter.Body.enabled = true;
            }
            fighter.Actor.rotation = facing;
            fighter.Avatar.SetVisible(fighter.Slot > 0 || !pulseFirstPerson);
            if (fighter.TeamMarker) fighter.TeamMarker.SetActive(true);
            if (fighter.SpawnHalo) ShowPulseSpawnHalo(fighter.SpawnHalo, fighter.SafeUntil - pulseClock, Save.Options.ReduceMotion);
            fighter.Bolt.enabled = false;
        }

        public void QueuePulseArenaShot()
        {
            if (PulseArenaActive && Application.isFocused && !ModalOpen && !PhotoMode && !pulsePlayer.IsOut && PulseRoundPlayable)
                pulseShotQueued = true;
        }

        public void QueuePulseArenaReload()
        {
            if (!PulseArenaActive || !PulseRoundPlayable || ModalOpen || PhotoMode || pulsePlayer.IsOut) return;
            if (PulseArenaOnlineActive) { Online.RequestArenaReload(); return; }
            if (pulsePlayer.Charge < pulsePlayer.Emitter.Capacity && pulsePlayer.ReloadAt == 0)
                pulsePlayer.ReloadAt = pulseClock + pulsePlayer.Emitter.Reload;
        }

        private void UpdatePulseArena(float dt)
        {
            UpdateOnlinePulseArena(dt);
            if (!PulseArenaActive) return;
            if (Connected || SharedConnected && !PulseArenaOnlineActive || (VR && VR.OwnsCamera))
            {
                RestoreAfterPulseArena();
                return;
            }

            UpdatePulseCursor();
            pulseStage.PresentScenery(dt, Save.Options.ReduceMotion);
            if (PulseArenaTeamMode)
            {
                int blue = pulseSoloRounds?.BlueScore ?? Online.Arena.teamScoreA;
                int amber = pulseSoloRounds?.AmberScore ?? Online.Arena.teamScoreB;
                pulseStage.ShowCourtScore(blue, amber);
            }
            else pulseStage.ShowCourtScore(Mathf.Max(PulseArenaPlayerScore, PulseArenaLeaderScore), PulseWinScore);
            TickPulseContacts(Save.Options.ReduceMotion);
            if (ModalOpen || PhotoMode || !Application.isFocused)
            {
                pulseShotQueued = false;
                return;
            }
            if (PulseArenaOnlineActive) return;
            pulseClock += dt;
            if (pulseSoloRounds != null)
            {
                UpdateSoloPulseRounds();
                if (!PulseArenaActive) return;
            }
            else if (pulseClock >= PulseRoundSeconds)
            {
                FinishPulseArena();
                return;
            }

            foreach (var fighter in pulseFighters)
            {
                if (fighter.SpawnHalo)
                    ShowPulseSpawnHalo(fighter.SpawnHalo, fighter.IsOut ? 0f : fighter.SafeUntil - pulseClock, Save.Options.ReduceMotion);
                if (fighter.RecoverAt > 0 && pulseClock >= fighter.RecoverAt)
                {
                    PlacePulseFighter(fighter);
                    if (fighter.Slot > 0) ResetPulseBot(fighter.Slot);
                }
                if (fighter.ReloadAt > 0 && pulseClock >= fighter.ReloadAt)
                {
                    fighter.Charge = fighter.Emitter.Capacity;
                    fighter.ReloadAt = 0;
                }
                if (fighter.Bolt.enabled && fighter.BoltUntil <= pulseClock) fighter.Bolt.enabled = false;
            }
            int countdown = pulseSoloRounds == null ? Mathf.CeilToInt(-pulseClock)
                : pulseSoloRounds.Phase == PulseTeamPhase.Countdown ? Mathf.CeilToInt(PulseArenaTimeLeft) : 0;
            PresentPulseAudio(pulseSoloRounds?.Round ?? 1, countdown, PulseRoundPlayable, pulsePlayer.ReloadAt > 0);
        }

        private void PresentPulseAudio(int round, int countdown, bool started, bool reloading)
        {
            if (countdown != pulseAudioCount && countdown is >= 1 and <= 3)
                Audio?.ArenaCountdown(countdown);
            pulseAudioCount = countdown;
            if (started && round > pulseAudioRound)
            {
                pulseAudioRound = round;
                Audio?.ArenaRoundStart();
            }
            if (reloading && !pulseAudioReloading) Audio?.ArenaReload();
            pulseAudioReloading = reloading;
        }

        private bool PulseCursorDesired => PulseArenaActive && !ModalOpen && !PhotoMode &&
            Application.isFocused && (Touch == null || !Touch.Requested) && Mouse.current != null;

        private void ReadPulseArenaTrigger(Mouse mouse, Gamepad gamepad)
        {
            if (!PulseArenaActive || PhotoMode) return;
            if ((!ModalOpen || Hud.FeaturePanel == "PULSE-PAUSE") && Keyboard.current != null && Keyboard.current.vKey.wasPressedThisFrame)
                TogglePulseArenaView();
            if (ModalOpen) return;
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame) QueuePulseArenaReload();
            if (gamepad != null && gamepad.rightTrigger.wasPressedThisFrame) QueuePulseArenaShot();
            if (!PulseCursorDesired || mouse == null || !mouse.leftButton.wasPressedThisFrame) return;
            if (Cursor.lockState == CursorLockMode.Locked || EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject())
            {
                UpdatePulseCursor(true);
                QueuePulseArenaShot();
            }
        }

        private void UpdatePulseCursor(bool engage = false)
        {
            if (PulseCursorDesired)
            {
                if (engage && Cursor.lockState != CursorLockMode.Locked) Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = Cursor.lockState != CursorLockMode.Locked;
            }
            else if (Cursor.lockState == CursorLockMode.Locked) Cursor.lockState = CursorLockMode.None;
            if (!PulseCursorDesired) Cursor.visible = true;
        }

        private void FireQueuedPulse()
        {
            if (!pulseShotQueued) return;
            pulseShotQueued = false;
            if (!PulseArenaActive || !PulseRoundPlayable || ModalOpen || PhotoMode || pulsePlayer.IsOut || !ViewCamera) return;
            Ray cameraRay = PulseAimRay();
            if (PulseArenaOnlineActive)
            {
                if (Time.unscaledTime < pulseLocalNextShot || PulseArenaTimeLeft <= 0 ||
                    !Online.RequestArenaShot(yaw, pitch)) return;
                pulseLocalNextShot = Time.unscaledTime + pulsePlayer.Emitter.Cadence;
                Vector3 endpoint = cameraRay.GetPoint(pulsePlayer.Emitter.Range);
                Vector3 muzzle = pulsePlayer.Chest + offline.transform.right * .35f;
                TracePulseContact(muzzle, ref endpoint);
                DrawPulseBolt(pulsePlayer, muzzle, endpoint);
                SignalPulseViewShot();
                Audio?.ArenaPulse(true, pulsePlayer.Weapon);
                return;
            }
            FirePulse(pulsePlayer, cameraRay);
        }

        private bool PulseCanFire(PulseFighter fighter) => PulseRoundPlayable && !fighter.IsOut &&
            pulseClock >= fighter.ReadyAt && fighter.Charge > 0 && fighter.ReloadAt <= 0;

        private void FirePulse(PulseFighter shooter, Ray ray)
        {
            if (!PulseCanFire(shooter)) return;
            var emitter = shooter.Emitter;
            shooter.ReadyAt = pulseClock + (shooter == pulsePlayer ? emitter.Cadence :
                (.44f + emitter.Cadence * .65f + shooter.Slot * .08f) * PulseBotCadenceScale);
            if (--shooter.Charge == 0) shooter.ReloadAt = pulseClock + emitter.Reload;
            if (shooter == pulsePlayer) pulseShots++;

            float nearest = PulseObstacleDistance(ray, emitter.Range);
            PulseFighter target = null;
            foreach (var fighter in pulseFighters)
            {
                if (fighter == shooter || fighter.IsOut) continue;
                if (PulseBodyHit(ray, fighter.Actor.position, nearest, out float distance))
                {
                    nearest = distance;
                    target = fighter;
                }
            }

            Vector3 muzzle = shooter.Chest + shooter.Actor.right * .35f;
            Vector3 end = ray.GetPoint(nearest);
            if (pulseStage.BlocksSegment(muzzle, end))
            {
                target = null;
                Vector3 offset = end - muzzle;
                if (offset.sqrMagnitude > .001f)
                {
                    var muzzleRay = new Ray(muzzle, offset.normalized);
                    end = muzzleRay.GetPoint(PulseObstacleDistance(muzzleRay, offset.magnitude));
                }
            }

            if (TracePulseContact(muzzle, ref end, target == null ? PulseSurfaceTolerance : 0f)) target = null;
            DrawPulseBolt(shooter, muzzle, end);
            if (shooter == pulsePlayer) SignalPulseViewShot();
            if (shooter == pulsePlayer || (shooter.Actor.position - pulsePlayer.Actor.position).sqrMagnitude < 144f)
                Audio?.ArenaPulse(shooter == pulsePlayer, shooter.Weapon);
            if (target != null && ApplyPulseHit(shooter, target))
                PresentPulseContact(end, (muzzle - end).normalized, target.Shield == 0 ? PulseContact.Break : PulseContact.Shield);
        }

        private void DrawPulseBolt(PulseFighter shooter, Vector3 start, Vector3 end)
        {
            shooter.Bolt.SetPosition(0, start);
            shooter.Bolt.SetPosition(1, end);
            shooter.Bolt.enabled = true;
            shooter.BoltUntil = pulseClock + PulseBoltTime;
        }

        private float PulseObstacleDistance(Ray ray, float maximum)
        {
            if (!pulseStage.BlocksSegment(ray.origin, ray.GetPoint(maximum))) return maximum;
            float low = 0, high = maximum;
            for (int i = 0; i < 10; i++)
            {
                float middle = (low + high) * .5f;
                if (pulseStage.BlocksSegment(ray.origin, ray.GetPoint(middle))) high = middle;
                else low = middle;
            }
            return low;
        }

        private bool ApplyPulseHit(PulseFighter shooter, PulseFighter target)
        {
            if (target.SafeUntil > pulseClock || AreSoloPulseTeammates(shooter, target)) return false;
            target.Shield = Mathf.Max(0, target.Shield - shooter.Emitter.Damage);
            bool broken = target.Shield == 0;
            if (shooter == pulsePlayer)
            {
                pulseHits++;
                PresentPulseTag(false, broken);
            }
            if (target == pulsePlayer) PresentPulseTag(true, broken, shooter.Actor.position);
            if (target.Slot == 2 && target.Shield == 1) target.GuardUntil = pulseClock + 1.4f;
            if (target.Shield > 0) return true;
            target.ReloadAt = 0;
            if (pulseSoloRounds != null) target.Eliminated = true;
            else target.RecoverAt = pulseClock + 1.8f;
            target.Body.enabled = false;
            target.Avatar.SetVisible(false);
            if (target.TeamMarker) target.TeamMarker.SetActive(false);
            target.Bolt.enabled = false;
            shooter.Score++;
            if (pulseSoloRounds != null) UpdateSoloPulseRounds();
            else if (shooter.Score >= PulseWinScore) FinishPulseArena();
            return true;
        }

        private void PresentPulseTag(bool incoming, bool broken, Vector3? source = null)
        {
            if (incoming)
            {
                pulseTakenUntil = pulseClock + (broken ? .74f : .53f);
                pulseDamageSourceKnown = source.HasValue;
                if (source.HasValue) pulseDamageSource = source.Value;
            }
            else
            {
                pulseHitUntil = pulseClock + (broken ? .40f : .26f);
                if (broken) pulseBreakUntil = pulseClock + .40f;
            }
            if (broken) Audio?.ArenaShieldBreak(incoming);
            else Audio?.ArenaTag(incoming);
        }

        private static bool PulseBodyHit(Ray ray, Vector3 feet, float maximum, out float distance)
        {
            distance = maximum;
            bool hit = false;
            for (int i = 0; i < 3; i++)
            {
                Vector3 center = feet + Vector3.up * (.58f + i * .38f);
                Vector3 relative = center - ray.origin;
                float along = Vector3.Dot(relative, ray.direction);
                float squared = relative.sqrMagnitude - along * along;
                const float radiusSquared = .43f * .43f;
                if (squared > radiusSquared) continue;
                float entry = Mathf.Max(0, along - Mathf.Sqrt(radiusSquared - squared));
                if (along < 0 || entry >= distance) continue;
                distance = entry;
                hit = true;
            }
            return hit;
        }
    }
}
