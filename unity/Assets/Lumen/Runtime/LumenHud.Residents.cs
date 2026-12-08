using Lumen.Core;
using Lumen.World;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        private bool ShowCampusResident(string id)
        {
            var resident = CampusResidents.Find(id);
            if (resident == null) return false;
            if (resident.FieldMission >= 0)
            {
                ShowResidentFieldQuest(resident);
                return true;
            }

            Open(resident.Name, ""); FeaturePanel = "NPC";
            BuildNpcDialogueHeader(id, resident.Role, resident.Welcome);
            if (id == "npc-nela")
                CompactButton(body, "Spoločný čas s petom", ShowPetCare, Lime);
            else if (id == "npc-klara")
                CompactButton(body, "Otvoriť učebnice", ShowStudy, Lime);
            else
                CompactButton(body, "Vybrať výpravu", ShowExpeditions, Lime);
            CompactButton(body, "Ďalšie možnosti", () => ShowResidentOptions(resident), Lavender);
            ApplyViewportLayout(true);
            return true;
        }

        private void ShowResidentFieldQuest(CampusResidents.Resident resident)
        {
            var mission = OfflineFieldExpeditionRules.Find(resident.FieldMission);
            int island = mission.Island, grade = game.Profile.Grade;
            var journal = game.Save.Purchases;
            int steps = OfflineFieldExpeditionRules.Steps(journal, grade, island);
            bool claimed = OfflineFieldExpeditionRules.Claimed(journal, grade, island);
            string line = claimed ? "Výborne, výsledok už mám. Ďakujem za pomoc!"
                : steps == 3 ? "Vyriešené! Odovzdaj mi výsledok a odmena je tvoja."
                : steps == 2 ? "Máš obe pozorovania. Pri bode B už môžeš vyriešiť otázku."
                : steps == 1 ? OfflineFieldExpeditionRules.RouteClue(island, 1)
                : resident.Welcome;

            Open(resident.Name, ""); FeaturePanel = "NPC";
            BuildNpcDialogueHeader(resident.Id, resident.Role, line);
            var quest = CompactCard(body, Cream);
            CompactLabel(quest, mission.Title, 20, Ink);
            CompactLabel(quest, claimed ? "Splnené" : steps + " / 3 krokov", 15, Muted);
            if (claimed)
                CompactButton(body, "Pokračovať vo svete", CloseModal, Lime);
            else if (steps == 3)
                CompactButton(body, "Odovzdať úlohu", () => game.TurnInResidentFieldQuest(resident.Id), Lime);
            else
            {
                int next = steps == 0 ? 0 : 1;
                string label = steps == 0 ? "Prijať a nájsť bod A" : "Naviesť k bodu B";
                CompactButton(body, label, () => GuideFieldObjective(island, next), Lime);
            }
            ApplyViewportLayout(true);
        }

        private void ShowResidentOptions(CampusResidents.Resident resident)
        {
            Open(resident.Name + " · možnosti", ""); FeaturePanel = "NPC";
            if (resident.Id == "npc-nela")
                CompactButton(body, "Zbierka, zostava a výbava", ShowPets, Lime);
            else if (resident.Id == "npc-klara")
            {
                CompactButton(body, "Vyzvať Kláru na súboj", () => ShowOfflineTrainer("klara"), Lime);
                CompactButton(body, "Ako čítať slovnú úlohu", () => ShowGuideBranch("npc-tobi", "reading"), Lavender);
                CompactButton(body, "Ako sa učiť z chýb", () => ShowGuideBranch("npc-tobi", "mistakes"), Lavender);
            }
            else
                CompactButton(body, "Mapa akadémie", ShowMap, Lime);
            CompactButton(body, "Späť k rozhovoru", () => ShowNpc(resident.Id), Cream);
            ApplyViewportLayout(true);
        }

        private void GuideBackToResident(CampusResidents.Resident resident)
        {
            foreach (var station in game.World.Stations)
            {
                if (!station || station.Id != resident.Id) continue;
                mapDestination = AcademyNavigation.ClampToFloor(station.transform.position);
                mapDestinationName = resident.Name;
                CloseModal();
                RefreshNavigation();
                game.Notify("Sleduj šípku k sprievodcovi.");
                return;
            }
        }
    }
}
