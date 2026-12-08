#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Lumen.Core;
using Lumen.Runtime;
using Lumen.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Lumen.Editor
{
    /// <summary>Actual shared touch widgets, pointer ownership and HUD geometry; no physical-device claim.</summary>
    public static class MobileControlValidation
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private static int checks, layouts, hudLayouts, careLayouts;
        [MenuItem("Numerion/Validate Mobile Controls")]
        public static void Run()
        {
            checks = layouts = hudLayouts = careLayouts = 0;
            GameObject root = null, eventsOwner = null; EventSystem events = null, previousEvents = EventSystem.current;
            var previousPad = Gamepad.current; var previousTouchscreen = Touchscreen.current; var previousControls = LumenTouchControls.Instance;
            Gamepad pad = null; Touchscreen touchscreen = null; bool registered = false;
            var errors = new List<string>();
            Application.LogCallback capture = (message, stack, type) =>
            { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors.Add(message); };
            Application.logMessageReceived += capture;
            try
            {
                root = new GameObject("Numerion actual mobile control validation"); root.hideFlags = HideFlags.DontSave;
                eventsOwner = new GameObject("Mobile pointer events", typeof(EventSystem), typeof(InputSystemUIInputModule));
                events = eventsOwner.GetComponent<EventSystem>();
                var registry = (IList)typeof(EventSystem).GetField("m_EventSystems", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
                registered = !registry.Contains(events); if (registered) typeof(EventSystem).GetMethod("OnEnable", Private).Invoke(events, null);
                EventSystem.current = events;
                pad = InputSystem.AddDevice<Gamepad>("Numerion validation pad"); pad.MakeCurrent();
                touchscreen = InputSystem.AddDevice<Touchscreen>("Numerion validation touchscreen");
                int devices = InputSystem.devices.Count;
                var controls = root.AddComponent<LumenTouchControls>(); controls.Initialize(null);
                Invoke(controls, "Update");
                Require(controls.Requested, "Native Input System touchscreen enables touch without any virtual gamepad.");
                Require(InputSystem.devices.Count == devices && Gamepad.current == pad, "Building native touch widgets preserves current physical-gamepad path and device count.");
                controls.SetEnabled(true); controls.SetInputAllowed(true);
                foreach (Vector2 window in new[] { new Vector2(320, 568), new Vector2(390, 844), new Vector2(844, 390), new Vector2(768, 1024), new Vector2(1024, 768) })
                    foreach (float density in new[] { 1f, 2f, 3f })
                        foreach (bool inset in new[] { false, true })
                            CheckLayout(controls, new Vector2(window.x, window.y - 48), density, inset);
                CheckPointers(controls, events);
                CheckHud(root, controls);
                Require(InputSystem.devices.Count == devices && Gamepad.current == pad, "Touch drag, actions, layout and HUD do not steal Gamepad.current or create input devices.");
                Require(errors.Count == 0, "No actual Unity touch-control errors: " + string.Join(" | ", errors));
                Debug.Log("NUMERION_MOBILE_CONTROLS_PASSED: " + checks + " checks across " + layouts + " safe-area/density layouts and " + hudLayouts
                    + " actual HUD layouts;320x568,390x844,844x390,768x1024,1024x768 minus48 header;44CSS targets,charcoal/brass,actual pointer ownership,independent move/look/actions,one-shot presses,direct accumulated CSS swipe,modal/focus/pause/orientation release and no virtual gamepad. No physical-device/GPU claim.");
                Debug.Log("NUMERION_PET_CARE_UI_PASSED: " + careLayouts + " actual pages at85/100/120%;44CSS actions,real scroll reachability,complete labels and actual failed pet-command callbacks keep the page open,show feedback inside the viewport and do not grant progression. No user-profile writes or GPU/physical-device claim.");
            }
            finally
            {
                if (root) Object.DestroyImmediate(root);
                if (events && registered) typeof(EventSystem).GetMethod("OnDisable", Private).Invoke(events, null);
                if (eventsOwner) Object.DestroyImmediate(eventsOwner); if (previousEvents) EventSystem.current = previousEvents;
                if (pad != null && pad.added) InputSystem.RemoveDevice(pad);
                if (touchscreen != null && touchscreen.added) InputSystem.RemoveDevice(touchscreen);
                if (previousPad != null && previousPad.added) previousPad.MakeCurrent();
                if (previousTouchscreen != null && previousTouchscreen.added) previousTouchscreen.MakeCurrent();
                if (previousControls) typeof(LumenTouchControls).GetProperty("Instance").SetValue(null, previousControls);
                Application.logMessageReceived -= capture;
            }
        }

        private static void Configure(LumenTouchControls c, Vector2 logical, float density, Rect safe)
        {
            c.ControlCanvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)c.ControlCanvas.transform).sizeDelta = logical;
            // Switching an overlay canvas to WorldSpace retains its former screen-centre position.
            // Match the HUD fixture's origin before comparing absolute world rectangles.
            c.ControlCanvas.transform.localPosition = Vector3.zero;
            c.ControlCanvas.transform.localRotation = Quaternion.identity;
            c.ControlCanvas.transform.localScale = Vector3.one * density;
            c.ConfigureLayout(logical * density, logical, safe); c.SetInputAllowed(true);
            Canvas.ForceUpdateCanvases(); c.SafeArea.ForceUpdateRectTransforms();
        }
        private static void CheckLayout(LumenTouchControls c, Vector2 logical, float density, bool inset)
        {
            layouts++; Vector2 pixels = logical * density;
            Rect safe = inset ? new Rect(8 * density, 20 * density, pixels.x - 16 * density, pixels.y - 44 * density) : new Rect(Vector2.zero, pixels);
            Configure(c, logical, density, safe);
            string context = logical + "@density" + density + "/safe" + inset;
            var targets = Targets(c);
            foreach (RectTransform target in targets)
            {
                Require(target.rect.width >= 44 && target.rect.height >= 44, context + "44CSS control: " + target.name);
                Bounds b = RectTransformUtility.CalculateRelativeRectTransformBounds(c.SafeArea, target);
                Require(b.min.x >= c.SafeArea.rect.xMin - .1f && b.max.x <= c.SafeArea.rect.xMax + .1f
                    && b.min.y >= c.SafeArea.rect.yMin - .1f && b.max.y <= c.SafeArea.rect.yMax + .1f, context + "control stays inside safe area: " + target.name);
                for (int j = 0; j < targets.Length; j++) if (target != targets[j])
                    Require(!Overlap(c.SafeArea, target, targets[j]), context + "separate targets: " + target.name + "/" + targets[j].name);
            }
            var swipe = c.SafeArea.Find("Camera swipe area").GetComponent<RectTransform>();
            Require(swipe.rect.width >= 44 && swipe.rect.height >= 44, context + "usable camera swipe area.");
            foreach (var button in c.SafeArea.GetComponentsInChildren<LumenTouchButton>())
            {
                var face = button.GetComponent<Image>().color;
                Require(face.r < .2f && face.g < .2f && face.b < .2f, context + "restrained charcoal action surface.");
                Require(button.GetComponent<Selectable>() == null, context + "world touch actions do not join menu gamepad focus.");
                var text = button.GetComponentInChildren<Text>();
                Require(text.preferredHeight <= text.rectTransform.rect.height + .5f && text.preferredWidth <= text.rectTransform.rect.width + .5f, context + "action caption fits: " + text.text);
            }
        }

        private static void CheckPointers(LumenTouchControls c, EventSystem events)
        {
            Configure(c, new Vector2(390, 796), 2, new Rect(0, 0, 780, 1592));
            var stick = c.SafeArea.Find("Movement stick").GetComponent<LumenTouchVector>();
            var look = c.SafeArea.Find("Camera swipe area").GetComponent<LumenTouchVector>();
            var jump = c.SafeArea.Find("Jump").GetComponent<LumenTouchButton>();
            var interact = c.SafeArea.Find("Interact").GetComponent<LumenTouchButton>();
            var sprint = c.SafeArea.Find("Sprint · hold").GetComponent<LumenTouchButton>();
            Vector2 centre = Point(stick.GetComponent<RectTransform>(), Vector2.zero);
            var first = Pointer(events, 101, centre); Send(stick, first, ExecuteEvents.pointerDownHandler);
            first.position = Point(stick.GetComponent<RectTransform>(), Vector2.right * stick.TravelRadius); Send(stick, first, ExecuteEvents.dragHandler);
            Near(c.Move, Vector2.right, "Actual fixed stick reaches its edge independently of pixel density.");
            var second = Pointer(events, 202, centre); Send(stick, second, ExecuteEvents.pointerDownHandler);
            second.position = centre - Vector2.one * 100; Send(stick, second, ExecuteEvents.dragHandler); Send(stick, second, ExecuteEvents.pointerUpHandler);
            Near(c.Move, Vector2.right, "A second finger neither redirects nor releases movement.");
            var cameraFinger = Pointer(events, 303, new Vector2(400, 600)); Send(look, cameraFinger, ExecuteEvents.pointerDownHandler);
            cameraFinger.position += new Vector2(120, -60); Send(look, cameraFinger, ExecuteEvents.dragHandler);
            Near(c.ConsumeLookDelta(), new Vector2(60, -30), "Camera consumes actual CSS displacement, without dt or stick saturation.");
            Near(c.ConsumeLookDelta(), Vector2.zero, "Camera displacement is consumed exactly once.");
            Near(c.Move, Vector2.right, "Independent camera finger preserves movement.");
            Send(look, second, ExecuteEvents.pointerUpHandler);
            cameraFinger.position += new Vector2(80, 20); Send(look, cameraFinger, ExecuteEvents.dragHandler);
            Near(c.ConsumeLookDelta(), new Vector2(40, 10), "Another finger release cannot stop the active camera swipe.");
            Send(look, cameraFinger, ExecuteEvents.pointerUpHandler);
            foreach (int segments in new[] { 1, 3, 30, 60, 120 })
            {
                var gesture = Pointer(events, 404, new Vector2(100, 100)); Send(look, gesture, ExecuteEvents.pointerDownHandler);
                for (int i = 1; i <= segments; i++) { gesture.position = new Vector2(100, 100) + new Vector2(720, -240) * i / segments; Send(look, gesture, ExecuteEvents.dragHandler); }
                Send(look, gesture, ExecuteEvents.pointerUpHandler);
                Near(c.ConsumeLookDelta(), new Vector2(360, -120), "Same full swipe survives" + segments + "event/frame partitions including release before consumption.");
            }
            var buttonFinger = Pointer(events, 505, Vector2.zero); Send(jump, buttonFinger, ExecuteEvents.pointerDownHandler); Send(jump, buttonFinger, ExecuteEvents.pointerUpHandler);
            Require(c.ConsumeJump() && !c.ConsumeJump(), "A short press between updates still queues exactly one jump.");
            Send(interact, buttonFinger, ExecuteEvents.pointerDownHandler); Send(interact, second, ExecuteEvents.pointerUpHandler);
            Require(interact.Held && c.ConsumeInteract() && !c.ConsumeInteract(), "Interaction has independent ownership and one-shot consumption.");
            Send(interact, buttonFinger, ExecuteEvents.pointerUpHandler);
            Send(sprint, buttonFinger, ExecuteEvents.pointerDownHandler); Send(sprint, second, ExecuteEvents.pointerExitHandler);
            Require(c.Sprint, "Another pointer exit cannot release held sprint.");
            Send(sprint, buttonFinger, ExecuteEvents.pointerExitHandler); Require(!c.Sprint, "Dragging the actual sprint finger off the target releases it.");
            first.position = new Vector2(float.NaN, 0); Send(stick, first, ExecuteEvents.dragHandler); Near(c.Move, Vector2.right, "Invalid pointer cannot poison movement.");
            first.position = centre; first.button = PointerEventData.InputButton.Right; Send(stick, first, ExecuteEvents.pointerUpHandler);
            Near(c.Move, Vector2.right, "Different mouse-button release cannot end an owned left-button/touch drag."); first.button = PointerEventData.InputButton.Left;
            Send(jump, buttonFinger, ExecuteEvents.pointerDownHandler); c.SetInputAllowed(false);
            AssertReleased(c, "Opening a modal releases all active channels and queued actions.");
            c.SetInputAllowed(true); Send(stick, first, ExecuteEvents.dragHandler); Near(c.Move, Vector2.zero, "Reopening requires a fresh down event, not the old finger drag.");
            Send(stick, first, ExecuteEvents.pointerDownHandler); first.position += Vector2.right * 100; Send(stick, first, ExecuteEvents.dragHandler);
            Invoke(c, "OnApplicationFocus", false); c.SetInputAllowed(true); AssertReleased(c, "Blur is authoritative even before the next Application.isFocused refresh.");
            Invoke(c, "OnApplicationFocus", true); c.SetInputAllowed(true);
            Send(sprint, buttonFinger, ExecuteEvents.pointerDownHandler); Invoke(c, "OnApplicationPause", true); c.SetInputAllowed(true); AssertReleased(c, "Pause cannot leave sprint held.");
            Invoke(c, "OnApplicationPause", false); c.SetInputAllowed(true);
            Send(stick, first, ExecuteEvents.pointerDownHandler); first.position += Vector2.right * 100; Send(stick, first, ExecuteEvents.dragHandler);
            c.ConfigureLayout(new Vector2(1688, 684), new Vector2(844, 342), new Rect(0, 0, 1688, 684));
            AssertReleased(c, "Orientation change resets ownership before reflow."); c.SetInputAllowed(true);
            Send(stick, first, ExecuteEvents.dragHandler); Near(c.Move, Vector2.zero, "Stale pre-rotation drag is ignored after reflow.");
            c.SetEnabled(false); c.SetInputAllowed(true); AssertReleased(c, "Explicit touch OFF stays off and clears input."); c.SetEnabled(true); c.SetInputAllowed(true);
            CheckCameraRecenter(c, look, events);
        }

        private static void CheckCameraRecenter(LumenTouchControls controls, LumenTouchVector look, EventSystem events)
        {
            look.Clear();
            var tap = Pointer(events, 710, new Vector2(400, 600));
            void Tap() { Send(look, tap, ExecuteEvents.pointerDownHandler); Send(look, tap, ExecuteEvents.pointerUpHandler); }
            Tap(); Require(!controls.ConsumeCameraRecenter(), "A single camera tap never resets the view.");
            tap.pointerId = 711; Tap();
            Require(controls.ConsumeCameraRecenter() && !controls.ConsumeCameraRecenter(), "Two short neighbouring taps queue exactly one camera reset across touch IDs.");
            look.Clear(); Tap(); look.Clear(); Tap();
            Require(!controls.ConsumeCameraRecenter(), "Modal/orientation clearing prevents a tap pair from crossing input contexts.");
            look.Clear(); Tap();
            Send(look, tap, ExecuteEvents.pointerDownHandler); tap.position += Vector2.right * 50;
            Send(look, tap, ExecuteEvents.dragHandler); Send(look, tap, ExecuteEvents.pointerUpHandler);
            Require(!controls.ConsumeCameraRecenter() && controls.ConsumeLookDelta().x > 0, "A real camera drag keeps its accumulated look and cannot count as a recenter tap.");
            look.Clear(); Tap(); Set(look, "lastTapAt", Time.unscaledTime - .5f); Tap();
            Require(!controls.ConsumeCameraRecenter(), "Two taps outside the double-tap window remain ordinary taps.");
            look.Clear(); Tap();
            Send(look, tap, ExecuteEvents.pointerDownHandler); Set(look, "pressedAt", Time.unscaledTime - 1);
            Send(look, tap, ExecuteEvents.pointerUpHandler);
            Require(!controls.ConsumeCameraRecenter(), "Holding the camera is not a short tap.");
            look.Clear(); Tap(); Tap(); controls.SetInputAllowed(false);
            Require(!controls.ConsumeCameraRecenter(), "A pending recenter is discarded when a modal or focus loss disables controls.");
            controls.SetInputAllowed(true);
            var owner = new GameObject("Isolated touch recenter camera owner"); owner.SetActive(false);
            try
            {
                var game = owner.AddComponent<LumenGame>(); var actor = new GameObject("Physical heading fixture"); actor.transform.SetParent(owner.transform, false);
                actor.transform.rotation = Quaternion.Euler(0, 37, 0); Set(game, "offline", actor); Set(game, "yaw", 251f); Set(game, "pitch", 61f);
                Invoke(game, "RecenterTouchCamera");
                Require(Mathf.Abs(Mathf.DeltaAngle((float)Get(game, "yaw"), 37)) < .001f && (float)Get(game, "pitch") == 24,
                    "The production reset aligns with the actor heading and comfortable pitch, without moving the actor.");
                Require(actor.transform.position == Vector3.zero && Mathf.Abs(Mathf.DeltaAngle(actor.transform.eulerAngles.y, 37)) < .001f, "Camera reset never teleports or rotates the player.");
                Set(game, "offline", null); Invoke(game, "RecenterTouchCamera");
            }
            finally { Object.DestroyImmediate(owner); }
        }

        private static void CheckHud(GameObject fixture, LumenTouchControls controls)
        {
            GameObject root = null; LumenGame game = null;
            try
            {
                root = new GameObject("Actual mobile HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler)); root.transform.SetParent(fixture.transform, false);
                root.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
                var hud = root.AddComponent<LumenHud>(); Set(hud, "canvas", root.GetComponent<Canvas>());
                var owner = new GameObject("Inactive mobile HUD owner"); owner.SetActive(false); owner.transform.SetParent(fixture.transform, false);
                game = owner.AddComponent<LumenGame>(); Set(hud, "game", game);
                typeof(LumenGame).GetProperty("Hud").SetValue(game, hud);
                var save = new GameSave { HasCreatedProfile = true }; ProfileRules.Normalize(save.Profile); typeof(LumenGame).GetProperty("Save").SetValue(game, save);
                var actor = new GameObject("Synthetic HUD explorer"); actor.transform.SetParent(owner.transform, false); Set(game, "offline", actor);
                var regular = Resources.Load<Font>("Fonts/BarlowSemiCondensed-Regular") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                Set(hud, "font", regular); Set(hud, "strongFont", regular); Set(hud, "headingFont", regular); Invoke(hud, "BuildHud");
                foreach (Vector2 window in new[] { new Vector2(320, 568), new Vector2(390, 844), new Vector2(844, 390), new Vector2(768, 1024), new Vector2(1024, 768) })
                    foreach (float scale in new[] { .85f, 1f, 1.2f })
                    {
                        hudLayouts++; var logical = new Vector2(window.x, window.y - 48);
                        Configure(controls, logical, 1, new Rect(Vector2.zero, logical));
                        Set(hud, "layoutPreviewSize", logical); Set(hud, "interfaceScale", scale);
                        root.GetComponent<RectTransform>().sizeDelta = logical / scale; root.transform.localScale = Vector3.one * scale;
                        Invoke(hud, "ApplyViewportLayout", true);
                        // The guide and nearby prompt are actual production widgets; test their occupied rectangles without invoking gameplay/profile actions.
                        ((RectTransform)Get(hud, "hudGuide")).gameObject.SetActive(true);
                        Set(hud, "mapDestination", (Vector3?)AcademyWorld.SectionPositions[0]); Set(hud, "mapDestinationName", "Čísla a zlomky"); Invoke(hud, "RefreshNavigation");
                        Canvas.ForceUpdateCanvases();
                        string context = logical + "@UI" + scale;
                        foreach (string field in new[] { "hudChat", "hudInteraction", "hudMenu", "hudStats", "hudWallet", "hudAdventureActions", "hudMinimap", "hudQuest", "hudGuide", "navigationHud" })
                        {
                            var widget = (RectTransform)Get(hud, field);
                            if (!widget.gameObject.activeInHierarchy) continue;
                            foreach (var target in Targets(controls))
                                Require(!WorldOverlap(widget, target), context + "actual " + field + " avoids touch " + target.name + " HUD=" + WorldRect(widget) + " touch=" + WorldRect(target));
                        }
                        Require(((Vector3?)Get(hud, "mapDestination")).HasValue, context + "a temporarily hidden navigation panel preserves its goal.");
                        ((RectTransform)Get(hud, "hudGuide")).gameObject.SetActive(false); Invoke(hud, "RefreshNavigation"); Canvas.ForceUpdateCanvases();
                        var freeNav = (RectTransform)Get(hud, "navigationHud");
                        Require(freeNav.gameObject.activeInHierarchy, context + "navigation is shown when the guide no longer occupies its row.");
                        foreach (var target in Targets(controls)) Require(!WorldOverlap(freeNav, target), context + "visible navigation avoids " + target.name);
                        var chat = (RectTransform)Get(hud, "hudChat"); Require(chat.rect.width * scale >= 43.5f && chat.rect.height * scale >= 43.5f, context + "actual touch Chat retains44CSS target.");
                    }
                CheckAdventureChrome(hud, root, save, controls);
                CheckPetCare(hud, root, game, save);
            }
            finally { if (game) typeof(LumenGame).GetProperty("Save").SetValue(game, null); if (root) Object.DestroyImmediate(root); }
        }

        private static void CheckAdventureChrome(LumenHud hud, GameObject root, GameSave save, LumenTouchControls controls)
        {
            var originalTutorial = save.Tutorial;
            var originalCompanions = save.Companions;
            save.Tutorial = new AcademyTutorial
            {
                Walked = true, TalkedToMira = true, ClaimedPet = true, EquippedPet = true, OpenedMap = true,
                VisitedPavilion = true, OpenedQuiz = true, AnsweredCorrectly = true, VisitedLibrary = true, OpenedTextbook = true
            };
            save.Companions = new CompanionCollection();
            CompanionRules.ClaimStarter(save.Companions, "ember");
            CompanionRules.Equip(save.Companions, "ember");
            var companion = (RectTransform)Get(hud, "hudCompanion");
            var minimap = (RectTransform)Get(hud, "hudMinimap");
            var quest = (RectTransform)Get(hud, "hudQuest");
            var menu = (RectTransform)Get(hud, "hudMenu");
            var stats = (RectTransform)Get(hud, "hudStats");
            var wallet = (RectTransform)Get(hud, "hudWallet");
            var shortcuts = (RectTransform)Get(hud, "hudAdventureActions");
            var safe = (RectTransform)Get(hud, "hudRoot");
            try
            {
                foreach (Vector2 viewport in new[] { new Vector2(320, 520), new Vector2(390, 796), new Vector2(640, 312), new Vector2(844, 342), new Vector2(768, 976), new Vector2(1024, 720) })
                {
                    Configure(controls, viewport, 1, new Rect(Vector2.zero, viewport));
                    Set(hud, "layoutPreviewSize", viewport);
                    Set(hud, "interfaceScale", 1.2f);
                    root.GetComponent<RectTransform>().sizeDelta = viewport / 1.2f;
                    root.transform.localScale = Vector3.one * 1.2f;
                    Invoke(hud, "RefreshAdventureObjectiveStatus", "");
                    Invoke(hud, "ApplyViewportLayout", true);
                    Canvas.ForceUpdateCanvases();
                    Invoke(hud, "RefreshAdventureVisibility");
                    Canvas.ForceUpdateCanvases();

                    string context = "Exploration HUD " + viewport + " at 120 percent";
                    Require(companion.gameObject.activeInHierarchy && companion.rect.height * 1.2f >= 44,
                        context + " shows the equipped companion with a touch-sized action.");
                    Require(((Text)Get(hud, "adventureCompanionName")).text == save.Companions.Equipped.Nickname,
                        context + " names the equipped companion.");
                    Require(((Text)Get(hud, "adventureCompanionLevel")).text.EndsWith("1/3", StringComparison.Ordinal),
                        context + " shows the count of companions in the battle roster.");
                    Require(wallet.gameObject.activeInHierarchy && shortcuts.gameObject.activeInHierarchy
                        && Inside(safe, wallet) && Inside(safe, shortcuts),
                        context + " keeps the coin balance and shortcuts in the safe area.");
                    var widgets = new[] { companion, minimap, quest, menu, stats, wallet, shortcuts };
                    for (int i = 0; i < widgets.Length; i++)
                    {
                        foreach (var action in Targets(controls))
                            Require(!WorldOverlap(widgets[i], action), context + " keeps " + widgets[i].name + " clear of " + action.name + ".");
                        for (int j = i + 1; j < widgets.Length; j++)
                            Require(!WorldOverlap(widgets[i], widgets[j]), context + " separates " + widgets[i].name + " and " + widgets[j].name + ".");
                    }
                    Require(minimap.GetComponent<Button>().interactable && companion.GetComponent<Button>().interactable,
                        context + " preserves direct map and companion actions.");
                    var buttons = shortcuts.GetComponentsInChildren<Button>();
                    Require(buttons.Length == 4, context + " provides four distinct shortcuts.");
                    foreach (var button in buttons)
                    {
                        var rect = (RectTransform)button.transform;
                        Require(button.interactable && rect.rect.height * 1.2f >= 43.5f && rect.rect.width * 1.2f >= 43.5f,
                            context + " leaves a full touch target for " + button.name + ".");
                        foreach (var other in buttons)
                            if (other != button) Require(!WorldOverlap(rect, (RectTransform)other.transform),
                                context + " keeps separate touch targets for " + button.name + " and " + other.name + ".");
                    }
                }
            }
            finally
            {
                save.Tutorial = originalTutorial;
                save.Companions = originalCompanions;
                Invoke(hud, "RefreshAdventureVisibility");
            }
        }

        private static void CheckPetCare(LumenHud hud, GameObject root, LumenGame game, GameSave save)
        {
            CompanionRules.ClaimStarter(save.Companions, CompanionRules.Species[0].Id);
            CompanionRules.Equip(save.Companions, CompanionRules.Species[0].Id);
            var pet = save.Companions.Equipped; pet.Nickname = "Prieskumník zlomkov";
            int coins = save.Profile.Progress.Coins, xp = save.Profile.Progress.XP, petXP = pet.XP, bond = pet.Bond;
            bool previousFrozen = WorldAnimation.Frozen;
            try
            {
                foreach (Vector2 viewport in new[] { new Vector2(320, 520), new Vector2(390, 796), new Vector2(844, 342), new Vector2(768, 976), new Vector2(1024, 720) })
                    foreach (float scale in new[] { .85f, 1f, 1.2f })
                    {
                        careLayouts++; Set(hud, "layoutPreviewSize", viewport); Set(hud, "interfaceScale", scale);
                        root.GetComponent<RectTransform>().sizeDelta = viewport / scale; root.transform.localScale = Vector3.one * scale;
                        var old = (GameObject)Get(hud, "modal"); if (old) Object.DestroyImmediate(old); Set(hud, "modal", null);
                        hud.ShowPetCare(); RebuildCare(hud);
                        var content = (RectTransform)Get(hud, "body"); var scroll = content.GetComponentInParent<LumenScrollRect>();
                        string context = "Pet care " + viewport + "@UI" + scale;
                        Require(hud.FeaturePanel == "PET-CARE" && scroll && scroll.vertical && !scroll.horizontal, context + "actual page has its independent real vertical scroll.");
                        var actions = content.GetComponentsInChildren<Button>();
                        Require(actions.Length == 7, context + "all five commands,collection and return remain available.");
                        foreach (var button in actions)
                        {
                            var rect = button.GetComponent<RectTransform>(); var caption = button.GetComponentInChildren<Text>();
                            Require(rect.rect.height * scale >= 43.5f && rect.rect.width * scale >= 43.5f, context + "44CSS action: " + caption.text);
                            Require(caption.preferredHeight <= caption.rectTransform.rect.height + 1, context + "complete action caption: " + caption.text);
                            Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(content, rect);
                            Require(bounds.min.x >= content.rect.xMin - 1 && bounds.max.x <= content.rect.xMax + 1, context + "action stays inside horizontal content: " + caption.text);
                            Reveal(scroll, rect); Require(Inside(scroll.viewport, rect), context + "real scrolling reveals the complete action: " + caption.text);
                        }
                        Button petAction = Array.Find(actions, button => button.GetComponentInChildren<Text>().text == "Pohladkať");
                        foreach (bool frozen in new[] { true, false })
                        {
                            Reveal(scroll, petAction.GetComponent<RectTransform>()); WorldAnimation.Frozen = frozen;
                            var modal = (GameObject)Get(hud, "modal"); petAction.onClick.Invoke(); RebuildCare(hud);
                            var feedback = (Text)Get(hud, "petCareFeedback");
                            Require(hud.ModalOpen && ReferenceEquals(Get(hud, "modal"), modal), context + "failed command keeps the same page open.");
                            Require(feedback && feedback.text.Contains(frozen ? "pozastavené" : "priblíž"), context + "actual command failure reaches inline feedback.");
                            Require(feedback.preferredHeight <= feedback.rectTransform.rect.height + 1, context + "full failure explanation has sufficient height.");
                            Bounds feedbackBounds=RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport,feedback.rectTransform);
                            Require(Inside(scroll.viewport, feedback.rectTransform), context + "failure explanation is actually visible without searching the page. feedback="+feedbackBounds+" viewport="+scroll.viewport.rect+" normalized="+scroll.verticalNormalizedPosition);
                            Require(save.Profile.Progress.Coins == coins && save.Profile.Progress.XP == xp && pet.XP == petXP && pet.Bond == bond,
                                context + "care failures grant no coins,player/petXP or bond.");
                        }
                    }
            }
            finally { WorldAnimation.Frozen = previousFrozen; }
        }
        private static void RebuildCare(LumenHud hud)
        {
            var panel = (RectTransform)Get(hud, "modalPanel"); var content = (RectTransform)Get(hud, "body");
            for (int i = 0; i < 4; i++) { Canvas.ForceUpdateCanvases(); LayoutRebuilder.ForceRebuildLayoutImmediate(panel); LayoutRebuilder.ForceRebuildLayoutImmediate(content); }
            content.GetComponentInParent<LumenScrollRect>().Rebuild(CanvasUpdate.PostLayout);
        }
        private static void Reveal(LumenScrollRect scroll, RectTransform target)
        {
            Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.content, target);
            float hidden = Mathf.Max(0, scroll.content.rect.height - scroll.viewport.rect.height);
            float offset = Mathf.Clamp(scroll.content.rect.yMax - bounds.center.y - scroll.viewport.rect.height * .5f, 0, hidden);
            scroll.StopMovement(); scroll.verticalNormalizedPosition = hidden > .001f ? 1 - offset / hidden : 1; Canvas.ForceUpdateCanvases();
        }
        private static bool Inside(RectTransform viewport, RectTransform target)
        { var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(viewport, target); return bounds.min.y >= viewport.rect.yMin - 1 && bounds.max.y <= viewport.rect.yMax + 1 && bounds.min.x >= viewport.rect.xMin - 1 && bounds.max.x <= viewport.rect.xMax + 1; }

        private static RectTransform[] Targets(LumenTouchControls c) => new[] { c.SafeArea.Find("Movement stick").GetComponent<RectTransform>(), c.SafeArea.Find("Jump").GetComponent<RectTransform>(), c.SafeArea.Find("Interact").GetComponent<RectTransform>(), c.SafeArea.Find("Sprint · hold").GetComponent<RectTransform>() };
        private static bool Overlap(RectTransform parent, RectTransform a, RectTransform b)
        { var x = RectTransformUtility.CalculateRelativeRectTransformBounds(parent, a); var y = RectTransformUtility.CalculateRelativeRectTransformBounds(parent, b); return x.min.x < y.max.x - .1f && x.max.x > y.min.x + .1f && x.min.y < y.max.y - .1f && x.max.y > y.min.y + .1f; }
        private static bool WorldOverlap(RectTransform a, RectTransform b)
        { var x = new Vector3[4]; var y = new Vector3[4]; a.GetWorldCorners(x); b.GetWorldCorners(y); return x[0].x < y[2].x - .1f && x[2].x > y[0].x + .1f && x[0].y < y[2].y - .1f && x[2].y > y[0].y + .1f; }
        private static Rect WorldRect(RectTransform rect)
        { var corners = new Vector3[4]; rect.GetWorldCorners(corners); return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y); }
        private static Vector2 Point(RectTransform rect, Vector2 local) => RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(local));
        private static PointerEventData Pointer(EventSystem events, int id, Vector2 point) => new PointerEventData(events) { pointerId = id, position = point, button = PointerEventData.InputButton.Left };
        private static void Send<T>(Component receiver, PointerEventData data, ExecuteEvents.EventFunction<T> action) where T : IEventSystemHandler => ExecuteEvents.Execute(receiver.gameObject, data, action);
        private static void AssertReleased(LumenTouchControls c, string message)
        { Require(!c.Visible && c.Move == Vector2.zero && !c.Sprint && c.ConsumeLookDelta() == Vector2.zero && !c.ConsumeJump() && !c.ConsumeInteract(), message); }
        private static void Near(Vector2 actual, Vector2 expected, string message) => Require(Vector2.Distance(actual, expected) < .01f, message + " actual=" + actual + " expected=" + expected);
        private static object Get(object value, string name) => value.GetType().GetField(name, Private).GetValue(value);
        private static void Set(object value, string name, object field) => value.GetType().GetField(name, Private).SetValue(value, field);
        private static void Invoke(object value, string name, params object[] args) => value.GetType().GetMethod(name, Private).Invoke(value, args);
        private static void Require(bool passed, string message) { checks++; if (!passed) throw new InvalidOperationException("Mobile controls: " + message); }
    }
}
#endif
