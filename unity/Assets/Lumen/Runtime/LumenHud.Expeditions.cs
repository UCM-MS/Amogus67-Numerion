using Lumen.Core;
using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        private int expeditionSelection;
        private static readonly string[] ExpeditionTabs = { "Zlomky", "Geometria", "Rovnice" };

        private void ShowCurrentExpedition()
        {
            if (game.ActiveExpeditionIndex >= 0) expeditionSelection = game.ActiveExpeditionIndex;
            ShowExpeditions();
        }

        public void ShowExpeditions()
        {
            if(!game.Save.HasCreatedProfile){ShowProfile(true);return;}
            Open("Výpravy", ""); FeaturePanel = "EXPEDITIONS";
            int active=game.ActiveExpeditionIndex;
            expeditionSelection=Mathf.Clamp(expeditionSelection,0,game.Expeditions.Count-1);
            var regions = CSSRow(body, MinimumTargetSize);
            regions.GetComponent<LumenAdaptiveRow>().MinimumHorizontalWidth = 320;
            foreach(var destination in game.Expeditions)
            {
                int index=destination.Index;
                bool selected=index==expeditionSelection;
                var tab = CompactButton(regions, ExpeditionTabs[index], () => { expeditionSelection=index; ShowExpeditions(); }, selected?Selected:Lavender, 17);
                tab.GetComponent<LumenButtonFocus>()?.MarkActive(selected);
            }
            var chosen=game.Expeditions[expeditionSelection];
            var journal=game.Save.Purchases;
            int grade=game.Profile.Grade, island=chosen.Index;
            bool visited=ExpeditionFieldGuide.Visited(journal,grade,island);
            bool book=ExpeditionFieldGuide.OpenedTextbook(journal,grade,island);
            bool passed=ExpeditionFieldGuide.PassedTest(game.Profile,island);
            bool claimed=ExpeditionFieldGuide.Claimed(journal,grade,island);
            var dossier = CompactCard(body, Mint);
            Rule(dossier, chosen.Accent);
            CompactLabel(dossier, chosen.Name, 25, Ink);
            CompactLabel(dossier, grade + ". ročník · " + (claimed ? "Výprava splnená" : ExpeditionFieldGuide.Steps(game.Profile,journal,island)+"/3 kroky"), 16, Brass);
            string next = !visited ? chosen.Description : !book ? "Otvor učebnicu pri chodníku."
                : !passed ? "Zvládni tematický test aspoň na 70 %." : claimed ? "Na ostrove môžeš pokračovať terénnou výzvou." : "Odmena čaká na vyzdvihnutie.";
            CompactLabel(dossier, next, 17, Muted);
            if (ExpeditionFieldGuide.CanClaim(game.Profile, journal, island))
                CompactButton(dossier, "Vyzdvihnúť odmenu", () => game.ClaimExpeditionReward(island), Lime, 18);
            else if (active != island)
                CompactButton(dossier, "Vstúpiť na ostrov", () => game.StartExpedition(island), Lime, 18);
            else if (!claimed)
                CompactButton(dossier, !book ? "Ukázať cestu k učebnici" : "Ukázať cestu k testu",
                    () => GuideExpeditionObjective(island, true, book), Lime, 18);
            var actions = CSSRow(body, MinimumTargetSize);
            actions.GetComponent<LumenAdaptiveRow>().MinimumHorizontalWidth = 280;
            CompactButton(actions, "Terénne výpravy", ShowFieldExpeditionPicker, Lavender, 17);
            if (active >= 0) CompactButton(actions, "Návrat do akadémie", game.ReturnFromExpedition, Lavender, 17);
            else CompactButton(actions, "Ukázať portál", () => GuideExpeditionObjective(island, false, false), Lavender, 17);
            ApplyViewportLayout(true);
        }

        private void GuideExpeditionObjective(int island,bool visited,bool book)
        {
            string id=(!visited?"expedition-portal-":!book?"expedition-lesson-":"expedition-test-")+island;
            foreach(var station in game.World.Stations)
            {
                if(!station||station.Id!=id)continue;
                mapDestination=AcademyNavigation.ClampToFloor(station.transform.position);
                mapDestinationName=station.Prompt;
                CloseModal(); RefreshNavigation(); return;
            }
        }
    }
}
