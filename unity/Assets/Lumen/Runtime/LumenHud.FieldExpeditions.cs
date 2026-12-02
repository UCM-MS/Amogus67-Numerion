using Lumen.Core;
using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        public void ShowFieldExpeditionPicker()
        {
            Open("Terénne výpravy", ""); FeaturePanel = "FIELD-PICKER";
            CompactLabel(body, game.Profile.Grade + ". ročník · pozoruj modely, prejdi trasu a vyrieš úlohu.", 16, Muted);
            for (int group = 0; group < 2; group++)
            {
                CompactLabel(body, group == 0 ? "Ostrovy za portálmi" : "Pešo po akadémii", 18, Ink);
                foreach (var mission in OfflineFieldExpeditionRules.Missions)
                {
                    if ((mission.AcademySection < 0 ? 0 : 1) != group) continue;
                    int id = mission.Island;
                    bool done = OfflineFieldExpeditionRules.Claimed(game.Save.Purchases, game.Profile.Grade, id);
                    string progress = done ? "splnené" : OfflineFieldExpeditionRules.Steps(game.Save.Purchases, game.Profile.Grade, id) + "/3";
                    CompactButton(body, mission.Title + " · " + progress, () => ShowFieldExpedition(id), done ? Cream : Lavender, 17);
                }
            }
            CompactButton(body, "Späť k výpravám", ShowExpeditions, Cream);
            ApplyViewportLayout(true);
        }

        public void ShowFieldExpedition(int island)
        {
            var mission = OfflineFieldExpeditionRules.Find(island);
            if (mission == null) { ShowExpeditions(); return; }
            int grade = game.Profile.Grade; var journal = game.Save.Purchases;
            Open("Terénna úloha", ""); FeaturePanel = "FIELD-EXPEDITION";
            CompactLabel(body, mission.Title, 23, Ink);
            CompactLabel(body, grade + ". ročník · " + OfflineFieldExpeditionRules.Steps(journal, grade, island) + "/3 krokov", 15, Muted);
            bool a = OfflineFieldExpeditionRules.Observed(journal, grade, island, 0), b = OfflineFieldExpeditionRules.Observed(journal, grade, island, 1);
            bool solved = OfflineFieldExpeditionRules.Solved(journal, grade, island), claimed = OfflineFieldExpeditionRules.Claimed(journal, grade, island);
            int nextPoint = !a ? 0 : 1;
            CompactLabel(body, claimed ? "Úloha je splnená a odmena uložená. Pozorovania si môžeš kedykoľvek pripomenúť."
                : !a ? "Preskúmaj bod A pri prvom modeli. Potom prejdi k bodu B a použi obe pozorovania pri riešení."
                : !b ? "Prvé pozorovanie je uložené. Prejdi k bodu B a preskúmaj druhý model."
                : !solved ? "Obe pozorovania máš v zápisníku. Pri bode B vyrieš krátku terénnu otázku."
                : "Terénnu otázku si vyriešil. Odmenu prevezmi priamo pri bode B.", 17, Ink);
            if (!claimed) CompactLabel(body, "Prvé splnenie: +25 XP · +45 mincí · +10 XP spoločníka", 14, Muted);
            if (mission.AcademySection < 0 && game.ActiveFieldMissionIndex != island)
                CompactButton(body, "Vstúpiť na ostrov", () => game.StartExpedition(island), Lime);
            else if (!claimed && solved && game.CanUseFieldPoint(island, 1))
                CompactButton(body, "Prevziať odmenu", () => game.ClaimFieldExpeditionReward(island), Lime);
            else if (!claimed && b && !solved && game.CanUseFieldPoint(island, 1))
                CompactButton(body, "Vyriešiť terénnu otázku", () => game.BeginFieldQuestion(island), Lime);
            else CompactButton(body, "Naviesť k bodu " + (nextPoint == 0 ? "A" : "B"), () => GuideFieldObjective(island, nextPoint), Lime);
            if (a) CompactButton(body, "Zápisník pozorovaní", () => ShowFieldNotebook(island), Lavender);
            CompactButton(body, "Súvisiaca učebnica", () => ShowFieldTextbook(island), Cream);
            CompactButton(body, "Tematický test · 6 otázok", () => game.BeginStudyTest(mission.Topic), Cream);
            CompactButton(body, "Terénne výpravy", ShowFieldExpeditionPicker, Cream);
            ApplyViewportLayout(true);
        }

        public void ShowFieldObservation(int island, int step)
        {
            var mission = OfflineFieldExpeditionRules.Find(island);
            if (mission == null || step < 0 || step > 1 || !OfflineFieldExpeditionRules.Observed(game.Save.Purchases, game.Profile.Grade, island, step))
            { ShowFieldExpedition(island); return; }
            var point = mission.Points[step]; Open("Pozorovanie " + (step == 0 ? "A" : "B"), ""); FeaturePanel = "FIELD-OBSERVATION";
            CompactLabel(body, point.Label, 21, Ink); CompactLabel(body, point.Observation, 18, Ink);
            if (step == 0) CompactButton(body, "Naviesť k bodu B", () => GuideFieldObjective(island, 1), Lime);
            else if (!OfflineFieldExpeditionRules.Solved(game.Save.Purchases, game.Profile.Grade, island))
                CompactButton(body, "Vyriešiť terénnu otázku", () => game.BeginFieldQuestion(island), Lime);
            else if (game.CanUseFieldPoint(island, 1) && OfflineFieldExpeditionRules.CanClaim(game.Save.Purchases, game.Profile.Grade, island))
                CompactButton(body, "Prevziať odmenu", () => game.ClaimFieldExpeditionReward(island), Lime);
            CompactButton(body, "Prehľad terénnej úlohy", () => ShowFieldExpedition(island), Lavender);
            CompactButton(body, "Pokračovať vo svete", CloseModal, Cream);
            ApplyViewportLayout(true);
        }

        private void ShowFieldNotebook(int island)
        {
            var mission = OfflineFieldExpeditionRules.Find(island); if (mission == null) { ShowExpeditions(); return; }
            Open("Zápisník pozorovaní", ""); FeaturePanel = "FIELD-NOTEBOOK";
            foreach (var point in mission.Points)
                if (OfflineFieldExpeditionRules.Observed(game.Save.Purchases, game.Profile.Grade, island, point.Step))
                { CompactLabel(body, point.Label, 20, Ink); CompactLabel(body, point.Observation, 17, Muted); }
            if (game.FieldQuestionOpen && game.FieldQuestionIsland == island && game.FieldQuestion?.Grade == game.Profile.Grade)
                CompactButton(body, "Späť k otázke", ShowFieldQuestion, Lime);
            CompactButton(body, "Prehľad terénnej úlohy", () => ShowFieldExpedition(island), Lavender);
            ApplyViewportLayout(true);
        }

        public void ShowFieldQuestion()
        {
            var question = game.FieldQuestion; int island = game.FieldQuestionIsland;
            if (!game.FieldQuestionOpen || question == null) { ShowFieldExpedition(island); return; }
            Open("Terénna otázka", ""); FeaturePanel = "FIELD-QUESTION";
            CompactLabel(body, question.Grade + ". ročník · " + OfflineFieldExpeditionRules.Find(island).Title, 14, Muted);
            BuildQuestionBlock(body, question, game.SubmitFieldAnswer);
            var actions = CSSRow(body);
            CompactButton(actions, "Pozorovania", () => ShowFieldNotebook(island), Lavender);
            CompactButton(actions, "Odložiť otázku", CloseModal, Cream);
            ApplyViewportLayout(true);
        }

        public void ShowFieldAnswer(Question question, int island, bool correct)
        {
            if (question == null) { ShowFieldExpedition(island); return; }
            Open(correct ? "Správne riešenie" : "Skús ďalší postup", ""); FeaturePanel = "FIELD-ANSWER";
            CompactLabel(body, question.Explanation, 18, Ink);
            if (!correct) CompactButton(body, "Skúsiť znova", () => game.BeginFieldQuestion(island), Lime);
            else if (game.CanUseFieldPoint(island, 1) && OfflineFieldExpeditionRules.CanClaim(game.Save.Purchases, game.Profile.Grade, island))
                CompactButton(body, "Prevziať odmenu", () => game.ClaimFieldExpeditionReward(island), Lime);
            CompactButton(body, "Súvisiaca učebnica", () => ShowFieldTextbook(island), Lavender);
            CompactButton(body, "Prehľad terénnej úlohy", () => ShowFieldExpedition(island), Cream);
            ApplyViewportLayout(true);
        }

        private void ShowFieldTextbook(int island)
        {
            var mission = OfflineFieldExpeditionRules.Find(island); if (mission == null) { ShowStudy(); return; }
            var lessons = LessonCatalog.GetLessons(game.Profile.Grade, mission.Topic);
            if (lessons.Count > 0) ShowLesson(lessons[0]); else ShowStudy();
        }
        private void GuideFieldObjective(int island, int step)
        {
            var mission = OfflineFieldExpeditionRules.Find(island); if (mission == null || step < 0 || step > 1) return;
            string id = mission.AcademySection >= 0 || game.ActiveFieldMissionIndex == island ? mission.Points[step].StationId : "expedition-portal-" + island;
            foreach (var station in game.World.Stations)
            {
                if (!station || station.Id != id) continue;
                mapDestination = AcademyNavigation.ClampToFloor(station.transform.position); mapDestinationName = station.Prompt;
                CloseModal(); RefreshNavigation(); game.Notify("Cieľ označený. Sleduj smerovku; M otvorí mapu trasy."); return;
            }
        }
    }
}
