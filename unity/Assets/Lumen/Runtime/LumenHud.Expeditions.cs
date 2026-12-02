using Lumen.Core;
using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        private int expeditionSelection;

        public void ShowExpeditions()
        {
            if(!game.Save.HasCreatedProfile){ShowProfile(true);return;}
            Open("Výpravy","PORTÁLY / MATEMATICKÉ OSTROVY");FeaturePanel="EXPEDITIONS";
            int active=game.ActiveExpeditionIndex;
            expeditionSelection=Mathf.Clamp(expeditionSelection,0,game.Expeditions.Count-1);
            Label(body,"Tri ostrovy, tri objavy. Denník si pamätá pokrok pre každý ročník.",23,Muted);
            CompactButton(body,"Terénne výpravy",ShowFieldExpeditionPicker,Lavender,18);
            var regions=Row(body,64);
            foreach(var destination in game.Expeditions)
            {
                int index=destination.Index;
                bool selected=index==expeditionSelection;
                string[] shortNames={"I · Zlomky","II · Geometria","III · Rovnice"};
                ButtonNode(regions,shortNames[index],()=>{expeditionSelection=index;ShowExpeditions();},selected?Selected:Lavender,Ink,23);
            }
            var chosen=game.Expeditions[expeditionSelection];
            var journal=game.Save.Purchases;
            int grade=game.Profile.Grade, island=chosen.Index;
            bool visited=ExpeditionFieldGuide.Visited(journal,grade,island);
            bool book=ExpeditionFieldGuide.OpenedTextbook(journal,grade,island);
            bool passed=ExpeditionFieldGuide.PassedTest(game.Profile,island);
            bool claimed=ExpeditionFieldGuide.Claimed(journal,grade,island);
            var dossier=Card(body,Cream);
            Label(dossier,chosen.Name,30,Ink);
            Label(dossier,chosen.Description,23,Muted);
            Label(dossier,grade+". ROČNÍK · "+(claimed?"VÝPRAVA SPLNENÁ":ExpeditionFieldGuide.Steps(game.Profile,journal,island)+" / 3 OBJAVY"),20,Brass);
            ProgressBar(dossier,ExpeditionFieldGuide.Steps(game.Profile,journal,island)/3f,Brass);
            Label(dossier,(visited?"Splnené · ":"1 · ")+"Navštív ostrov cez portál",23,visited?Brass:Ink);
            Label(dossier,(book?"Splnené · ":"2 · ")+"Po návšteve otvor tematickú učebnicu",23,book?Brass:Ink);
            Label(dossier,(passed?"Splnené · ":"3 · ")+"Zvládni celý test aspoň na 70 %",23,passed?Brass:Ink);
            Label(dossier,claimed?"Odmena je uložená v tvojom profile.":"Za prvé splnenie: 100 mincí · 35 XP · 15 XP spoločníka",21,Muted);
            if(ExpeditionFieldGuide.CanClaim(game.Profile,journal,island))
                ButtonNode(dossier,"Vyzdvihnúť odmenu",()=>game.ClaimExpeditionReward(island),Lime);
            else if(!claimed)
                ButtonNode(dossier,!visited?"Naviesť k portálu  →":!book?"Naviesť k učebnici  →":"Naviesť k testu  →",()=>GuideExpeditionObjective(island,visited,book),Lavender,Ink,24);
            var actions=Row(body,72);
            ButtonNode(actions,active==chosen.Index?"Pokračovať v oblasti  →":"Vstúpiť: "+chosen.Name+"  →",()=>{if(game.ActiveExpeditionIndex==chosen.Index)CloseModal();else game.StartExpedition(chosen.Index);},Lime);
            if(active>=0)ButtonNode(actions,"Návrat do akadémie",game.ReturnFromExpedition,Lavender);
            else ButtonNode(actions,"Späť do akadémie",CloseModal,Lavender);
            Label(body,"Učivo sa riadi tvojím ročníkom. Výsledky testov a získané odmeny zostávajú uložené aj po návrate.",22,Muted);
        }

        private void GuideExpeditionObjective(int island,bool visited,bool book)
        {
            string id=(!visited?"expedition-portal-":!book?"expedition-lesson-":"expedition-test-")+island;
            foreach(var station in game.World.Stations)
            {
                if(!station||station.Id!=id)continue;
                mapDestination=AcademyNavigation.ClampToFloor(station.transform.position);
                mapDestinationName=station.Prompt;
                CloseModal();RefreshNavigation();
                game.Notify("Cieľ označený. Sleduj smerovku; M otvorí mapu trasy.");return;
            }
        }
    }
}
