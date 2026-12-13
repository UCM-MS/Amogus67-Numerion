using Lumen.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        private void AddArtifactChestEntry()
        {
            int pending = game.PendingArtifactRewards(out _);
            var card = CompactCard(body, Cream);
            var row = CSSRow(card);
            row.GetComponent<LumenAdaptiveRow>().MinimumHorizontalWidth = 520;
            AddArtifactChestIllustration(row, 112);
            var column = TextColumn(row);
            CompactLabel(column, pending > 0 ? "Truhlice na otvorenie" : "Truhlica vedomostí", 24, Ink);
            CompactLabel(column, pending > 0 ? "Odmeny na otvorenie: " + pending
                : "Otvor odmenu po prvom správnom vyriešení novej úlohy z matematiky.", 17, Muted);
            if (pending > 0) CompactButton(column, "Pozrieť truhlicu", ShowArtifactChest, Lime);
        }

        private void ShowArtifactRules()
        {
            Open("Pravidlá artefaktov", "DIELŇA ARTEFAKTOV");
            FeaturePanel = "ARTIFACT-DETAIL";
            SetModalScrollContext("artifact-rules");
            SetArtifactBackButton();
            var inventory = game.Save.Artifacts;
            var rewards = CompactCard(body, Cream);
            CompactLabel(rewards, "Ako získaš truhlicu", 22, Ink);
            CompactLabel(rewards, "Prvé správne riešenie matematickej úlohy prinesie artefakt a 2 jednotky prachu. Odmeny z online kôl majú vlastné pravidlá.", 18, Muted);
            CompactLabel(rewards, "Epický alebo lepší za najviac " + (12 - inventory.PityEpic)
                + " odmien. Legendárny za najviac " + (40 - inventory.PityLegendary) + " odmien.", 18, Ink);
            var gear = CompactCard(body, Cream);
            CompactLabel(gear, "Výbava pre spoločníka", 22, Ink);
            CompactLabel(gear, "Spoločník má štyri pozície. Dva kusy zo setu pridajú 5 HP. Štyri kusy pridajú ešte 2 k útoku.", 18, Muted);
            CompactLabel(gear, "Vitalita a ochrana zvyšujú HP. Každé štyri body sily alebo poznania pridajú 1 k útoku. Limit je +20 HP a +3 k útoku v tréningu. Online súboje používajú vyrovnané štatistiky.", 18, Muted);
        }

        private void ShowArtifactChest()
        {
            if (game.PendingArtifactRewards(out var reward) == 0) { ShowArtifacts(); return; }
            ShowArtifactChest(reward, ShowArtifacts);
        }

        private void ShowArtifactChest(ArtifactReveal reward, System.Action back, bool purchasedOnly = false)
        {
            Open(reward.Purchased ? "Truhlica prieskumníka" : "Truhlica vedomostí",
                reward.Purchased ? "OBCHOD AKADÉMIE" : "ODMENA ZA RIEŠENIE");
            FeaturePanel = "ARTIFACT-DETAIL";
            SetModalScrollContext(reward.Purchased ? "explorer-chest" : "artifact-chest");
            SetArtifactBackButton(back);
            var illustration = AddArtifactChestIllustration(body, UiViewportSize.y < 480 ? 174 : 232);
            string readyText = reward.Purchased ? "Truhlica je zaplatená. Otvor ju, keď budeš chcieť."
                : "Odmenu si už získal. Otvor truhlicu a prezri si ju.";
            var status = CompactLabel(body, readyText, 17, Ink);
            var controls = CSSRow(body, MinimumTargetSize, true);
            bool opening = false;
            bool revealed = false;
            var action = CompactButton(controls, "Otvoriť truhlicu", null, Lime);
            var actionLabel = ButtonText(action);
            var result = CompactCard(body, Cream);
            if (reward.Item is ArtifactItem item)
            {
                CompactLabel(result, ArtifactRules.RarityName(item.Rarity) + " · " + ArtifactRules.SlotName(item.Slot), 17, Ink);
                CompactLabel(result, ArtifactRules.SetName(item.Set), 24, Ink);
                CompactLabel(result, ArtifactRules.StatName(item.MainStat) + " +" + item.MainValue
                    + " · +" + reward.Dust + " prachu", 19, Purple);
            }
            else
            {
                CompactLabel(result, "+" + reward.Dust + " prachu", 24, Ink);
                CompactLabel(result, "Výbava bola plná a odmena sa uložila ako prach na vylepšenia.", 18, Muted);
            }
            result.gameObject.SetActive(false);
            action.onClick.AddListener(() =>
            {
                if (revealed)
                {
                    if (game.PendingArtifactRewards(out var next, purchasedOnly) > 0) ShowArtifactChest(next, back, purchasedOnly);
                    else ShowArtifacts();
                    return;
                }
                if (opening) { illustration.FinishOpening(); return; }
                if (!game.OpenArtifactReward(reward.Receipt)) { back(); return; }
                opening = true;
                status.text = "Truhlica sa otvára…";
                actionLabel.text = "Preskočiť animáciu";
                game.Audio?.ArtifactOpening();
                illustration.BeginOpening(reward.Item, game.Save.Options?.ReduceMotion == true, () =>
                {
                    revealed = true;
                    status.text = reward.Item != null ? "Odmena je uložená vo výbave." : "Prach sa pripočítal k zásobám.";
                    result.gameObject.SetActive(true);
                    actionLabel.text = game.PendingArtifactRewards(out _, purchasedOnly) > 0 ? "Ďalšia truhlica" : "Otvoriť výbavu";
                    game.Audio?.ArtifactRevealed();
                    LayoutRebuilder.MarkLayoutForRebuild(body);
                }, () => game.Audio?.ArtifactWheelTick());
            });
        }

        private void SetArtifactBackButton(System.Action back = null)
        {
            modalClose.onClick.RemoveAllListeners();
            modalClose.onClick.AddListener(() => (back ?? ShowArtifacts)());
        }

        private ArtifactChestIllustration AddArtifactChestIllustration(Transform parent, float height)
        {
            var node = new GameObject("Truhlica vedomostí", typeof(RectTransform), typeof(LayoutElement), typeof(ArtifactChestIllustration));
            node.transform.SetParent(parent, false);
            var art = node.GetComponent<ArtifactChestIllustration>();
            art.raycastTarget = false;
            var sizing = node.GetComponent<LayoutElement>();
            sizing.preferredWidth = height * 1.8f;
            sizing.flexibleWidth = 1;
            SetHeight(art.rectTransform, height);
            return art;
        }
    }
}
