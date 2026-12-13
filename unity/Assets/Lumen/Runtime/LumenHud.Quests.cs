using System;
using System.Collections.Generic;
using System.Linq;
using Lumen.Core;
using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        private string trackedQuestId;
        private Vector3? questWaypoint;
        private string questWaypointName;
        private bool questTrackingRestored;
        private string TrackedQuestPreference => "numerion.active-quest." + ProfileStore.ProfileSuffix;

        public void ShowQuestJournal()
        {
            RestoreQuestTracking();
            Open("Denník úloh", "AKADÉMIA"); FeaturePanel = "QUEST-JOURNAL";
            var tracked = ResolveTrackedQuest(game.Learning.GetQuests(game.Profile, DateTime.UtcNow));
            var guide = game.Save.Tutorial;
            var current = CompactCard(body, Mint);
            CompactLabel(current, tracked != null ? "SLEDUJEŠ" : "ĎALŠÍ KROK", 14, Brass);
            if (tracked != null)
            {
                CompactLabel(current, QuestProgressLabel(tracked), 24, Chalk);
                CompactLabel(current, tracked.Description, 18, Muted);
                if (tracked.Complete)
                {
                    string id = tracked.Id;
                    CompactButton(current, "Prevziať odmenu", () => game.Claim(id), Lime, 18);
                }
                else CompactButton(current, "Ukázať cestu", () => StartQuestTracking(tracked), Lime, 18);
                CompactButton(current, "Prestať sledovať", () => { StopQuestTracking(); ShowQuestJournal(); }, Lavender, 16);
            }
            else if (CurrentFirstJourneyTask() is JourneyTask task && task.Station != null)
                AddFirstJourneySummary(current, task);
            else if (game.FirstJourney == FirstJourneyStage.Paused)
            {
                CompactLabel(current, "Mirina výprava", 24, Ink);
                CompactButton(current, "Pokračovať v Mirinej výprave", SelectFirstJourney, Lime, 18);
            }
            else if (!guide.Complete)
            {
                CompactLabel(current, AcademyTutorial.Titles[guide.Step], 24, Chalk);
                CompactLabel(current, TutorialFocusHint(guide.Step), 18, Muted);
                CompactButton(current, guide.Step == 0 ? "Idem sa prejsť" : TutorialActionCaption(guide.Step), () =>
                {
                    guide.Active = true;
                    RunTutorialAction(true);
                }, Lime, 18);
            }
            else if (AcademyStoryRules.NextChapter(game.Save.Purchases) is AcademyStoryChapter chapter)
            {
                CompactLabel(current, chapter.Title, 24, Ink);
                CompactLabel(current, "Pokračuj v príbehu pri kronike na námestí.", 18, Muted);
                CompactButton(current, "Cesta ku kronike", () => GuideToAcademyStation(AcademyWorld.ChronicleStationId), Lime, 18);
                CompactButton(current, "Otvoriť príbeh", ShowAcademyStory, Lavender, 16);
            }
            else
            {
                CompactLabel(current, "Vyber si jednu úlohu", 24, Chalk);
                CompactLabel(current, "Stlač Sledovať úlohu a na mape sa označí miesto, kde môžeš začať.", 18, Muted);
            }

            var goals = CSSRow(body, MinimumTargetSize, true);
            CompactButton(goals, "Denné úlohy", ShowQuests, Lavender, 17);
            CompactButton(goals, "Ciele podľa učiva", ShowStudyGoals, Lavender, 17);
            var journeys = CSSRow(body, MinimumTargetSize, true);
            CompactButton(journeys, "Výpravy", ShowExpeditions, Lavender, 17);
            CompactButton(journeys, "Prvé kroky", ShowTutorial, Lavender, 17);
            var study = CSSRow(body, MinimumTargetSize, true);
            CompactButton(study, "Zvládnuté učivo", ShowJournal, Cream, 16);
            CompactButton(study, "Precvičovanie", ShowCurriculum, Cream, 16);
            ApplyViewportLayout(true);
        }

        private static string QuestProgressLabel(QuestView quest)
        {
            const string prefix = "Expedícia: ";
            string name = quest.Name.StartsWith(prefix, StringComparison.Ordinal) ? quest.Name.Substring(prefix.Length) : quest.Name;
            return name + " · " + quest.Current + "/" + quest.Target;
        }

        private QuestView ResolveTrackedQuest(IReadOnlyList<QuestView> quests)
        {
            if (string.IsNullOrEmpty(trackedQuestId)) return null;
            var quest = quests.FirstOrDefault(item => item.Id == trackedQuestId);
            if (quest == null || quest.Claimed)
            {
                StopQuestTracking();
                return null;
            }
            if (quest.Complete) ReleaseQuestWaypoint();
            return quest;
        }

        private void StartQuestTracking(QuestView quest)
        {
            SetTrackedQuest(quest);
            CloseModal();
            RefreshNavigation();
        }

        private void SetTrackedQuest(QuestView quest)
        {
            ReleaseQuestWaypoint();
            trackedQuestId = quest.Id;
            if (Application.isPlaying)
            {
                PlayerPrefs.SetString(TrackedQuestPreference, quest.Id);
                PlayerPrefs.Save();
            }
            ShowQuestWaypoint(quest);
        }

        private void RestoreQuestTracking()
        {
            if (questTrackingRestored || !Application.isPlaying || game.Save == null || !game.Save.HasCreatedProfile || game.World == null)
                return;
            questTrackingRestored = true;
            string id = PlayerPrefs.GetString(TrackedQuestPreference, "");
            if (id.Length == 0) return;
            trackedQuestId = id;
            var quest = ResolveTrackedQuest(game.Learning.GetQuests(game.Profile, DateTime.UtcNow));
            if (quest != null) ShowQuestWaypoint(quest);
        }

        private void ShowQuestWaypoint(QuestView quest)
        {
            if (quest.Complete || game.World == null) return;
            var destinationId = QuestStationId(quest.Id);
            foreach (var station in game.World.Stations)
            {
                if (!station || station.Id != destinationId) continue;
                mapDestination = questWaypoint = AcademyNavigation.ClampToFloor(station.transform.position);
                mapDestinationName = questWaypointName = "Úloha · " + station.Prompt;
                return;
            }
        }

        private string QuestStationId(string id)
        {
            if (id.StartsWith("math.", StringComparison.Ordinal))
            {
                for (int i = 0; i < AcademyWorld.SubjectIds.Length; i++)
                    if (id.EndsWith(".s" + i, StringComparison.Ordinal)) return "section-" + AcademyWorld.SubjectIds[i];
            }
            if (id.EndsWith(".horizons", StringComparison.Ordinal))
            {
                string day = id.Split('.')[1];
                for (int i = 0; i < AcademyWorld.SubjectIds.Length; i++)
                {
                    var subject = (Subject)i;
                    if (!game.Profile.Progress.Attempts.Any(attempt => attempt.UtcDay == day && attempt.Subject == subject && attempt.Correct))
                        return "section-" + AcademyWorld.SubjectIds[i];
                }
            }
            return "section-" + AcademyWorld.SubjectIds[0];
        }

        private void StopQuestTracking()
        {
            ReleaseQuestWaypoint();
            trackedQuestId = null;
            tutorialTrackedStep = -1;
            if (Application.isPlaying && PlayerPrefs.HasKey(TrackedQuestPreference))
            {
                PlayerPrefs.DeleteKey(TrackedQuestPreference);
                PlayerPrefs.Save();
            }
        }

        private void ReleaseQuestWaypoint()
        {
            // An independently chosen map point keeps its route, even when a quest expires.
            if (questWaypoint.HasValue && questWaypoint == mapDestination && questWaypointName == mapDestinationName)
            {
                mapDestination = null;
                mapDestinationName = null;
            }
            questWaypoint = null;
            questWaypointName = null;
        }
    }
}
