using Lumen.World;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        private bool ShowCampusResident(string id)
        {
            var resident=CampusResidents.Find(id);if(resident==null)return false;
            Open(resident.Name,"AKADÉMIA / "+resident.Role);FeaturePanel="NPC";
            BuildNpcDialogueHeader(id,resident.Name,resident.Role);
            CompactLabel(body,resident.Welcome,21,Ink);
            if(id=="npc-nela")
            {
                CompactLabel(body,"Peti majú vlastné nálady a pokojové činnosti. Pohraj sa s nimi, skús pohladenie alebo ich nechaj chvíľu čakať. Keď sa vzdiališ, bezpečne sa vrátia za tebou.",18,Muted);
                CompactButton(body,"Stráviť čas so spoločníkom",ShowPetCare,Lime);
                CompactButton(body,"Zbierka, zostava a výbava",ShowPets,Lavender);
                CompactLabel(body,"Za tieto pokojné chvíle sa neudeľujú mince ani XP. Postup a výbavu získate spoločným učením.",16,Muted);
            }
            else if(id=="npc-klara")
            {
                CompactLabel(body,"Vyber si konkrétne učivo svojho ročníka. Vysvetlenie, vzorový príklad a tematický test patria k sebe. Po chybe si prečítaj postup a ďalší príklad vyrieš samostatne.",18,Muted);
                CompactButton(body,"Vybrať učebnicu a test",ShowStudy,Lime);
                CompactButton(body,"Vyzvať Kláru · offline súboj",()=>ShowOfflineTrainer("klara"),Lavender);
                CompactButton(body,"Ako čítať slovnú úlohu",()=>ShowGuideBranch("npc-tobi","reading"),Lavender);
                CompactButton(body,"Ako sa učiť z chýb",()=>ShowGuideBranch("npc-tobi","mistakes"),Cream);
            }
            else
            {
                CompactLabel(body,"Každá výprava má tri jasné kroky: porozumieť lekcii, vyriešiť skúšku a prevziať zaslúženú odmenu. Portály prepájajú akadémiu s ostrovmi výprav; návrat nájdeš aj na druhej strane.",18,Muted);
                CompactButton(body,"Denník a výpravy",ShowExpeditions,Lime);
                CompactButton(body,"Mapa akadémie",ShowMap,Lavender);
            }
            CompactButton(body,"Späť do sveta",CloseModal,Cream);return true;
        }
    }
}
