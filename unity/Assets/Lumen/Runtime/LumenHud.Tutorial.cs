using Lumen.Core;
using Lumen.World;
using UnityEngine;
using UnityEngine.UI;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        private const string MiraStation = "npc-mira";
        private Image tutorialProgress, tutorialProgressTrack;
        private Text tutorialActionLabel;
        private int tutorialTrackedStep = -1;
        private Vector3? tutorialAssignedWaypoint;
        private string tutorialAssignedWaypointName;
        private bool tutorialHandoffPending;
        private float tutorialSafeHeight;
        private Rect tutorialPosition;
        private bool tutorialPortraitWalk;

        private void BuildTutorialHud()
        {
            var surface = ImageNode("First steps · field guide", hudRoot, SoftInk);
            surface.raycastTarget = false; hudGuide = surface.rectTransform; tutorialCard = surface.gameObject;
            var edge = ImageNode("Guide brass edge", hudGuide, Brass); edge.raycastTarget = false;
            Stretch(edge.rectTransform, Vector2.zero, new Vector2(0, 1));
            edge.rectTransform.sizeDelta = new Vector2(2, 0);
            tutorialTitle = CompactLabel(hudGuide, "Urob prvé kroky", 18, Chalk);
            tutorialText = CompactLabel(hudGuide, "", 14, Muted);
            tutorialProgressTrack = ImageNode("Onboarding progress rail", hudGuide, Frame); tutorialProgressTrack.raycastTarget = false;
            tutorialProgress = ImageNode("Completed guide steps", tutorialProgressTrack.transform, Brass); tutorialProgress.raycastTarget = false;
            tutorialProgress.type = Image.Type.Filled; tutorialProgress.fillMethod = Image.FillMethod.Horizontal;
            Stretch(tutorialProgress.rectTransform, Vector2.zero, Vector2.one);
            tutorialAction = CompactButton(hudGuide, "Ovládanie", TutorialAction, Lime, 15);
            tutorialActionLabel = tutorialAction.GetComponentInChildren<Text>(true);
            tutorialCard.SetActive(false);
        }

        private void LayoutTutorialHud(float safeWidth, float safeHeight, bool portrait, bool compact)
        {
            tutorialSafeHeight = safeHeight;
            tutorialPortraitWalk = portrait && safeWidth * interfaceScale < 600;
            float scale = Mathf.Max(.5f, interfaceScale);
            tutorialPosition = AdventureHudGeometry(safeWidth * scale, safeHeight * scale, TouchInterface, false).Goal;
            LayoutTutorialStep();
        }

        private void LayoutTutorialStep()
        {
            if (!hudGuide || tutorialPosition.width <= 0) return;
            float scale = Mathf.Max(.5f, interfaceScale);
            float width = tutorialPosition.width / scale;
            float inset = 12 / scale;
            float contentWidth = width - inset * 2;
            bool showAction = tutorialAction.gameObject.activeSelf;
            float titleHeight = FitTutorialLabel(tutorialTitle, contentWidth, 23 / scale, 17, 14, scale);
            float hintHeight = FitTutorialLabel(tutorialText, contentWidth, 34 / scale, 14, 12, scale);
            float hintTop = 8 / scale + titleHeight;
            float height = Mathf.Max((showAction ? 120 : 73) / scale,
                hintTop + hintHeight + (showAction ? 55 : 8) / scale);
            float top = Mathf.Min(tutorialPosition.y / scale,
                Mathf.Max(8 / scale, tutorialSafeHeight - height - 8 / scale));
            if (tutorialPortraitWalk && !showAction)
                top = Mathf.Max(top, tutorialSafeHeight - height - (TouchInterface ? 232 : 100) / scale);
            Anchor(hudGuide, new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(tutorialPosition.x / scale, -top), new Vector2(width, height));
            Anchor(tutorialTitle.rectTransform, Vector2.up, Vector2.up, new Vector2(inset, -7 / scale), new Vector2(contentWidth, titleHeight));
            Anchor(tutorialText.rectTransform, Vector2.up, Vector2.up, new Vector2(inset, -hintTop), new Vector2(contentWidth, hintHeight));
            Anchor(tutorialProgressTrack.rectTransform, Vector2.zero, Vector2.zero,
                new Vector2(inset, 5 / scale), new Vector2(contentWidth, 2 / scale));
            Anchor(tutorialAction.GetComponent<RectTransform>(), Vector2.zero, Vector2.zero,
                new Vector2(inset, 11 / scale), new Vector2(contentWidth, 44 / scale));
            SetTutorialFont(tutorialActionLabel, 15, scale);
        }

        private static float FitTutorialLabel(Text label, float width, float height, int pixels, int minPixels, float scale)
        {
            SetTutorialFont(label, pixels, scale);
            label.rectTransform.sizeDelta = new Vector2(width, height);
            int minimum = Mathf.Max(10, Mathf.RoundToInt(minPixels / scale));
            while (label.fontSize > minimum && label.preferredHeight > height)
                label.fontSize--;
            return Mathf.Max(height, label.preferredHeight);
        }

        private static void SetTutorialFont(Text label, int cssSize, float scale)
        {
            label.fontSize = Mathf.Max(10, Mathf.RoundToInt(cssSize / scale));
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        private void RefreshTutorialHud()
        {
            if (!tutorialCard || game == null) return;
            var guide = game.Save.Tutorial;
            if (!guide.Complete) tutorialHandoffPending = false;
            else if (tutorialTrackedStep >= 0) tutorialHandoffPending = true;
            bool notice = toastCard && toastCard.activeSelf;
            bool showTracker = !notice && !titleOpen && !ModalOpen && !game.PhotoMode
                && !game.RaceActive && !game.CourseActive && !game.PulseArenaActive && !game.WildWorldActive
                && !(game.VR != null && game.VR.OwnsCamera);
            if (RefreshFirstJourneyHud(showTracker)) return;
            bool guiding = guide.Active && !guide.Complete && !game.WildWorldActive && string.IsNullOrEmpty(trackedQuestId);
            if (!guiding)
            {
                ReleaseTutorialWaypoint();
                tutorialTrackedStep = -1;
            }
            bool handoff = tutorialHandoffPending && string.IsNullOrEmpty(trackedQuestId) && !game.StoryTracked
                && !mapDestination.HasValue && game.Target == null;
            bool visible = (guiding || handoff) && showTracker;
            tutorialCard.SetActive(visible);
            if (hudQuest) hudQuest.gameObject.SetActive(!visible && !notice);
            if (!guiding)
            {
                if (visible) PresentTutorialTracker("Prvý deň v akadémii", "Sleduj stopy výboja ku kronike pri knižnici.", "Čo ďalej?", 1);
                return;
            }
            int step = Mathf.Clamp(guide.Step, 0, AcademyTutorial.TotalSteps - 1);
            if (step != tutorialTrackedStep)
            {
                ReleaseTutorialWaypoint(); tutorialTrackedStep = step;
                if (!mapDestination.HasValue) SetTutorialWaypoint(step);
            }
            // Mira's marker follows her short local walk; another map selection stays untouched.
            if (step == 1 && OwnsTutorialWaypoint()) SetTutorialWaypoint(step);
            if (!visible) return;
            int total = game.FirstJourney == FirstJourneyStage.Foundations ? FirstJourneyStepCount : AcademyTutorial.TotalSteps;
            PresentTutorialTracker($"{step + 1}/{total} · {AcademyTutorial.Titles[step]}", TutorialFocusHint(step),
                step == 0 ? "" : TutorialActionCaption(step), (step == 0 ? guide.Distance / 8f : step) / total);
        }

        private void PresentTutorialTracker(string title, string hint, string action, float progress)
        {
            bool showAction = !string.IsNullOrEmpty(action);
            bool relayout = tutorialTitle.text != title || tutorialText.text != hint;
            if (tutorialAction.gameObject.activeSelf != showAction)
            {
                tutorialAction.gameObject.SetActive(showAction);
                relayout = true;
            }
            Put(tutorialTitle, title);
            Put(tutorialText, hint);
            Put(tutorialActionLabel, action);
            if (relayout) LayoutTutorialStep();
            tutorialProgress.fillAmount = progress;
        }

        private string TutorialFocusHint(int step)
        {
            switch (step)
            {
                case 0:
                    int metres = Mathf.Clamp(Mathf.FloorToInt(game.Save.Tutorial.Distance), 0, 8);
                    if (!TouchInterface) return $"Pohyb: WASD alebo ľavá páčka · {metres}/8 m";
                    bool leftHanded = LumenTouchControls.Instance && LumenTouchControls.Instance.LeftHanded;
                    return $"Použi {(leftHanded ? "pravú" : "ľavú")} páčku · {metres}/8 m";
                case 1:
                    if (mapDestination.HasValue && !OwnsTutorialWaypoint()) return "Tlačidlom označíš Miru na mape.";
                    return TouchInterface ? "Sleduj šípku a pri Mire klepni na Objav." : "Sleduj šípku. Pri Mire použi interakciu.";
                case 2: return "Otvor zbierku a vyber si spoločníka zadarmo.";
                case 3: return "V zbierke stlač Vziať na výpravu.";
                case 4: return "Otvor mapu a nájdi svoju polohu.";
                case AcademyTutorial.PavilionStep: return mapDestination.HasValue && !OwnsTutorialWaypoint()
                    ? "Tlačidlom označíš pavilón na mape." : "Sleduj šípku cez most k pavilónu.";
                case AcademyTutorial.QuizStep: return "Pri kiosku Čísla a zlomky otvor výzvu.";
                case AcademyTutorial.AnswerStep: return "Vyrieš jeden príklad. Nápovedu nájdeš pri otázke.";
                case AcademyTutorial.LibraryStep: return "Vráť sa po moste ku knižnici. Sleduj šípku.";
                default: return "Otvor kapitolu pre svoj ročník a skús listovať.";
            }
        }

        private static string TutorialActionCaption(int step)
        {
            switch (step)
            {
                case 0: return "Ovládanie";
                case 1: return "Cesta k Mire";
                case 2: return "Vybrať pomocníka";
                case 3: return "Vziať na výpravu";
                case 4: return "Otvoriť mapu";
                case AcademyTutorial.PavilionStep: return "Cesta k pavilónu";
                case AcademyTutorial.QuizStep: return "Nájsť kvízový kiosk";
                case AcademyTutorial.AnswerStep: return "Vrátiť sa k výzve";
                case AcademyTutorial.LibraryStep: return "Cesta do knižnice";
                case AcademyTutorial.TextbookStep: return "Otvoriť prvú kapitolu";
                default: return "Čo ďalej?";
            }
        }

        private void RunTutorialAction(bool fromGuide = false)
        {
            int step = game.Save.Tutorial.Step;
            switch (step)
            {
                case 0: if (fromGuide) CloseModal(); else ShowTutorialGuide(); break;
                case 1:
                case AcademyTutorial.PavilionStep:
                case AcademyTutorial.QuizStep:
                case AcademyTutorial.AnswerStep:
                case AcademyTutorial.LibraryStep:
                    if (ModalOpen) CloseModal();
                    if (IsTutorialInteractionTarget(game.Target)) game.Interact();
                    else SetTutorialWaypoint(step);
                    break;
                case 2: case 3: ShowPets(); break;
                case 4: ShowMap(); break;
                case AcademyTutorial.TextbookStep: OpenTutorialTextbook(); break;
                default: ShowTutorialGuide(); break;
            }
        }

        private bool IsTutorialInteractionTarget(InteractiveStation station)
        {
            if (!station) return false;
            return game.Save.Tutorial.Step switch
            {
                1 => station.Id == MiraStation,
                AcademyTutorial.QuizStep or AcademyTutorial.AnswerStep => station.Id == LumenGame.TutorialPavilionStation,
                AcademyTutorial.LibraryStep => station.Id == LumenGame.TutorialLibraryStation,
                _ => false
            };
        }

        private void SetTutorialWaypoint(int step)
        {
            if (step == AcademyTutorial.PavilionStep)
            {
                // The forecourt is walkable. The next step marks the actual quiz kiosk.
                AssignTutorialWaypoint(AcademyWorld.SectionPositions[0] + new Vector3(0, 0, 6), "Čísla a zlomky · prvý pavilón");
                return;
            }

            string stationId = step switch
            {
                1 => MiraStation,
                AcademyTutorial.QuizStep or AcademyTutorial.AnswerStep => LumenGame.TutorialPavilionStation,
                AcademyTutorial.LibraryStep => LumenGame.TutorialLibraryStation,
                _ => null
            };
            if (stationId == null || game.World == null) return;
            foreach (var station in game.World.Stations)
            {
                if (!station || station.Id != stationId) continue;
                var entrance = station.transform.position;
                if (station.Id == LumenGame.TutorialLibraryStation) entrance += Vector3.forward * 2.25f;
                string label = step == 1 ? "Mira · sprievodkyňa" : station.Id == LumenGame.TutorialLibraryStation
                    ? "Knižnica akadémie" : "Kvíz · Čísla a zlomky";
                AssignTutorialWaypoint(entrance, label);
                return;
            }
        }

        private void AssignTutorialWaypoint(Vector3 position, string name)
        {
            mapDestination = tutorialAssignedWaypoint = position;
            mapDestinationName = tutorialAssignedWaypointName = name;
        }

        private bool OwnsTutorialWaypoint() => tutorialAssignedWaypoint.HasValue && mapDestination.HasValue
            && tutorialAssignedWaypointName == mapDestinationName
            && (tutorialAssignedWaypoint.Value - mapDestination.Value).sqrMagnitude < .001f;

        private void ReleaseTutorialWaypoint()
        {
            if (OwnsTutorialWaypoint()) { mapDestination = null; mapDestinationName = null; }
            tutorialAssignedWaypoint = null;
            tutorialAssignedWaypointName = null;
        }

        private void ShowTutorialGuide()
        {
            tutorialHandoffPending = false;
            if (game.Save.Tutorial.Complete) tutorialTrackedStep = -1;
            Open("Prvé kroky", ""); FeaturePanel = "TUTORIAL";
            BuildTutorialGuideContent();
        }

        private void AddTutorialCompanionAction(CompanionCollection collection)
        {
            var guide = game.Save.Tutorial;
            if (!guide.Active || (guide.Step != 3 && guide.Step != 4)) return;
            var pet = guide.Step == 3 && collection.Owned.Count > 0 ? collection.Owned[0] : null;
            if (guide.Step == 3 && pet == null) return;

            var current = CompactCard(body, Mint);
            CompactLabel(current, $"PRVÉ KROKY · {guide.Step + 1}/{AcademyTutorial.TotalSteps}", 14, Brass);
            if (pet != null)
            {
                CompactLabel(current, pet.Nickname + " je pripravený ísť s tebou.", 18, Chalk);
                CompactButton(current, "Vziať na výpravu", () => game.EquipCompanion(pet.SpeciesId), Lime, 18);
            }
            else
            {
                CompactLabel(current, "Teraz sa zorientuj na mape akadémie.", 18, Chalk);
                CompactButton(current, "Otvoriť mapu", ShowMap, Lime, 18);
            }
        }

        private bool AddTutorialAnswerAction(AnswerResult answer)
        {
            if (!answer.Accepted || !answer.Correct) return false;
            var guide = game.Save.Tutorial;
            // Local grading updates the guide before showing this panel. LAN grading
            // shows the panel first and commits the result in the same callback.
            if (!guide.Active || (guide.Step != AcademyTutorial.AnswerStep && guide.Step != AcademyTutorial.LibraryStep)) return false;
            CompactButton(body, "Cesta do knižnice", () =>
            {
                CloseModal();
                SetTutorialWaypoint(AcademyTutorial.LibraryStep);
            }, Lime, 18);
            return true;
        }

        internal void ShowTutorialLibrary()
        {
            Open("Knižnica akadémie", "");
            FeaturePanel = "TUTORIAL";
            CompactLabel(body, game.FirstJourney is FirstJourneyStage.Foundations or FirstJourneyStage.Library
                ? "Mira ti tu nechala kapitolu pre tvoj ročník. Nájdi v nej otázku a vyskúšaj si postup."
                : "Každá téma má učebnicu s postupmi a priestor na precvičenie. Začni kapitolou pre svoj ročník.", 18, Chalk);
            CompactButton(body, "Otvoriť prvú kapitolu", OpenTutorialTextbook, Lime, 18);
            CompactButton(body, "Všetky učebnice", ShowSchoolStudy, Cream, 17);
            ApplyViewportLayout(true);
        }

        private void OpenTutorialTextbook()
        {
            var chapters = game.LessonsFor(game.Profile.Grade, Subject.Mathematics);
            if (chapters.Count == 0) { ShowStudy(); return; }
            if (game.FirstJourney is FirstJourneyStage.Foundations or FirstJourneyStage.Library)
            {
                game.RecordTutorialTextbookOpened();
                ShowLessonWithReturn(chapters[0], ShowTutorialGuide, firstJourney: true);
                return;
            }
            ShowLesson(chapters[0]);
            game.RecordTutorialTextbookOpened();
        }

        private void BuildTutorialGuideContent()
        {
            var guide = game.Save.Tutorial;
            var current = Card(body, Mint);
            var task = CurrentFirstJourneyTask();
            if (task.Station != null)
            {
                AddFirstJourneySummary(current, task);
                CompactButton(current, "Odložiť výpravu", () => { CloseModal(); game.SuspendTutorial(); }, Lavender, 16);
            }
            else if (game.FirstJourney == FirstJourneyStage.Paused)
            {
                CompactLabel(current, "Mirina výprava", 24, Ink);
                CompactLabel(current, "Rozrobený krok máš uložený.", 18, Ink);
                CompactButton(current, "Pokračovať v Mirinej výprave", SelectFirstJourney, Lime, 18);
            }
            else if (guide.Complete)
            {
                CompactLabel(current, "Stopy výboja", 24, Ink);
                bool completed = game.FirstJourney == FirstJourneyStage.Complete;
                CompactLabel(current, completed
                    ? "Zvládol si učebnicu, obchod, ostrov aj Strážcu prahu. Kronika má ďalšie kapitoly."
                    : "Mira ťa môže previesť od knižnice až k Strážcovi prahu.", 18, Ink);
                if (!completed && guide.TalkedToMira)
                    CompactButton(current, "Začať Mirinu výpravu", SelectFirstJourney, Lime, 18);
                CompactButton(current, "Cesta ku kronike", () => GuideToAcademyStation(AcademyWorld.ChronicleStationId), Lime, 18);
                CompactButton(current, "Otvoriť príbeh Akadémie", ShowAcademyStory, Lavender, 17);

                var workshop = CompactCard(body, Cream);
                CompactLabel(workshop, "Učivo a výbava", 22, Ink);
                CompactLabel(workshop, "Príklady si prejdeš v knižnici. Správne riešenia ti dajú výbavu pre spoločníka. Herné mince minieš na trhovom dvore.", 17, Muted);
                var routes = CSSRow(workshop, MinimumTargetSize, true);
                CompactButton(routes, "Knižnica", () => GuideToAcademyStation(LumenGame.TutorialLibraryStation), Lavender, 16);
                CompactButton(routes, "Dielňa", () => GuideToAcademyStation("artifact-workshop"), Lavender, 16);
                CompactButton(routes, "Obchod", () => GuideToAcademyStation(AcademyWorld.EmoteShopStationId), Lavender, 16);
                var actions = CSSRow(body, MinimumTargetSize, true);
                CompactButton(actions, "Mapa akadémie", ShowMap, Lavender, 16);
                CompactButton(actions, "Herné zóny", ShowActivityZones, Lavender, 16);
                CompactButton(body, "Zopakovať sprievodcu", game.RestartTutorial, Cream, 16);
            }
            else
            {
                Label(current, (guide.Step + 1) + " / " + AcademyTutorial.TotalSteps, 20, Brass);
                Label(current, AcademyTutorial.Titles[guide.Step], 30, Ink);
                Label(current, TutorialFocusHint(guide.Step), 25, Ink);
                ButtonNode(current, guide.Step == 0 ? "Idem sa prejsť" : TutorialActionCaption(guide.Step), () =>
                {
                    StopQuestTracking();
                    guide.Active = true;
                    RunTutorialAction(true);
                }, Lime);
                ButtonNode(current, "Odložiť a hrať voľne", () => { CloseModal(); game.SuspendTutorial(); }, Lavender);
            }
            ButtonNode(body, "Všetky kroky a ovládanie", ShowTutorialOverview, Lavender);
            if (game.CanPlayPrologue) CompactButton(body, "Zopakovať prológ", game.ReplayPrologue, Cream);
        }

        private void ShowTutorialOverview()
        {
            Open("Sprievodca", ""); FeaturePanel = "TUTORIAL";
            var guide = game.Save.Tutorial;
            for (int i = 0; i < AcademyTutorial.TotalSteps; i++)
            {
                bool done = i < guide.Step;
                var card = Card(body, i == guide.Step ? Selected : Cream);
                Label(card, (done ? "HOTOVO  ·  " : (i + 1) + "  ·  ") + AcademyTutorial.Titles[i], 25, done ? Muted : Ink);
                Label(card, TutorialLongInstruction(i), 22, Muted);
            }
            GuideNote("Pomoc je vždy poruke", TouchInterface
                ? "Páčka ovláda pohyb. Potiahnutím opačnej strany otáčaš kameru; Skok a Objav majú samostatné tlačidlá. Strany si môžeš zrkadliť v Nastaveniach. Mapu a učivo otvoríš v Ponuke. Spoločník ti pri príklade pripomenie postup."
                : "WASD / šípky: pohyb · pravé tlačidlo myši: kamera · koliesko: vzdialenosť · medzerník: skok · Shift: beh · E: interakcia · M: mapa · K: učivo · Esc: ponuka. Spoločník ti pri príklade pripomenie postup.");
            Label(body, guide.RewardClaimed ? "Odmenu za úvod si už získal. Opakovanie ju nepripíše druhýkrát."
                : "Za dokončenie: 120 mincí, 20 XP a 1 vajíčko. Postup sa ukladá; odmena sa dá získať iba raz.", 23, Brass);
        }

        private string TutorialLongInstruction(int step)
        {
            if (!TouchInterface) return AcademyTutorial.Instructions[step];
            if (step == 0) return LumenTouchControls.Instance&&LumenTouchControls.Instance.LeftHanded
                ? "Prejdi 8 metrov po námestí pravou páčkou. Kameru otočíš potiahnutím vľavo. Tlačidlo Skok je na ľavej strane."
                : "Prejdi 8 metrov po námestí ľavou páčkou. Kameru otočíš potiahnutím vpravo. Tlačidlo Skok je na pravej strane.";
            if (step == 1) return "Mira je na námestí. Sleduj navigačnú šípku, priblíž sa a klepni na interakciu. Rozhovor ti vysvetlí akadémiu.";
            if (step == 4) return "V Ponuke otvor Mapu. Tvoja šípka ukazuje polohu a smer. Klepnutím na mapu označíš cieľ. Zatvor ju tlačidlom vpravo hore a pokračuj podľa šípky.";
            if (step == AcademyTutorial.QuizStep) return "Pri kiosku Čísla a zlomky klepni na Objav. Výzva je pre tvoj ročník.";
            if (step == AcademyTutorial.LibraryStep) return "Sleduj značku cez most ku knižnici. Pri vstupe klepni na Objav.";
            return AcademyTutorial.Instructions[step];
        }
    }
}
