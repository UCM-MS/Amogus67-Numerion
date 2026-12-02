#if UNITY_EDITOR
using System;
using System.Collections.Generic;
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
    /// <summary>Real saved states and production guide layouts; no GPU or physical touch-device claim.</summary>
    public static class TutorialValidation
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private static int checks, screens;
        private static readonly string[] ActionFields = { "Walked", "TalkedToMira", "ClaimedPet", "EquippedPet", "OpenedMap", "VisitedPavilion", "OpenedQuiz", "AnsweredCorrectly" };

        [MenuItem("Numerion/Validate Guided First Steps")]
        public static void Run()
        {
            checks = screens = 0;
            CheckStates();
            var errors = new List<string>();
            Application.LogCallback capture = (message, stack, type) =>
            { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors.Add(message); };
            Application.logMessageReceived += capture;
            GameObject root = null, owner = null;
            LumenGame game = null;
            try
            {
                root = new GameObject("Numerion first steps validation", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
                root.hideFlags = HideFlags.DontSave; root.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
                var hud = root.AddComponent<LumenHud>();
                Set(hud, "canvas", root.GetComponent<Canvas>());
                var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                Set(hud, "font", font); Set(hud, "strongFont", font); Set(hud, "headingFont", font);
                owner = new GameObject("Inactive first steps fixture owner"); owner.SetActive(false); owner.hideFlags = HideFlags.DontSave;
                game = owner.AddComponent<LumenGame>();
                typeof(LumenGame).GetProperty("Save").SetValue(game, new GameSave { HasCreatedProfile = true });
                Set(hud, "game", game);
                var hudRoot = new GameObject("Actual guide HUD root", typeof(RectTransform)).GetComponent<RectTransform>();
                hudRoot.SetParent(root.transform, false); Stretch(hudRoot); Set(hud, "hudRoot", hudRoot);
                Call(hud, "BuildTutorialHud");
                foreach (var viewport in new[] { new Vector2(1280, 720), new Vector2(1024, 768), new Vector2(768, 1024),
                    new Vector2(390, 844), new Vector2(320, 568), new Vector2(844, 390) })
                    foreach (float scale in new[] { .85f, 1f, 1.2f }) CheckScreen(hud, root, game, viewport, scale);
                CheckWaypoints(hud, owner, game);
                Require(errors.Count == 0, "No actual Unity layout errors: " + string.Join(" | ", errors));
                Debug.Log("NUMERION_TUTORIAL_PASSED: " + checks + " checks across " + screens
                    + " actual production tracker/guide layouts; eight action-driven steps, legacy save migration, bounded walking, one-time completion reward and ownership-safe tutorial waypoints. GPU rendering and physical touch devices are not exercised by this headless check.");
            }
            finally
            {
                // The isolated owner must never write a test profile on destruction.
                if (game) typeof(LumenGame).GetProperty("Save").SetValue(game, null);
                if (root) Object.DestroyImmediate(root); if (owner) Object.DestroyImmediate(owner);
                Application.logMessageReceived -= capture;
            }
        }

        private static void CheckStates()
        {
            Require(AcademyTutorial.Titles.Length == AcademyTutorial.TotalSteps + 1
                && AcademyTutorial.Instructions.Length == AcademyTutorial.Titles.Length
                && AcademyTutorial.BriefInstructions.Length == AcademyTutorial.Titles.Length,
                "All eight steps and completion have matching titles and instructions.");
            for (int mask = 0; mask < 1 << AcademyTutorial.TotalSteps; mask++)
            {
                var guide = new AcademyTutorial { GuideVersion = AcademyTutorial.CurrentGuideVersion, Active = true };
                int expected = AcademyTutorial.TotalSteps;
                for (int bit = 0; bit < AcademyTutorial.TotalSteps; bit++)
                {
                    bool set = (mask & (1 << bit)) != 0;
                    typeof(AcademyTutorial).GetField(ActionFields[bit]).SetValue(guide, set);
                    if (!set && expected == AcademyTutorial.TotalSteps) expected = bit;
                }
                Require(guide.Step == expected && guide.Complete == (expected == AcademyTutorial.TotalSteps), "First unfinished action controls state " + mask + ".");
                var roundTrip = JsonUtility.FromJson<AcademyTutorial>(JsonUtility.ToJson(guide)); roundTrip.Normalize();
                Require(roundTrip.Step == expected && roundTrip.Active, "Actual JsonUtility preserves action state " + mask + ".");
                Require(roundTrip.TryClaimCompletionReward() == guide.Complete, "Only a completed action state can claim reward " + mask + ".");
                Require(!roundTrip.TryClaimCompletionReward(), "No repeat completion reward in state " + mask + ".");
                foreach (bool touch in new[] { false, true })
                    Require(!string.IsNullOrWhiteSpace(AcademyTutorial.Hint(expected, touch)), "Every state has an input-appropriate hint " + mask + ".");
            }
            string[] oldFields = { "Walked", "Jumped", "OpenedQuiz", "AnsweredCorrectly", "ClaimedPet", "EquippedPet" };
            for (int mask = 0; mask < 64; mask++)
            {
                var legacy = new AcademyTutorial { RewardClaimed = mask == 63 };
                for (int bit = 0; bit < oldFields.Length; bit++) typeof(AcademyTutorial).GetField(oldFields[bit]).SetValue(legacy, (mask & 1 << bit) != 0);
                legacy.Normalize();
                Require(legacy.GuideVersion == AcademyTutorial.CurrentGuideVersion, "Legacy version migrates " + mask + ".");
                Require(legacy.Complete == (mask == 63), "Completed legacy guide stays complete; partial legacy guide remains resumable " + mask + ".");
                Require(legacy.RewardClaimed == (mask == 63), "Migration never fabricates or clears a reward " + mask + ".");
            }
            var movement = new AcademyTutorial { Active = true }; movement.Normalize();
            foreach (float delta in new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity, -1, 0, 2, 150 }) movement.RecordWalkDistance(delta);
            Require(movement.Distance == 0 && !movement.Walked, "Invalid values and teleports do not count as walking.");
            movement.Active = false; movement.RecordWalkDistance(1); Require(movement.Distance == 0, "Paused guide does not count movement.");
            movement.Active = true;
            for (int i = 0; i < 32; i++) movement.RecordWalkDistance(.25f);
            Require(movement.Distance == 8 && movement.Walked && movement.Step == 1, "Eight actual metres lead to Mira, without requiring a jump.");
            movement.RecordWalkDistance(1); Require(movement.Distance == 8, "Walking progress stays bounded.");
            var collection = new CompanionCollection(); CompanionRules.ClaimStarter(collection, "ember"); CompanionRules.Equip(collection, "ember");
            var returning = new AcademyTutorial(); returning.Normalize(collection);
            Require(returning.ClaimedPet && returning.EquippedPet && !returning.Complete, "Existing real collection restores pet objectives without bypassing the guide.");
            foreach (float value in new[] { float.NaN, float.PositiveInfinity, -10, 100 })
            {
                var malformed = new AcademyTutorial { Distance = value }; malformed.Normalize();
                Require(!float.IsNaN(malformed.Distance) && malformed.Distance >= 0 && malformed.Distance <= 8, "Loaded walking progress is finite and bounded.");
            }
            var replay = new AcademyTutorial { RewardClaimed = true, GuideVersion = AcademyTutorial.CurrentGuideVersion };
            for (int bit = 0; bit < ActionFields.Length; bit++) typeof(AcademyTutorial).GetField(ActionFields[bit]).SetValue(replay, true);
            Require(replay.Complete && !replay.TryClaimCompletionReward(), "Replaying the completed guide cannot farm the old reward.");
        }

        private static void CheckScreen(LumenHud hud, GameObject root, LumenGame game, Vector2 viewport, float scale)
        {
            screens++;
            Set(hud, "layoutPreviewSize", viewport); Set(hud, "interfaceScale", scale);
            root.GetComponent<RectTransform>().sizeDelta = viewport / scale;
            var old = (GameObject)Get(hud, "modal"); if (old) Object.DestroyImmediate(old); Set(hud, "modal", null);
            Set(hud, "titleOpen", false);
            Call(hud, "LayoutTutorialHud", viewport.x / scale, viewport.y / scale, viewport.y > viewport.x, viewport.x < 1100 || viewport.y < 720);
            string context = viewport.x + "x" + viewport.y + "@" + scale;
            var card = (GameObject)Get(hud, "tutorialCard");
            for (int step = 0; step < AcademyTutorial.TotalSteps; step++)
            {
                SetStep(game.Save.Tutorial, step); Call(hud, "RefreshTutorialHud"); Canvas.ForceUpdateCanvases();
                Require(card.activeSelf, context + " active step " + step + " is visible even with a startup toast.");
                Require(!((Text)Get(hud,"tutorialKicker")).gameObject.activeSelf,context+" redundant tutorial kicker remains hidden.");
                foreach (string field in new[] { "tutorialTitle", "tutorialText" })
                {
                    var text = (Text)Get(hud, field);
                    Require(text.gameObject.activeSelf && !string.IsNullOrWhiteSpace(text.text), context + " actual " + field + " has visible content.");
                    Require(text.preferredHeight <= text.rectTransform.rect.height + 1, context + " actual " + field + " fits without clipping at step " + step + ".");
                    Inside((RectTransform)card.transform, text.rectTransform, context + " " + field + " lies inside tracker.");
                }
                foreach (string field in new[] { "tutorialAction", "tutorialSkip" })
                {
                    var button = (Button)Get(hud, field); var rect = (RectTransform)button.transform;
                    Require(button.gameObject.activeSelf && rect.rect.height * scale >= 43.5f && rect.rect.width * scale >= 43.5f,
                        context + " " + field + " remains an actual 44 CSS px action.");
                    Inside((RectTransform)card.transform, rect, context + " " + field + " remains inside tracker.");
                    var caption = button.GetComponentInChildren<Text>();
                    Require(caption.preferredHeight <= caption.rectTransform.rect.height + 1, context + " action caption fits step " + step + ".");
                }
                Inside((RectTransform)Get(hud, "hudRoot"), (RectTransform)card.transform, context + " entire tracker stays onscreen.");
            }
            game.Save.Tutorial.Active = false; Call(hud, "RefreshTutorialHud"); Require(!card.activeSelf, context + " pause hides tracker.");
            SetStep(game.Save.Tutorial, AcademyTutorial.TotalSteps); Call(hud, "RefreshTutorialHud"); Require(!card.activeSelf, context + " completion hides tracker.");
            SetStep(game.Save.Tutorial, 0); Call(hud, "ShowTutorialGuide");
            var body = (RectTransform)Get(hud, "body");
            for (int pass = 0; pass < 3; pass++)
            {
                Canvas.ForceUpdateCanvases(); LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)Get(hud, "modalPanel"));
                LayoutRebuilder.ForceRebuildLayoutImmediate(body);
            }
            var scroll = body.GetComponentInParent<ScrollRect>();
            Require(scroll is LumenScrollRect && scroll.vertical && !scroll.horizontal, context + " guide uses the repaired vertical scroller.");
            var actions=body.GetComponentsInChildren<Button>();
            Require(actions.Length>=3&&Array.Exists(actions,b=>b.GetComponentInChildren<Text>().text=="Všetky kroky a ovládanie"),context+" current-step guide keeps continue,pause and explicit access to all steps.");
            Require(!Array.Exists(body.GetComponentsInChildren<Text>(),t=>t.text==AcademyTutorial.Titles[1]),context+" next steps are not automatically stacked on the current-step page.");
            Object.DestroyImmediate((GameObject)Get(hud,"modal"));Set(hud,"modal",null);
            Call(hud,"ShowTutorialOverview");body=(RectTransform)Get(hud,"body");
            for(int pass=0;pass<3;pass++){Canvas.ForceUpdateCanvases();LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)Get(hud,"modalPanel"));LayoutRebuilder.ForceRebuildLayoutImmediate(body);}
            scroll=body.GetComponentInParent<ScrollRect>();
            Require(scroll is LumenScrollRect&&scroll.vertical&&!scroll.horizontal,context+" requested full guide retains repaired vertical scrolling.");
            Require(body.rect.height>scroll.viewport.rect.height,context+" requested eight-step overview remains scrollable.");
            foreach(string title in AcademyTutorial.Titles)
            {
                if(title==AcademyTutorial.Titles[AcademyTutorial.TotalSteps])continue;
                Require(Array.Exists(body.GetComponentsInChildren<Text>(),t=>t.text.EndsWith(title)),context+" requested overview contains"+title);
            }
            Object.DestroyImmediate((GameObject)Get(hud, "modal")); Set(hud, "modal", null);
        }

        private static void CheckWaypoints(LumenHud hud, GameObject owner, LumenGame game)
        {
            var world = new WorldLayout(); Set(game, "world", world);
            var mira = new GameObject("Tutorial validation Mira").AddComponent<InteractiveStation>(); mira.transform.SetParent(owner.transform);
            mira.Id = "npc-mira"; mira.transform.position = new Vector3(-4, .05f, 4); world.Stations.Add(mira);
            Set(hud, "titleOpen", false); Set(hud, "mapDestination", null); Set(hud, "tutorialTrackedStep", -1);
            SetStep(game.Save.Tutorial, 1); Call(hud, "RefreshTutorialHud");
            Require((Vector3?)Get(hud, "mapDestination") == mira.transform.position, "Mira objective assigns her real interaction target.");
            mira.transform.position += Vector3.right * .3f; Call(hud, "RefreshTutorialHud");
            Require((Vector3?)Get(hud, "mapDestination") == mira.transform.position, "Mira guidance follows local NPC movement.");
            Vector3 manual = new Vector3(15, 0, -10); Set(hud, "mapDestination", (Vector3?)manual);
            mira.transform.position += Vector3.right * .3f; Call(hud, "RefreshTutorialHud");
            Require((Vector3?)Get(hud, "mapDestination") == manual, "A player-selected destination is never overwritten by the guide.");
            game.Save.Tutorial.Active = false; Call(hud, "RefreshTutorialHud");
            Require((Vector3?)Get(hud, "mapDestination") == manual, "Pausing the guide preserves a player's own destination.");
            Set(hud, "mapDestination", null); SetStep(game.Save.Tutorial, 5); Call(hud, "RefreshTutorialHud");
            Require((Vector3?)Get(hud, "mapDestination") == AcademyWorld.SectionPositions[0] + new Vector3(0, 0, 6), "Pavilion guidance targets its walkable forecourt, away from the solid exhibit.");
            SetStep(game.Save.Tutorial, 6); Call(hud, "RefreshTutorialHud");
            Require(Get(hud, "mapDestination") == null, "Completing a route releases only the guide's own destination.");
        }

        private static void SetStep(AcademyTutorial guide, int step)
        {
            guide.GuideVersion = AcademyTutorial.CurrentGuideVersion; guide.Active = true;
            for (int bit = 0; bit < ActionFields.Length; bit++) typeof(AcademyTutorial).GetField(ActionFields[bit]).SetValue(guide, bit < step);
        }
        private static void Stretch(RectTransform rect) { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }
        private static void Inside(RectTransform parent, RectTransform child, string context)
        {
            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(parent, child);
            Require(bounds.min.x >= parent.rect.xMin - 1 && bounds.max.x <= parent.rect.xMax + 1
                && bounds.min.y >= parent.rect.yMin - 1 && bounds.max.y <= parent.rect.yMax + 1, context);
        }
        private static object Call(LumenHud hud, string method, params object[] args) => typeof(LumenHud).GetMethod(method, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Invoke(hud, args);
        private static object Get(object obj, string field) => obj.GetType().GetField(field, Private).GetValue(obj);
        private static void Set(object obj, string field, object value) => obj.GetType().GetField(field, Private).SetValue(obj, value);
        private static void Require(bool condition, string message) { checks++; if (!condition) throw new InvalidOperationException("First steps validation: " + message); }
    }
}
#endif
