using System;
using Lumen.Core;
using UnityEngine.UI;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        internal void ShowFirstJourneyMarketChest()
        {
            if (!game.FirstJourneyNeedsMarketChest || !game.IsAtAcademyShop)
            {
                ShowAcademyShopFromStation();
                return;
            }

            Open("Cvičná truhlica", "OBCHOD AKADÉMIE");
            FeaturePanel = "FIRST-JOURNEY-MARKET";
            SetModalScrollContext("first-journey-market");
            SetArtifactBackButton(ShowAcademyShop);

            var box = CompactCard(body, Cream);
            var illustration = AddArtifactChestIllustration(box, UiViewportSize.y < 480 ? 118 : 156);
            var prompt = CompactLabel(box, "Mira ti pri pulte nechala truhlicu na skúšku. Prevzatie stojí 0 mincí.", 17, Ink);
            var action = CompactButton(box, "Prevziať · 0 mincí", null, Lime);
            var caption = ButtonText(action);
            var sample = new ArtifactItem { Set = Subject.Mathematics, Slot = ArtifactSlot.Charm,
                Rarity = 1, MainStat = ArtifactStat.Insight, MainValue = 2 };
            var result = CompactCard(box, PaperHighlight);
            CompactLabel(result, "Ukážka výbavy · " + ArtifactRules.Name(sample), 20, Ink);
            CompactLabel(result, ArtifactRules.RarityName(sample.Rarity) + " · "
                + ArtifactRules.StatName(sample.MainStat) + " +" + sample.MainValue, 17, Purple);
            CompactLabel(result, "Pri truhliciach na predaj nájdeš pred potvrdením cenu aj šance na jednotlivé rarity.", 16, Muted);
            result.gameObject.SetActive(false);

            bool accepted = false;
            bool opening = false;
            bool revealed = false;
            action.onClick.AddListener(() =>
            {
                if (revealed) { CloseModal(); return; }
                if (opening) { illustration.FinishOpening(); return; }
                if (!game.FirstJourneyNeedsMarketChest || !game.IsAtAcademyShop) { CloseModal(); return; }
                if (!accepted)
                {
                    accepted = true;
                    prompt.text = "Ponuku si prevzal. Teraz môžeš truhlicu otvoriť.";
                    caption.text = "Otvoriť truhlicu";
                    return;
                }

                game.RecordFirstJourneyMarketChestOpened();
                opening = true;
                prompt.text = "Truhlica sa otvára…";
                caption.text = "Preskočiť animáciu";
                game.Audio?.ArtifactOpening();
                illustration.BeginOpening(sample, game.Save.Options?.ReduceMotion == true, () =>
                {
                    revealed = true;
                    prompt.text = "Cvičná truhlica ukazuje, ako rozpoznať raritu a bonus výbavy.";
                    result.gameObject.SetActive(true);
                    caption.text = "Pokračovať vo výprave";
                    game.Audio?.ArtifactRevealed();
                    LayoutRebuilder.MarkLayoutForRebuild(body);
                }, () => game.Audio?.ArtifactWheelTick());
            });
        }

        private void ShowArtifactShop()
        {
            var progress = game.Save?.Profile?.Progress;
            var inventory = game.Save?.Artifacts;
            if (progress == null || inventory == null) return;
            bool atMarket = game.IsAtAcademyShop;
            Open("Truhlice prieskumníkov", "OBCHOD AKADÉMIE");
            FeaturePanel = "ARTIFACT-SHOP";
            SetModalScrollContext("market-chests");
            SetArtifactBackButton(ShowAcademyShop);

            var wallet = CompactCard(body, ShopBand);
            CompactLabel(wallet, "Máš " + progress.Coins + " herných mincí", 18, PaperHighlight);
            if (atMarket && game.FirstJourneyNeedsMarketChest)
                CompactButton(body, "Cvičná truhlica · 0 mincí", ShowFirstJourneyMarketChest, Lime);
            int waiting = game.PendingArtifactRewards(out var waitingReward, purchasedOnly: true);
            if (waiting > 0)
                CompactButton(body, "Otvoriť kúpenú truhlicu · " + waiting,
                    () => ShowArtifactChest(waitingReward, ShowArtifactShop, purchasedOnly: true), Lime);

            var listing = CompactCard(body, Cream);
            AddArtifactChestIllustration(listing, UiViewportSize.y < 480 ? 144 : 186);
            CompactLabel(listing, "Truhlica prieskumníka", 25, Ink);
            CompactLabel(listing, "Jeden náhodný artefakt pre tréning spoločníka a 2 jednotky prachu.", 17, Ink);
            CompactLabel(listing, "Bežný " + ArtifactRules.ExplorerChestCommonChance + " % · Vzácny " +
                ArtifactRules.ExplorerChestRareChance + " % · Epický " + ArtifactRules.ExplorerChestEpicChance + " %", 17, Ink);
            CompactLabel(listing, "Legendárne artefakty sa získavajú za úlohy a súboje. Online duely majú vyrovnané štatistiky.",
                16, Muted);

            var status = CompactLabel(listing, "", 17, Ink);
            var actions = CSSRow(listing, MinimumTargetSize);
            var buy = CompactButton(actions, "", null, Lime);
            var caption = ButtonText(buy);
            var cancel = CompactButton(actions, "Zrušiť", null, ShopTabs);
            Guid transaction = Guid.Empty;
            string price = ArtifactRules.ExplorerChestCost + " mincí";

            void RefreshPurchase(ArtifactChestPurchase? error = null)
            {
                bool confirming = transaction != Guid.Empty;
                caption.text = (confirming ? "Potvrdiť nákup · " : "Kúpiť · ") + price;
                cancel.gameObject.SetActive(confirming);
                buy.interactable = atMarket && inventory.Items.Count < ArtifactRules.MaximumItems
                    && progress.Coins >= ArtifactRules.ExplorerChestCost;
                status.text = error switch
                {
                    ArtifactChestPurchase.AlreadyBought => "Tento nákup už je uložený.",
                    ArtifactChestPurchase.InventoryFull => "Najprv uvoľni miesto vo výbave.",
                    ArtifactChestPurchase.InsufficientCoins => "Na nákup potrebuješ " + price + ".",
                    ArtifactChestPurchase.Unavailable => "Nákup je dostupný pri pulte Obchodu akadémie.",
                    _ when confirming => "Po potvrdení sa odpočíta " + price + ". Truhlicu môžeš otvoriť aj neskôr.",
                    _ when !atMarket => "Nakupuje sa pri pulte Obchodu akadémie.",
                    _ when inventory.Items.Count >= ArtifactRules.MaximumItems => "Najprv uvoľni miesto vo výbave.",
                    _ when progress.Coins < ArtifactRules.ExplorerChestCost => "Na nákup potrebuješ " + price + ".",
                    _ => ""
                };
                status.gameObject.SetActive(status.text.Length > 0);
            }

            buy.onClick.AddListener(() =>
            {
                if (!buy.interactable) return;
                if (transaction == Guid.Empty)
                {
                    transaction = Guid.NewGuid();
                    RefreshPurchase();
                    return;
                }
                var result = game.BuyExplorerChest(transaction, out var receipt);
                transaction = Guid.Empty;
                if (result == ArtifactChestPurchase.Success && game.PendingArtifactReward(receipt, out var reward))
                {
                    buy.interactable = false;
                    ShowArtifactChest(reward, ShowArtifactShop, purchasedOnly: true);
                }
                else RefreshPurchase(result);
            });
            cancel.onClick.AddListener(() => { transaction = Guid.Empty; RefreshPurchase(); });
            if (!atMarket && !game.WildWorldActive)
                CompactButton(body, "Obchod na mape", ShowAcademyShopOnMap, ShopTabs);
            CompactButton(body, "Moja výbava", ShowArtifacts, ShopTabs);
            RefreshPurchase();
        }
    }
}
