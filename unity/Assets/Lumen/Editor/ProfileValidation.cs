#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Lumen.Core;
using Lumen.Runtime;
using Lumen.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Lumen.Editor
{
    /// <summary>Exercises the production character form and its real layout; does not claim GPU output.</summary>
    public static class ProfileValidation
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private static int checks, screens;

        [MenuItem("Numerion/Validate Character Editor")]
        public static void Run()
        {
            checks = screens = 0;
            var errors = new List<string>();
            Application.LogCallback capture = (message, stack, type) =>
            { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors.Add(message); };
            Application.logMessageReceived += capture;
            GameObject root = null;
            try
            {
                root = new GameObject("Numerion character editor validation", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
                root.hideFlags = HideFlags.DontSave; root.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
                var hud = root.AddComponent<LumenHud>(); Set(hud, "canvas", root.GetComponent<Canvas>());
                // Production buttons route their click sound through the owner. Keep a real,
                // inactive owner so Awake cannot load a profile or start a world/network here.
                var owner = new GameObject("Inactive character editor owner");
                owner.SetActive(false); owner.transform.SetParent(root.transform, false);
                Set(hud, "game", owner.AddComponent<LumenGame>());
                var hudRoot = new GameObject("HUD root", typeof(RectTransform)).GetComponent<RectTransform>();
                hudRoot.SetParent(root.transform, false); Set(hud, "hudRoot", hudRoot);
                var regular = Resources.Load<Font>("Fonts/BarlowSemiCondensed-Regular") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                var strong = Resources.Load<Font>("Fonts/BarlowSemiCondensed-SemiBold") ?? regular;
                Set(hud, "font", regular); Set(hud, "strongFont", strong); Set(hud, "headingFont", strong);
                foreach (var window in new[] {new Vector2(1280, 720), new Vector2(1024, 768), new Vector2(768, 1024), new Vector2(390, 844), new Vector2(941, 764), new Vector2(844, 390), new Vector2(320, 568)})
                    foreach (float scale in new[] {1f, .85f, 1.2f})
                        CheckScreen(hud, root, new Vector2(window.x, window.y - 48), scale);
                CheckCancelAndOwnedLook(hud, root);
                CheckGradeTransition(hud);
                Require(errors.Count == 0, "Actual Unity character editor errors: " + string.Join(" | ", errors));
                Debug.Log("NUMERION_PROFILE_UI_PASSED: " + checks + " checks across " + screens
                    + " actual production profile layouts including 844x390 short landscape and 320x568 portrait at85/100/120percent; retained categories, fixed preview/save/cancel bounds, independent options scroll,44CSS controls, mixed wardrobe drafts, locked preview isolation, grade transition, framing and confirm/cancel behavior. GPU preview rendering is not exercised by this headless check.");
            }
            finally { if (root) Object.DestroyImmediate(root); Application.logMessageReceived -= capture; }
        }

        private static void CheckScreen(LumenHud hud, GameObject root, Vector2 viewport, float scale)
        {
            screens++;
            Set(hud, "layoutPreviewSize", viewport); Set(hud, "interfaceScale", scale);
            root.GetComponent<RectTransform>().sizeDelta = viewport / scale;
            Call(hud, "CleanupProfilePreview");
            var old = (GameObject)Get(hud, "modal"); if (old) Object.DestroyImmediate(old);
            Set(hud, "modal", null);
            Call(hud, "Open", "Tvoja postava", "OBJAVITEĽ / ŽIVÝ 3D NÁHĽAD");
            var original = new PlayerAppearance { SkinTone = 1, OutfitColor = 2, HairStyle = 0, Accessory = 0 };
            var source = new AvatarAppearance { SkinIndex = 1, ColorIndex = 2, Hair = 0, Hat = 0, Backpack = 0 };
            int saved = 0, savedGrade = 0, savedSkin = -1, savedOutfit = -1, savedHair = -1, savedAccessory = -1;
            string savedName = null;
            Action<string, int, int, int, int, int> commit = (name, grade, skin, outfit, hair, accessory) =>
            { saved++; savedName = name; savedGrade = grade; savedSkin = skin; savedOutfit = outfit; savedHair = hair; savedAccessory = accessory; };
            Call(hud, "BuildProfileContent", "Náhľad", 7, original, source, commit, false, false);
            Rebuild(hud);
            string context = viewport.x + "x" + viewport.y + "@" + scale;
            var body = (RectTransform)Get(hud, "body");
            var preview = (RectTransform)Get(hud, "profilePreviewPanel");
            var footer = (RectTransform)Get(hud, "profileFooter");
            var rootRect = (RectTransform)Get(hud, "profileEditorRoot");
            var outer = body.GetComponentInParent<ScrollRect>();
            var options = (ScrollRect)Get(hud, "profileControlsScroll");
            var rotation = (RectTransform)Get(hud, "profileRotationRow");
            var image = (RectTransform)Get(hud, "profileImageRect");
            Require(!outer.vertical && !outer.horizontal, context + " modal cannot scroll the preview offscreen.");
            Require(options is LumenScrollRect && options.vertical && !options.horizontal, context + " only options use the normalized scroll implementation.");
            Require(options.viewport.rect.height >= 79, context + " useful options viewport stays visible.");
            float availableHeight = rootRect.rect.height - 44f / Mathf.Min(1, scale) - 10;
            bool expectedWide = rootRect.rect.width >= 740 || (availableHeight < 260 && rootRect.rect.width >= 500);
            Require((bool)Get(hud, "profileWide") == expectedWide, context + " height-aware responsive split.");
            AssertRectInside(body, rootRect, context + " fixed editor cannot overflow its actual body viewport.");
            AssertRectInside(body, options.GetComponent<RectTransform>(), context + " complete options panel stays inside the modal.");
            Require(image.rect.width * scale >= 56 && image.rect.height * scale >= 44,
                context + " a useful live image remains visible beside the editing controls.");
            if (!expectedWide && viewport.x < 620)
            {
                Require(!((Text)Get(hud, "profilePreviewName")).gameObject.activeSelf && !((Text)Get(hud, "profilePreviewHint")).gameObject.activeSelf,
                    context + " portrait phone preview gives its height to the model instead of repeating the name and hint.");
                if (viewport.y >= 700) Require(image.rect.height * scale >= 130,
                    context + " tall phone keeps at least130CSS pixels of actual model surface for readable face and accessory details.");
            }
            AssertInside(body, preview, context + " full preview panel stays inside the modal.");
            AssertInside(body, footer, context + " confirmation stays inside the modal.");
            AssertInside(preview, image, context + " image stays inside preview frame.");
            AssertInside(preview, rotation, context + " rotation controls stay inside preview frame.");
            Bounds previewBounds = RectBounds(rootRect, preview);
            Bounds optionsBounds = RectBounds(rootRect, options.GetComponent<RectTransform>());
            Bounds footerBounds = RectBounds(rootRect, footer);
            Require(footerBounds.max.y <= Mathf.Min(previewBounds.min.y, optionsBounds.min.y) - 8,
                context + " fixed confirmation remains separated from both editor panels.");
            if (expectedWide) Require(previewBounds.max.x <= optionsBounds.min.x - 8,
                context + " landscape preview and options columns never overlap.");
            else Require(optionsBounds.max.y <= previewBounds.min.y - 8,
                context + " portrait preview and options rows never overlap.");
            Require(footer.rect.height * scale >= 43.5f, context + " confirm retains44CSS height.");
            var imageBounds = RectBounds(preview, image);
            var rotationBounds = RectBounds(preview, rotation);
            Require(imageBounds.max.x <= rotationBounds.min.x + 1 || imageBounds.min.x >= rotationBounds.max.x - 1
                || imageBounds.max.y <= rotationBounds.min.y + 1 || imageBounds.min.y >= rotationBounds.max.y - 1,
                context + " image and rotation targets occupy separate regions.");
            var rotationButtons = rotation.GetComponentsInChildren<Button>();
            Require(rotationButtons.Length == 3, context + " left, front and right rotation controls exist.");
            foreach (var button in rotationButtons)
            {
                var rect = (RectTransform)button.transform;
                Require(rect.rect.width * scale >= 43.5f && rect.rect.height * scale >= 43.5f,
                    context + " rotation control retains44CSS target.");
            }
            var fixedPosition = preview.position; var fixedFooter = footer.position;
            options.verticalNormalizedPosition = 0; Canvas.ForceUpdateCanvases();
            Require((preview.position - fixedPosition).sqrMagnitude < .01f && (footer.position - fixedFooter).sqrMagnitude < .01f,
                context + " scrolling options cannot move preview or confirmation.");
            var input = options.content.GetComponentInChildren<InputField>();
            input.text = "Nový objaviteľ";
            var editorPreview = Get(hud, "profilePreview");
            var buttons = options.content.GetComponentsInChildren<Button>();
            CheckCategory(hud, root, scale, 0, context);
            Require(input.GetComponent<RectTransform>().rect.height * scale >= 43.5f,
                context + " name input retains44CSS height.");
            for (int chosen = 7; chosen <= 9; chosen++)
            {
                var caption = buttons.Single(b => b.name == "Grade option " + chosen).GetComponentInChildren<Text>();
                Require(caption.text == chosen + "." && caption.preferredWidth <= caption.rectTransform.rect.width + .5f,
                    context + " compact grade caption fits its actual available width.");
                caption.cachedTextGenerator.Populate(caption.text, caption.GetGenerationSettings(caption.rectTransform.rect.size));
                Require(caption.cachedTextGenerator.lineCount == 1,
                    context + " grade choice stays on one line without stranded letters.");
            }
            buttons.Single(b => b.name == "POKOŽKA 5").onClick.Invoke();
            buttons.Single(b => b.name == "Grade option 9").onClick.Invoke();
            Require(options.content.GetComponentsInChildren<Text>().Single(t => t.name == "Selected grade").text.Contains(CurriculumLabels.Grade(9)),
                context + " the selected-grade heading immediately shows the draft grade.");
            CheckCategory(hud, root, scale, 1, context);
            buttons = options.content.GetComponentsInChildren<Button>();
            Require(input.text == "Nový objaviteľ" && ReferenceEquals(editorPreview, Get(hud, "profilePreview")), context + " category switching preserves the same name draft and preview owner.");
            buttons.Single(b => b.name == "OBLEČENIE 8").onClick.Invoke();
            buttons.Single(b => b.GetComponentInChildren<Text>().text.StartsWith("Účes:")).onClick.Invoke();
            var framing = buttons.Single(b => b.name == "Character portrait framing");
            var retainedPreview = (LumenCharacterPreview)Get(hud, "profilePreview");
            framing.onClick.Invoke(); Require(retainedPreview.PortraitFraming, context + " face framing can be selected without replacing the preview.");
            framing.onClick.Invoke(); Require(!retainedPreview.PortraitFraming, context + " full-body framing restores the same preview.");
            CheckCategory(hud, root, scale, 2, context);
            var equip = Option(options, "Character accessory equip");
            BrowseTo(options, WardrobeSlot.Head, 1);
            Require(equip.gameObject.activeSelf, context + " an owned item can be equipped.");
            equip.onClick.Invoke();
            BrowseTo(options, WardrobeSlot.Back, 2);
            equip.onClick.Invoke();
            BrowseTo(options, WardrobeSlot.Face, 4);
            var confirm = footer.GetComponentsInChildren<Button>().Single(b => b.name == "Confirm character draft");
            Require(confirm.interactable && !equip.gameObject.activeSelf, context + " a locked preview does not block unrelated profile edits.");
            equip.onClick.Invoke();
            var purchase = Option(options, "Character accessory purchase");
            Require(purchase.gameObject.activeSelf && !purchase.interactable && purchase.GetComponentInChildren<Text>().text.Contains("60"),
                context + " zero-coin fixture sees the explicit60coin cost and cannot buy.");
            Require(saved == 0 && original.SkinTone == 1 && original.OutfitColor == 2 && original.HairStyle == 0 && original.Accessory == 0,
                context + " all appearance edits remain an isolated draft.");
            Require(source.SkinIndex == 1 && source.ColorIndex == 2 && source.Hair == 0 && source.Backpack == 0,
                context + " preview input appearance is not mutated.");
            confirm.onClick.Invoke();
            Require(saved == 1 && savedName == "Nový objaviteľ" && savedGrade == 9
                && savedSkin == 4 && savedOutfit == 7 && savedHair == 1
                && WardrobeCatalog.GetSlot(savedAccessory, WardrobeSlot.Head) == 1
                && WardrobeCatalog.GetSlot(savedAccessory, WardrobeSlot.Back) == 2
                && WardrobeCatalog.GetSlot(savedAccessory, WardrobeSlot.Face) == 0,
                context + " confirmation passes both equipped pieces and the grade, with the locked piece confined to the preview.");
            Require(input.characterLimit == 20 && input.lineType == InputField.LineType.SingleLine,
                context + " identity input preserves the shared20character limit.");
            var renderer = (LumenCharacterPreview)Get(hud, "profilePreview");
            renderer.Rotate(35); Require(Mathf.Abs(renderer.Rotation - 35) < .01f, context + " rotation state is controllable before rendering.");
            renderer.Rotate(float.NaN); renderer.Rotate(float.PositiveInfinity);
            Require(Mathf.Abs(renderer.Rotation - 35) < .01f, context + " nonfinite rotation cannot corrupt the preview.");
            renderer.ResetRotation(); Require(Mathf.Abs(renderer.Rotation) < .01f, context + " reset returns the front orientation.");
            footer.GetComponentsInChildren<Button>().Single(b => b.name == "Cancel character draft").onClick.Invoke();
            Require(Get(hud, "profilePreview") == null && !renderer.HasRenderingTarget,
                context + " cancelling releases preview ownership without another commit.");
            Require(saved == 1 && original.Accessory == 0 && original.OutfitColor == 2, context + " cancellation does not commit the draft or mutate the source.");
            Call(hud, "CleanupProfilePreview");
        }

        private static void CheckCategory(LumenHud hud, GameObject root, float scale, int category, string context)
        {
            var preview = Get(hud, "profilePreview");
            var options = (ScrollRect)Get(hud, "profileControlsScroll");
            var tabRow = (RectTransform)Get(hud, "profileTabs");
            var tabs = tabRow.GetComponentsInChildren<Button>();
            tabs.Single(b => b.name == "Character category " + category).onClick.Invoke(); Rebuild(hud);
            var groups = (RectTransform[])Get(hud, "profileCategoryGroups");
            Require(groups.Count(g => g.gameObject.activeSelf) == 1 && groups[category].gameObject.activeSelf,
                context + " only the selected character category is presented.");
            Require(ReferenceEquals(preview, Get(hud, "profilePreview")), context + " categories never replace the live preview.");
            foreach (var button in options.content.GetComponentsInChildren<Button>())
            {
                var rect = (RectTransform)button.transform;
                Require(rect.rect.width * scale >= 43.5f && rect.rect.height * scale >= 43.5f,
                    context + " category" + category + " keeps every actual action at44CSS pixels.");
                float hidden = Mathf.Max(0, options.content.rect.height - options.viewport.rect.height);
                Bounds inContent = RectTransformUtility.CalculateRelativeRectTransformBounds(options.content, rect);
                float offset = Mathf.Clamp(options.content.rect.yMax - inContent.center.y - options.viewport.rect.height * .5f, 0, hidden);
                options.verticalNormalizedPosition = hidden > .001f ? 1 - offset / hidden : 1;
                Canvas.ForceUpdateCanvases();
                Bounds inViewport = RectTransformUtility.CalculateRelativeRectTransformBounds(options.viewport, rect);
                Require(inViewport.min.y >= options.viewport.rect.yMin - 1 && inViewport.max.y <= options.viewport.rect.yMax + 1,
                    context + " category" + category + " scroll can reach the complete action target.");
            }
            if (tabRow.parent != options.content)
            {
                AssertRectInside((RectTransform)options.transform, tabRow, context + " pinned tabs stay inside options.");
                Require(RectBounds((RectTransform)options.transform, tabRow).min.y >= RectBounds((RectTransform)options.transform, options.viewport).max.y - 1,
                    context + " pinned tabs leave the scroll viewport unobstructed.");
                foreach (var tab in tabs) Require(((RectTransform)tab.transform).rect.height * scale >= 43.5f,
                    context + " pinned category tabs retain their touch target.");
            }
            options.verticalNormalizedPosition = 1;
        }

        private static Button Option(ScrollRect options, string name) =>
            options.content.GetComponentsInChildren<Button>(true).Single(b => b.name == name);

        private static void BrowseTo(ScrollRect options, WardrobeSlot slot, int item)
        {
            Option(options, "Wardrobe slot " + slot).onClick.Invoke();
            var caption = options.content.GetComponentsInChildren<Text>(true).Single(t => t.name == "Character accessory title");
            string name = WardrobeCatalog.Find(item).Name + " · ";
            var next = Option(options, "Character accessory next");
            for (int step = 0; !caption.text.StartsWith(name, StringComparison.Ordinal) && step <= WardrobeCatalog.Items.Count; step++)
                next.onClick.Invoke();
            Require(caption.text.StartsWith(name, StringComparison.Ordinal), "The real slot carousel can reach " + name);
        }

        private static void CheckCancelAndOwnedLook(LumenHud hud, GameObject root)
        {
            var game = (LumenGame)Get(hud, "game");
            var saveField = typeof(LumenGame).GetField("<Save>k__BackingField", Private);
            var previousSave = saveField.GetValue(game);
            try
            {
                var isolated = new GameSave { HasCreatedProfile = true };
                isolated.Profile.Progress.Coins = 500; isolated.Profile.Progress.XP = 123;
                saveField.SetValue(game, isolated);
                int commits = 0, selected = -1;
                foreach (bool owned in new[] { false, true })
                {
                    screens++;
                    if (owned) Require(WardrobeCatalog.TryPurchase(isolated.Profile.Progress, isolated.Purchases, 6, out _), "The owned-look UI fixture uses the real150coin purchase rule in memory.");
                    string before = JsonUtility.ToJson(isolated);
                    Set(hud, "layoutPreviewSize", new Vector2(390, 796)); Set(hud, "interfaceScale", 1f);
                    root.GetComponent<RectTransform>().sizeDelta = new Vector2(390, 796);
                    Call(hud, "CleanupProfilePreview"); var old = (GameObject)Get(hud, "modal"); if (old) Object.DestroyImmediate(old); Set(hud, "modal", null);
                    Call(hud, "Open", "Tvoja postava", "");
                    Call(hud, "BuildProfileContent", "Pôvodné meno", 7, new PlayerAppearance { Accessory = 6 }, new AvatarAppearance { Accessory = 6 },
                        (Action<string, int, int, int, int, int>)((a, b, c, d, e, f) => { commits++; selected = f; }), false, false);
                    Rebuild(hud); CheckCategory(hud, root, 1, 2, "Owned/cancel fixture");
                    var options = (ScrollRect)Get(hud, "profileControlsScroll"); var footer = (RectTransform)Get(hud, "profileFooter");
                    var confirm = footer.GetComponentsInChildren<Button>().Single(b => b.name == "Confirm character draft");
                    BrowseTo(options, WardrobeSlot.Head, 6);
                    var purchase = Option(options, "Character accessory purchase");
                    var wallet = options.content.GetComponentsInChildren<Text>().Single(t => t.name == "Character wallet balance");
                    Require(confirm.interactable && purchase.gameObject.activeSelf != owned, "Actual editor gates the purchase row by the existing receipt and leaves other edits available.");
                    Require(wallet.text.Contains(owned ? "350" : "500"), "The actual wardrobe UI reads the existing wallet after a real in-memory debit.");
                    if (owned)
                    {
                        confirm.onClick.Invoke();
                        Require(commits == 1 && WardrobeCatalog.GetSlot(selected, WardrobeSlot.Head) == 6,
                            "An owned premium draft reaches the real apply callback exactly once.");
                    }
                    footer.GetComponentsInChildren<Button>().Single(b => b.name == "Cancel character draft").onClick.Invoke();
                    Require(commits == (owned ? 1 : 0) && Get(hud, "profilePreview") == null, "Explicit cancel discards an uncommitted preview and never invokes apply.");
                    Require(JsonUtility.ToJson(isolated) == before, "Opening, previewing, confirming through the fixture delegate and cancelling never mutate or persist the game save.");
                }
            }
            finally { saveField.SetValue(game, previousSave); }
        }

        private static void CheckGradeTransition(LumenHud hud)
        {
            var game = (LumenGame)Get(hud, "game");
            var saveField = typeof(LumenGame).GetField("<Save>k__BackingField", Private);
            var currentField = typeof(LumenGame).GetField("<CurrentQuestion>k__BackingField", Private);
            var priorSave = saveField.GetValue(game);
            var priorQuestion = currentField.GetValue(game);
            try
            {
                var save = new GameSave { HasCreatedProfile = true };
                save.Profile.Grade = 7;
                save.Profile.Progress.Coins = 120;
                save.Profile.Appearance.Accessory = 6; // A legacy look without an unlock receipt.
                var catalog = ContentCatalog.CreateDefault();
                var learning = new LearningService(catalog);
                var tests = new StudyTestService(catalog);
                save.ActiveStudyTest = tests.CreateTest(save.Profile, Subject.Mathematics, 7);
                var retainedTest = save.ActiveStudyTest;
                var active = learning.BeginQuestion(save.Profile, Subject.Mathematics, DateTime.UtcNow, true);
                currentField.SetValue(game, active);
                saveField.SetValue(game, save);
                var change = typeof(LumenGame).GetMethod("ChangeStudyGrade", Private);
                for (int grade = 8; grade <= 9; grade++)
                {
                    Require((bool)change.Invoke(game, new object[] { grade }) && save.Profile.Grade == grade,
                        "Changing the study grade works independently of an old cosmetic receipt.");
                    Require(game.CurrentQuestion == null && save.Profile.Progress.ActiveQuestionId.Length == 0,
                        "Only the old grade's open question is cleared.");
                    Require(ReferenceEquals(retainedTest, save.ActiveStudyTest) && save.Profile.Appearance.Accessory == 6 && save.Profile.Progress.Coins == 120,
                        "Changing grade preserves the saved test, outfit and wallet.");
                    var next = learning.BeginQuestion(save.Profile, Subject.Mathematics, DateTime.UtcNow, true);
                    currentField.SetValue(game, next);
                    var lessons = LessonCatalog.GetLessons(grade, Subject.Mathematics);
                    Require(next?.Grade == grade && tests.CreateTest(save.Profile, Subject.Mathematics, grade).Grade == grade
                        && lessons.Count > 0 && lessons.All(lesson => lesson.Grade == grade),
                        "The chosen grade selects matching practice questions, tests and lessons.");
                }
            }
            finally { saveField.SetValue(game, priorSave); currentField.SetValue(game, priorQuestion); }
        }

        private static void Rebuild(LumenHud hud)
        {
            for (int pass = 0; pass < 4; pass++)
            {
                Canvas.ForceUpdateCanvases();
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)Get(hud, "modalPanel"));
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)Get(hud, "body"));
                Call(hud, "RefreshProfileEditor");
                var options = (ScrollRect)Get(hud, "profileControlsScroll");
                LayoutRebuilder.ForceRebuildLayoutImmediate(options.content);
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)Get(hud, "profileRotationRow"));
            }
        }
        private static Bounds RectBounds(RectTransform parent, RectTransform child)
        {
            // Panel bounds intentionally exclude its masked, scrollable descendants.
            var corners = new Vector3[4]; child.GetWorldCorners(corners);
            var bounds = new Bounds(parent.InverseTransformPoint(corners[0]), Vector3.zero);
            for (int i = 1; i < corners.Length; i++) bounds.Encapsulate(parent.InverseTransformPoint(corners[i]));
            return bounds;
        }
        private static void AssertRectInside(RectTransform parent, RectTransform child, string message)
        {
            Bounds bounds = RectBounds(parent, child);
            Require(bounds.min.x >= parent.rect.xMin - 1 && bounds.max.x <= parent.rect.xMax + 1
                && bounds.min.y >= parent.rect.yMin - 1 && bounds.max.y <= parent.rect.yMax + 1, message);
        }
        private static void AssertInside(RectTransform parent, RectTransform child, string message)
        {
            Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(parent, child);
            Require(bounds.min.x >= parent.rect.xMin - 1 && bounds.max.x <= parent.rect.xMax + 1
                && bounds.min.y >= parent.rect.yMin - 1 && bounds.max.y <= parent.rect.yMax + 1, message);
        }
        private static object Call(LumenHud hud, string method, params object[] args) => typeof(LumenHud).GetMethod(method, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Invoke(hud, args);
        private static object Get(LumenHud hud, string field) => typeof(LumenHud).GetField(field, Private).GetValue(hud);
        private static void Set(LumenHud hud, string field, object value) => typeof(LumenHud).GetField(field, Private).SetValue(hud, value);
        private static void Require(bool condition, string message)
        { checks++; if (!condition) throw new InvalidOperationException("Character profile UI validation: " + message); }
    }
}
#endif
