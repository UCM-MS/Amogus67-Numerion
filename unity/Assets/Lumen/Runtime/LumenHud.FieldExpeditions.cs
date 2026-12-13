using System.Linq;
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
            int grade = game.Profile.Grade;
            var journal = game.Save.Purchases;
            var missions = OfflineFieldExpeditionRules.Missions;
            int mastered = missions.Count(mission => OfflineFieldExpeditionRules.Mastered(journal, grade, mission.Island));
            CompactLabel(body, grade + ". ročník · zvládnuté výzvy " + mastered + "/" + missions.Count, 16, Muted);
            for (int group = 0; group < 2; group++)
            {
                CompactLabel(body, group == 0 ? "Ostrovy za portálmi" : "Pešo po akadémii", 18, Ink);
                foreach (var mission in missions)
                {
                    if ((mission.AcademySection < 0 ? 0 : 1) != group) continue;
                    int id = mission.Island;
                    bool hasMastery = OfflineFieldExpeditionRules.Mastered(journal, grade, id);
                    bool done = OfflineFieldExpeditionRules.Claimed(journal, grade, id);
                    string progress = hasMastery ? "zvládnutá výzva" : done ? "splnené" : OfflineFieldExpeditionRules.Steps(journal, grade, id) + "/3";
                    CompactButton(body, mission.Title + " · " + progress, () => ShowFieldExpedition(id), hasMastery ? Mint : done ? Cream : Lavender, 17);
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
            bool mastered = OfflineFieldExpeditionRules.Mastered(journal, grade, island);
            bool firstJourney = island == 0 && game.FirstJourneyNeedsExpedition;
            bool returning = firstJourney && game.FirstJourneyFirstIslandSolved && game.ActiveExpeditionIndex == island;
            int nextPoint = !a ? 0 : 1;
            CompactLabel(body, returning ? "Výprava hotová. Vráť sa portálom do akadémie."
                : mastered ? "Majstrovská výzva zvládnutá. Pri bode B si ju môžeš zopakovať."
                : claimed ? "Odmena uložená. Pri bode B ťa čaká majstrovská výzva."
                : !a ? "Bod A · " + OfflineFieldExpeditionRules.RouteClue(island, 0)
                : !b ? "Bod B · " + OfflineFieldExpeditionRules.RouteClue(island, 1)
                : !solved ? "Pri bode B použi pozorovania zo zápisníka a vyrieš otázku."
                : "Úlohu si vyriešil. Odmenu prevezmi pri bode B.", 17, Ink);
            if (returning)
            {
                AddFirstJourneyFieldReturn();
                if (solved && !claimed && game.CanUseFieldPoint(island, 1))
                    CompactButton(body, "Prevziať odmenu", () => game.ClaimFieldExpeditionReward(island), Lavender);
            }
            else if (mission.AcademySection < 0 && game.ActiveFieldMissionIndex != island)
            {
                if (firstJourney)
                    CompactButton(body, "K portálu na ostrov", () => GuideCurrentFirstJourney(), Lime);
                else CompactButton(body, "Vstúpiť na ostrov", () => game.StartExpedition(island), Lime);
            }
            else if (claimed && game.CanUseFieldPoint(island, 1))
                CompactButton(body, mastered ? "Zopakovať výzvu" : "Majstrovská výzva", () => game.BeginFieldMastery(island), Lime);
            else if (!claimed && solved && game.CanUseFieldPoint(island, 1))
                CompactButton(body, "Prevziať odmenu", () => game.ClaimFieldExpeditionReward(island), Lime);
            else if (!claimed && b && !solved && game.CanUseFieldPoint(island, 1))
                CompactButton(body, "Vyriešiť terénnu otázku", () => game.BeginFieldQuestion(island), Lime);
            else CompactButton(body, "Naviesť k bodu " + (nextPoint == 0 ? "A" : "B"), () => GuideFieldObjective(island, nextPoint), Lime);
            if (!claimed) CompactLabel(body, "Prvé splnenie · +" + OfflineFieldExpeditionRules.RewardXP + " XP · +" + OfflineFieldExpeditionRules.RewardCoins
                + " mincí · +" + OfflineFieldExpeditionRules.RewardPetXP + " XP spoločníka", 14, Muted);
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
            bool solved = OfflineFieldExpeditionRules.Solved(game.Save.Purchases, game.Profile.Grade, island);
            if (island == 0 && game.FirstJourneyNeedsExpedition && game.FirstJourneyFirstIslandSolved && game.ActiveExpeditionIndex == island)
                AddFirstJourneyFieldReturn();
            else if (step == 0)
            {
                CompactLabel(body, "Bod B · " + OfflineFieldExpeditionRules.RouteClue(island, 1), 16, Muted);
                CompactButton(body, "Naviesť k bodu B", () => GuideFieldObjective(island, 1), Lime);
            }
            else if (OfflineFieldExpeditionRules.Claimed(game.Save.Purchases, game.Profile.Grade, island) && game.CanUseFieldPoint(island, 1))
                CompactButton(body, OfflineFieldExpeditionRules.Mastered(game.Save.Purchases, game.Profile.Grade, island)
                    ? "Zopakovať výzvu" : "Majstrovská výzva", () => game.BeginFieldMastery(island), Lime);
            else if (!solved)
                CompactButton(body, "Vyriešiť terénnu otázku", () => game.BeginFieldQuestion(island), Lime);
            else if (game.CanUseFieldPoint(island, 1) && OfflineFieldExpeditionRules.CanClaim(game.Save.Purchases, game.Profile.Grade, island))
                CompactButton(body, "Prevziať odmenu", () => game.ClaimFieldExpeditionReward(island), Lime);
            CompactButton(body, "Prehľad terénnej úlohy", () => ShowFieldExpedition(island), Lavender);
            CompactButton(body, "Pokračovať vo svete", CloseModal, Cream);
            ApplyViewportLayout(true);
        }

        private void ShowFieldNotebook(int island, System.Action returnToQuestion = null)
        {
            var mission = OfflineFieldExpeditionRules.Find(island); if (mission == null) { ShowExpeditions(); return; }
            Open("Zápisník pozorovaní", ""); FeaturePanel = "FIELD-NOTEBOOK";
            foreach (var point in mission.Points)
                if (OfflineFieldExpeditionRules.Observed(game.Save.Purchases, game.Profile.Grade, island, point.Step))
                { CompactLabel(body, point.Label, 20, Ink); CompactLabel(body, point.Observation, 17, Muted); }
            if (returnToQuestion != null)
                CompactButton(body, "Späť k otázke", returnToQuestion, Lime);
            else if (game.FieldQuestionOpen && game.FieldQuestionIsland == island && game.FieldQuestion?.Grade == game.Profile.Grade)
                CompactButton(body, "Späť k otázke", ShowFieldQuestion, Lime);
            CompactButton(body, "Prehľad terénnej úlohy", () => ShowFieldExpedition(island), Lavender);
            ApplyViewportLayout(true);
        }

        public void ShowFieldQuestion()
        {
            var question = game.FieldQuestion; int island = game.FieldQuestionIsland;
            if (!game.FieldQuestionOpen || question == null) { ShowFieldExpedition(island); return; }
            Open(game.FieldQuestionMastery ? "Majstrovská výzva" : "Terénna otázka", ""); FeaturePanel = "FIELD-QUESTION";
            CompactLabel(body, question.Grade + ". ročník · " + (game.FieldQuestionMastery ? "Tréning" : OfflineFieldExpeditionRules.Find(island).Title), 14, Muted);
            BuildQuestionBlock(body, question, game.SubmitFieldAnswer);
            var actions = CSSRow(body);
            CompactButton(actions, "Pozorovania", () => ShowFieldNotebook(island), Lavender);
            CompactButton(actions, "Odložiť otázku", CloseModal, Cream);
            ApplyViewportLayout(true);
        }

        public void ShowFieldAnswer(Question question, int island, bool correct, bool mastery)
        {
            if (question == null) { ShowFieldExpedition(island); return; }
            Open(correct ? (mastery ? "Výzva zvládnutá" : "Správne riešenie") : "Nápoveda", ""); FeaturePanel = "FIELD-ANSWER";
            CompactLabel(body, correct ? question.Explanation : OfflineFieldExpeditionRules.Hint(question.Grade, island, mastery), 18, Ink);
            if (!correct)
            {
                System.Action retry = () => { if (mastery) game.BeginFieldMastery(island); else game.BeginFieldQuestion(island); };
                CompactButton(body, "Skúsiť znova", retry, Lime);
                CompactButton(body, "Zápisník pozorovaní", () => ShowFieldNotebook(island, retry), Lavender);
            }
            else if (!mastery)
            {
                bool returning = island == 0 && game.FirstJourneyNeedsExpedition && game.ActiveExpeditionIndex == island;
                if (returning) AddFirstJourneyFieldReturn();
                if (game.CanUseFieldPoint(island, 1) && OfflineFieldExpeditionRules.CanClaim(game.Save.Purchases, game.Profile.Grade, island))
                {
                    CompactButton(body, "Prevziať odmenu tu", () => game.ClaimFieldExpeditionReward(island), returning ? Lavender : Lime);
                    var guide = CampusResidents.GuideForMission(island);
                    if (guide != null)
                        CompactButton(body, "Späť za sprievodcom · " + guide.Name, () => GuideBackToResident(guide), Lavender);
                }
            }
            CompactButton(body, "Súvisiaca učebnica", () => ShowFieldTextbook(island), Lavender);
            CompactButton(body, "Prehľad terénnej úlohy", () => ShowFieldExpedition(island), Cream);
            ApplyViewportLayout(true);
        }

        private void AddFirstJourneyFieldReturn()
            => CompactButton(body, "K návratovému portálu", () => GuideCurrentFirstJourney(), Lime);

        private void ShowFieldTextbook(int island)
        {
            var mission = OfflineFieldExpeditionRules.Find(island); if (mission == null) { ShowStudy(); return; }
            var lessons = game.LessonsFor(game.Profile.Grade, mission.Topic);
            if (lessons.Count > 0) ShowLesson(lessons[0]); else ShowStudy();
        }
        private void GuideFieldObjective(int island, int step)
        {
            var mission = OfflineFieldExpeditionRules.Find(island); if (mission == null || step < 0 || step > 1) return;
            if (island == 0 && game.FirstJourneyNeedsExpedition)
            {
                GuideCurrentFirstJourney();
                return;
            }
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
