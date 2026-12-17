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
    /// <summary>Real saved states and production guide layouts; no GPU or physical touch-device claim.</summary>
    public static class TutorialValidation
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private static int checks, screens;
        private static readonly string[] ActionFields = { "Walked", "TalkedToMira", "ClaimedPet", "EquippedPet", "OpenedMap",
            "VisitedPavilion", "OpenedQuiz", "AnsweredCorrectly", "VisitedLibrary", "OpenedTextbook" };

        [MenuItem("Numerion/Validate Guided First Steps")]
        public static void Run()
        {
            checks = screens = 0;
            CheckStates();
            CheckFirstJourney();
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
                var font = Resources.Load<Font>("Fonts/BarlowSemiCondensed-Regular") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                var strongFont = Resources.Load<Font>("Fonts/BarlowSemiCondensed-SemiBold") ?? font;
                Set(hud, "font", font); Set(hud, "strongFont", strongFont); Set(hud, "headingFont", strongFont);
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
                CheckQuestTracking(hud, owner, game);
                CheckCompanionHandoff(hud, game);
                CheckAnswerHandoff(hud, game);
                Require(errors.Count == 0, "No actual Unity layout errors: " + string.Join(" | ", errors));
                Debug.Log("NUMERION_TUTORIAL_PASSED: " + checks + " checks across " + screens
                    + " actual production tracker/guide layouts; ten action-driven steps, legacy save migration, bounded walking, contextual handoffs, one-time completion reward and ownership-safe waypoints.");
            }
            finally
            {
                // The isolated owner must never write a test profile on destruction.
                if (game) typeof(LumenGame).GetProperty("Save").SetValue(game, null);
                if (root) Object.DestroyImmediate(root); if (owner) Object.DestroyImmediate(owner);
                Application.logMessageReceived -= capture;
            }
        }

        private static void CheckFirstJourney()
        {
            var resolve = typeof(LumenGame).GetMethod("ResolveFirstJourney", BindingFlags.Static | BindingFlags.NonPublic);
            var save = new GameSave();
            string Stage(int island = -1) => resolve.Invoke(null, new object[] { save, island }).ToString();

            Require(Stage() == "Inactive", "An old save does not start Mirina výprava on its own.");
            save.Purchases.Add("academy-first-journey:v1:started");
            Require(Stage() == "Foundations", "Meeting Mira does not skip the first steps.");
            SetStep(save.Tutorial, AcademyTutorial.TotalSteps);
            Require(Stage() == "Library", "Opening the tutorial book does not complete the new exercise.");
            save.Purchases.Add("academy-first-journey:v1:library");
            Require(Stage() == "Market", "An answered textbook exercise unlocks the market visit.");
            save.Purchases.Add("academy-first-journey:v1:market");
            Require(Stage() == "Expedition", "Opening the practice chest unlocks the expedition.");

            var question = OfflineFieldExpeditionRules.Question(7, 0);
            const string pointB = "expedition-field-0-1";
            Require(OfflineFieldExpeditionRules.RecordObservation(save.Purchases, 7, 0, 0, "expedition-field-0-0", 0, 0)
                && OfflineFieldExpeditionRules.RecordObservation(save.Purchases, 7, 0, 1, pointB, 0, 0)
                && !OfflineFieldExpeditionRules.RecordAnswer(save.Purchases, 7, 0, question.Id, (question.CorrectOption + 1) % question.Options.Length, pointB, 0, 0)
                && Stage() == "Expedition", "A wrong field answer keeps the expedition active.");
            Require(OfflineFieldExpeditionRules.RecordAnswer(save.Purchases, 7, 0, question.Id, question.CorrectOption, pointB, 0, 0)
                && Stage(0) == "Expedition", "After the correct field answer, the island still offers the return portal.");

            save.Profile.Grade = 9;
            save = JsonUtility.FromJson<GameSave>(JsonUtility.ToJson(save));
            Require(Stage() == "Chronicle", "Changing grade and reloading keeps progress from the completed island.");
            save.Purchases.Add("academy-first-journey:v1:paused");
            Require(Stage() == "Paused", "Pausing suspends guidance without clearing earned progress.");
            save.Purchases.Remove("academy-first-journey:v1:paused");
            Require(Stage() == "Chronicle", "Resuming returns to the unfinished Chronicle objective.");
            save.Purchases.Add(AcademyStoryRules.FirstGuardian.Receipt);
            Require(Stage() == "Complete", "The saved guardian victory completes the journey.");
        }

        private static void CheckStates()
        {
            Require(AcademyTutorial.Titles.Length == AcademyTutorial.TotalSteps + 1
                && AcademyTutorial.Instructions.Length == AcademyTutorial.Titles.Length
                && AcademyTutorial.BriefInstructions.Length == AcademyTutorial.Titles.Length,
                "All ten steps and completion have matching titles and instructions.");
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
            var priorGuide = new AcademyTutorial();
            SetStep(priorGuide, AcademyTutorial.LibraryStep);
            priorGuide.GuideVersion = 2;
            priorGuide.RewardClaimed = true;
            priorGuide.Normalize();
            Require(priorGuide.Complete && !priorGuide.TryClaimCompletionReward(), "Completed v2 guides stay finished with their prior reward.");
            SetStep(priorGuide, AcademyTutorial.AnswerStep);
            priorGuide.GuideVersion = 2;
            priorGuide.RewardClaimed = false;
            priorGuide.Normalize();
            Require(priorGuide.Step == AcademyTutorial.AnswerStep && !priorGuide.VisitedLibrary,
                "An unfinished v2 guide resumes at the saved answer and includes the new library chapter.");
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
                Require(((Text)Get(hud, "tutorialTitle")).text.StartsWith($"{step + 1}/{AcademyTutorial.TotalSteps} · ", StringComparison.Ordinal),
                    context + " shows the current step and the total.");
                var track = (Image)Get(hud, "tutorialProgressTrack");
                Require(track.gameObject.activeSelf && !track.raycastTarget, context + " step progress is visible and never intercepts input.");
                foreach (string field in new[] { "tutorialTitle", "tutorialText" })
                {
                    var text = (Text)Get(hud, field);
                    Require(text.gameObject.activeSelf && !string.IsNullOrWhiteSpace(text.text), context + " actual " + field + " has visible content.");
                    Require(text.preferredHeight <= text.rectTransform.rect.height + 1, context + " actual " + field + " fits without clipping at step " + step + ".");
                    Inside((RectTransform)card.transform, text.rectTransform, context + " " + field + " lies inside tracker.");
                }
                var button = (Button)Get(hud, "tutorialAction");
                Require(button.gameObject.activeSelf == (step > 0), context + " movement is taught through play and later steps have one action.");
                if (button.gameObject.activeSelf)
                {
                    var rect = (RectTransform)button.transform;
                    Require(rect.rect.height * scale >= 43.5f && rect.rect.width * scale >= 43.5f,
                        context + " primary action remains an actual 44 CSS px target.");
                    Inside((RectTransform)card.transform, rect, context + " primary action remains inside tracker.");
                    var caption = button.GetComponentInChildren<Text>();
                    Require(caption.preferredHeight <= caption.rectTransform.rect.height + 1, context + " action caption fits step " + step + ".");
                }
                Inside((RectTransform)Get(hud, "hudRoot"), (RectTransform)card.transform, context + " entire tracker stays onscreen.");
            }
            game.Save.Tutorial.Active = false; Call(hud, "RefreshTutorialHud"); Require(!card.activeSelf, context + " pause hides tracker.");
            SetStep(game.Save.Tutorial, AcademyTutorial.TotalSteps); Call(hud, "RefreshTutorialHud"); Require(!card.activeSelf, context + " completion hides tracker.");
            SetStep(game.Save.Tutorial, AcademyTutorial.TotalSteps - 1); Call(hud, "RefreshTutorialHud");
            SetStep(game.Save.Tutorial, AcademyTutorial.TotalSteps); Call(hud, "RefreshTutorialHud"); Canvas.ForceUpdateCanvases();
            Require(card.activeSelf && ((Text)Get(hud, "tutorialActionLabel")).text == "Čo ďalej?", context + " just-finished intro offers an optional next activity.");
            Inside((RectTransform)Get(hud, "hudRoot"), (RectTransform)card.transform, context + " completion prompt stays onscreen.");
            Call(hud, "ShowTutorialGuide");
            var completion = (RectTransform)Get(hud, "body");
            string[] nextActions = completion.GetComponentsInChildren<Button>().Select(button => button.GetComponentInChildren<Text>().text).ToArray();
            Require(nextActions.FirstOrDefault() == "Začať Mirinu výpravu" && nextActions.Contains("Cesta ku kronike")
                && nextActions.Contains("Otvoriť príbeh Akadémie")
                && nextActions.Contains("Knižnica") && nextActions.Contains("Dielňa") && nextActions.Contains("Obchod")
                && nextActions.Contains("Mapa akadémie") && nextActions.Contains("Herné zóny"),
                context + " the completed guide joins the story to real academy stations and keeps a direct story action.");
            Object.DestroyImmediate((GameObject)Get(hud, "modal")); Set(hud, "modal", null);
            Call(hud, "RefreshTutorialHud"); Require(!card.activeSelf, context + " the handoff prompt does not repeat after opening it.");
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
            Require(body.rect.height>scroll.viewport.rect.height,context+" requested ten-step overview remains scrollable.");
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
            Vector3 samePosition = mira.transform.position;
            Set(hud, "mapDestinationName", "Vlastný bod pri Mire");
            mira.transform.position += Vector3.right * .3f; Call(hud, "RefreshTutorialHud");
            Require((Vector3?)Get(hud, "mapDestination") == samePosition, "A player-selected name at the same point is not claimed by the guide.");
            Vector3 manual = new Vector3(15, 0, -10); Set(hud, "mapDestination", (Vector3?)manual);
            mira.transform.position += Vector3.right * .3f; Call(hud, "RefreshTutorialHud");
            Require((Vector3?)Get(hud, "mapDestination") == manual, "A player-selected destination is never overwritten by the guide.");
            game.Save.Tutorial.Active = false; Call(hud, "RefreshTutorialHud");
            Require((Vector3?)Get(hud, "mapDestination") == manual, "Pausing the guide preserves a player's own destination.");
            Set(hud, "mapDestination", null); SetStep(game.Save.Tutorial, AcademyTutorial.PavilionStep); Call(hud, "RefreshTutorialHud");
            Require((Vector3?)Get(hud, "mapDestination") == AcademyWorld.SectionPositions[0] + new Vector3(0, 0, 6), "Pavilion guidance targets its walkable forecourt, away from the solid exhibit.");
            var kiosk = new GameObject("Tutorial validation quiz kiosk").AddComponent<InteractiveStation>();
            kiosk.transform.SetParent(owner.transform);
            kiosk.Id = "section-math"; kiosk.Subject = "math"; kiosk.Mode = "quiz";
            kiosk.transform.position = AcademyWorld.SectionPositions[0] + new Vector3(-3.4f, 0, 4);
            world.Stations.Add(kiosk);
            SetStep(game.Save.Tutorial, AcademyTutorial.QuizStep); Call(hud, "RefreshTutorialHud");
            Require((Vector3?)Get(hud, "mapDestination") == kiosk.transform.position
                && (bool)Call(hud, "IsTutorialInteractionTarget", kiosk)
                && !(bool)Call(hud, "IsTutorialInteractionTarget", mira), "Quiz navigation and interaction point at the actual kiosk ID.");
            var library = new GameObject("Tutorial validation library").AddComponent<InteractiveStation>();
            library.transform.SetParent(owner.transform);
            library.Id = "study-library"; library.Mode = "study"; library.transform.position = new Vector3(-10, 0, -2);
            world.Stations.Add(library);
            SetStep(game.Save.Tutorial, AcademyTutorial.LibraryStep); Call(hud, "RefreshTutorialHud");
            Require((Vector3?)Get(hud, "mapDestination") == library.transform.position + Vector3.forward * 2.25f
                && (bool)Call(hud, "IsTutorialInteractionTarget", library), "Library guide points to the walkable approach before the station.");
            SetStep(game.Save.Tutorial, AcademyTutorial.TextbookStep); Call(hud, "RefreshTutorialHud");
            Require(Get(hud, "mapDestination") == null, "Opening the library releases the world route.");
            Call(hud, "ShowTutorialLibrary");
            var body = (RectTransform)Get(hud, "body");
            var libraryActions = body.GetComponentsInChildren<Button>()
                .Select(button => button.GetComponentInChildren<Text>().text);
            Require(libraryActions.SequenceEqual(new[] { "Otvoriť prvú kapitolu", "Všetky učebnice" }),
                "Library arrival leads with the guided chapter and offers the whole library as a second action.");
            Object.DestroyImmediate((GameObject)Get(hud, "modal")); Set(hud, "modal", null);

            var chronicle = new GameObject("Tutorial validation Chronicle").AddComponent<InteractiveStation>();
            chronicle.transform.SetParent(owner.transform);
            chronicle.Id = AcademyWorld.ChronicleStationId;
            chronicle.Prompt = AcademyWorld.ChronicleStationName;
            chronicle.transform.position = AcademyWorld.ChroniclePosition;
            world.Stations.Add(chronicle);
            Require((bool)Call(hud, "TrySetAcademyStationWaypoint", chronicle.Id)
                && (Vector3?)Get(hud, "mapDestination") == AcademyNavigation.ClampToFloor(chronicle.transform.position)
                && (string)Get(hud, "mapDestinationName") == chronicle.Prompt, "The completed guide pins the physical chronicle.");
            Require(!(bool)Call(hud, "TrySetAcademyStationWaypoint", "missing-navigation-target")
                && (string)Get(hud, "mapDestinationName") == chronicle.Prompt, "A missing destination keeps the player's active waypoint.");
        }

        private static void SetStep(AcademyTutorial guide, int step)
        {
            guide.GuideVersion = AcademyTutorial.CurrentGuideVersion; guide.Active = true;
            for (int bit = 0; bit < ActionFields.Length; bit++) typeof(AcademyTutorial).GetField(ActionFields[bit]).SetValue(guide, bit < step);
        }

        private static void CheckQuestTracking(LumenHud hud, GameObject owner, LumenGame game)
        {
            var station = new GameObject("Quest validation pavilion").AddComponent<InteractiveStation>();
            station.transform.SetParent(owner.transform);
            station.Id = "section-science"; station.Prompt = "Percentá a pomer";
            station.transform.position = AcademyWorld.SectionPositions[1];
            game.World.Stations.Add(station);
            var learning = new LearningService(ContentCatalog.CreateDefault());
            var quests = learning.GetQuests(game.Profile, DateTime.UtcNow);
            var selected = quests.Single(quest => quest.Id.EndsWith(".s1", StringComparison.Ordinal));
            SetStep(game.Save.Tutorial, 1);
            Call(hud, "SetTrackedQuest", selected);
            Call(hud, "RefreshTutorialHud");
            Vector3 point = AcademyNavigation.ClampToFloor(station.transform.position);
            Require((Vector3?)Get(hud, "mapDestination") == point && !((GameObject)Get(hud, "tutorialCard")).activeSelf,
                "Explicit topic tracking replaces tutorial guidance and uses the actual quiz station.");
            Require(ReferenceEquals(Call(hud, "ResolveTrackedQuest", quests), selected), "The selected objective uses live quest progress.");
            Set(hud, "mapDestinationName", "Ručne vybraná stanica");
            Call(hud, "StopQuestTracking");
            Require((Vector3?)Get(hud, "mapDestination") == point, "Untracking preserves an independently selected destination at the same place.");
            Call(hud, "SetTrackedQuest", selected);
            selected.Claimed = true;
            Require(Call(hud, "ResolveTrackedQuest", quests) == null && Get(hud, "mapDestination") == null,
                "Claiming a tracked objective releases its own map route and resumes default guidance.");
        }

        private static void CheckCompanionHandoff(LumenHud hud, LumenGame game)
        {
            CompanionRules.ClaimStarter(game.Save.Companions, "ember");
            foreach (var step in new[] { 3, 4 })
            {
                SetStep(game.Save.Tutorial, step);
                Call(hud, "Open", "Spoločníci", "");
                Call(hud, "AddTutorialCompanionAction", game.Save.Companions);
                var body = (RectTransform)Get(hud, "body");
                string action = body.GetComponentsInChildren<Button>().Single().GetComponentInChildren<Text>().text;
                Require(action == (step == 3 ? "Vziať na výpravu" : "Otvoriť mapu"), "Companion onboarding offers one immediate next action above the collection.");
                Object.DestroyImmediate((GameObject)Get(hud, "modal")); Set(hud, "modal", null);
            }
        }

        private static void CheckAnswerHandoff(LumenHud hud, LumenGame game)
        {
            Call(hud, "Open", "Odpoveď", "");
            SetStep(game.Save.Tutorial, AcademyTutorial.AnswerStep);
            Require(!(bool)Call(hud, "AddTutorialAnswerAction", new AnswerResult { Accepted = true }),
                "Incorrect answers keep the ordinary retry.");
            Require((bool)Call(hud, "AddTutorialAnswerAction", new AnswerResult { Accepted = true, Correct = true }),
                "Correct feedback while LAN grading commits the answer offers the library route.");
            SetStep(game.Save.Tutorial, AcademyTutorial.LibraryStep);
            Require((bool)Call(hud, "AddTutorialAnswerAction", new AnswerResult { Accepted = true, Correct = true }),
                "Correct feedback after local grading offers the same library route.");
            SetStep(game.Save.Tutorial, AcademyTutorial.TotalSteps);
            Require(!(bool)Call(hud, "AddTutorialAnswerAction", new AnswerResult { Accepted = true, Correct = true }),
                "Ordinary correct feedback on an already-completed profile does not repeat the handoff.");
            Object.DestroyImmediate((GameObject)Get(hud, "modal")); Set(hud, "modal", null);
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
