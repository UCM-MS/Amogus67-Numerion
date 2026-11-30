using Lumen.Core;
using Lumen.World;
using UnityEngine;
using UnityEngine.UI;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        private Text tutorialKicker;
        private Image tutorialProgress, tutorialProgressTrack;
        private int tutorialTrackedStep = -1;
        private Vector3? tutorialAssignedWaypoint;

        private void BuildTutorialHud()
        {
            var surface = ImageNode("First steps · field guide", hudRoot, SoftInk);
            surface.raycastTarget = false; hudGuide = surface.rectTransform; tutorialCard = surface.gameObject;
            var edge = ImageNode("Guide brass edge", hudGuide, Brass); edge.raycastTarget = false;
            Stretch(edge.rectTransform, Vector2.zero, new Vector2(0, 1));
            edge.rectTransform.sizeDelta = new Vector2(2, 0);
            tutorialKicker = CompactLabel(hudGuide, "PRVÉ KROKY", 12, Brass);
            tutorialTitle = CompactLabel(hudGuide, "Urob prvé kroky", 18, Chalk);
            tutorialText = CompactLabel(hudGuide, "", 14, Muted);
            tutorialProgressTrack = ImageNode("Onboarding progress rail", hudGuide, Frame); tutorialProgressTrack.raycastTarget = false;
            tutorialProgress = ImageNode("Completed guide steps", tutorialProgressTrack.transform, Brass); tutorialProgress.raycastTarget = false;
            tutorialProgress.type = Image.Type.Filled; tutorialProgress.fillMethod = Image.FillMethod.Horizontal;
            Stretch(tutorialProgress.rectTransform, Vector2.zero, Vector2.one);
            tutorialAction = CompactButton(hudGuide, "Ovládanie", TutorialAction, Lime, 15);
            tutorialSkip = CompactButton(hudGuide, "Odložiť", () => game.SuspendTutorial(), Lavender, 14);
            tutorialCard.SetActive(false);
        }

        // The tracker contains actual instructions on every viewport. CSS-sized controls
        // keep its two actions reachable even when the interface scale is changed.
        private void LayoutTutorialHud(float safeWidth, float safeHeight, bool portrait, bool compact)
        {
            if (!hudGuide || !tutorialKicker) return;
            float scale = Mathf.Max(.5f, interfaceScale), cssHeight = safeHeight * scale;
            bool shortScreen = !portrait && cssHeight < 500;
            float width = Mathf.Min(portrait ? 360 : 340, safeWidth * scale - 32) / scale;
            float height = (shortScreen ? 150 : 174) / scale;
            float top = (portrait ? 144 : cssHeight < 380 ? 68 : 80) / scale;
            // Extremely short windows retain the controls and avoid extending offscreen.
            top = Mathf.Min(top, Mathf.Max(8 / scale, safeHeight - height - 8 / scale));
            Anchor(hudGuide, new Vector2(portrait ? 0 : 1, 1), new Vector2(portrait ? 0 : 1, 1),
                new Vector2((portrait ? 16 : -16) / scale, -top), new Vector2(width, height));
            float inset = 12 / scale, contentWidth = width - inset * 2;
            Anchor(tutorialKicker.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(inset, -(shortScreen ? 7 : 9) / scale), new Vector2(contentWidth, 16 / scale));
            Anchor(tutorialTitle.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(inset, -(shortScreen ? 24 : 28) / scale), new Vector2(contentWidth, (shortScreen ? 23 : 25) / scale));
            // Unity's rounded font size can make two lines taller at 120% scale.
            // Short landscape keeps real instruction space instead of clipping the text.
            float textHeight = (shortScreen ? 42 : 45) / scale;
            Anchor(tutorialText.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(inset, -(shortScreen ? 49 : 55) / scale), new Vector2(contentWidth, textHeight));
            Anchor(tutorialProgressTrack.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(inset, (shortScreen ? 54 : 60) / scale), new Vector2(contentWidth, 3 / scale));
            float skipWidth = 86 / scale, gap = 6 / scale, target = 44 / scale;
            Anchor(tutorialAction.GetComponent<RectTransform>(), Vector2.zero, Vector2.zero,
                new Vector2(inset, 8 / scale), new Vector2(contentWidth - skipWidth - gap, target));
            Anchor(tutorialSkip.GetComponent<RectTransform>(), new Vector2(1, 0), new Vector2(1, 0),
                new Vector2(-inset, 8 / scale), new Vector2(skipWidth, target));
            SetTutorialFont(tutorialKicker, 12, scale); SetTutorialFont(tutorialTitle, 18, scale);
            SetTutorialFont(tutorialText, shortScreen ? 13 : 14, scale);
            SetTutorialFont(ButtonText(tutorialAction), 15, scale); SetTutorialFont(ButtonText(tutorialSkip), 14, scale);
            tutorialText.gameObject.SetActive(true); tutorialSkip.gameObject.SetActive(true);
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
            bool visible = guide.Active && !guide.Complete && !titleOpen && !ModalOpen && !game.PhotoMode
                && !(game.VR != null && game.VR.OwnsCamera);
            tutorialCard.SetActive(visible);
            if (hudQuest) hudQuest.gameObject.SetActive(!visible);
            if (hudNotification && UiViewportSize.y > UiViewportSize.x)
            {
                float scale = Mathf.Max(.5f, interfaceScale);
                float width = Mathf.Min(480 / scale, hudRoot.rect.width - 32 / scale);
                Anchor(hudNotification, new Vector2(.5f, 1), new Vector2(.5f, 1),
                    new Vector2(0, -(visible ? 326 : 144) / scale), new Vector2(width, 54 / scale));
            }
            if (!guide.Active || guide.Complete)
            {
                ReleaseTutorialWaypoint(); tutorialTrackedStep = -1; return;
            }
            int step = Mathf.Clamp(guide.Step, 0, AcademyTutorial.TotalSteps - 1);
            if (step != tutorialTrackedStep)
            {
                ReleaseTutorialWaypoint(); tutorialTrackedStep = step;
                if (!mapDestination.HasValue && (step == 1 || step == 5)) SetTutorialWaypoint(step, false);
            }
            // Mira's marker follows her short local walk; another map selection stays untouched.
            if (step == 1 && OwnsTutorialWaypoint()) SetTutorialWaypoint(step, false);
            if (!visible) return;
            Put(tutorialKicker, "PRVÉ KROKY  ·  " + (step + 1) + "/" + AcademyTutorial.TotalSteps);
            Put(tutorialTitle, AcademyTutorial.Titles[step]);
            string hint = AcademyTutorial.Hint(step, TouchInterface);
            if (step == 0) hint = "Prejdené " + Mathf.Min(8, Mathf.FloorToInt(guide.Distance)) + "/8 m. " + hint;
            Put(tutorialText, hint); Put(ButtonText(tutorialAction), TutorialActionCaption(step));
            tutorialProgress.fillAmount = (float)step / AcademyTutorial.TotalSteps;
        }

        private static string TutorialActionCaption(int step)
        {
            switch (step)
            {
                case 0: return "Ovládanie";
                case 1: return "Naviesť k Mire";
                case 2: return "Vybrať pomocníka";
                case 3: return "Vziať na výpravu";
                case 4: return "Otvoriť mapu";
                case 5: return "Naviesť k pavilónu";
                default: return "Otvoriť výzvu";
            }
        }

        private void RunTutorialAction(bool fromGuide = false)
        {
            int step = game.Save.Tutorial.Step;
            switch (step)
            {
                case 0: if (fromGuide) CloseModal(); else ShowTutorialGuide(); break;
                case 1:
                    if (!ModalOpen && game.Target != null && game.Target.Id == "npc-mira") game.Interact();
                    else { CloseModal(); SetTutorialWaypoint(step, true); }
                    break;
                case 2: case 3: ShowPets(); break;
                case 4: ShowMap(); break;
                case 5: CloseModal(); SetTutorialWaypoint(step, true); break;
                case 6: case 7: game.BeginQuiz(Subject.Mathematics); break;
                default: game.EnterAcademy(); break;
            }
        }

        private void SetTutorialWaypoint(int step, bool notify)
        {
            if (game.World == null) return;
            if (step == 1)
            {
                foreach (var station in game.World.Stations)
                {
                    if (!station || station.Id != "npc-mira") continue;
                    mapDestination = station.transform.position; mapDestinationName = "Mira · sprievodkyňa";
                    tutorialAssignedWaypoint = mapDestination;
                    if (notify) game.Notify(TouchInterface ? "Sleduj šípku. Pri Mire klepni na interakciu." : "Sleduj šípku. Pri Mire stlač E.");
                    return;
                }
            }
            else if (step == 5)
            {
                // Select a walkable point in front of the central exhibit, not its solid plinth.
                mapDestination = AcademyWorld.SectionPositions[0] + new Vector3(0, 0, 6);
                mapDestinationName = "Čísla a zlomky · prvý pavilón"; tutorialAssignedWaypoint = mapDestination;
                if (notify) game.Notify("Šípka ťa povedie cez most k prvému pavilónu. Obíď miestne prekážky.");
            }
        }

        private bool OwnsTutorialWaypoint() => tutorialAssignedWaypoint.HasValue && mapDestination.HasValue
            && (tutorialAssignedWaypoint.Value - mapDestination.Value).sqrMagnitude < .001f;

        private void ReleaseTutorialWaypoint()
        {
            if (OwnsTutorialWaypoint()) { mapDestination = null; mapDestinationName = null; }
            tutorialAssignedWaypoint = null;
        }

        private void ShowTutorialGuide()
        {
            Open("Prvé kroky v Numerione", "SPRIEVODCA / UČ SA OBJAVOVANÍM"); FeaturePanel = "TUTORIAL";
            BuildTutorialGuideContent();
        }

        private void BuildTutorialGuideContent()
        {
            var guide = game.Save.Tutorial;
            var current = Card(body, Mint);
            if (guide.Complete)
            {
                Label(current, "Prvé kroky už poznáš", 30, Brass);
                Label(current, AcademyTutorial.Instructions[AcademyTutorial.TotalSteps], 24, Ink);
                ButtonNode(current, "Späť do akadémie", () => game.EnterAcademy(), Lime);
                ButtonNode(current, "Zopakovať sprievodcu", () => game.RestartTutorial(), Lavender);
            }
            else
            {
                Label(current, "TERAZ  ·  " + (guide.Step + 1) + "/" + AcademyTutorial.TotalSteps, 20, Brass);
                Label(current, AcademyTutorial.Titles[guide.Step], 30, Ink);
                Label(current, TutorialLongInstruction(guide.Step), 25, Ink);
                ButtonNode(current, guide.Step == 0 ? "Idem sa prejsť" : TutorialActionCaption(guide.Step), () =>
                {
                    guide.Active = true;
                    RunTutorialAction(true);
                }, Lime);
                ButtonNode(current, "Odložiť a hrať voľne", () => { CloseModal(); game.SuspendTutorial(); }, Lavender);
            }
            Label(body, "ČO BUDEŠ VEDIEŤ", 21, Brass);
            for (int i = 0; i < AcademyTutorial.TotalSteps; i++)
            {
                bool done = i < guide.Step;
                var card = Card(body, i == guide.Step ? Selected : Cream);
                Label(card, (done ? "HOTOVO  ·  " : (i + 1) + "  ·  ") + AcademyTutorial.Titles[i], 25, done ? Muted : Ink);
                Label(card, TutorialLongInstruction(i), 22, Muted);
            }
            GuideNote("Pomoc je vždy poruke", TouchInterface
                ? "Ľavý joystick ovláda pohyb. Pravou časťou obrazovky otáčaš kameru; Skok a interakcia majú samostatné tlačidlá. Mapu a učivo otvoríš v Ponuke. Spoločník ti pri príklade pripomenie postup."
                : "WASD / šípky: pohyb · pravé tlačidlo myši: kamera · koliesko: vzdialenosť · medzerník: skok · Shift: beh · E: interakcia · M: mapa · K: učivo · Esc: ponuka. Spoločník ti pri príklade pripomenie postup.");
            Label(body, guide.RewardClaimed ? "Odmenu za úvod si už získal. Opakovanie ju nepripíše druhýkrát."
                : "Za dokončenie: 120 mincí, 20 XP a 1 vajíčko. Postup sa ukladá; odmena sa dá získať iba raz.", 23, Brass);
        }

        private string TutorialLongInstruction(int step)
        {
            if (!TouchInterface) return AcademyTutorial.Instructions[step];
            if (step == 0) return "Prejdi 8 metrov po námestí ľavým joystickom. Pravou časťou obrazovky potiahni na otočenie kamery. Tlačidlo so šípkou nahor je skok.";
            if (step == 1) return "Mira je na námestí. Sleduj navigačnú šípku, priblíž sa a klepni na interakciu. Rozhovor ti vysvetlí akadémiu.";
            if (step == 4) return "V Ponuke otvor Mapu. Tvoja šípka ukazuje polohu a smer. Klepnutím na mapu označíš cieľ. Zatvor ju tlačidlom vpravo hore a pokračuj podľa šípky.";
            if (step == 6) return "Pri kiosku klepni na interakciu alebo zvoľ Otvoriť výzvu. Dostaneš matematickú úlohu pre svoj ročník. Učebnice a tematické testy nájdeš v Ponuke.";
            return AcademyTutorial.Instructions[step];
        }
    }
}
