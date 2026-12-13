using System.Linq;
using Lumen.Core;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        private string artifactPet = "";
        private int artifactPage;
        public void ShowArtifacts()
        {
            var inventory = game.Save.Artifacts; ArtifactRules.Normalize(inventory);
            Open("Artefakty vedomostí", "VÝBAVA / ODMENY ZA RIEŠENIA"); FeaturePanel = "ARTIFACTS";
            SetModalScrollContext("artifact-inventory");
            AddArtifactChestEntry();
            CompactLabel(body, inventory.Items.Count + "/" + ArtifactRules.MaximumItems + " artefaktov · " + inventory.Dust + " prachu", 19, Ink);
            var owned = game.Save.Companions.Owned;
            if (!owned.Any(p => p.SpeciesId == artifactPet)) artifactPet = owned.FirstOrDefault()?.SpeciesId ?? "";
            foreach (var pet in owned)
            {
                string id = pet.SpeciesId;
                ButtonNode(body, (artifactPet == id ? "✓  " : "") + pet.Nickname + " · " + ArtifactRules.Bonus(inventory, id).Description, () => { artifactPet = id; ShowArtifacts(); }, artifactPet == id ? Mint : Cream, Ink, 24);
            }
            CompactButton(body, "Pravidlá artefaktov", ShowArtifactRules, Lavender);
            if (inventory.Items.Count == 0) ButtonNode(body, "Získať prvý artefakt · otvoriť učebnice", ShowStudy, Lime);
            var unopened = game.PendingExplorerChestItems();
            var sorted = inventory.Items.Where(i => !unopened.Contains(i.Id))
                .OrderByDescending(i => i.EquippedTo == artifactPet && !string.IsNullOrEmpty(artifactPet))
                .ThenByDescending(i => i.Rarity).ThenByDescending(i => i.Level).ToArray();
            const int perPage = 12; int pages = System.Math.Max(1, (sorted.Length + perPage - 1) / perPage); artifactPage = Mathf.Clamp(artifactPage, 0, pages - 1);
            if (pages > 1) { var row = Row(body, 70); ButtonNode(row, "←", () => { artifactPage--; ShowArtifacts(); }, Lavender); Label(row, (artifactPage + 1) + "/" + pages, 24, Ink); ButtonNode(row, "→", () => { artifactPage++; ShowArtifacts(); }, Lavender); }
            RectTransform artifactRow=null;int artifactIndex=0;
            foreach (var item in sorted.Skip(artifactPage * perPage).Take(perPage))
            {
                if(artifactIndex++%2==0)artifactRow=CardRow(body);
                string id = item.Id; var card = Card(artifactRow, Cream);
                Label(card, ArtifactRules.RarityName(item.Rarity) + " · " + ArtifactRules.Name(item) + "  +" + item.Level, 27, Ink);
                Label(card, ArtifactRules.StatName(item.MainStat) + " +" + item.MainValue + "\n" + string.Join(" · ", item.Substats.Select(s => ArtifactRules.StatName(s.Stat) + " +" + s.Value)), 24, Purple);
                Label(card, string.IsNullOrEmpty(item.EquippedTo) ? "Voľný artefakt" : "Nosí: " + (owned.FirstOrDefault(p => p.SpeciesId == item.EquippedTo)?.Nickname ?? item.EquippedTo), 22, Muted);
                if (!string.IsNullOrEmpty(artifactPet)) ButtonNode(card, item.EquippedTo == artifactPet ? "Odložiť artefakt" : "Nasadiť vybranému spoločníkovi", () => { if (item.EquippedTo == artifactPet) item.EquippedTo = null; else ArtifactRules.Equip(inventory, id, artifactPet, game.Save.Companions); ProfileStore.Save(game.Save); ShowArtifacts(); }, Mint, Ink, 23);
                if (item.Level < item.Rarity * 3) { int cost = (item.Level + 1) * 3; var b = ButtonNode(card, "Vylepšiť · " + cost + " prachu", () => { ArtifactRules.Upgrade(inventory, id); ProfileStore.Save(game.Save); ShowArtifacts(); }, Lavender, Ink, 23); b.interactable = inventory.Dust >= cost; }
                if (string.IsNullOrEmpty(item.EquippedTo)) ButtonNode(card, "Rozobrať na " + (item.Rarity * 4 + item.Level) + " prachu", () => { ArtifactRules.Salvage(inventory, id); ProfileStore.Save(game.Save); ShowArtifacts(); }, Color.white, Muted, 22);
            }
            ButtonNode(body, "Aréna spoločníkov", ShowArena, Lime);
        }
    }
}
