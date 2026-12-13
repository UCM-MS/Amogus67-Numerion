using System;
using System.Linq;
using Lumen.Core;
using Lumen.World;
using UnityEngine;
using UnityEngine.UI;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        private const int ShopPageSize = 6;
        private const int ChronicleShop = 3;
        private readonly int[] shopSelection = new int[4];
        private int shopCategory;
        private int shopWardrobeFilter;
        private int shopChronicleFilter;
        private bool shopFitCollection;

        private static readonly Color ShopStage = new Color32(23, 39, 46, 255);
        private static readonly Color ShopListing = new Color32(236, 233, 215, 255);
        private static readonly Color ShopTabs = new Color32(227, 233, 219, 255);
        private static readonly Color ShopBand = new Color32(52, 79, 76, 255);

        public void ShowAcademyShop() => ShowAcademyShopPage(shopCategory);
        public void ShowAcademyShopFromStation() => ShowGestureOffer(AcademyUnlocks.GalleryExclusiveEmote);

        public void ShowAcademyShopOnMap()
        {
            mapDestination = AcademyWorld.EmoteShopEntrance;
            mapDestinationName = AcademyWorld.EmoteShopName;
            ShowMap();
        }

        private void ShowGestureOffer(string id)
        {
            for (int i = 0; i < AcademyUnlocks.Emotes.Count; i++)
            {
                if (AcademyUnlocks.Emotes[i].Id != id) continue;
                shopSelection[0] = i;
                break;
            }
            ShowAcademyShopPage(0);
        }

        private static WardrobeItem[] ShopWardrobe(int filter) => WardrobeCatalog.Items
            .Where(item => item.ChapterId == null && (int)item.Slot / 2 == filter)
            .OrderByDescending(item => item.Accessory >= 16)
            .ThenBy(item => item.Cost == 0)
            .ThenBy(item => item.Cost)
            .ToArray();

        private void ShowAcademyShopPage(int category)
        {
            if (game.Save?.Profile?.Progress == null) return;
            shopCategory = category;
            bool chronicle = category == ChronicleShop;
            bool atGallery = game.IsAtAcademyShop;
            Open(AcademyWorld.EmoteShopName, "");
            FeaturePanel = "ACADEMY-SHOP";
            SetModalScrollContext("academy-shop/" + category);
            modal.AddComponent<AcademyShopLifetime>().Game = game;

            WardrobeItem[] wardrobe = category == 1 ? ShopWardrobe(shopWardrobeFilter)
                : chronicle ? ChronicleWardrobe(shopChronicleFilter)
                : AcademyUnlocks.MilestoneAccessories.Select(WardrobeCatalog.Find).ToArray();
            int Count() => category == 0 ? AcademyUnlocks.Emotes.Count : wardrobe.Length;
            int selected = Mathf.Clamp(shopSelection[category], 0, Count() - 1);
            int page = selected / ShopPageSize;
            bool confirming = false;

            var tabs = new GameObject("Shop categories", typeof(RectTransform), typeof(GridLayoutGroup),
                typeof(LayoutElement), typeof(LumenMenuTabLayout)).GetComponent<RectTransform>();
            tabs.SetParent(body, false);
            var tabGrid = tabs.GetComponent<GridLayoutGroup>();
            tabGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            tabGrid.constraintCount = 4;
            tabGrid.spacing = new Vector2(6, 6);
            var tabLayout = tabs.GetComponent<LumenMenuTabLayout>();
            tabLayout.MinimumWidthForFourColumns = 272;
            tabLayout.MinimumCellWidth = 44;
            SetHeight(tabs, MinimumTargetSize);
            ShopTab(0, "Gestá");
            ShopTab(1, "Šatník");
            ShopTab(2, "Odmeny");
            ShopTab(ChronicleShop, "Kronika");

            var wallet = CSSRow(body, MinimumTargetSize);
            var walletLayout = wallet.GetComponent<LumenAdaptiveRow>();
            walletLayout.MinimumHorizontalWidth = 252;
            walletLayout.StackMixedContent = true;
            var walletPlate = CompactCard(wallet, ShopBand);
            var balance = CompactLabel(walletPlate, "", 17, PaperHighlight);
            balance.alignment = TextAnchor.MiddleCenter;
            if (!atGallery && !game.WildWorldActive)
                CenterShopButton(CompactButton(wallet, "Obchod na mape", ShowAcademyShopOnMap, ShopTabs, 15));
            if (atGallery)
                CenterShopButton(CompactButton(wallet, "Zvonkohra", ShowMarketChimes, ShopTabs, 15));
            CenterShopButton(CompactButton(wallet, "Truhlice", ShowArtifactShop, ShopTabs, 15));

            Image collectionBanner = null;
            Text collectionTitle = null, collectionStatus = null;
            if (chronicle)
                BuildChronicleShopBanner(out collectionBanner, out collectionTitle, out collectionStatus);
            var displays = CSSRow(body);
            var displayLayout = displays.GetComponent<LumenAdaptiveRow>();
            displayLayout.StackCards = true;
            displayLayout.spacing = 10;

            var detail = CompactCard(displays, PaperHighlight);
            detail.name = "Shop selected offer";
            var name = CompactLabel(detail, "", 25, Ink);
            var description = CompactLabel(detail, "", 16, Muted);
            BuildShopPreview(detail, out var preview);
            var status = CompactLabel(detail, "", 17, Ink);
            var actions = CSSRow(detail, MinimumTargetSize);
            actions.GetComponent<LumenAdaptiveRow>().MinimumHorizontalWidth = 270;
            var primary = CompactButton(actions, "", null, Lime, 17);
            var cancel = CompactButton(actions, "Zrušiť", null, ShopTabs, 16);
            var previewActions = CSSRow(detail, MinimumTargetSize, true);
            var rotate = CompactButton(previewActions, "Otočiť", () => preview.Rotate(60), ShopTabs, 16);
            if (!Application.isPlaying) rotate.interactable = false;
            if (category == 0)
            {
                CompactButton(previewActions, game.Save.Options.ReduceMotion ? "Zvuk gesta" : "Prehrať gesto", () =>
                {
                    string id = AcademyUnlocks.Emotes[selected].Id;
                    if (!game.Save.Options.ReduceMotion) preview.PlayGesture(id);
                    game.PreviewShopEmoteSound(id);
                }, Lavender, 16);
            }
            else if (category == 1)
                CompactButton(previewActions, "Môj šatník", () => ShowProfile(false), ShopTabs, 16);
            Button fitCollection = null;
            if (chronicle)
                fitCollection = CompactButton(previewActions, "Vyskúšať kolekciu", null, ShopTabs, 16);

            var catalog = CompactCard(displays, ShopListing);
            catalog.name = "Shop catalogue";
            var catalogueHeading = CSSRow(catalog, MinimumTargetSize, true);
            CompactLabel(catalogueHeading, category == 0 ? "Zbierka gest" : category == 1 ? "Oblečenie a doplnky"
                : chronicle ? "Vybavenie z príbehu" : "Za úroveň", 19, Ink);
            if (TouchInterface)
            {
                var jump = CompactButton(catalogueHeading, "Náhľad", () => modalScroll?.QueueVerticalOffset(0), ShopTabs, 15);
                SetWidth((RectTransform)jump.transform, 75);
                CenterShopButton(jump);
            }
            var filters = new Button[3];
            if (category == 1 || chronicle)
            {
                var groups = CSSRow(catalog, MinimumTargetSize, true);
                if (chronicle)
                {
                    for (int index = 0; index < ChronicleShopSets.Length; index++)
                        FilterTab(index, ChronicleShopSets[index].Tab);
                }
                else
                {
                    FilterTab(0, "Hlava");
                    FilterTab(1, "Doplnky");
                    FilterTab(2, "Odev");
                }

                void FilterTab(int index, string label)
                {
                    filters[index] = CompactButton(groups, label, null, ShopTabs, 14);
                    CenterShopButton(filters[index]);
                }
            }

            var buttons = new Button[ShopPageSize];
            var stamps = new RectTransform[ShopPageSize];
            var gestures = new LumenEmoteGraphic[ShopPageSize];
            RectTransform offerRow = null;
            for (int i = 0; i < buttons.Length; i++)
            {
                if (i % 2 == 0) offerRow = CSSRow(catalog, MinimumTargetSize, true);
                var button = CompactButton(offerRow, "", null, PaperHighlight, 16);
                buttons[i] = button;
                var caption = ButtonText(button);
                if (category == 0)
                {
                    DecorateGestureButton(button, "", false);
                    gestures[i] = button.GetComponentInChildren<LumenEmoteGraphic>();
                    caption.fontSize = 16;
                }
                else
                {
                    stamps[i] = AtlasStroke(button.transform, "Garment slot emblem", ShopBand);
                    Anchor(stamps[i], new Vector2(0, .58f), new Vector2(.5f, .5f), new Vector2(18, 0), new Vector2(18, 18));
                    caption.rectTransform.offsetMin = new Vector2(33, 3);
                }
                caption.rectTransform.offsetMax = new Vector2(-5, -3);
            }

            var pager = CSSRow(catalog, MinimumTargetSize, true);
            var previous = CompactButton(pager, "Späť", null, ShopTabs, 15);
            var pageLabel = CompactLabel(pager, "", 15, Ink);
            pageLabel.alignment = TextAnchor.MiddleCenter;
            var nextPage = CompactButton(pager, "Ďalej", null, ShopTabs, 15);
            CenterShopButton(previous);
            CenterShopButton(nextPage);
            primary.onClick.AddListener(TakeOffer);
            cancel.onClick.AddListener(() => { confirming = false; RefreshOffer(false); });
            previous.onClick.AddListener(() => ChangeShopPage(-1));
            nextPage.onClick.AddListener(() => ChangeShopPage(1));
            for (int i = 0; i < buttons.Length; i++)
            {
                int slot = i;
                buttons[i].onClick.AddListener(() =>
                {
                    int next = page * ShopPageSize + slot;
                    if (next == selected) return;
                    if (chronicle) game.Audio?.ShopCue(AcademyShopCue.Leaf);
                    else game.Audio?.Click();
                    shopSelection[category] = selected = next;
                    confirming = false;
                    RefreshOffer(true);
                });
            }
            if (category == 1 || chronicle)
            {
                for (int i = 0; i < filters.Length; i++)
                {
                    int filter = i;
                    filters[i].onClick.AddListener(() =>
                    {
                        if ((chronicle ? shopChronicleFilter : shopWardrobeFilter) == filter) return;
                        if (chronicle)
                        {
                            game.Audio?.ShopCue(AcademyShopCue.Leaf);
                            shopChronicleFilter = filter;
                            wardrobe = ChronicleWardrobe(filter);
                        }
                        else
                        {
                            game.Audio?.Click();
                            shopWardrobeFilter = filter;
                            wardrobe = ShopWardrobe(filter);
                        }
                        shopSelection[category] = selected = page = 0;
                        confirming = false;
                        RefreshOffer(true);
                    });
                }
            }
            if (fitCollection)
                fitCollection.onClick.AddListener(() =>
                {
                    shopFitCollection = !shopFitCollection;
                    game.Audio?.ShopCue(AcademyShopCue.Fitting);
                    RefreshOffer(true);
                });
            RefreshOffer(true);
            ApplyViewportLayout(true);

            void ShopTab(int index, string title)
            {
                bool active = category == index;
                var tab = CompactButton(tabs, title, () => { if (!active) ShowAcademyShopPage(index); },
                    active ? Selected : ShopTabs, 17);
                CenterShopButton(tab);
                var caption = ButtonText(tab);
                caption.rectTransform.offsetMin = new Vector2(4, 6);
                caption.rectTransform.offsetMax = new Vector2(-4, -6);
                tab.GetComponent<LumenButtonFocus>()?.MarkActive(active);
            }

            void ChangeShopPage(int direction)
            {
                game.Audio?.Click();
                page = Mathf.Clamp(page + direction, 0, (Count() - 1) / ShopPageSize);
                shopSelection[category] = selected = page * ShopPageSize;
                confirming = false;
                RefreshOffer(true);
            }

            void RefreshOffer(bool changedItem)
            {
                var progress = game.Profile.Progress;
                var purchases = game.Save.Purchases;
                Put(balance, $"{progress.Coins:N0} mincí");
                if (category == 1 || chronicle)
                    for (int i = 0; i < filters.Length; i++)
                    {
                        bool filterActive = i == (chronicle ? shopChronicleFilter : shopWardrobeFilter);
                        Tint(filters[i], filterActive ? Selected : ShopTabs);
                        filters[i].GetComponent<LumenButtonFocus>()?.MarkActive(filterActive);
                    }
                if (chronicle)
                {
                    var set = ChronicleShopSets[shopChronicleFilter];
                    collectionBanner.color = set.Accent;
                    Put(collectionTitle, set.Name);
                    string chapterName = WardrobeCatalog.RequiredChapter(wardrobe[0])?.Title ?? set.Name;
                    int collected = wardrobe.Count(item => WardrobeCatalog.IsOwned(purchases, item.Accessory));
                    Put(collectionStatus, WardrobeCatalog.IsChapterUnlocked(purchases, wardrobe[0])
                        ? "V zbierke " + collected + " / " + wardrobe.Length
                        : "Odomkne kapitola „" + chapterName + "“");
                    Put(ButtonText(fitCollection), shopFitCollection ? "Vyskúšať jeden kus" : "Vyskúšať kolekciu");
                }

                int pageCount = (Count() + ShopPageSize - 1) / ShopPageSize;
                pager.gameObject.SetActive(pageCount > 1);
                Put(pageLabel, (page + 1) + " / " + pageCount);
                previous.interactable = page > 0;
                nextPage.interactable = page + 1 < pageCount;
                for (int i = 0; i < buttons.Length; i++)
                {
                    int index = page * ShopPageSize + i;
                    var button = buttons[i];
                    if (i % 2 == 0) button.transform.parent.gameObject.SetActive(index < Count());
                    button.gameObject.SetActive(index < Count());
                    if (index >= Count()) continue;
                    bool active = index == selected;
                    Tint(button, active ? Selected : PaperHighlight);
                    if (category == 0)
                    {
                        var emote = AcademyUnlocks.Emotes[index];
                        Put(ButtonText(button), LumenEmotes.Label(emote.Id));
                        if (gestures[i].EmoteId != emote.Id)
                        {
                            gestures[i].EmoteId = emote.Id;
                            gestures[i].SetVerticesDirty();
                        }
                    }
                    else
                    {
                        var item = wardrobe[index];
                        bool owned = WardrobeCatalog.IsOwned(purchases, item.Accessory);
                        Put(ButtonText(button), item.Name + "\n" + (owned ? "V šatníku" : item.IsStoryReward ? "Príbehová odmena"
                            : category == 2 ? "Úroveň " + AcademyUnlocks.MilestoneLevel(item.Accessory) : item.Cost + " mincí"));
                        if (stamps[i].name != item.Slot.ToString()) DrawShopSlot(stamps[i], item.Slot);
                    }
                }

                if (changedItem)
                {
                    game.StopShopEmoteSound();
                    preview.StopGesture();
                    preview.ResetRotation();
                }
                if (category == 0)
                {
                    var offer = AcademyUnlocks.Emotes[selected];
                    var state = AcademyUnlocks.GetEmoteState(progress, purchases, offer.Id);
                    Put(name, LumenEmotes.Label(offer.Id));
                    Put(description, offer.Description);
                    bool localOffer = offer.Id == AcademyUnlocks.GalleryExclusiveEmote && state != EmoteOfferState.Owned;
                    string guidance = EmoteOfferGuidance(offer, state, progress);
                    if (localOffer && !atGallery) guidance = "Len v Galérii gest · " + guidance;
                    Put(status, confirming ? AfterPurchaseBalance(progress.Coins, offer.Coins) : guidance);
                    SetAction(state == EmoteOfferState.Owned || state == EmoteOfferState.Available && (!localOffer || atGallery),
                        state == EmoteOfferState.Owned ? "Použiť gesto" : PurchaseText(offer.Coins, confirming));
                    if (changedItem) preview.SetBackdrop(new Color32(41, 39, 61, 255));
                    return;
                }

                var product = wardrobe[selected];
                bool hasItem = WardrobeCatalog.IsOwned(purchases, product.Accessory);
                bool chapterUnlocked = WardrobeCatalog.IsChapterUnlocked(purchases, product);
                bool dressed = WardrobeCatalog.GetSlot(game.Profile.Appearance.Accessory, product.Slot) == product.Accessory;
                bool milestone = category == 2;
                int level = AcademyUnlocks.MilestoneLevel(product.Accessory);
                Put(name, product.Name);
                Put(description, product.Description);
                if (changedItem && Application.isPlaying)
                {
                    var appearance = game.Appearance();
                    bool whole = chronicle && shopFitCollection;
                    if (whole)
                        foreach (var item in wardrobe)
                            appearance.Accessory = WardrobeCatalog.WithSlot(appearance.Accessory, item.Slot, item.Accessory);
                    else
                        appearance.Accessory = WardrobeCatalog.WithSlot(appearance.Accessory, product.Slot, product.Accessory);
                    preview.SetAppearance(appearance);
                    bool closeup = !whole && (product.Slot is WardrobeSlot.Head or WardrobeSlot.Face or WardrobeSlot.Neck);
                    preview.SetPortraitFraming(closeup);
                    if (product.Slot == WardrobeSlot.Back) preview.Rotate(160);
                    preview.SetBackdrop(chronicle ? ChronicleShopSets[shopChronicleFilter].Accent : ShopSlotColor(product.Slot));
                }

                if (dressed && hasItem) Put(status, "Oblečené");
                else if (hasItem) Put(status, product.IsStoryReward ? "Získané v príbehu" : "V šatníku");
                else if (!chapterUnlocked) Put(status, product.IsStoryReward ? "Odmena za dokončenie kapitoly" : product.Cost + " mincí po dokončení kapitoly");
                else if (milestone) Put(status, progress.Level >= level ? "Odmena za úroveň " + level : LevelRequirement(level, progress));
                else if (confirming) Put(status, AfterPurchaseBalance(progress.Coins, product.Cost));
                else Put(status, progress.Coins < product.Cost ? MissingCoins(product.Cost, progress.Coins) : product.Cost + " mincí");
                SetAction(hasItem ? !dressed : milestone ? progress.Level >= level : chapterUnlocked && progress.Coins >= product.Cost,
                    hasItem ? "Obliecť" : milestone ? "Prevziať doplnok" : PurchaseText(product.Cost, confirming));
            }

            void SetAction(bool visible, string caption)
            {
                actions.gameObject.SetActive(visible);
                primary.gameObject.SetActive(visible);
                cancel.gameObject.SetActive(visible && confirming);
                Put(ButtonText(primary), caption);
            }

            void TakeOffer()
            {
                if (category == 0 && game.CanPerformEmote(AcademyUnlocks.Emotes[selected].Id))
                {
                    game.PerformEmote(AcademyUnlocks.Emotes[selected].Id);
                    return;
                }

                if (category != 0 && WardrobeCatalog.IsOwned(game.Save.Purchases, wardrobe[selected].Accessory))
                {
                    if (game.EquipAcademyWardrobe(wardrobe[selected].Accessory))
                        game.Audio?.ShopCue(AcademyShopCue.Fitting);
                }
                else if (category == 2)
                {
                    if (game.ClaimAcademyAccessory(wardrobe[selected].Accessory))
                        game.Audio?.ShopCue(AcademyShopCue.Commission);
                }
                else if (!confirming)
                {
                    game.Audio?.Click();
                    confirming = true;
                    RefreshOffer(false);
                    return;
                }
                else if (category == 0
                    ? game.BuyAcademyEmote(AcademyUnlocks.Emotes[selected].Id)
                    : game.BuyWardrobeItem(wardrobe[selected].Accessory))
                    game.Audio?.ShopCue(AcademyShopCue.Commission);

                confirming = false;
                RefreshOffer(false);
            }
        }

        private void BuildShopPreview(Transform detail, out LumenCharacterPreview preview)
        {
            var frame = ImageNode("Shop display frame", detail, ShopStage);
            frame.raycastTarget = false;
            SetHeight(frame.rectTransform, TouchInterface ? 152 / Mathf.Max(.5f, interfaceScale) : 225);
            var render = new GameObject("Shop 3D fitting", typeof(RectTransform), typeof(RawImage), typeof(LumenCharacterPreview));
            render.transform.SetParent(frame.transform, false);
            var surface = render.GetComponent<RawImage>();
            Stretch(surface.rectTransform, Vector2.zero, Vector2.one);
            surface.rectTransform.offsetMin = Vector2.one * 2;
            surface.rectTransform.offsetMax = Vector2.one * -2;
            preview = render.GetComponent<LumenCharacterPreview>();
            render.SetActive(Application.isPlaying);
            frame.gameObject.SetActive(Application.isPlaying);
            if (!Application.isPlaying) return;
            preview.Initialize(game.Appearance());
            // The rotate button owns rotation so a touch drag over the stage still scrolls the shop.
            surface.raycastTarget = false;

            foreach (float x in new[] { .07f, .93f })
            {
                var point = new Vector2(x, .12f);
                var glint = AtlasStroke(frame.transform, "Brass display inlay", Brass);
                Anchor(glint, point, new Vector2(.5f, .5f), Vector2.zero, new Vector2(4, 4));
                glint.localRotation = Quaternion.Euler(0, 0, 45);
            }
        }

        private static void CenterShopButton(Button button) => ButtonText(button).alignment = TextAnchor.MiddleCenter;

        private static Color ShopSlotColor(WardrobeSlot slot) => slot switch
        {
            WardrobeSlot.Head or WardrobeSlot.Face => new Color32(43, 41, 59, 255),
            WardrobeSlot.Neck or WardrobeSlot.Back => new Color32(28, 51, 51, 255),
            _ => new Color32(57, 43, 42, 255)
        };

        private void DrawShopSlot(RectTransform stamp, WardrobeSlot slot)
        {
            for (int i = stamp.childCount - 1; i >= 0; i--)
            {
                var child = stamp.GetChild(i).gameObject;
                child.SetActive(false);
                if (Application.isPlaying) Destroy(child);
                else DestroyImmediate(child);
            }
            stamp.name = slot.ToString();
            void Stroke(float x, float y, float width, float height, float angle = 0)
                => AtlasGlyph(stamp, new Vector2(x, y), new Vector2(width, height), angle);
            switch (slot)
            {
                case WardrobeSlot.Head:
                    Stroke(-1, 1, 9, 5); Stroke(2, -2, 12, 1.5f); break;
                case WardrobeSlot.Face:
                    Stroke(-4, 0, 4.5f, 4); Stroke(4, 0, 4.5f, 4); Stroke(0, 1, 5, 1.5f); break;
                case WardrobeSlot.Neck:
                    Stroke(-2, 2, 1.5f, 6, 25); Stroke(2, 2, 1.5f, 6, -25); Stroke(0, -3, 4, 4, 45); break;
                case WardrobeSlot.Back:
                    Stroke(0, 0, 8, 8); Stroke(0, 5, 3, 1.5f); Stroke(0, 1, 5, 1.5f); break;
                case WardrobeSlot.Jacket:
                    Stroke(0, 0, 5.5f, 10); Stroke(-4, 0, 2, 8, -20); Stroke(4, 0, 2, 8, 20); break;
                default:
                    Stroke(-4, 1, 3.5f, 5); Stroke(3, 1, 3.5f, 5); Stroke(-2, -3, 7.5f, 2); Stroke(5, -3, 5, 2); break;
            }
        }

        private static string EmoteOfferGuidance(AcademyEmoteOffer offer, EmoteOfferState state, PlayerProgress progress)
        {
            return state switch
            {
                EmoteOfferState.Owned => "Tvoje gesto",
                EmoteOfferState.QuestReward => "Odmena za výpravu v Divočine",
                EmoteOfferState.LevelRequired => LevelRequirement(offer.Level, progress),
                EmoteOfferState.CoinsRequired => MissingCoins(offer.Coins, progress.Coins),
                EmoteOfferState.Available => offer.Coins + " mincí",
                _ => "Nedostupné"
            };
        }

        private static string PurchaseText(int cost, bool confirming) => (confirming ? "Potvrdiť · " : "Kúpiť · ") + cost + " mincí";
        private static string AfterPurchaseBalance(int coins, int cost) => "Po kúpe ti zostane " + Mathf.Max(0, coins - cost) + " mincí.";
        private static string MissingCoins(int cost, int coins) => cost + " mincí · chýba " + (cost - coins);
        private static string LevelRequirement(int level, PlayerProgress progress)
            => "Úroveň " + level + " · chýba " + Mathf.Max(0, (level - 1) * 150 - progress.XP) + " XP";
    }

    internal sealed class AcademyShopLifetime : MonoBehaviour
    {
        internal LumenGame Game;
        private void OnDisable() { if (Game) Game.StopShopEmoteSound(); }
    }
}
