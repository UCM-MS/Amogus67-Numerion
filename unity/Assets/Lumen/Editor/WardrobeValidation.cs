#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Lumen.Core;
using Lumen.Runtime;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Lumen.Editor
{
    /// <summary>Exercises real coin transactions and Unity save round trips without writing a player profile.</summary>
    public static class WardrobeValidation
    {
        private static int checks;
        [MenuItem("Numerion/Validate Coin Wardrobe")]
        public static void Run()
        {
            checks = 0;
            Require(WardrobeCatalog.Items.Select(i => i.Accessory).SequenceEqual(Enumerable.Range(1, 33)),
                "All 33 items use distinct IDs and retain the original IDs.");
            Require(WardrobeCatalog.Items.Select(i => i.Id).Distinct(StringComparer.Ordinal).Count() == 33
                && WardrobeCatalog.Items.Select(i => i.Receipt).Distinct(StringComparer.Ordinal).Count() == 33,
                "Every unlock has a unique namespaced receipt.");
            Require(WardrobeCatalog.Items.Take(7).Select(i => i.Cost).SequenceEqual(new[] {0,0,0,60,100,150,220}), "Legacy prices and free items stay stable.");
            for (int free = 0; free <= 3; free++) Require(WardrobeCatalog.IsOwned(null, free), "Old free appearance stays available even on a legacy save.");
            foreach (var item in WardrobeCatalog.Items)
            {
                int look = WardrobeCatalog.WithSlot(0, item.Slot, item.Accessory);
                Require(item == WardrobeCatalog.Find(item.Accessory) && WardrobeCatalog.GetSlot(look, item.Slot) == item.Accessory
                    && !string.IsNullOrWhiteSpace(item.Name) && !string.IsNullOrWhiteSpace(item.Description), "Every item fits its registered slot.");
                if (item.Cost == 0 || item.ChapterId != null) continue;
                var forged = new List<string> { item.Receipt.ToUpperInvariant(), item.Receipt + ":other", "field.v1:7:0:claimed", "first-course" };
                Require(!WardrobeCatalog.IsOwned(forged, item.Accessory), "Unrelated and case-altered receipts do not unlock the cosmetic.");
                foreach (int coins in new[] {int.MinValue, -1, 0, item.Cost - 1, item.Cost, item.Cost + 1, int.MaxValue})
                {
                    var save = Fixture(coins); string before = SaveNormalization.ToJson(save);
                    string battleBefore = JsonUtility.ToJson(save.Profile.Appearance);
                    var progress = save.Profile.Progress; var receiptList = save.Purchases;
                    var attempts = progress.Attempts; var mastery = progress.Mastery;
                    bool accepted = WardrobeCatalog.TryPurchase(progress, receiptList, item.Accessory, out string message);
                    Require(accepted == (coins >= item.Cost), "Only a sufficient coin balance buys " + item.Id + ".");
                    Require(!string.IsNullOrWhiteSpace(message), "Both successful and rejected actions explain their outcome.");
                    if (!accepted)
                    {
                        Require(SaveNormalization.ToJson(save) == before, "Insufficient funds leave the whole original save untouched.");
                        continue;
                    }
                    Require(progress.Coins == coins - item.Cost && progress.Coins >= 0, "Exact bounded debit without underflow or overflow.");
                    Require(ReferenceEquals(save.Purchases, receiptList) && receiptList.Count == 3
                        && receiptList.Take(2).SequenceEqual(new[] {"first-course", "field.v1:7:0:claimed"})
                        && receiptList.Last() == item.Receipt, "A purchase preserves old progression receipts and adds exactly one unlock.");
                    Require(ReferenceEquals(progress.Attempts, attempts) && ReferenceEquals(progress.Mastery, mastery)
                        && progress.XP == 123 && progress.PetXP == 37 && progress.Streak == 4 && progress.BestStreak == 6,
                        "Cosmetics do not change learning or pet power, streaks, attempts or mastery.");
                    Require(JsonUtility.ToJson(save.Profile.Appearance) == battleBefore && save.Companions.Owned.Single().XP == 19
                        && save.Companions.Owned.Single().Bond == 2 && save.Companions.Owned.Single().Gear == 1,
                        "Buying never silently equips the draft or buffs a pet.");
                    Require(WardrobeCatalog.IsOwned(receiptList, item.Accessory), "The newly bought item is now owned.");
                    string purchased = SaveNormalization.ToJson(save);
                    for (int retry = 0; retry < 5; retry++)
                    {
                        Require(!WardrobeCatalog.TryPurchase(progress, receiptList, item.Accessory, out _), "Duplicate taps cannot buy an already owned item.");
                        Require(SaveNormalization.ToJson(save) == purchased, "A duplicate purchase cannot debit or append anything.");
                    }
                    save.Profile.Appearance.Accessory = look;
                    var restored = SaveNormalization.NormalizeSaveJson(SaveNormalization.ToJson(save));
                    ProfileRules.Normalize(restored.Profile);
                    Require(WardrobeCatalog.IsOwned(restored.Purchases, item.Accessory) && restored.Profile.Progress.Coins == coins - item.Cost
                        && restored.Profile.Appearance.Accessory == look, "Actual Unity JSON save and profile normalization preserve the paid appearance and balance.");
                    Require(!WardrobeCatalog.TryPurchase(restored.Profile.Progress, restored.Purchases, item.Accessory, out _)
                        && restored.Profile.Progress.Coins == coins - item.Cost, "Restored ownership remains idempotent.");
                }
            }
            CheckRejectedInputs(); CheckLegacySave(); CheckCombinedLook(); CheckChronicleCollections(); CheckRuntimeGuards(); CheckChronicleShopView();
            Debug.Log("NUMERION_WARDROBE_PASSED: " + checks + " checks; 33 wardrobe items, story receipts, six independent slots, exact one-time debits, wardrobe ownership and mixed save/network round trips.");
        }

        private static GameSave Fixture(int coins) => new GameSave {
            HasCreatedProfile = true,
            Profile = new PlayerProfile { DisplayName = "Šatník QA", Grade = 7,
                Appearance = new PlayerAppearance {SkinTone=2, OutfitColor=3, HairStyle=1, Accessory=2},
                Progress = new PlayerProgress { Coins=coins, XP=123, PetXP=37, Streak=4, BestStreak=6 } },
            Purchases = new List<string> { "first-course", "field.v1:7:0:claimed" },
            Companions = new CompanionCollection { Owned = new List<CompanionProgress> {
                new CompanionProgress {SpeciesId="ember", Nickname="QA", XP=19, Bond=2, Gear=1}}, EquippedId="ember", StarterClaimed=true }
        };

        private static void CheckRejectedInputs()
        {
            foreach (int invalid in new[] {int.MinValue,-1,0,1,2,3,34,int.MaxValue})
            {
                var save=Fixture(1000); string before=SaveNormalization.ToJson(save);
                Require(!WardrobeCatalog.TryPurchase(save.Profile.Progress,save.Purchases,invalid,out _), "Unknown or free options are not sale transactions.");
                Require(SaveNormalization.ToJson(save)==before, "Rejected appearance IDs leave every field unchanged.");
                if(invalid<0||invalid>33)Require(!WardrobeCatalog.IsOwned(save.Purchases,invalid), "Out-of-range items are never implicitly owned.");
            }
            var progress=new PlayerProgress {Coins=100}; var purchases=new List<string>();
            Require(!WardrobeCatalog.TryPurchase(null,purchases,4,out _)&&purchases.Count==0, "Missing balance cannot grant an unlock.");
            Require(!WardrobeCatalog.TryPurchase(progress,null,4,out _)&&progress.Coins==100, "Missing receipt storage cannot debit coins.");
            Require(!WardrobeCatalog.TryPurchase(null,null,4,out _), "Missing legacy inputs are safely rejected.");
        }

        private static void CheckCombinedLook()
        {
            var save = Fixture(1000);
            int look = 1;
            foreach (int id in new[] {4,10,2,13,14})
            {
                var item = WardrobeCatalog.Find(id);
                look = WardrobeCatalog.WithSlot(look, item.Slot, id);
                if (item.Cost == 0) continue;
                Require(!WardrobeCatalog.IsLookOwned(save.Purchases, look), "Every selected paid slot needs its own receipt.");
                Require(WardrobeCatalog.TryPurchase(save.Profile.Progress, save.Purchases, id, out _), "Fixture buys the chosen item.");
            }
            Require(look == 303753 && WardrobeCatalog.IsLookOwned(save.Purchases, look), "All six slots use the same fixed representation as the hosted API.");
            int changed = WardrobeCatalog.WithSlot(look, WardrobeSlot.Face, 0);
            Require(WardrobeCatalog.GetSlot(changed, WardrobeSlot.Face) == 0
                && WardrobeCatalog.GetSlot(changed, WardrobeSlot.Boots) == 14
                && WardrobeCatalog.GetSlot(changed, WardrobeSlot.Head) == 1, "Removing one slot keeps the other selected items.");
            Require(WardrobeCatalog.WithSlot(look, WardrobeSlot.Head, 14) == look, "Items cannot be placed in an incompatible slot.");
            Require(WardrobeCatalog.SanitizeAppearance(WardrobeCatalog.CombinedMarker + (7 << 6) + (1 << 3)) == 4,
                "Reserved slot codes are discarded and the remaining legacy item stays canonical.");
            save.Profile.Appearance.Accessory = look;
            var restored = SaveNormalization.NormalizeSaveJson(SaveNormalization.ToJson(save));
            Require(restored.Profile.Appearance.Accessory == look && WardrobeCatalog.IsLookOwned(restored.Purchases, look),
                "The real save round trip preserves the whole mix and its receipts.");

            var newSet = Fixture(2000);
            int fitted = 0;
            foreach (int id in new[] {17, 19, 21, 23, 25, 27})
            {
                var item = WardrobeCatalog.Find(id);
                fitted = WardrobeCatalog.WithSlot(fitted, item.Slot, id);
                Require(WardrobeCatalog.TryPurchase(newSet.Profile.Progress, newSet.Purchases, id, out _),
                    "The new collection uses the same coin wallet.");
            }
            int newMix = WardrobeCatalog.CombinedMarker | 6 | (4 << 3) | (4 << 6) | (5 << 9) | (4 << 12) | (4 << 15);
            Require(fitted == newMix && WardrobeCatalog.IsLookOwned(newSet.Purchases, newMix),
                "The new collection preserves the shared slot order.");
            newSet.Profile.Appearance.Accessory = newMix;
            newSet = SaveNormalization.NormalizeSaveJson(SaveNormalization.ToJson(newSet));
            Require(newSet.Profile.Appearance.Accessory == newMix && WardrobeCatalog.IsLookOwned(newSet.Purchases, newMix),
                "A new six-piece wardrobe set survives the existing save format.");
        }

        private static void CheckChronicleCollections()
        {
            var groups = WardrobeCatalog.Items.Where(item => item.ChapterId != null)
                .GroupBy(item => item.ChapterId).ToArray();
            Require(groups.Length == 3 && groups.All(group => group.Count() == 2),
                "Each of the three story collections has a reward and a commission.");
            var save = Fixture(1000);
            int look = 0, total = 0;
            foreach (var set in groups)
            {
                var reward = set.Single(item => item.IsStoryReward);
                var commission = set.Single(item => item.Cost > 0);
                var chapter = WardrobeCatalog.RequiredChapter(reward);
                Require(chapter != null && chapter == WardrobeCatalog.RequiredChapter(commission),
                    "Both pieces refer to a real chapter in the chronicle.");
                string original = SaveNormalization.ToJson(save);
                Require(!WardrobeCatalog.IsOwned(save.Purchases, reward.Accessory)
                    && !WardrobeCatalog.IsChapterUnlocked(save.Purchases, commission)
                    && !WardrobeCatalog.TryPurchase(save.Profile.Progress, save.Purchases, commission.Accessory, out string reason)
                    && reason.Contains(chapter.Title) && SaveNormalization.ToJson(save) == original,
                    "A locked commission explains its actual chapter and leaves a sufficiently funded save untouched.");
                save.Purchases.Add(chapter.Receipt.ToUpperInvariant());
                Require(!WardrobeCatalog.IsOwned(save.Purchases, reward.Accessory),
                    "Case-altered receipts do not grant a reward.");
                save.Purchases.RemoveAt(save.Purchases.Count - 1);
                save.Purchases.Add(chapter.Receipt);
                Require(WardrobeCatalog.IsOwned(save.Purchases, reward.Accessory)
                    && !WardrobeCatalog.IsOwned(save.Purchases, commission.Accessory),
                    "A completed chapter owns the reward and unlocks the other piece for purchase.");
                int coins = save.Profile.Progress.Coins;
                Require(!WardrobeCatalog.TryPurchase(save.Profile.Progress, save.Purchases, reward.Accessory, out _)
                    && save.Profile.Progress.Coins == coins && !save.Purchases.Contains(reward.Receipt),
                    "Story gifts use the chapter receipt and need no coin transaction or duplicate item entry.");
                Require(WardrobeCatalog.TryPurchase(save.Profile.Progress, save.Purchases, commission.Accessory, out _)
                    && !WardrobeCatalog.TryPurchase(save.Profile.Progress, save.Purchases, commission.Accessory, out _)
                    && save.Purchases.Count(entry => entry == commission.Receipt) == 1,
                    "The separate commission can only debit once.");
                total += commission.Cost;
                look = WardrobeCatalog.WithSlot(look, reward.Slot, reward.Accessory);
                look = WardrobeCatalog.WithSlot(look, commission.Slot, commission.Accessory);
            }

            int wire = WardrobeCatalog.CombinedMarker | 7 | (5 << 3) | (5 << 6) | (6 << 9) | (5 << 12) | (5 << 15);
            Require(look == wire && WardrobeCatalog.IsLookOwned(save.Purchases, look)
                && save.Profile.Progress.Coins == 1000 - total, "All six new slots share the canonical wire representation and wallet.");
            save.Profile.Appearance.Accessory = look;
            var restored = SaveNormalization.NormalizeSaveJson(SaveNormalization.ToJson(save));
            Require(restored.Profile.Appearance.Accessory == look && WardrobeCatalog.IsLookOwned(restored.Purchases, look),
                "Chronicle ownership and the equipped combination survive a real save round trip.");
        }

        private static void CheckLegacySave()
        {
            foreach(int oldAccessory in new[]{0,1,2,3})
            {
                var old=SaveNormalization.NormalizeSaveJson("{\"Profile\":{\"DisplayName\":\"Starší hráč\",\"Grade\":8,\"Appearance\":{\"Accessory\":"+oldAccessory+"},\"Progress\":{\"Coins\":81}}}");
                ProfileRules.Normalize(old.Profile);
                Require(old.Profile.Progress.Coins==81&&old.Profile.Appearance.Accessory==oldAccessory
                    &&WardrobeCatalog.IsOwned(old.Purchases,oldAccessory), "A real old JSON profile keeps its free appearance and existing coins.");
                Require(!WardrobeCatalog.IsOwned(old.Purchases,4), "Missing wardrobe receipts do not invent a paid unlock.");
            }
        }

        private static void CheckChronicleShopView()
        {
            Type fixtureType = typeof(SimpleUiValidation).GetNestedType("Fixture", BindingFlags.NonPublic);
            object fixture = Activator.CreateInstance(fixtureType, true);
            try
            {
                var hud = (LumenHud)fixtureType.GetField("Hud").GetValue(fixture);
                var save = (GameSave)fixtureType.GetField("Save").GetValue(fixture);
                var layout = fixtureType.GetMethod("Layout");
                var body = fixtureType.GetProperty("Body");
                save.Profile.Progress.Coins = 900;

                RectTransform Current() => (RectTransform)body.GetValue(fixture);
                string Caption(Button button) => button.GetComponentInChildren<Text>().text;
                Button Find(string label) => Current().GetComponentsInChildren<Button>()
                    .Single(button => Caption(button) == label || Caption(button).StartsWith(label + "\n", StringComparison.Ordinal));
                bool ButtonShown(string prefix) => Current().GetComponentsInChildren<Button>()
                    .Any(button => Caption(button).StartsWith(prefix, StringComparison.Ordinal));
                bool TextShown(string value) => Current().GetComponentsInChildren<Text>().Any(text => text.text.Contains(value));
                Text FindLabel(string value) => Current().GetComponentsInChildren<Text>().Single(text => text.text == value);

                TextGenerator GenerateCaption(Text caption)
                {
                    var generator = new TextGenerator();
                    var settings = caption.GetGenerationSettings(caption.rectTransform.rect.size);
                    settings.verticalOverflow = VerticalWrapMode.Overflow;
                    return generator.Populate(caption.text, settings) ? generator : null;
                }

                int Lines(Text caption) => GenerateCaption(caption)?.lineCount ?? int.MaxValue;
                bool UsesNaturalLineBreaks(Text caption, TextGenerator generated) =>
                    generated != null && generated.lineCount > 0 && generated.lines.All(line =>
                        line.startCharIdx == 0 || line.startCharIdx >= caption.text.Length
                        || char.IsWhiteSpace(caption.text[line.startCharIdx - 1])
                        || char.IsWhiteSpace(caption.text[line.startCharIdx]));

                void CheckShopResponsiveRow(RectTransform first, RectTransform second, bool stacked, string group)
                {
                    var a = RectTransformUtility.CalculateRelativeRectTransformBounds(Current(), first);
                    var b = RectTransformUtility.CalculateRelativeRectTransformBounds(Current(), second);
                    bool separated = stacked ? a.min.y >= b.max.y - .5f : a.max.x <= b.min.x + .5f;
                    Require(separated, group + (stacked ? " stacks without overlap." : " stays side by side."));
                }

                foreach (var (screen, scale) in new[] {
                    (new Vector2(320, 568), .85f), (new Vector2(320, 568), 1.2f),
                    (new Vector2(390, 796), 1f), (new Vector2(1280, 720), 1f)
                })
                {
                    fixtureType.GetMethod("Viewport").Invoke(fixture, new object[] { screen, scale, screen.x < 1000 });
                    fixtureType.GetMethod("Clear").Invoke(fixture, null);
                    save.Purchases.Clear();
                    hud.ShowAcademyShop();
                    Find("Kronika").onClick.Invoke();
                    layout.Invoke(fixture, null);
                    foreach (string tab in new[] { "Gestá", "Šatník", "Odmeny", "Kronika" })
                    {
                        var button = Find(tab);
                        var caption = button.GetComponentInChildren<Text>();
                        Require(Lines(caption) == 1
                            && ((RectTransform)button.transform).rect.height * scale >= 43.5f,
                            "Shop tab caption fits on one line with an accessible target: " + tab + " at " + screen + " / " + scale);
                    }

                    foreach (var (tab, title) in new[] {
                        ("Archív", "Výstroj zrkadlového archívu"), ("Signály", "Strážcovia poludníka"), ("Príliv", "Prílivová hliadka")
                    })
                    {
                        Find(tab).onClick.Invoke();
                        layout.Invoke(fixture, null);
                        var heading = FindLabel(title);
                        var story = Find("Otvoriť príbeh").GetComponentInChildren<Text>();
                        var headingText = GenerateCaption(heading);
                        Require(UsesNaturalLineBreaks(heading, headingText)
                            && heading.preferredHeight <= heading.rectTransform.rect.height + 1 && Lines(story) == 1
                            && ((RectTransform)story.transform.parent).rect.height * scale >= 43.5f,
                            "The complete Chronicle heading and action fit at " + screen + " / " + scale + ": "
                            + title + " (" + headingText?.lineCount + " lines, " + heading.rectTransform.rect.width
                            + " wide, action " + Lines(story) + " lines).");
                        CheckShopResponsiveRow(heading.rectTransform, (RectTransform)story.transform.parent,
                            screen.x < 500, "Chronicle heading and action");
                    }
                    var map = Find("Obchod na mape").GetComponentInChildren<Text>();
                    var balance = FindLabel("900 mincí");
                    var mapText = GenerateCaption(map);
                    bool readableMap = UsesNaturalLineBreaks(map, mapText);
                    if (screen.x == 320 && scale > 1f) readableMap &= mapText?.lineCount == 1;
                    Require(readableMap && map.preferredHeight <= map.rectTransform.rect.height + 1
                        && ((RectTransform)map.transform.parent).rect.height * scale >= 43.5f,
                        "The wallet map action fits its full caption without splitting words at " + screen + " / " + scale);
                    CheckShopResponsiveRow((RectTransform)balance.transform.parent, (RectTransform)map.transform.parent,
                        ((RectTransform)map.transform.parent.parent).rect.width < 252, "Wallet and map action");

                    Find("Príliv").onClick.Invoke();
                    Find("Uzol prílivu").onClick.Invoke();
                    Require(TextShown("Odomkne kapitola „Srdce prílivu“") && !ButtonShown("Kúpiť") && !ButtonShown("Obliecť"),
                        "The gift has a clear chapter requirement and no action before completion.");
                    Find("Prílivové čižmy").onClick.Invoke();
                    Require(TextShown("145 mincí po dokončení kapitoly") && !ButtonShown("Kúpiť"),
                        "A locked commission can be inspected before the purchase action is available.");
                    var tryOn = Find(ButtonShown("Vyskúšať kolekciu") ? "Vyskúšať kolekciu" : "Vyskúšať jeden kus");
                    string beforePreview = Caption(tryOn);
                    tryOn.onClick.Invoke();
                    Require(Caption(tryOn) != beforePreview
                        && ((RectTransform)tryOn.transform).rect.height * scale >= 43.5f && save.Profile.Progress.Coins == 900,
                        "Whole collection fitting is reachable and leaves the coin wallet alone.");

                    save.Purchases.Add(WardrobeCatalog.RequiredChapter(WardrobeCatalog.Find(30)).Receipt);
                    hud.ShowAcademyShop();
                    Find("Uzol prílivu").onClick.Invoke();
                    layout.Invoke(fixture, null);
                    Require(TextShown("V zbierke 1 / 2") && ButtonShown("Obliecť"), "The earned gift is immediately available to wear.");
                    Find("Prílivové čižmy").onClick.Invoke();
                    var purchase = Find("Kúpiť · 145 mincí");
                    purchase.onClick.Invoke();
                    Require(Caption(purchase) == "Potvrdiť · 145 mincí" && save.Profile.Progress.Coins == 900,
                        "The commission uses the existing confirmation step before spending coins.");
                    Find("Zrušiť").onClick.Invoke();
                    Require(Caption(purchase) == "Kúpiť · 145 mincí" && save.Purchases.Count == 1,
                        "Cancelling a commission retains the finished chapter and untouched balance.");
                }
            }
            finally { ((IDisposable)fixture).Dispose(); }
        }

        private static void CheckRuntimeGuards()
        {
            var root=new GameObject("Coin wardrobe isolated runtime fixture"); root.hideFlags=HideFlags.DontSave;root.SetActive(false);
            var game=root.AddComponent<LumenGame>();var save=Fixture(500);
            var saveProperty=typeof(LumenGame).GetProperty("Save");
            typeof(LumenGame).GetField("headless",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(game,true);
            saveProperty.SetValue(game,save);
            try
            {
                Require(game.CanWearAccessory(0)&&game.CanWearAccessory(3)&&!game.CanWearAccessory(4)&&!game.CanWearAccessory(8),
                    "The production runtime gates paid and invalid choices while preserving free legacy options.");
                string lockedSnapshot = SaveNormalization.ToJson(save);
                game.ApplyProfile("Rejected locked draft", AgeBand.Ages13To15, 2, 4, 1, 7, 9);
                Require(SaveNormalization.ToJson(save) == lockedSnapshot, "Applying a locked appearance cannot alter identity, grade, progression or save before the ownership gate.");
                foreach (var item in WardrobeCatalog.Items)
                {
                    int look = WardrobeCatalog.WithSlot(0, item.Slot, item.Accessory);
                    Require(new Lumen.Networking.NetworkAppearance(0,0,0,look).Sanitized().Accessory == look,
                        "A registered wardrobe look survives the native network sanitizer.");
                }
                Require(new Lumen.Networking.NetworkAppearance(0,0,0,int.MaxValue).Sanitized().Accessory == WardrobeCatalog.LegacyMaxAccessory,
                    "Unknown native appearance stays bounded to the registered catalog.");
                Require(WardrobeCatalog.TryPurchase(save.Profile.Progress,save.Purchases,4,out _)&&game.CanWearAccessory(4), "Actual runtime ownership reads the canonical successful purchase receipt.");
                string snapshot=SaveNormalization.ToJson(save);
                Require(!game.BuyWardrobeItem(4)&&!game.BuyWardrobeItem(-1), "Actual duplicate and invalid runtime commands return failure before persistence.");
                var equip = typeof(LumenGame).GetMethod("EquipAcademyWardrobe", BindingFlags.Instance | BindingFlags.NonPublic);
                Require(!(bool)equip.Invoke(game, new object[] { 16 }) && !(bool)equip.Invoke(game, new object[] { -1 }),
                    "Shop fitting cannot equip an unowned or unknown item.");
                Require(SaveNormalization.ToJson(save)==snapshot, "Rejected runtime commands do not silently equip or debit anything.");
            }
            finally { saveProperty.SetValue(game,null);Object.DestroyImmediate(root); }
        }
        private static void Require(bool condition,string message) { checks++;if(!condition)throw new InvalidOperationException(message); }
    }
}
#endif
