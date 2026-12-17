using System;
using System.Collections.Generic;
using System.Linq;
using Lumen.Content;
using Lumen.Core;
using Lumen.Networking;
using Lumen.World;
using UnityEngine;
using UnityEngine.InputSystem;
using RenderMode = Lumen.Graphics.RenderMode;

namespace Lumen.Runtime
{
    public sealed partial class LumenGame : MonoBehaviour
    {
        internal const string TutorialPavilionStation = "section-math";
        internal const string TutorialLibraryStation = "study-library";
        private const string AcademyWelcomeNotice = "Numerion · ďalší cieľ nájdeš v ponuke.";
        private const string AvatarReadyNotice = "Tvoja postava je pripravená. Vyraz objavovať.";
        public GameObject ExplorerPrefab;
        public GameSave Save { get; private set; }
        public PlayerProfile Profile => Save.Profile;
        public LearningService Learning { get; private set; }
        public ContentCatalog Catalog { get; private set; }
        public NetworkSession Session { get; private set; }
        public Lumen.Graphics.GraphicsController Graphics { get; private set; }
        public LumenHud Hud { get; private set; }
        public LumenTouchControls Touch { get; private set; }
        public NativeVRRuntime VR { get; private set; }
        public Camera ViewCamera { get; private set; }
        public bool ModalOpen => Hud != null && Hud.ModalOpen;
        public bool Connected => Session != null && Session.LocalPlayer != null;
        public Vector3 PlayerPosition => Connected ? Session.LocalPlayer.transform.position : offline.transform.position;
        public float PlayerYaw => Connected ? Session.LocalPlayer.transform.eulerAngles.y : offline != null ? offline.transform.eulerAngles.y : yaw;
        public InteractiveStation Target { get; private set; }
        public bool PhotoMode => Graphics != null && Graphics.IsPhotoMode;
        public float CourseSeconds { get; private set; }
        public int CourseCheckpoint { get; private set; }
        public bool CourseActive { get; private set; }
        public string Toast { get; private set; } = AcademyWelcomeNotice;
        public bool OnlineQuestion { get; private set; }
        public Question CurrentQuestion { get; private set; }
        public Subject CurrentSubject { get; private set; }
        private WorldLayout world;
        private GameObject offline;
        private CharacterController offlineController;
        private AvatarVisual offlineAvatar;
        private Transform offlineVisualRoot;
        private Vector3 previousLocalFixedPosition;
        private Quaternion previousLocalFixedRotation;
        private bool localFixedPoseReady;
        private StationFocus stationFocus;
        private Transform pet;
        private Vector3 offlineVelocity;
        private float offlineGroundSpeed, offlineLandingSpeed;
        private bool offlineGrounded = true;
        private const float AcademyArrivalPitch = 5f, AcademyArrivalDistance = 9.7f;
        private float yaw = 180, pitch = AcademyArrivalPitch, cameraDistance = AcademyArrivalDistance, saveTimer, toastUntil, courseFall;
        private bool headless;
        private bool jumpQueued, wasOnline;
        private int pendingOnlineChoice = -1;
        private float onlineQuestionDeadline;
        private Vector3 tutorialLastPosition;
        private float tutorialJumpUntil, tutorialJumpY;
        private Vector3 lastOnlinePosition;
        private float nextSharedBeaconRequest;
        private readonly Dictionary<NetworkExplorer, AvatarVisual> peers = new Dictionary<NetworkExplorer, AvatarVisual>();
        private readonly HashSet<string> acceptedNetworkAnswers = new HashSet<string>();
        private readonly ExplorerCameraCollision cameraCollision = new ExplorerCameraCollision();
        private Vector3 cameraFocus;
        private float cameraYaw, cameraPitch;
        private bool cameraReady;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBoot()
        {
            if (FindFirstObjectByType<LumenGame>() == null)
            {
                var go = new GameObject("Numerion Academy");
                go.AddComponent<LumenGame>();
            }
        }

        private void Awake()
        {
            headless = Application.isBatchMode && Environment.GetCommandLineArgs().Any(a => a == "-lumen-server" || a == "-lumen-smoke");
            Catalog = UnityCurriculum.Current.Catalog;
            Learning = new LearningService(Catalog);
            Save = headless ? new GameSave() : ProfileStore.Load(); Save.Options ??= new GameOptions(); Save.Options.Normalize(); NativePerformance.Apply(Save);
            if (!headless && !Application.isEditor && Display.main.systemWidth > 0)
                Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
            Time.fixedDeltaTime = 1f / 60; Time.maximumDeltaTime = .15f;
            world = AcademyWorld.Build(headless);
            Session = new GameObject("LUMEN Network · 60 Hz").AddComponent<NetworkSession>();
            ExplorerPrefab ??= Resources.Load<GameObject>("Generated/Explorer");
            if (ExplorerPrefab != null) Session.Configure(ExplorerPrefab, 60, world.SpawnPosition);
            else Debug.LogError("Chýba sieťový prefab. Spusti Numerion > Prepare Academy v Editore.");
            var beacons = world.Collectibles.Where(c => c.IsBeacon).ToArray();
            if (beacons.Length > 0) Session.ConfigureBeacons(beacons.Select(c => c.transform.position).ToArray());
            if (world.ParkourPlatforms.Count > 0) Session.ConfigureCourse(world.ParkourPlatforms.ToArray());
            Session.LocalPlayerReady += AttachLocalPlayer;
            Session.StatusChanged += Notify;
            Session.BeaconCollected += (index, name, total) => Notify($"{name} rozsvietil maják · {total / 10}/{beacons.Length}");
            NetworkExplorer.Spawned += AddPeer;
            NetworkExplorer.Despawned += RemovePeer;
            if (headless) { Session.TryStartFromCommandLine(); return; }

            offline = new GameObject("Solo explorer"); offline.transform.position = world.SpawnPosition;
            offline.transform.rotation = Quaternion.Euler(0, yaw, 0);
            offlineController = offline.AddComponent<CharacterController>();
            ExplorerPhysics.Configure(offlineController);
            offlineVisualRoot = new GameObject("Local explorer presentation").transform;
            offlineVisualRoot.SetParent(offline.transform, false);
            offlineAvatar = AvatarFactory.Create(Profile.DisplayName, Appearance());
            offlineAvatar.transform.SetParent(offlineVisualRoot, false);
            offlineAvatar.ConfigureCompanionWorld();
            offlineAvatar.SetNameVisible(false);
            NpcMentorMotion.BindAll(offline.transform);
            stationFocus = StationFocus.Create();
            var cameraGo = new GameObject("Lumen Camera"); cameraGo.tag = "MainCamera";
            ViewCamera = cameraGo.AddComponent<Camera>(); ViewCamera.fieldOfView = Save.Options.FieldOfView;
            ViewCamera.nearClipPlane = .07f; ViewCamera.farClipPlane = 450;
            cameraGo.AddComponent<AudioListener>();
            Graphics = Lumen.Graphics.GraphicsController.Create(ViewCamera);
            Hud = gameObject.AddComponent<LumenHud>(); Hud.Initialize(this);
            Touch=gameObject.AddComponent<LumenTouchControls>();Touch.Initialize(this);
            VR = gameObject.AddComponent<NativeVRRuntime>(); VR.Initialize(this);
            InitializeSharedAcademy();
            InitializeOptions();
            toastUntil = Time.unscaledTime + 7;
            VR.ActiveChanged += active => {
                offlineAvatar?.SetVisible(!active);
                foreach (var pair in peers) if (pair.Key != null && pair.Key.IsOwner && pair.Value != null) pair.Value.SetVisible(!active);
            };
            UpdateCamera(1);
            tutorialLastPosition = world.SpawnPosition;
            if (!Environment.GetCommandLineArgs().Any(a => a.StartsWith("-lumen-smoke") || a == "-lumen-graphics-smoke" || a == "-lumen-skip-menu" || a == "-lumen-host" || a == "-lumen-connect")) Hud.ShowTitle();
            Session.TryStartFromCommandLine();
        }

        private void Update()
        {
            if (headless) return;
            Touch?.SetInputAllowed(Application.isFocused&&!ModalOpen&&!PhotoMode&&!(VR!=null&&VR.OwnsCamera));
            Vector2 touchLook=Touch?Touch.ConsumeLookDelta():Vector2.zero;
            bool touchJump=Touch&&Touch.ConsumeJump(),touchInteract=Touch&&Touch.ConsumeInteract();
            bool touchRecenter=Touch&&Touch.ConsumeCameraRecenter();
            if (Touch && Touch.ConsumePulseArenaReload()) QueuePulseArenaReload();
            float dt = Mathf.Min(Time.deltaTime, .1f);
            var keyboard = Keyboard.current;
            if (onlineQuestionDeadline > 0 && Time.unscaledTime > onlineQuestionDeadline) { onlineQuestionDeadline = 0; Hud.CloseModal(); Notify("Server neodpovedá. Otázku môžeš otvoriť znova; odmeny sa neduplikujú."); }
            if (Connected) { lastOnlinePosition = Session.LocalPlayer.transform.position; wasOnline = true; }
            else if (wasOnline) { wasOnline = false; offline.SetActive(true); TeleportOffline(lastOnlinePosition); NpcMentorMotion.BindAll(offline.transform); CourseActive = false; Notify("Spojenie sa ukončilo. Pokračuješ v sólo svete."); }
            RaceFrame();
            UpdatePulseArena(dt);
            if (!ModalOpen && !PhotoMode) jumpQueued |= keyboard != null && keyboard.spaceKey.wasPressedThisFrame;
            if(!ModalOpen&&!PhotoMode)jumpQueued|=touchJump;
            if(touchInteract&&!ModalOpen&&!PhotoMode)Interact();
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) Hud.ToggleMenu();
            if (RaceActive && !ModalOpen && keyboard != null && keyboard.eKey.wasPressedThisFrame) UseRaceItem();
            if (!RaceActive && !PulseArenaActive && keyboard != null && keyboard.mKey.wasPressedThisFrame && (!ModalOpen || Hud.FeaturePanel is "MAP" or "WILD-MAP")) Hud.ToggleMap();
            if (!RaceActive && !PulseArenaActive && keyboard != null && !ModalOpen && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)) Hud.ShowChat();
            if (!RaceActive && !PulseArenaActive && !ModalOpen && keyboard != null)
            {
                if (keyboard.eKey.wasPressedThisFrame) Interact();
                if (keyboard.kKey.wasPressedThisFrame) Hud.ShowSchoolStudy();
                if (keyboard.jKey.wasPressedThisFrame)
                {
                    if (WildWorldActive) Hud.ShowWildWorld();
                    else Hud.ShowQuestJournal();
                }
                if (keyboard.pKey.wasPressedThisFrame) Hud.ShowPetCare();
                if (keyboard.bKey.wasPressedThisFrame) Hud.ShowEmotes();
            }
            var mouse = Mouse.current;
            ReadPulseArenaTrigger(mouse, Gamepad.current);
            float minimumPitch = PulseArenaActive ? -28 : 4;
            float maximumPitch = PulseArenaActive ? 58 : 65;
            if(!RaceActive&&!ModalOpen&&!PhotoMode&&!(VR!=null&&VR.OwnsCamera))
            {
                if (touchRecenter && !PulseArenaActive) RecenterTouchCamera();
                yaw+=touchLook.x*.16f*Save.Options.MouseSensitivity;
                pitch=Mathf.Clamp(pitch-touchLook.y*.12f*Save.Options.MouseSensitivity*(Save.Options.InvertCamera?-1:1),minimumPitch,maximumPitch);
            }
            if (!RaceActive && !ModalOpen && !PhotoMode && !(VR != null && VR.OwnsCamera) && mouse != null
                && (mouse.rightButton.isPressed || PulseArenaActive && Cursor.lockState == CursorLockMode.Locked))
            {
                Vector2 delta = mouse.delta.ReadValue(); yaw += delta.x * .16f * Save.Options.MouseSensitivity;
                pitch = Mathf.Clamp(pitch - delta.y * .12f * Save.Options.MouseSensitivity * (Save.Options.InvertCamera ? -1 : 1), minimumPitch, maximumPitch);
            }
            if (!RaceActive && !PulseArenaActive && !ModalOpen && mouse != null) cameraDistance = Mathf.Clamp(cameraDistance - mouse.scroll.ReadValue().y * .004f, 3, 11);
            if (Gamepad.current != null && !ModalOpen)
            {
                if (!RaceActive && !(VR != null && VR.OwnsCamera)) {
                    var look = Gamepad.current.rightStick.ReadValue(); yaw += look.x * 125 * dt;
                    pitch = Mathf.Clamp(pitch - look.y * 80 * dt * (Save.Options.InvertCamera ? -1 : 1), minimumPitch, maximumPitch);
                }
                if (Gamepad.current.buttonWest.wasPressedThisFrame)
                {
                    if (PulseArenaActive) QueuePulseArenaReload();
                    else Interact();
                }
                if (!PhotoMode) jumpQueued |= Gamepad.current.buttonSouth.wasPressedThisFrame;
            }
            if (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame) Hud.ToggleMenu();
            WorldAnimation.Frozen = PhotoMode || Save.Options.ReduceMotion;
            if (!Connected && offlineAvatar)
            {
                offlineAvatar.TickTravel(dt, offlineGroundSpeed, offlineGrounded, offlineVelocity.y, offlineLandingSpeed);
                offlineLandingSpeed = 0;
            }
            UpdateWorld(dt);
            UpdateSharedAcademy(dt);
            if (toastUntil > 0 && Time.unscaledTime > toastUntil) { Toast = ""; toastUntil = 0; }
            saveTimer += dt; if (saveTimer > 20) { saveTimer = 0; ProfileStore.Save(Save); }
            Hud.Refresh();
        }

        private void FixedUpdate()
        {
            if (headless || offline == null) return;
            if (!Connected && !offline.activeSelf) { offline.SetActive(true); TeleportOffline(wasOnline ? lastOnlinePosition : world.SpawnPosition); }
            if (PhotoMode) { if (Connected) Session.LocalPlayer.SetInput(Vector2.zero, yaw, false); jumpQueued = false; return; }
            previousLocalFixedPosition = offline.transform.position;
            previousLocalFixedRotation = offline.transform.rotation;
            localFixedPoseReady = !Connected;
            Vector2 move = Vector2.zero; bool jump = false, sprint = false;
            bool xrJump = VR != null && VR.ConsumeJump();
            if (!ModalOpen && !PhotoMode)
            {
                var k = Keyboard.current;
                if (k != null)
                {
                    move = new Vector2((k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0),
                        (k.wKey.isPressed || k.upArrowKey.isPressed ? 1 : 0) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1 : 0));
                    sprint = k.leftShiftKey.isPressed;
                }
                if (Gamepad.current != null) { move += Gamepad.current.leftStick.ReadValue(); sprint |= Gamepad.current.leftStickButton.isPressed; }
                if(Touch){move+=Touch.Move;sprint|=Touch.Sprint;}
                jump = jumpQueued;
                if (VR != null && VR.Active) {
                    move += VR.Move; yaw = VR.HeadYaw; jump |= xrJump; sprint = false;
                    if (!VR.HeadTracked) { move = Vector2.zero; jump = false; }
                }
            }
            jumpQueued = false;
            move = Vector2.ClampMagnitude(move, 1);
            if (RaceActive) { RaceFixedTick(move, jump); return; }
            if (PulseArenaActive)
            {
                if (ModalOpen || !Application.isFocused || !PulseRoundPlayable) return;
                if (!PulseArenaOnlineActive) TickPulseBots(Time.fixedDeltaTime);
                sprint = false;
                if (!PulseArenaActive || pulsePlayer.IsOut) return;
            }
            if (jump && !PulseArenaActive && Save.Tutorial.Active) { tutorialJumpUntil = Time.unscaledTime + 1.5f; tutorialJumpY = PlayerPosition.y; }
            if (Connected) { Session.LocalPlayer.SetInput(move, yaw, jump, sprint); return; }
            bool grounded = offlineController.isGrounded;
            if (grounded && offlineVelocity.y < 0) offlineVelocity.y = -2;
            if (jump && grounded)
            {
                offlineVelocity.y = 7;
                Audio?.TravelJump();
            }
            offlineVelocity.y = Mathf.Max(ExplorerPhysics.TerminalSpeed, offlineVelocity.y - 22 * Time.fixedDeltaTime);
            Vector3 forward = Quaternion.Euler(0, yaw, 0) * new Vector3(move.x, 0, move.y);
            Vector3 beforeMove = offline.transform.position;
            var contacts = offlineController.Move((forward * (sprint ? 7.8f : 5.4f) + offlineVelocity) * Time.fixedDeltaTime);
            Vector3 displacement = offline.transform.position - beforeMove;
            offlineGroundSpeed = new Vector2(displacement.x, displacement.z).magnitude / Time.fixedDeltaTime;
            offlineGrounded = offlineController.isGrounded || (contacts & CollisionFlags.Below) != 0;
            if (!grounded && offlineGrounded)
            {
                offlineLandingSpeed = Mathf.Max(offlineLandingSpeed, -offlineVelocity.y);
                if (!ModalOpen) Audio?.TravelLand(offline.transform.position, -offlineVelocity.y);
            }
            offlineVelocity.y = ExplorerPhysics.ResolveVerticalSpeed(offlineVelocity.y, contacts, offlineGrounded);
            if (PulseArenaActive) offline.transform.rotation = Quaternion.Euler(0, yaw, 0);
            else if (forward.sqrMagnitude > .01f) offline.transform.rotation = Quaternion.Slerp(offline.transform.rotation, Quaternion.LookRotation(forward), .2f);
            if (offline.transform.position.y < -12)
            {
                if (PulseArenaActive)
                {
                    var self = Online?.LocalArenaPlayer;
                    if (PulseArenaOnlineActive && self != null) TeleportOffline(new Vector3(self.x, self.y, self.z));
                    else PlacePulseFighter(pulsePlayer);
                    return;
                }
                if (TryReturnToWildWorldAfterFall()) return;
                if (SharedConnected) RequestSharedRespawn("spawn", -1, world.SpawnPosition);
                else TeleportOffline(world.SpawnPosition);
            }
        }

        private void RecenterTouchCamera()
        {
            if (ModalOpen || PhotoMode || (VR != null && VR.OwnsCamera)) return;
            Transform actor = Connected ? Session.LocalPlayer?.transform : offline ? offline.transform : null;
            if (!actor) return;
            yaw = actor.eulerAngles.y; pitch = 24;
        }

        private void LateUpdate()
        {
            PresentLocalMovement();
            if (headless || !ViewCamera || !offline || PhotoMode || (VR != null && VR.OwnsCamera))
            {
                cameraReady = false;
                return;
            }
            UpdateCamera(Mathf.Min(Time.unscaledDeltaTime, .1f));
            FireQueuedPulse();
        }

        private Vector3 LocalRenderPosition => offlineVisualRoot ? offlineVisualRoot.position : PlayerPosition;

        private void PresentLocalMovement()
        {
            if (!offlineVisualRoot || !offline.activeSelf) return;
            if (!localFixedPoseReady || PhotoMode || raceRescueFlying || (VR != null && VR.OwnsCamera))
            {
                offlineVisualRoot.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                return;
            }
            float alpha = Mathf.Clamp01((float)((Time.timeAsDouble - Time.fixedTimeAsDouble) / Time.fixedDeltaTime));
            var actor = offline.transform;
            offlineVisualRoot.SetPositionAndRotation(Vector3.Lerp(previousLocalFixedPosition, actor.position, alpha),
                Quaternion.Slerp(previousLocalFixedRotation, actor.rotation, alpha));
        }

        private void UpdateCamera(float dt)
        {
            if (PulseArenaActive) { UpdatePulseView(dt); return; }
            var pivot = (Connected ? Session.LocalPlayer.RenderPosition : LocalRenderPosition) + Vector3.up * 1.35f;
            bool cut = !cameraReady || dt >= .9f || (cameraFocus - pivot).sqrMagnitude > 36f;
            float blend = cut ? 1f : 1f - Mathf.Exp(-(RaceActive ? 13f : 20f) * dt);
            cameraFocus = Vector3.Lerp(cameraFocus, pivot, blend);
            cameraYaw = cut ? yaw : Mathf.LerpAngle(cameraYaw, yaw, blend);
            cameraPitch = Mathf.Lerp(cameraPitch, pitch, blend);
            Vector3 orbit = Quaternion.Euler(cameraPitch, cameraYaw, 0) * Vector3.back * cameraDistance;
            Vector3 offset = cameraFocus - pivot + orbit;
            Transform rig = ViewCamera.transform;
            rig.position = cameraCollision.Resolve(pivot, offset, cut ? pivot + offset : rig.position,
                Connected ? Session.LocalPlayer.transform : offline.transform, dt);
            Vector3 look = (rig.position - pivot).sqrMagnitude < 1f ? pivot : cameraFocus;
            if ((look - rig.position).sqrMagnitude > .0001f) rig.LookAt(look);
            cameraReady = true;
        }

        private void UpdateWorld(float dt)
        {
            UpdateWildWorld(dt);
            if (PulseArenaActive)
            {
                Audio?.TickWorld(PlayerPosition, !ModalOpen && !PhotoMode, dt, false, false, false);
                Target = null;
                stationFocus?.Present(null, false, dt);
                return;
            }
            UpdateExpeditionJournal();
            Vector3 position = PlayerPosition;
            bool battling = HasActiveBattleScore();
            bool studying = Hud.FeaturePanel is "QUESTION" or "FIELD-QUESTION" or "FIELD-ANSWER"
                or "lesson" or "study-test" or "study-feedback" || battling && BattleQuestionOpen;
            Audio?.TickWorld(position, !ModalOpen && !PhotoMode, dt, studying, battling, RaceActive, inWilderness: WildWorldActive);
            if (RaceActive) { Target = null; stationFocus?.Present(null, false, dt); return; }
            if (Save.Tutorial.Active && !ModalOpen && !PhotoMode && !CourseActive && !WildWorldActive)
            {
                int previousStep = Save.Tutorial.Step;
                float distance = Vector2.Distance(new Vector2(position.x, position.z), new Vector2(tutorialLastPosition.x, tutorialLastPosition.z));
                Save.Tutorial.RecordWalkDistance(distance);
                if (Time.unscaledTime < tutorialJumpUntil && position.y > tutorialJumpY + .25f) Save.Tutorial.Jumped = true;
                if (Vector2.Distance(new Vector2(position.x, position.z), new Vector2(AcademyWorld.SectionPositions[0].x, AcademyWorld.SectionPositions[0].z)) < 11
                    && Mathf.Abs(position.y - AcademyWorld.SectionPositions[0].y) < 3) Save.Tutorial.VisitedPavilion = true;
                CheckTutorialCompletion();
                if (Save.Tutorial.Step != previousStep) ProfileStore.Save(Save);
            }
            tutorialLastPosition = position;
            Target = null; float closest = 4;
            foreach (var station in world.Stations)
            {
                float d = Vector3.Distance(position, station.transform.position);
                if (d < station.InteractionRadius && d < closest) { Target = station; closest = d; }
            }
            stationFocus?.Present(Target, !ModalOpen && !PhotoMode && !(VR != null && VR.OwnsCamera), dt);
            int beaconIndex = 0;
            foreach (var item in world.Collectibles)
            {
                if (item.IsBeacon)
                {
                    bool lit = SharedConnected ? (Online.Room.beaconsMask & (1 << beaconIndex)) != 0
                        : Connected && (Session.LocalPlayer.SharedBeaconsMask & (1UL << beaconIndex)) != 0;
                    item.SetCollected(lit);
                    if (!lit && (Connected || SharedConnected) && !ModalOpen && !PhotoMode && Vector3.Distance(position, item.transform.position) < 2.4f)
                    {
                        if (SharedConnected && Time.unscaledTime >= nextSharedBeaconRequest && !Online.Busy)
                        { nextSharedBeaconRequest = Time.unscaledTime + 1; Online.CollectBeacon(beaconIndex); }
                        else if (Connected) Session.LocalPlayer.TryCollectBeacon(beaconIndex);
                    }
                    beaconIndex++;
                }
                else if (!item.Collected && !ModalOpen && !PhotoMode && Vector3.Distance(position + Vector3.up, item.transform.position) < 1.6f)
                {
                    item.SetCollected(true);
                    if (Save.Collected.Contains(item.Id)) continue;
                    Save.Collected.Add(item.Id); Profile.Progress.XP += 10; Profile.Progress.Coins += item.Value;
                    Audio?.CrystalPickup();
                    Profile.Progress.PetXP += 2; Notify($"Prieskum · +10 XP · +{item.Value} mincí"); ProfileStore.Save(Save);
                }
                else if (!item.IsBeacon && Save.Collected.Contains(item.Id)) item.SetCollected(true);
            }
            foreach (var pair in peers)
                if (pair.Key != null && pair.Value != null && !PhotoMode) pair.Value.Tick(dt, pair.Key.Speed > .1f);
            if (CourseActive && (Connected || (!ModalOpen && !PhotoMode)))
            {
                CourseSeconds += dt;
                if (Connected) CourseCheckpoint = Session.LocalPlayer.CourseCheckpoint;
                else if (SharedConnected)
                {
                    var self = Online.Room.players.FirstOrDefault(peer => peer.id == Online.IdentityId);
                    if (self != null) CourseCheckpoint = Mathf.Max(0, self.courseCheckpoint);
                }
                else if (CourseCheckpoint + 1 < world.ParkourPlatforms.Count && Vector3.Distance(position, world.ParkourPlatforms[CourseCheckpoint + 1]) < 1.3f)
                    CourseCheckpoint++;
                if (!Connected && CourseCheckpoint == world.ParkourPlatforms.Count - 1) FinishCourse(CourseSeconds);
                if (position.y < -3 && !Connected) { courseFall += dt; if (courseFall > .3f) { CourseRespawn(); courseFall = 0; } }
            }
        }

        private void AddPeer(NetworkExplorer explorer)
        {
            if (headless) return;
            var avatar = AvatarFactory.Create(explorer.DisplayName, explorer.IsOwner ? Appearance() : Appearance(explorer.Appearance));
            avatar.transform.SetParent(explorer.transform, false); avatar.SetNameVisible(!explorer.IsOwner && Save.Options.ShowNames);
            explorer.AttachPresentation(avatar.transform);
            avatar.ConfigureCompanionWorld();
            peers[explorer] = avatar;
            if (explorer.IsOwner && VR != null && VR.Active) avatar.SetVisible(false);
            explorer.AppearanceChanged += () => { if (avatar != null) { avatar.SetName(explorer.DisplayName); avatar.ApplyAppearance(explorer.IsOwner ? Appearance() : Appearance(explorer.Appearance)); } };
        }
        private void RemovePeer(NetworkExplorer explorer) { if (peers.TryGetValue(explorer, out var avatar) && avatar != null) Destroy(avatar.gameObject); peers.Remove(explorer); }
        private void AttachLocalPlayer(NetworkExplorer explorer)
        {
            if (headless) return;
            offline?.SetActive(false);
            NpcMentorMotion.BindAll(explorer.transform);
            explorer.QuestionReceived += q =>
            {
                if (!OnlineQuestion || onlineQuestionDeadline <= 0 || q == null || q.Grade != Profile.Grade) return;
                onlineQuestionDeadline = 0;
                CurrentQuestion = q;
                Hud.ShowQuestion(q);
            };
            explorer.QuizAnswerReceived += result =>
            {
                if (!OnlineQuestion || onlineQuestionDeadline <= 0 || CurrentQuestion?.Grade != Profile.Grade) return;
                onlineQuestionDeadline = 0;
                bool freshAnswer = result.Accepted && CurrentQuestion != null && acceptedNetworkAnswers.Add(CurrentQuestion.Id);
                if (freshAnswer)
                {
                    Profile.Progress.ActiveQuestionId = CurrentQuestion.Id;
                    Profile.Progress.ActiveQuestionIsPractice = result.Practice || Profile.Progress.Attempts.Any(a => a.QuestionId == CurrentQuestion.Id);
                    var localResult = Learning.SubmitAnswer(Profile, CurrentQuestion.Id, pendingOnlineChoice, DateTime.UtcNow);
                    if (localResult.Accepted && !localResult.Practice)
                    {
                        Profile.Progress.XP += result.XpAwarded - localResult.XpAwarded;
                        Profile.Progress.Coins += result.CoinsAwarded - localResult.CoinsAwarded;
                        Profile.Progress.PetXP += result.PetXpAwarded - localResult.PetXpAwarded;
                        var attempt = Profile.Progress.Attempts.Last(); attempt.XpAwarded = result.XpAwarded;
                        attempt.CoinsAwarded = result.CoinsAwarded; attempt.PetXpAwarded = result.PetXpAwarded;
                    }
                    else if (localResult.Practice) { result.Practice = true; result.XpAwarded = result.CoinsAwarded = result.PetXpAwarded = 0; }
                    ProfileStore.Save(Save);
                }
                Hud.ShowAnswer(result);
                if (freshAnswer) RewardCompanionAnswer(result);
            };
            explorer.QuizError += message =>
            {
                if (!OnlineQuestion || onlineQuestionDeadline <= 0) return;
                onlineQuestionDeadline = 0;
                Hud.CloseModal();
                Notify(message);
            };
            explorer.CourseCompleted += FinishCourse;
        }
        public void Disconnect()
        {
            Vector3 position = PlayerPosition; Session.Disconnect(); offline.SetActive(true); TeleportOffline(position);
            CourseActive = false; Notify("Pokračuješ v sólo svete.");
        }
        public void Interact()
        {
            if (RaceActive) { UseRaceItem(); return; }
            if (PulseArenaActive && !PhotoMode) { QueuePulseArenaShot(); return; }
            if (PhotoMode) { Hud.ExitPhotoMode(); return; }
            if (Target == null) { Notify("Priblíž sa ku kiosku alebo otvor mapu klávesom M."); return; }
            switch (Target.Mode)
            {
                case "parkour": Hud.ShowRaceHub(); return;
                case "pets": Hud.ShowPets(); return;
                case AcademyWorld.ChronicleStationId:
                    if (FirstJourneyNeedsChronicle) Hud.ShowGuidedAcademyChronicle(); else Hud.ShowAcademyStory();
                    return;
                case "emote-shop":
                    if (FirstJourneyNeedsMarketChest) Hud.ShowFirstJourneyMarketChest(); else Hud.ShowAcademyShopFromStation();
                    return;
                case "customize": Hud.ShowProfile(false); return;
                case "coop": Hud.ShowMultiplayer(); return;
                case "expedition": InteractWithExpeditionStation(); return;
                case "arena": Hud.ShowArena(); return;
                case "companion-isle": InteractWithCompanionIsle(); return;
                case "target-range": Hud.ShowPulseArena(); return;
                case AcademyWorld.WildGateStationId: Hud.ShowWildWorld(); return;
                case "wild-world": InteractWithWildWorld(); return;
                case "school-directory": Hud.ShowSchoolStudy(); return;
                case "challenge":
                    var examTopic = CurriculumLabels.TrySchoolTopic(Target.Subject, out var schoolExam)
                        ? schoolExam : ParseSubject(Target.Subject);
                    if (Save.ActiveStudyTest is { Completed: false } exam && exam.Grade == Profile.Grade && exam.Subject == examTopic)
                        Hud.ShowStudyTest();
                    else BeginStudyTest(examTopic);
                    return;
                case "study-subject":
                    if (Target.Subject == "math") Hud.ShowStudy();
                    else if (CurriculumLabels.TrySchoolTopic(Target.Subject, out var schoolTopic)) Hud.ShowStudyTopic(schoolTopic);
                    else Hud.ShowSchoolStudy();
                    return;
                case "npc":
                    if (Target.Id == "npc-mira")
                    {
                        RecordFirstJourneyMira();
                        if (Save.Tutorial.Active) CheckTutorialCompletion();
                    }
                    Hud.ShowNpc(Target.Id); return;
                case "study":
                    var guide = Save.Tutorial;
                    if (Target.Id == TutorialLibraryStation && (FirstJourneyNeedsLibrary || (guide.Active
                        && (guide.Step == AcademyTutorial.LibraryStep || guide.Step == AcademyTutorial.TextbookStep))))
                    {
                        if (!guide.VisitedLibrary)
                        {
                            guide.VisitedLibrary = true;
                            ProfileStore.Save(Save);
                        }
                        Hud.ShowTutorialLibrary();
                    }
                    else if (Target.Id == TutorialLibraryStation) Hud.ShowSchoolStudy();
                    else Hud.ShowStudy();
                    return;
                case "artifacts": Hud.ShowArtifacts(); return;
                default: BeginQuiz(ParseSubject(Target.Subject)); return;
            }
        }
        public IReadOnlyList<Lesson> LessonsFor(int grade, Subject subject) => UnityCurriculum.ForTopic(subject).LessonsFor(grade, subject);
        public string TopicName(Subject subject) =>
            StudyCatalogFor(subject)?.Sections.FirstOrDefault(section => section.Subject == subject)?.Name ?? CurriculumLabels.SubjectName(subject);

        public void BeginQuiz(Subject subject)
        {
            if (Save.Tutorial.Active && !Save.Tutorial.OpenedQuiz)
            { Save.Tutorial.OpenedQuiz = true; ProfileStore.Save(Save); }
            CurrentQuestion = null; CurrentSubject = subject; OnlineQuestion = Connected;
            if (OnlineQuestion) { onlineQuestionDeadline = Time.unscaledTime + 8; Hud.ShowWaiting("Hostiteľ pripravuje otázku…"); Session.LocalPlayer.BeginQuiz(subject, Profile.AgeBand, Profile.Grade); }
            else { CurrentQuestion = Learning.BeginQuestion(Profile, subject, DateTime.UtcNow, true); Hud.ShowQuestion(CurrentQuestion); }
        }
        public void Answer(int option)
        {
            if (CurrentQuestion == null) return;
            if (OnlineQuestion && Connected) { pendingOnlineChoice = option; onlineQuestionDeadline = Time.unscaledTime + 8; Hud.ShowWaiting("Vyhodnocujeme odpoveď…"); Session.LocalPlayer.SubmitQuizAnswer(CurrentQuestion.Id, option); }
            else { var result = Learning.SubmitAnswer(Profile, CurrentQuestion.Id, option, DateTime.UtcNow); RewardCompanionAnswer(result); ProfileStore.Save(Save); Hud.ShowAnswer(result); }
        }
        public void ApplyProfile(string name, AgeBand age, int skin, int outfit, int hair, int accessory, int grade = 7)
        {
            if (!CanWearAccessory(accessory)) { Notify("Tento doplnok ešte nemáš odomknutý. Najprv ho získaj za herné mince."); return; }
            Profile.DisplayName = ProfileRules.CleanName(name); Profile.AgeBand = age;
            ChangeStudyGrade(grade);
            Profile.Appearance.SkinTone = skin; Profile.Appearance.OutfitColor = outfit;
            Profile.Appearance.HairStyle = hair; Profile.Appearance.Accessory = accessory;
            ProfileRules.Normalize(Profile);
            if (!Save.HasCreatedProfile && !Save.Purchases.Contains(PendingPrologue)) Save.Purchases.Add(PendingPrologue);
            Save.HasCreatedProfile = true;
            offlineAvatar.SetName(Profile.DisplayName); offlineAvatar.ApplyAppearance(Appearance());
            Session.SendAppearance(Profile.DisplayName, NetworkLook()); ProfileStore.Save(Save);
            Notify(AvatarReadyNotice);
        }
        public AvatarAppearance Appearance()
        {
            var appearance = Appearance(NetworkLook()); var equipped = Save.Companions.Equipped;
            appearance.Pet = equipped == null ? 0 : CompanionRules.Find(equipped.SpeciesId).Visual;
            appearance.PetGear = equipped?.Gear ?? 0; return appearance;
        }
        private AvatarAppearance Appearance(NetworkAppearance a) => new AvatarAppearance
        {
            SkinIndex = a.SkinTone, ColorIndex = a.OutfitColor, Hair = a.HairStyle,
            Accessory = WardrobeCatalog.SanitizeAppearance(a.Accessory), Hat = 0, Backpack = 0, Pet = 0
        };
        public NetworkAppearance NetworkLook() => new NetworkAppearance(Profile.Appearance.SkinTone, Profile.Appearance.OutfitColor, Profile.Appearance.HairStyle, Profile.Appearance.Accessory);
        public void StartCourse()
        {
            if (world.ParkourPlatforms.Count < 2) return;
            Hud.CloseModal(); CourseActive = true; CourseSeconds = 0; CourseCheckpoint = 0;
            if (Connected) Session.LocalPlayer.StartCourse();
            else if (SharedConnected) RequestSharedRespawn("course", 0, world.ParkourPlatforms[0] + Vector3.up * .1f);
            else TeleportOffline(world.ParkourPlatforms[0] + Vector3.up * .1f);
            Notify("Nebeská dráha · preskoč plošiny po poradí. R v menu vráti kontrolný bod.");
        }
        public void CourseRespawn()
        {
            if (!CourseActive) return;
            if (Connected) Session.LocalPlayer.ReturnToCheckpoint(CourseCheckpoint);
            else if (SharedConnected) RequestSharedRespawn("checkpoint", CourseCheckpoint,
                world.ParkourPlatforms[Mathf.Clamp(CourseCheckpoint, 0, world.ParkourPlatforms.Count - 1)] + Vector3.up * .1f);
            else TeleportOffline(world.ParkourPlatforms[Mathf.Clamp(CourseCheckpoint, 0, world.ParkourPlatforms.Count - 1)] + Vector3.up * .1f);
        }
        private void FinishCourse(float seconds)
        {
            if (!CourseActive) return; CourseActive = false;
            bool record = Save.ParkourBest <= 0 || seconds < Save.ParkourBest;
            if (record) Save.ParkourBest = seconds;
            if (!Save.Purchases.Contains("first-course")) { Save.Purchases.Add("first-course"); Profile.Progress.Coins += 100; Profile.Progress.XP += 60; Save.Companions.Eggs++; }
            ProfileStore.Save(Save); Notify($"Dráha dokončená za {seconds:0.0} s{(record ? " · nový rekord!" : "")}");
        }
        public void TrainPet()
        {
            var pet = Save.Companions.Equipped;
            if (pet == null) { Notify("Najprv vezmi spoločníka na výpravu."); return; }
            if (Profile.Progress.Coins < CompanionRules.TrainingCost) { Notify("Na tréning potrebuješ 75 mincí."); return; }
            Profile.Progress.Coins -= CompanionRules.TrainingCost; Profile.Progress.PetXP += 60; pet.XP += 60; pet.Bond++;
            RefreshCompanion(); Hud.ShowPets(); Notify(pet.Nickname + " · +60 XP a silnejšie puto.");
        }
        public void EnterAcademy(bool guided = false)
        {
            if (!Save.HasCreatedProfile) { Hud.ShowFirstPlayer(); return; }
            Save.Tutorial.Normalize(Save.Companions);
            if (PrologueActive || TryStartOpeningPrologue()) return;
            Hud.CloseModal();
            if (!Save.Tutorial.Complete && (guided || FirstJourney == FirstJourneyStage.Foundations
                || !Save.Purchases.Contains("tutorial-dismissed")))
            {
                Save.Tutorial.Active = true;
                if (Toast == AcademyWelcomeNotice || Toast == AvatarReadyNotice) { Toast = ""; toastUntil = 0; }
            }
            if (Save.Tutorial.Active && Save.Tutorial.TalkedToMira && !Save.Tutorial.Complete
                && FirstJourney == FirstJourneyStage.Inactive)
                ResumeFirstJourney();
            tutorialLastPosition = PlayerPosition; ProfileStore.Save(Save);
        }
        public void ResumeTutorial()
        {
            if (Save.Tutorial.Complete) { Hud.ShowTutorial(); return; }
            Save.Tutorial.Active = true; EnterAcademy(true); Notify("Sprievodca pokračuje tam, kde si skončil.");
        }
        public void SuspendTutorial()
        {
            Save.Tutorial.Active = false;
            PauseFirstJourney();
            if (!Save.Purchases.Contains("tutorial-dismissed")) Save.Purchases.Add("tutorial-dismissed");
            ProfileStore.Save(Save); Notify("Sprievodcu kedykoľvek obnovíš v menu.");
        }
        public void RestartTutorial()
        {
            bool rewarded = Save.Tutorial.RewardClaimed;
            Save.Tutorial = new AcademyTutorial { Active = true, GuideVersion = AcademyTutorial.CurrentGuideVersion, RewardClaimed = rewarded,
                ClaimedPet = Save.Companions.StarterClaimed, EquippedPet = Save.Companions.Equipped != null };
            EnterAcademy(true); Notify("Sprievodca sa začína od pohybu. Odmenu možno získať iba raz.");
        }
        private void CheckTutorialCompletion()
        {
            if (!Save.Tutorial.Complete) return;
            Save.Tutorial.Active = false;
            if (!Save.Tutorial.TryClaimCompletionReward()) return;
            Profile.Progress.Coins += 120; Profile.Progress.XP += 20; Save.Companions.Eggs++;
            ProfileStore.Save(Save); Notify("Úvod zvládnutý! +120 mincí · +20 XP · 1 vajíčko pre zbierku.");
        }
        internal void RecordTutorialTextbookOpened()
        {
            var guide = Save.Tutorial;
            if (!guide.Active || guide.Step != AcademyTutorial.TextbookStep) return;
            guide.OpenedTextbook = true;
            CheckTutorialCompletion();
            ProfileStore.Save(Save);
        }
        private void RewardCompanionAnswer(AnswerResult result)
        {
            if (!result.Accepted) return;
            Audio?.Answer(result.Correct);
            if (!result.Correct) return;
            if (Save.Tutorial.Active) Save.Tutorial.AnsweredCorrectly = true;
            if (!result.Practice)
            {
                GrantArtifact("question:" + Profile.Progress.Attempts.LastOrDefault()?.QuestionId, CurrentSubject);
                if (CompanionRules.RewardCorrectAnswer(Save.Companions, result.PetXpAwarded)) Notify("Tri správne odpovede · získavaš vajíčko pre spoločníka!");
                RefreshCompanion();
            }
            CheckTutorialCompletion(); ProfileStore.Save(Save);
        }
        public void ClaimStarter(string species)
        {
            var pet = CompanionRules.ClaimStarter(Save.Companions, species);
            if (pet == null) return;
            pet.XP = Mathf.Max(0, Profile.Progress.PetXP);
            Save.Tutorial.ClaimedPet = true; ProfileStore.Save(Save); Hud.ShowPets(); Notify(pet.Nickname + " sa pripája do tvojej zbierky. Vezmi ho na výpravu.");
        }
        public void EquipCompanion(string species)
        {
            if (!CompanionRules.Equip(Save.Companions, species)) return;
            Save.Tutorial.EquippedPet = true; RefreshCompanion(); CheckTutorialCompletion(); Hud.ShowPets();
            Notify(Save.Companions.Equipped.Nickname + " ide s tebou na výpravu.");
        }
        public void HatchCompanion()
        {
            var pet = CompanionRules.Hatch(Save.Companions, out bool duplicate); if (pet == null) return;
            Audio?.Hatch();
            RefreshCompanion(); Hud.ShowHatchResult(pet, duplicate);
        }
        public void BuyCompanionEgg()
        {
            if (!Save.Companions.StarterClaimed || Profile.Progress.Coins < CompanionRules.EggCost) return;
            Profile.Progress.Coins -= CompanionRules.EggCost; Save.Companions.Eggs++; ProfileStore.Save(Save); Hud.ShowPets();
        }
        public void SetCompanionGear(int gear)
        {
            var pet = Save.Companions.Equipped; if (pet == null) return;
            pet.Gear = Mathf.Clamp(gear, 0, pet.Level >= 5 ? 2 : pet.Level >= 3 ? 1 : 0); RefreshCompanion(); Hud.ShowPets();
        }
        private void RefreshCompanion()
        {
            offlineAvatar?.ApplyAppearance(Appearance());
            if (Connected && peers.TryGetValue(Session.LocalPlayer, out var local)) local.ApplyAppearance(Appearance());
            ProfileStore.Save(Save);
        }
        public void Claim(string id)
        {
            var r = Learning.ClaimQuest(Profile, id, DateTime.UtcNow);
            if (r.Claimed && Save.Companions.Equipped != null)
            {
                Save.Companions.Equipped.XP += r.PetXP;
                RefreshCompanion();
            }
            Notify(r.Claimed ? "Odmena · " + LumenHud.QuestReward(r.Coins, r.XP, r.PetXP) : r.Error);
            ProfileStore.Save(Save);
            if (id?.StartsWith("math.", StringComparison.Ordinal) == true) Hud.ShowStudyGoals();
            else Hud.ShowQuests();
        }
        public void Notify(string message) { Toast = message; toastUntil = Time.unscaledTime + 5; }
        public void TeleportOffline(Vector3 destination)
        {
            if (offlineController == null) return;
            offlineController.enabled = false;
            cameraReady = false;
            offline.transform.position = destination;
            localFixedPoseReady = false;
            if (offlineVisualRoot) offlineVisualRoot.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            offlineVelocity = Vector3.zero;
            offlineGroundSpeed = offlineLandingSpeed = 0;
            offlineGrounded = true;
            offlineController.enabled = true;
        }
        public static Subject ParseSubject(string name) { switch (name) { case "math": return Subject.Mathematics; case "science": return Subject.Science; case "nature": return Subject.Nature; case "history": return Subject.History; case "language": return Subject.Languages; default: return Subject.Technology; } }
        public WorldLayout World => world;
        private void OnApplicationPause(bool paused) { if (!headless && paused && Save != null) ProfileStore.Save(Save); }
        private void OnApplicationQuit() { if (!headless && Save != null) ProfileStore.Save(Save); }
        private void OnDestroy() { NetworkExplorer.Spawned -= AddPeer; NetworkExplorer.Despawned -= RemovePeer; ClearSharedPeers(); if (!headless && Save != null) ProfileStore.Save(Save); }
    }
}
