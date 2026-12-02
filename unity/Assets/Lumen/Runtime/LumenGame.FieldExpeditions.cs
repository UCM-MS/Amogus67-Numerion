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
            { Notify("Najprv prejdi body A a B priamo na ostrove."); Hud.ShowFieldExpedition(island); return; }
            if (OfflineFieldExpeditionRules.Solved(Save.Purchases, Profile.Grade, island)) { Hud.ShowFieldExpedition(island); return; }
            FieldQuestion = OfflineFieldExpeditionRules.Question(Profile.Grade, island); FieldQuestionIsland = island; FieldQuestionOpen = FieldQuestion != null;
            Hud.ShowFieldQuestion();
        }

        public void SubmitFieldAnswer(int option)
        {
            var question = FieldQuestion; int island = FieldQuestionIsland;
            if (!FieldQuestionOpen || question == null || option < 0 || option >= question.Options.Length) return;
            if (question.Grade != Profile.Grade || !TryFieldPointProof(island, 1, out var station, out float distance))
            { FieldQuestionOpen = false; Notify("Vráť sa k bodu B v správnom ročníku a otvor terénnu otázku znova."); Hud.ShowFieldExpedition(island); return; }
            bool correct = option == question.CorrectOption;
            if (correct && !RecordFieldAnswerProgress(island, question, option, station, distance))
            { FieldQuestionOpen = false; Hud.ShowFieldExpedition(island); return; }
            FieldQuestionOpen = false; Audio?.Answer(correct);
            if (correct) ProfileStore.Save(Save);
            Hud.ShowFieldAnswer(question, island, correct);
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
            ApplyProgressReward(OfflineFieldExpeditionRules.RewardKey(Profile.Grade, island), OfflineFieldExpeditionRules.RewardXP,
                OfflineFieldExpeditionRules.RewardCoins, OfflineFieldExpeditionRules.RewardPetXP);
            Hud.ShowFieldExpedition(island); Notify("Terénna úloha splnená · +25 XP · +45 mincí · +10 XP spoločníka.");
        }
    }
}
