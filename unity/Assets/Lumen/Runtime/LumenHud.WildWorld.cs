using Lumen.Core;
using Lumen.World;
using UnityEngine;
using UnityEngine.UI;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        private Text wildSurveySummary;

        public void ShowWildWorld()
        {
            Open("Denník Divočiny", "");
            FeaturePanel = "WILD-WORLD";
            wildSurveySummary = null;
            AddWildExpeditionJournal();
            if (game.SharedWildWorldActive)
            {
                var card = CompactCard(body, Mint);
                wildSurveySummary = CompactLabel(card, WildSurveySummary(), 18, Ink);
                CompactLabel(card, "Nalaďte tri signály. Aspoň jeden musí vyriešiť druhý člen tímu. Ich polohu uvidíš na mape.", 16, Muted);
            }
            CompactButton(body, "Stopy severnej žiary", ShowOriginalWildTrail, Lavender, 17);
            CompactButton(body, "Atlas spoločníkov", ShowWildAtlasFromJournal, Lavender, 17);
            CompactButton(body, $"Terénne zápisky · {game.WildFieldNotesCollected}/{AcademyWorld.WildFieldSites.Count}", ShowWildFieldJournal, Lavender, 17);
            if (game.WildWorldActive) CompactButton(body, "Návrat do akadémie", game.ReturnFromWildWorld, Lavender);
            ApplyViewportLayout(true);
        }

        private string WildTrailObjective() => game.CurrentWildExpedition is WildExpeditionStage expedition
            ? expedition.Objective
            : game.CurrentWildTrailStage is WildTrailStage stage
            ? "Divočina · " + stage.Encounter.Habitat
            : game.WildFieldNotesCollected < AcademyWorld.WildFieldSites.Count
                ? $"Terénne zápisky · {game.WildFieldNotesCollected}/{AcademyWorld.WildFieldSites.Count}"
                : "Divočina · výprava dokončená";

        private void ShowWildFieldJournal()
        {
            Open("Terénne zápisky", "DIVOČINA");
            FeaturePanel = "WILD-FIELD";
            WildAtlasBack(ShowWildWorld);
            foreach (var note in AcademyWorld.WildFieldSites)
            {
                bool discovered = game.HasWildFieldNote(note);
                bool tracked = WildFieldPin == note;
                var card = CompactCard(body, tracked ? Lime : Mint);
                CompactLabel(card, note.Title, 19, Ink);
                CompactLabel(card, note.Region, 15, Muted);
                if (discovered)
                    CompactButton(card, "Prečítať zápis", () => ShowWildFieldNote(note, false), Lavender, 17);
                else
                {
                    CompactLabel(card, note.RouteHint, 16, Ink);
                    CompactButton(card, tracked ? "Zrušiť značku" : "Sledovať zápis", () =>
                    {
                        ClearWildWaypoint();
                        if (!tracked)
                        {
                            wildFieldPin = note;
                            wildWaypointProfile = game.Save;
                        }
                        if (!tracked && game.WildWorldActive) ShowWildWorldMap();
                        else ShowWildFieldJournal();
                    }, Lavender, 17);
                }
            }
            if (game.WildWorldActive) CompactButton(body, "Mapa Divočiny", ShowWildWorldMap, Lavender, 17);
            CompactButton(body, "Denník Divočiny", ShowWildWorld, Lavender, 16);
            ApplyViewportLayout(true);
        }

        internal void ShowWildFieldNote(WildFieldSite note, bool first)
        {
            if (WildFieldPin == note) ClearWildWaypoint();
            Open(note.Title, note.Region.ToUpperInvariant());
            FeaturePanel = "WILD-FIELD";
            var card = CompactCard(body, Mint);
            CompactLabel(card, note.Observation, 20, Ink);
            if (first)
                CompactLabel(body, $"Zápis pridaný · +{WildFieldSite.XP} XP · +{WildFieldSite.Coins} mincí", 16, Brass);
            CompactButton(body, "Overiť pozorovanie", () => ShowWildFieldCheck(note), Lime, 18);
            CompactButton(body, "Terénne zápisky", ShowWildFieldJournal, Lavender, 17);
            if (game.WildWorldActive) CompactButton(body, "Pokračovať v prieskume", CloseModal, Lavender, 17);
            ApplyViewportLayout(true);
        }

        private void ShowWildFieldCheck(WildFieldSite note, bool? correct = null)
        {
            Question question = note.ObservationCheck;
            Open("Overenie pozorovania", note.Title);
            FeaturePanel = "WILD-FIELD-CHECK";
            WildAtlasBack(() => ShowWildFieldNote(note, false));
            if (correct is bool success)
            {
                var result = CompactCard(body, success ? Mint : Cream);
                CompactLabel(result, success ? "Správne pozorovanie" : "Vysvetlenie", 20, Ink);
                CompactLabel(result, question.Explanation, 18, Ink);
                if (!success) CompactButton(body, "Skúsiť znova", () => ShowWildFieldCheck(note), Lime, 18);
            }
            else BuildQuestionBlock(body, question, option =>
            {
                bool success = option == question.CorrectOption;
                game.Audio?.Answer(success);
                ShowWildFieldCheck(note, success);
            });
            CompactButton(body, "Späť k zápisu", () => ShowWildFieldNote(note, false), Lavender, 17);
            ApplyViewportLayout(true);
        }

        private string WildSurveySummary() => game.WildSurveyTuned == 3
            ? "Tri signály · výprava splnená"
            : $"Tri signály · {game.WildSurveyTuned}/3 naladené";

        internal void RefreshWildSurveySummary()
        {
            if (FeaturePanel == "WILD-WORLD" && wildSurveySummary) Put(wildSurveySummary, WildSurveySummary());
        }

        internal void ShowWildSurveyStation(int station, string status, OnlineQuestion question = null,
            string explanation = null, bool retry = false)
        {
            Open(AcademyWorld.WildSurveyName(station), "");
            FeaturePanel = "WILD-SURVEY";
            CompactLabel(body, WildSurveySummary(), 17, Brass);
            if (!string.IsNullOrEmpty(status)) CompactLabel(body, status, 19, Ink);
            if (!string.IsNullOrEmpty(explanation)) CompactLabel(body, explanation, 17, Ink);
            if (question != null)
            {
                var card = new Question { Id = question.id, Prompt = question.prompt, Options = question.options };
                BuildQuestionBlock(body, card, option => game.SubmitWildSurvey(station, question, option));
            }
            if (retry) CompactButton(body, "Skúsiť znova", () => game.BeginWildSurvey(station), Lime, 18);
            CompactButton(body, "Pokračovať v prieskume", CloseModal, Lavender, 16);
            ApplyViewportLayout(true);
        }

        internal void ShowWildEncounter(WildEncounter encounter, Question question, bool showQuestion = false)
        {
            bool locked = WildWorldRules.IsTrailEncounterLocked(game.Save.Purchases, encounter);
            bool hiddenClue = locked && !game.WildCaptureTargetVisible(encounter);
            Open(hiddenClue ? encounter.Habitat : encounter.Species.Name, "");
            FeaturePanel = "WILD-ENCOUNTER";
            var activeStage = game.CurrentWildTrailStage;
            if (hiddenClue)
            {
                CompactLabel(body, "Túto stopu odomkneš počas výpravy.", 18, Brass);
                if (activeStage != null) CompactLabel(body, "Najprv navštív miesto „" + activeStage.Encounter.Habitat + "“.", 17, Ink);
            }
            else
            {
                var identity = CSSRow(body, 0, true);
                SetWidth(PetPortrait(identity, encounter.SpeciesId, false, 70f), 70f);
                var habitat = TextColumn(identity);
                CompactLabel(habitat, encounter.Habitat, 18, Chalk);
                CompactLabel(habitat, WildCompanionHabitat.ObservationFor(encounter.SpeciesId), 16, Muted);
                if (showQuestion && question != null)
                {
                    if (activeStage?.Encounter == encounter) CompactLabel(body, activeStage.Observation, 17, Brass);
                    BuildQuestionBlock(body, question, option => game.SubmitWildEncounter(encounter, question, option));
                }
                else
                {
                    bool canCatch = game.CanFieldCatch(encounter.SpeciesId);
                    if (canCatch)
                    {
                        CompactButton(body, "Chytiť spoločníka", () => game.BeginOrdinaryWildCatch(encounter), Lime, 18);
                        AddWildBattleEntry(body, () => game.BeginOrdinaryWildBattle(encounter));
                    }
                    else CompactLabel(body, "Odchyt máš zapísaný v denníku.", 16, Brass);
                    if (question != null)
                        CompactButton(body, activeStage?.Encounter == encounter ? "Úloha výpravy" : "Vyriešiť úlohu",
                            () => game.BeginWildEncounter(encounter, showQuestion: true), Lavender, 17);
                    else if (locked && activeStage != null)
                        CompactLabel(body, "Úloha výpravy sa odomkne po návšteve miesta „" + activeStage.Encounter.Habitat + "“.", 16, Muted);
                    else if (activeStage?.Encounter == encounter && !WildWorldRules.CanRecruit(game.Save.Companions))
                        CompactLabel(body, "Chyť prvého spoločníka. Potom sa odomkne úloha výpravy.", 16, Muted);
                }
            }
            CompactButton(body, "Denník Divočiny", ShowWildWorld, Lavender, 16);
            ApplyViewportLayout(true);
        }

        internal void ShowWildResult(WildEncounter encounter, Question question, bool correct, bool recruited, WildTrailStage cleared)
        {
            Open(recruited ? encounter.Species.Name + " sa k tebe pridáva" : correct ? "Správna odpoveď" : "Skús ďalšiu úlohu", "");
            FeaturePanel = "WILD-RESULT";
            var feedback = CompactCard(body, Mint);
            CompactLabel(feedback, "Riešenie · " + question.Options[question.CorrectOption], 20, Brass);
            CompactLabel(feedback, question.Explanation, 18, Ink);
            if (cleared != null)
            {
                CompactLabel(body, $"+{cleared.XP} XP · +{cleared.Coins} mincí · +{cleared.PetXP} XP spoločníka", 17, Brass);
                if (game.CurrentWildTrailStage != null)
                    CompactButton(body, "Ukázať ďalší cieľ", ShowWildWorldMap, Lime, 18);
                else CompactLabel(body, "Odomknuté gesto · Svetlo hviezd", 20, Brass);
            }
            if (recruited) CompactLabel(body, "Nového spoločníka nájdeš v zbierke.", 16, Muted);
            if (correct) CompactButton(body, "Pokračovať v prieskume", CloseModal, cleared != null && game.CurrentWildTrailStage != null ? Lavender : Lime, 18);
            else CompactButton(body, "Skúsiť ďalšiu úlohu", () => game.BeginWildEncounter(encounter, showQuestion: true), Lime, 18);
            CompactButton(body, "Denník Divočiny", ShowWildWorld, Lavender, 16);
            ApplyViewportLayout(true);
        }
    }
}
