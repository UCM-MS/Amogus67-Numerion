using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Lumen.Runtime
{
    /// <summary>Shared direct touch input. Never creates or selects a virtual gamepad.</summary>
    public sealed class LumenTouchControls : MonoBehaviour
    {
        public static LumenTouchControls Instance { get; private set; }
        public bool Requested => requested;
        public bool Visible => controls && controls.activeSelf;
        public Vector2 Move => CanRead ? movement.Value : Vector2.zero;
        public bool Sprint => CanRead && !arenaActions && sprint.Active;
        public bool LeftHanded => leftHanded;
        public bool ToggleSprint => sprintToggle;
        public float KeyboardInsetCss { get; private set; }
        public bool VirtualKeyboardVisible { get; private set; }
        public RectTransform SafeArea => safe;
        public Canvas ControlCanvas => canvas;
        private LumenGame game;
        private GameObject controls;
        private Canvas canvas;
        private CanvasScaler scaler;
        private RectTransform safe;
        private LumenTouchVector movement, look;
        private LumenTouchButton jump, interact, sprint;
        private Text cameraHint;
        private RectTransform cameraHintPlate;
        private bool leftHanded, sprintToggle, arenaActions;
        private bool requested, explicitChoice, inputAllowed, paused, hasFocus = true;
        private Vector2 cssViewport, previousScreen;
        private Rect previousSafe;
        private Sprite disc, rounded;
        private Texture2D discTexture, roundedTexture;
        private static readonly Color Ink = new Color(.065f, .085f, .105f, .88f);
        private static readonly Color Brass = new Color(.91f, .67f, .30f, .94f);
        private static readonly Color Chalk = new Color(.91f, .93f, .94f);
        private bool CanRead => controls && controls.activeInHierarchy && inputAllowed && requested
            && (game == null || (!game.ModalOpen && !game.PhotoMode && !(game.VR != null && game.VR.OwnsCamera)));

        public void Initialize(LumenGame owner)
        {
            game = owner; Instance = this;
            if (controls) return;
            controls = new GameObject("NUMERION · Touch controls", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            controls.transform.SetParent(transform, false);
            canvas = controls.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 90;
            scaler = controls.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            disc = MakeSprite(false, out discTexture); rounded = MakeSprite(true, out roundedTexture);
            safe = Node("Safe touch area", controls.transform);
            safe.anchorMin = Vector2.zero; safe.anchorMax = Vector2.one; safe.offsetMin = safe.offsetMax = Vector2.zero;
            var lookArea = Surface("Camera swipe area", safe, Color.clear, null);
            look = lookArea.gameObject.AddComponent<LumenTouchVector>(); look.Swipe = true;
            var stick = Surface("Movement stick", safe, Brass, disc);
            var inner = Surface("Movement face", stick, Ink, disc); Fill(inner, 2); inner.GetComponent<Image>().raycastTarget = false;
            Caption(stick, "POHYB", 10, new Vector2(0, -32), new Vector2(90, 14));
            var knob = Surface("Movement thumb", stick, Brass, disc); knob.sizeDelta = new Vector2(40, 40);
            knob.GetComponent<Image>().raycastTarget = false;
            movement = stick.gameObject.AddComponent<LumenTouchVector>(); movement.Knob = knob;
            movement.Feedback = knob.GetComponent<Image>(); movement.IdleTint = Brass; movement.ActiveTint = Chalk;
            jump = Action("Skok", "Jump", 13); interact = Action("Objav", "Interact", 13); sprint = Action("Beh", "Sprint · hold", 12);
            sprint.HoldOnly = true; sprint.ToggleMode = sprintToggle;
            cameraHintPlate=Surface("Camera hint backplate",safe,new Color(.065f,.085f,.105f,.94f),rounded);cameraHintPlate.GetComponent<Image>().raycastTarget=false;
            cameraHint = Caption(safe, "KAMERA\npotiahni vpravo", 10, Vector2.zero, new Vector2(84, 26));
            cameraHint.gameObject.name = "Camera gesture hint"; cameraHint.color = new Color(.78f,.82f,.84f,.9f);
            UpdateLayout(); controls.SetActive(false);
        }

        public void SetEnabled(bool value) { explicitChoice = true; requested = value; ReleaseInput(); }
        public void ConfigurePreferences(bool useLeftHand, bool useSprintToggle)
        {
            if (leftHanded == useLeftHand && sprintToggle == useSprintToggle) return;
            leftHanded = useLeftHand; sprintToggle = useSprintToggle; ReleaseInput();
            if (sprint) sprint.ToggleMode = !arenaActions && sprintToggle;
            UpdateLayout(); RefreshPresentation();
        }
        public void SetViewport(Vector2 value, float keyboardInset = 0, bool keyboardVisible = false)
        {
            if (!Finite(value) || value.x < 1 || value.y < 1) return;
            keyboardInset = float.IsNaN(keyboardInset) || float.IsInfinity(keyboardInset) ? 0 : Mathf.Clamp(keyboardInset, 0, value.y);
            bool same = value == cssViewport && Mathf.Abs(keyboardInset - KeyboardInsetCss) < .1f && VirtualKeyboardVisible == keyboardVisible;
            KeyboardInsetCss = keyboardInset; VirtualKeyboardVisible = keyboardVisible;
            if (same) return;
            cssViewport = value; ReleaseInput(); UpdateLayout();
        }
        public Vector2 ConsumeLookDelta()
        {
            if (!CanRead) { ReleaseInput(); return Vector2.zero; }
            return look.ConsumeDelta();
        }
        public bool ConsumeJump() => Consume(jump);
        public bool ConsumeInteract() => Consume(interact);
        public bool ConsumePulseArenaReload() => arenaActions && Consume(sprint);
        public bool ConsumeCameraRecenter()
        {
            if (!CanRead) { ReleaseInput(); return false; }
            return look.ConsumeDoubleTap();
        }
        private bool Consume(LumenTouchButton button)
        {
            if (!CanRead) { ReleaseInput(); return false; }
            return button.ConsumePress();
        }

        /// <summary>Production modal/focus/pause path, also callable by actual uGUI fixtures.</summary>
        public void SetInputAllowed(bool allowed)
        {
            inputAllowed = allowed && hasFocus && !paused && isActiveAndEnabled;
            if (!requested || !inputAllowed) ReleaseInput();
            else if (controls && !controls.activeSelf) controls.SetActive(true);
            RefreshPresentation();
        }
        public void ReleaseInput()
        {
            movement?.Clear(); look?.Clear(); jump?.Clear(); interact?.Clear(); sprint?.Clear();
            if (controls && controls.activeSelf) controls.SetActive(false);
        }
        private void Update()
        {
            if (!controls) return;
            if (!explicitChoice)
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                requested = false;
#else
                requested = Application.isMobilePlatform || Touchscreen.current != null;
#endif
            }
            if (previousScreen.x != Screen.width || previousScreen.y != Screen.height || previousSafe != Screen.safeArea)
            { ReleaseInput(); UpdateLayout(); }
            SetInputAllowed(game != null && Application.isFocused && !paused && !game.ModalOpen && !game.PhotoMode
                && !(game.VR != null && game.VR.OwnsCamera));
        }
        private void OnApplicationFocus(bool focused) { hasFocus = focused; if (!focused) SetInputAllowed(false); }
        private void OnApplicationPause(bool value) { paused = value; if (value) SetInputAllowed(false); }
        private void OnDisable() { SetInputAllowed(false); }
        private void RefreshPresentation()
        {
            if (!controls || !interact || !cameraHint) return;
            bool racing = game != null && game.RaceActive;
            bool arena = game != null && game.PulseArenaActive;
            if (arenaActions != arena)
            {
                arenaActions = arena;
                sprint.Clear();
                sprint.HoldOnly = !arena;
                sprint.ToggleMode = !arena && sprintToggle;
            }
            // Discovery is contextual; jump and sprint remain in fixed thumb positions.
            bool available = arena || (racing ? game.HasRaceItem : game == null || game.Target != null);
            if (interact.gameObject.activeSelf != available) { if(!available)interact.Clear(); interact.gameObject.SetActive(available); }
            if (sprint.gameObject.activeSelf == racing) { sprint.Clear(); sprint.gameObject.SetActive(!racing); }
            jump.SetCaption(racing ? "Drift" : "Skok");
            interact.SetCaption(arena ? "Pulz" : racing ? (game.RaceHasCompanion ? "Pet\n" : "Použiť\n") + game.RaceItemName : "Objav");
            bool guide = game != null && game.Save != null && game.Save.Tutorial.Active && !game.Save.Tutorial.Complete;
            cameraHint.gameObject.SetActive(!racing && !look.GestureUsed && !guide && !available);
            if (game == null) cameraHint.gameObject.SetActive(!look.GestureUsed);
            if(cameraHintPlate)cameraHintPlate.gameObject.SetActive(cameraHint.gameObject.activeSelf);
            cameraHint.text = leftHanded ? "KAMERA\npotiahni vľavo" : "KAMERA\npotiahni vpravo";
            sprint.SetCaption(arena ? "Dobiť" : sprintToggle ? (sprint.Active ? "Beh\nzapnutý" : "Beh\nťukni") : "Beh\npodrž");
        }
        private void UpdateLayout()
        {
            if (!controls) return;
            var pixels = new Vector2(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));
            var logical = cssViewport;
            if (logical.x <= 0 || logical.y <= 0)
            {
                // Match the native HUD's logical viewport instead of trusting often missing monitor DPI.
#if UNITY_WEBGL && !UNITY_EDITOR
                logical = pixels;
#else
                float density = Mathf.Max(1, Mathf.Min(pixels.x / 1600, pixels.y / 900));
                logical = pixels / density;
#endif
            }
            ConfigureLayout(pixels, logical, Screen.safeArea);
        }

        /// <summary>One layout path in physical pixels and CSS-sized units, including safe-area insets.</summary>
        public void ConfigureLayout(Vector2 pixels, Vector2 logical, Rect safePixels)
        {
            if (!controls || !Finite(pixels) || !Finite(logical) || pixels.x < 1 || pixels.y < 1 || logical.x < 1 || logical.y < 1) return;
            ReleaseInput(); previousScreen = pixels; previousSafe = safePixels;
            float scale = Mathf.Max(.1f, pixels.x / logical.x); scaler.scaleFactor = scale;
            if (!Finite(new Vector2(safePixels.x, safePixels.y)) || !Finite(new Vector2(safePixels.width, safePixels.height))
                || safePixels.width <= 0 || safePixels.height <= 0) safePixels = new Rect(Vector2.zero, pixels);
            safePixels = Rect.MinMaxRect(Mathf.Clamp(safePixels.xMin, 0, pixels.x), Mathf.Clamp(safePixels.yMin, 0, pixels.y),
                Mathf.Clamp(safePixels.xMax, 0, pixels.x), Mathf.Clamp(safePixels.yMax, 0, pixels.y));
            if (safePixels.width <= 0 || safePixels.height <= 0) safePixels = new Rect(Vector2.zero, pixels);
            safe.anchorMin = safePixels.min / pixels; safe.anchorMax = safePixels.max / pixels;
            safe.offsetMin = safe.offsetMax = Vector2.zero;
            float width = safePixels.width / scale, height = safePixels.height / scale;
            bool narrow = width <= 340, landscape = width > height;
            float stickSize = narrow ? 96 : landscape ? 104 : width >= 700 ? 128 : 112;
            float inset = narrow ? 12 : 16, actionSize = narrow ? 60 : 64;
            float stickBottom = width < 312 ? 62 : 24;
            Place(movement.GetComponent<RectTransform>(), Vector2.zero, new Vector2(inset + stickSize / 2, stickBottom + stickSize / 2), new Vector2(stickSize, stickSize));
            movement.TravelRadius = stickSize / 2 - 24;
            Place(jump.GetComponent<RectTransform>(), new Vector2(1, 0), new Vector2(-inset - actionSize / 2, 20 + actionSize / 2), new Vector2(actionSize, actionSize));
            Place(interact.GetComponent<RectTransform>(), new Vector2(1, 0), new Vector2(-inset - actionSize / 2, 94 + actionSize / 2), new Vector2(actionSize, actionSize));
            Place(sprint.GetComponent<RectTransform>(), new Vector2(1, 0), new Vector2(-inset - actionSize - 12 - 26, 88 + 26), new Vector2(52, 52));
            if (landscape)
            {
                // Short landscape leaves the mentor guide above the right thumb, rather than under a stacked action.
                Place(jump.GetComponent<RectTransform>(), new Vector2(1, 0), new Vector2(-inset - actionSize / 2, 12 + actionSize / 2), new Vector2(actionSize, actionSize));
                Place(interact.GetComponent<RectTransform>(), new Vector2(1, 0), new Vector2(-inset - actionSize * 1.5f - 12, 12 + actionSize / 2), new Vector2(actionSize, actionSize));
                Place(sprint.GetComponent<RectTransform>(), new Vector2(1, 0), new Vector2(-inset - actionSize * 2 - 24 - 26, 18 + 26), new Vector2(52, 52));
            }
            if (leftHanded)
                foreach (var rect in new[] { movement.GetComponent<RectTransform>(), jump.GetComponent<RectTransform>(), interact.GetComponent<RectTransform>(), sprint.GetComponent<RectTransform>() })
                {
                    rect.anchorMin = rect.anchorMax = new Vector2(1 - rect.anchorMin.x, 0);
                    rect.anchoredPosition = new Vector2(-rect.anchoredPosition.x, rect.anchoredPosition.y);
                }
            var swipe = look.GetComponent<RectTransform>(); swipe.anchorMin = Vector2.zero; swipe.anchorMax = Vector2.one;
            float swipeBottom = landscape ? 140 : 172;
            swipe.offsetMin = new Vector2(leftHanded ? inset : width * .38f, swipeBottom);
            swipe.offsetMax = new Vector2(leftHanded ? -width * .38f : -inset, -Mathf.Min(80, Mathf.Max(0, height - swipeBottom - 44)));
            look.PixelScale = movement.PixelScale = scale; look.MaximumSegment = Mathf.Max(width, height) * 2;
            Place(cameraHint.rectTransform,new Vector2(.5f,0),new Vector2(0,landscape?100:75),new Vector2(narrow?84:116,26));
            Place(cameraHintPlate,new Vector2(.5f,0),new Vector2(0,landscape?100:75),new Vector2(narrow?96:128,26));
        }

        private LumenTouchButton Action(string label, string name, int fontSize)
        {
            var panel = Surface(name, safe, Ink, rounded);
            var edge = Surface("Brass edge", panel, Brass, null); edge.anchorMin = new Vector2(0, 0); edge.anchorMax = new Vector2(1, 0);
            edge.offsetMin = new Vector2(8, 0); edge.offsetMax = new Vector2(-8, 2); edge.GetComponent<Image>().raycastTarget = false;
            Text caption = Caption(panel, label, fontSize, Vector2.zero, new Vector2(44, 34));
            var button = panel.gameObject.AddComponent<LumenTouchButton>(); button.Face = panel.GetComponent<Image>();
            button.Caption = caption;
            button.Idle = Ink; button.Pressed = new Color(.36f, .28f, .16f, .96f); return button;
        }
        private static RectTransform Node(string name, Transform parent)
        { var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent, false); return rect; }
        private static RectTransform Surface(string name, Transform parent, Color color, Sprite sprite)
        { var rect = Node(name, parent); var image = rect.gameObject.AddComponent<Image>(); image.sprite = sprite; image.color = color; return rect; }
        private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        { rect.anchorMin = rect.anchorMax = anchor; rect.pivot = new Vector2(.5f, .5f); rect.anchoredPosition = position; rect.sizeDelta = size; }
        private static void Fill(RectTransform rect, float inset)
        { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = Vector2.one * inset; rect.offsetMax = Vector2.one * -inset; }
        private static Text Caption(Transform parent, string value, int size, Vector2 position, Vector2 bounds)
        {
            var rect = Node("Caption", parent); Place(rect, new Vector2(.5f, .5f), position, bounds);
            var text = rect.gameObject.AddComponent<Text>(); text.font = Resources.Load<Font>("Fonts/BarlowSemiCondensed-SemiBold") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = value; text.fontSize = size; text.alignment = TextAnchor.MiddleCenter; text.color = Chalk; text.raycastTarget = false;
            return text;
        }
        private static Sprite MakeSprite(bool square, out Texture2D texture)
        {
            texture = new Texture2D(64, 64, TextureFormat.RGBA32, false) { name = square ? "Numerion touch panel" : "Numerion touch ring" };
            for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
            {
                Vector2 q = new Vector2(Mathf.Abs(x - 31.5f), Mathf.Abs(y - 31.5f));
                float distance = square ? Vector2.Max(q - Vector2.one * 25, Vector2.zero).magnitude - 6 : q.magnitude - 31;
                texture.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(.5f - distance)));
            }
            texture.Apply(); return Sprite.Create(texture, new Rect(0, 0, 64, 64), new Vector2(.5f, .5f));
        }
        private void OnDestroy()
        {
            ReleaseInput(); if (Instance == this) Instance = null;
            Release(disc); Release(rounded); Release(discTexture); Release(roundedTexture);
        }
        private static void Release(Object value) { if (!value) return; if (Application.isPlaying) Destroy(value); else DestroyImmediate(value); }
        internal static bool Finite(Vector2 value) => !float.IsNaN(value.x) && !float.IsInfinity(value.x) && !float.IsNaN(value.y) && !float.IsInfinity(value.y);
    }

    public sealed class LumenTouchVector : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform Knob;
        public Image Feedback;
        public Color IdleTint, ActiveTint;
        public bool Swipe;
        public float PixelScale = 1, TravelRadius = 32, MaximumSegment = 4096, DeadZone = .12f;
        public Vector2 Value { get; private set; }
        public bool GestureUsed { get; private set; }
        public bool HasPointer => pointer != int.MinValue;
        private Vector2 previous, pending, pressPosition, lastTapPosition;
        private float gestureDistance, strokeDistance, pressedAt, lastTapAt = float.NegativeInfinity;
        private bool doubleTap;
        private int pointer = int.MinValue;
        public void OnPointerDown(PointerEventData e)
        {
            if (!isActiveAndEnabled || pointer != int.MinValue || e.button != PointerEventData.InputButton.Left || !LumenTouchControls.Finite(e.position)) return;
            pointer = e.pointerId; previous = pressPosition = e.position;
            strokeDistance = 0; pressedAt = Time.unscaledTime;
            if (!Swipe) UpdateStick(e);
            if (Feedback) Feedback.color = ActiveTint;
        }
        public void OnDrag(PointerEventData e)
        {
            if (!isActiveAndEnabled || e.pointerId != pointer || e.button != PointerEventData.InputButton.Left || !LumenTouchControls.Finite(e.position)) return;
            if (!Swipe) { UpdateStick(e); return; }
            Vector2 delta = (e.position - previous) / Mathf.Max(.1f, PixelScale); previous = e.position;
            if (delta.magnitude <= MaximumSegment)
            { pending += delta; gestureDistance += delta.magnitude; strokeDistance += delta.magnitude; GestureUsed |= gestureDistance >= 10; }
        }
        private void UpdateStick(PointerEventData e)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, e.position, e.pressEventCamera, out var local)) return;
            Vector2 displacement = Vector2.ClampMagnitude(local / Mathf.Max(1, TravelRadius), 1); float length = displacement.magnitude;
            float deadZone = Mathf.Clamp(DeadZone, 0, .5f);
            Value = length <= deadZone ? Vector2.zero : displacement / length * Mathf.InverseLerp(deadZone, 1, length);
            if (Knob) Knob.anchoredPosition = Value * TravelRadius;
        }
        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId != pointer || e.button != PointerEventData.InputButton.Left) return;
            if (Swipe)
            {
                float now = Time.unscaledTime, scale = Mathf.Max(.1f, PixelScale);
                bool tap = LumenTouchControls.Finite(e.position) && strokeDistance < 9
                    && Vector2.Distance(e.position, pressPosition) / scale < 9 && now - pressedAt <= .28f;
                if (tap && now - lastTapAt <= .32f && Vector2.Distance(e.position, lastTapPosition) / scale <= 32)
                { doubleTap = true; lastTapAt = float.NegativeInfinity; }
                else lastTapAt = tap ? now : float.NegativeInfinity;
                if (tap) lastTapPosition = e.position;
            }
            pointer = int.MinValue; Value = Vector2.zero;
            if (Knob) Knob.anchoredPosition = Vector2.zero; if (Feedback) Feedback.color = IdleTint;
        }
        public Vector2 ConsumeDelta() { Vector2 value = pending; pending = Vector2.zero; return value; }
        public bool ConsumeDoubleTap() { bool value = doubleTap; doubleTap = false; return value; }
        public void Clear() { pointer = int.MinValue; Value = pending = Vector2.zero; doubleTap = false; lastTapAt = float.NegativeInfinity; if (Knob) Knob.anchoredPosition = Vector2.zero; if(Feedback)Feedback.color=IdleTint; }
        private void OnDisable() { Clear(); }
    }

    public sealed class LumenTouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public Image Face;
        public Text Caption;
        public Color Idle, Pressed;
        public bool HoldOnly, ToggleMode;
        public bool Held { get; private set; }
        public bool Active => ToggleMode ? latched : Held;
        private int pointer = int.MinValue;
        private bool pending, latched;
        public void OnPointerDown(PointerEventData e)
        {
            if (!isActiveAndEnabled || pointer != int.MinValue || e.button != PointerEventData.InputButton.Left || !LumenTouchControls.Finite(e.position)) return;
            pointer = e.pointerId; Held = true; if(ToggleMode)latched=!latched; if (!HoldOnly) pending = true; RefreshFace();
        }
        public void OnPointerUp(PointerEventData e) { if (e.pointerId == pointer && e.button == PointerEventData.InputButton.Left) ReleaseHeld(); }
        public void OnPointerExit(PointerEventData e) { if (e.pointerId == pointer && e.button == PointerEventData.InputButton.Left) ReleaseHeld(); }
        private void ReleaseHeld() { pointer = int.MinValue; Held = false; RefreshFace(); }
        private void RefreshFace() { if(Face)Face.color=Active||Held?Pressed:Idle; }
        public void SetCaption(string text) { if(Caption&&Caption.text!=text)Caption.text=text; }
        public bool ConsumePress() { bool value = pending; pending = false; return value; }
        public void Clear() { pending = latched = false; ReleaseHeld(); }
        private void OnDisable() { Clear(); }
    }
}
