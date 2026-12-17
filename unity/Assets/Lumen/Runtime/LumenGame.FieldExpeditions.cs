using System;
using System.Linq;
using Lumen.Core;
using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class LumenGame
    {
        public Question FieldQuestion { get; private set; }
        public int FieldQuestionIsland { get; private set; } = -1;
        public bool FieldQuestionOpen { get; private set; }
        public bool FieldQuestionMastery { get; private set; }
        public bool CanUseFieldPoint(int island, int step) => TryFieldPointProof(island, step, out _, out _);
        public Vector3 FieldMissionCenter(int missionId)
        {
            var mission = OfflineFieldExpeditionRules.Find(missionId);
            if (mission == null) return Vector3.zero;
            return mission.AcademySection < 0 ? AcademyWorld.ExpeditionCenters[missionId] : AcademyWorld.SectionPositions[mission.AcademySection];
        }
        public int ActiveFieldMissionIndex
        {
            get {
                if (headless || offline == null) return -1;
                Vector3 position = PlayerPosition; if (position.y < -4 || position.y > 18) return -1;
                foreach (var mission in OfflineFieldExpeditionRules.Missions)
                { Vector3 delta = position - FieldMissionCenter(mission.Island); delta.y = 0; if (delta.sqrMagnitude <= 12.5f * 12.5f) return mission.Island; }
                return -1;
            }
        }

        internal string FirstQuestExpeditionStation()
        {
            const int island = 0;
            if (ActiveExpeditionIndex != island) return "expedition-portal-0";
            if (FirstJourneyFirstIslandSolved) return "expedition-return-0";

            int grade = Profile.Grade;
            var journal = Save.Purchases;
            int nextPoint = OfflineFieldExpeditionRules.Observed(journal, grade, island, 0) ? 1 : 0;
            return OfflineFieldExpeditionRules.Find(island).Points[nextPoint].StationId;
        }

        private bool TryFieldPointProof(int island, int step, out InteractiveStation station, out float distance)
        {
            station = null; distance = float.PositiveInfinity;
            var mission = OfflineFieldExpeditionRules.Find(island);
            if (headless || Save == null || !Save.HasCreatedProfile || PhotoMode || world == null || mission == null || step < 0 || step > 1) return false;
            string id = mission.Points[step].StationId;
            station = world.Stations.FirstOrDefault(s => s && s.Id == id);
            if (!station || Target != station || station.Mode != "expedition") return false;
            distance = Vector3.Distance(PlayerPosition, station.transform.position);
            return distance <= station.InteractionRadius && OfflineFieldExpeditionRules.NearPoint(island, step, station.Id, ActiveFieldMissionIndex, distance);
        }

        /// <summary>Called only from the real E/touch interaction dispatcher after it selected a physical field node.</summary>
        private void InteractWithFieldExpeditionPoint(int island, int step)
        {
            if (!TryFieldPointProof(island, step, out var station, out float distance)) { Notify("Priblíž sa k označenému bodu terénnej úlohy."); return; }
            if (step == 1 && !OfflineFieldExpeditionRules.Observed(Save.Purchases, Profile.Grade, island, 0))
            { Hud.ShowFieldExpedition(island); Notify("Najprv preskúmaj bod A. V úlohe si môžeš zapnúť smerovku."); return; }
            if (RecordFieldObservationProgress(island, step, station, distance)) ProfileStore.Save(Save);
            FieldQuestionOpen = false; FieldQuestion = null;
            Hud.ShowFieldObservation(island, step);
        }

        // Kept separate from UI/persistence so engine validation can exercise the exact live position/identity guard.
        private bool RecordFieldObservationProgress(int island, int step, InteractiveStation station, float distance)
        {
            if (!TryFieldPointProof(island, step, out var actual, out float actualDistance) || actual != station || Math.Abs(actualDistance - distance) > .01f) return false;
            return OfflineFieldExpeditionRules.RecordObservation(Save.Purchases, Profile.Grade, island, step, station.Id, ActiveFieldMissionIndex, actualDistance);
        }

        public void BeginFieldQuestion(int island)
        {
            if (!TryFieldPointProof(island, 1, out _, out _) || !OfflineFieldExpeditionRules.Observed(Save.Purchases, Profile.Grade, island, 0)
                || !OfflineFieldExpeditionRules.Observed(Save.Purchases, Profile.Grade, island, 1))
            { Notify("Najprv preskúmaj body A a B. Otázku otvor pri bode B."); Hud.ShowFieldExpedition(island); return; }
            if (OfflineFieldExpeditionRules.Solved(Save.Purchases, Profile.Grade, island)) { Hud.ShowFieldExpedition(island); return; }
            OpenFieldQuestion(island, OfflineFieldExpeditionRules.Question(Profile.Grade, island), false);
        }

        public void BeginFieldMastery(int island)
        {
            if (!TryFieldPointProof(island, 1, out var station, out float distance)
                || !OfflineFieldExpeditionRules.CanPractice(Save.Purchases, Profile.Grade, island, station.Id, ActiveFieldMissionIndex, distance))
            { Notify("Majstrovskú výzvu otvoríš pri bode B po prevzatí odmeny za výpravu."); Hud.ShowFieldExpedition(island); return; }
            OpenFieldQuestion(island, OfflineFieldExpeditionRules.MasteryQuestion(Profile.Grade, island), true);
        }

        private void OpenFieldQuestion(int island, Question question, bool mastery)
        {
            FieldQuestion = question; FieldQuestionIsland = island; FieldQuestionMastery = mastery; FieldQuestionOpen = question != null;
            Hud.ShowFieldQuestion();
        }

        public void SubmitFieldAnswer(int option)
        {
            var question = FieldQuestion; int island = FieldQuestionIsland; bool mastery = FieldQuestionMastery;
            if (!FieldQuestionOpen || question == null || option < 0 || option >= question.Options.Length) return;
            if (question.Grade != Profile.Grade || !TryFieldPointProof(island, 1, out var station, out float distance)
                || mastery && !OfflineFieldExpeditionRules.CanPractice(Save.Purchases, Profile.Grade, island, station.Id, ActiveFieldMissionIndex, distance))
            { FieldQuestionOpen = false; Notify("Vráť sa k bodu B v správnom ročníku a otvor terénnu otázku znova."); Hud.ShowFieldExpedition(island); return; }
            bool correct = option == question.CorrectOption;
            if (correct && !mastery && !RecordFieldAnswerProgress(island, question, option, station, distance))
            { FieldQuestionOpen = false; Hud.ShowFieldExpedition(island); return; }
            bool recorded = correct && (!mastery || OfflineFieldExpeditionRules.RecordMastery(Save.Purchases,
                question.Grade, island, question.Id, option, station.Id, ActiveFieldMissionIndex, distance));
            FieldQuestionOpen = false; Audio?.Answer(correct);
            if (recorded && Application.isPlaying) ProfileStore.Save(Save);
            Hud.ShowFieldAnswer(question, island, correct, mastery);
        }

        private bool RecordFieldAnswerProgress(int island, Question question, int option, InteractiveStation station, float distance)
        {
            if (question == null || question.Grade != Profile.Grade || !TryFieldPointProof(island, 1, out var actual, out float actualDistance)
                || actual != station || Math.Abs(actualDistance - distance) > .01f) return false;
            return OfflineFieldExpeditionRules.RecordAnswer(Save.Purchases, Profile.Grade, island, question.Id, option, actual.Id, ActiveFieldMissionIndex, actualDistance);
        }

        public void ClaimFieldExpeditionReward(int island)
        {
            if (!TryFieldPointProof(island, 1, out _, out _) || !OfflineFieldExpeditionRules.CanClaim(Save.Purchases, Profile.Grade, island))
            { Notify("Odmenu prevezmi pri bode B po splnení terénnej úlohy."); Hud.ShowFieldExpedition(island); return; }
            GrantFieldExpeditionReward(island);
            Hud.ShowFieldExpedition(island);
        }

        public void TurnInResidentFieldQuest(string residentId)
        {
            var resident = CampusResidents.Find(residentId);
            if (!CanTurnInResidentFieldQuest(resident))
            {
                Notify("Odmenu prevezmi po splnení úlohy pri jej sprievodcovi.");
                return;
            }
            GrantFieldExpeditionReward(resident.FieldMission);
            Hud.ShowNpc(resident.Id);
        }

        private bool CanTurnInResidentFieldQuest(CampusResidents.Resident resident)
        {
            return resident != null && resident.FieldMission >= 0 && !headless && Save != null
                && Save.HasCreatedProfile && !PhotoMode && ActiveFieldMissionIndex == resident.FieldMission
                && Target && Target.Id == resident.Id && Target.Mode == "npc"
                && Vector3.Distance(PlayerPosition, Target.transform.position) <= Target.InteractionRadius
                && OfflineFieldExpeditionRules.CanClaim(Save.Purchases, Profile.Grade, resident.FieldMission);
        }

        private void GrantFieldExpeditionReward(int island)
        {
            ApplyProgressReward(OfflineFieldExpeditionRules.RewardKey(Profile.Grade, island), OfflineFieldExpeditionRules.RewardXP,
                OfflineFieldExpeditionRules.RewardCoins, OfflineFieldExpeditionRules.RewardPetXP);
            Notify("Terénna úloha splnená · +25 XP · +45 mincí · +10 XP spoločníka.");
        }
    }
}
