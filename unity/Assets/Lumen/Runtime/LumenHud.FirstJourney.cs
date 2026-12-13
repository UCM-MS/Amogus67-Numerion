using Lumen.Core;
using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        private const int FirstJourneyStepCount = AcademyTutorial.TotalSteps + 4;
        private string firstJourneyStationId;
        private Vector3? firstJourneyWaypoint;
        private string firstJourneyWaypointName;

        private readonly struct JourneyTask
        {
            public readonly int Number;
            public readonly string Station, Title, Action;
            public readonly MiraLine Cue;

            public JourneyTask(int number, string station, string title, MiraLine cue, string action)
            {
                Number = number;
                Station = station;
                Title = title;
                Cue = cue;
                Action = action;
            }
        }

        private JourneyTask CurrentFirstJourneyTask()
        {
            switch (game.FirstJourney)
            {
                case FirstJourneyStage.Library:
                    return new JourneyTask(11, LumenGame.TutorialLibraryStation, "Vyskúšaj učebnicu",
                        MiraDialogue.Library, "Cesta do knižnice");
                case FirstJourneyStage.Market:
                    return new JourneyTask(12, AcademyWorld.EmoteShopStationId, "Otvor cvičnú truhlicu",
                        MiraDialogue.Market, "Cesta do obchodu");
                case FirstJourneyStage.Expedition:
                    string station = game.FirstQuestExpeditionStation();
                    return station switch
                    {
                        "expedition-field-0-0" => new JourneyTask(13, station, "Prečítaj bod A",
                            MiraDialogue.MarkerA, "Nájsť bod A"),
                        "expedition-field-0-1" => new JourneyTask(13, station, "Vyrieš úlohu pri bode B",
                            MiraDialogue.MarkerB, "Nájsť bod B"),
                        "expedition-return-0" => new JourneyTask(13, station, "Vráť sa do akadémie",
                            MiraDialogue.Return, "Návratový portál"),
                        _ => new JourneyTask(13, station, "Vyraz na Príliv zlomkov",
                            MiraDialogue.Island, "Cesta k výprave")
                    };
                case FirstJourneyStage.Chronicle:
                    var chapter = AcademyStoryRules.NextChapter(game.Save.Purchases);
                    return new JourneyTask(14, AcademyWorld.ChronicleStationId,
                        chapter == AcademyStoryRules.FirstGuardian ? "Premôž Strážcu prahu" : chapter?.Title ?? "Priprav sa na Strážcu",
                        MiraDialogue.Chronicle,
                        "Cesta ku kronike");
                default:
                    return default;
            }
        }

        private bool OwnsFirstJourneyWaypoint() => firstJourneyWaypoint.HasValue && mapDestination.HasValue
            && firstJourneyWaypointName == mapDestinationName
            && (firstJourneyWaypoint.Value - mapDestination.Value).sqrMagnitude < .001f;

        private void ReleaseFirstJourneyWaypoint()
        {
            if (OwnsFirstJourneyWaypoint()) { mapDestination = null; mapDestinationName = null; }
            firstJourneyWaypoint = null;
            firstJourneyWaypointName = null;
            firstJourneyStationId = null;
        }

        private void PinFirstJourneyTask(JourneyTask task)
        {
            var station = AcademyMapPlaces.FindStation(game.World, task.Station);
            if (!station) return;
            var position = station.transform.position;
            if (task.Station == LumenGame.TutorialLibraryStation) position += Vector3.forward * 2.25f;
            SetAcademyWaypoint(position, station.Prompt);
            firstJourneyStationId = task.Station;
            firstJourneyWaypoint = mapDestination;
            firstJourneyWaypointName = mapDestinationName;
        }

        private bool FirstJourneyTargetInReach(JourneyTask task) => game.Target && game.Target.Id == task.Station;

        internal void GuideCurrentFirstJourney()
        {
            if (game.WildWorldActive)
            {
                ShowWildWorld();
                return;
            }
            if (game.FirstJourney == FirstJourneyStage.Complete) { ShowTutorialGuide(); return; }
            var task = CurrentFirstJourneyTask();
            if (task.Station == null)
            {
                RunTutorialAction(true);
                return;
            }
            if (ModalOpen) CloseModal();
            if (FirstJourneyTargetInReach(task)) game.Interact();
            else
            {
                PinFirstJourneyTask(task);
                RefreshNavigation();
                game.Audio?.SpeakMira(task.Cue);
            }
        }

        private void SelectFirstJourney()
        {
            StopQuestTracking();
            game.ResumeFirstJourney();
            GuideCurrentFirstJourney();
        }

        private void AddFirstJourneySummary(Transform card, JourneyTask task)
        {
            CompactLabel(card, "Mirina výprava · " + task.Number + "/" + FirstJourneyStepCount, 14, Ink);
            CompactLabel(card, task.Title, 23, Ink);
            CompactLabel(card, task.Cue.Text, 17, Ink);
            CompactButton(card, task.Action, GuideCurrentFirstJourney, Lime, 17);
        }

        private bool RefreshFirstJourneyHud(bool visible)
        {
            var task = CurrentFirstJourneyTask();
            if (task.Station == null || game.WildWorldActive || !string.IsNullOrEmpty(trackedQuestId))
            {
                ReleaseFirstJourneyWaypoint();
                return false;
            }
            tutorialHandoffPending = false;
            ReleaseTutorialWaypoint();
            tutorialTrackedStep = -1;
            if (firstJourneyStationId != task.Station)
            {
                ReleaseFirstJourneyWaypoint();
                if (!mapDestination.HasValue) PinFirstJourneyTask(task);
                firstJourneyStationId = task.Station;
            }
            tutorialCard.SetActive(visible);
            if (hudQuest) hudQuest.gameObject.SetActive(!visible && !(toastCard && toastCard.activeSelf));
            if (visible)
                PresentTutorialTracker(task.Number + "/" + FirstJourneyStepCount + " · " + task.Title, task.Cue.Text,
                    FirstJourneyTargetInReach(task) ? "Interagovať" : task.Action, (task.Number - 1f) / FirstJourneyStepCount);
            return true;
        }
    }
}
