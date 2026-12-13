using System;
using System.Collections.Generic;

namespace Lumen.Core
{
    public enum WardrobeSlot { Head, Face, Neck, Back, Jacket, Boots }

    public sealed class WardrobeItem
    {
        public string Id { get; }
        public string Name { get; }
        public string Description { get; }
        public int Accessory { get; }
        public int Cost { get; }
        public WardrobeSlot Slot { get; }
        public string ChapterId { get; }
        public bool IsStoryReward => ChapterId != null && Cost == 0;
        public string Receipt => WardrobeCatalog.ReceiptPrefix + Id;

        internal WardrobeItem(string id, string name, string description, WardrobeSlot slot, int accessory, int cost,
            string chapterId = null)
        { Id = id; Name = name; Description = description; Slot = slot; Accessory = accessory; Cost = cost; ChapterId = chapterId; }
    }

    /// <summary>Permanent cosmetic unlocks bought only with the existing learning-earned coins.</summary>
    public static class WardrobeCatalog
    {
        public const int LegacyMaxAccessory = 7;
        public const int CombinedMarker = 1 << 18;
        private static readonly int[][] SlotItems = {
            new[] { 0, 1, 3, 6, 8, 16, 17, 28 },
            new[] { 0, 4, 9, 18, 19, 29, 34 },
            new[] { 0, 5, 10, 20, 21, 30, 35 },
            new[] { 0, 2, 7, 11, 22, 23, 31, 36 },
            new[] { 0, 12, 13, 24, 25, 32 },
            new[] { 0, 14, 15, 26, 27, 33 }
        };
        public const string ReceiptPrefix = "wardrobe.v1:";
        public static IReadOnlyList<WardrobeItem> Items { get; } = Array.AsReadOnly(new[] {
            new WardrobeItem("camp-cap", "Táborová šiltovka", "Ľahká šiltovka do slnečného počasia.", WardrobeSlot.Head, 1, 0),
            new WardrobeItem("student-pack", "Školský batoh", "Batoh s miestom na zošit aj mapu.", WardrobeSlot.Back, 2, 0),
            new WardrobeItem("academy-hat", "Akademický klobúk", "Klobúk so stuhou akadémie.", WardrobeSlot.Head, 3, 0),
            new WardrobeItem("round-glasses", "Okuliare bádateľa", "Okrúhle okuliare s kovovým rámom.", WardrobeSlot.Face, 4, 60),
            new WardrobeItem("field-scarf", "Prieskumnícka šatka", "Látková šatka na cesty akadémiou.", WardrobeSlot.Neck, 5, 100),
            new WardrobeItem("signal-headset", "Výskumné slúchadlá", "Slúchadlá s malým komunikačným mikrofónom.", WardrobeSlot.Head, 6, 150),
            new WardrobeItem("expedition-cape", "Expedičný plášť", "Krátky plášť s výskumným znakom.", WardrobeSlot.Back, 7, 220),
            new WardrobeItem("ridge-hood", "Horská kapucňa", "Kapucňa na výpravy do hôr.", WardrobeSlot.Head, 8, 95),
            new WardrobeItem("aviator-goggles", "Letové okuliare", "Okuliare do vetra s výrazným rámom.", WardrobeSlot.Face, 9, 85),
            new WardrobeItem("trail-bandana", "Táborová bandana", "Krátka viazaná šatka ku krku.", WardrobeSlot.Neck, 10, 55),
            new WardrobeItem("trail-pack", "Expedičný ruksak", "Priestranný ruksak s popruhmi.", WardrobeSlot.Back, 11, 125),
            new WardrobeItem("field-vest", "Terénna vesta", "Vesta s vreckami na vybavenie.", WardrobeSlot.Jacket, 12, 105),
            new WardrobeItem("camp-bomber", "Pilotná bunda", "Bunda s pevným lemom a kontrastnými rukávmi.", WardrobeSlot.Jacket, 13, 145),
            new WardrobeItem("hiking-boots", "Turistické topánky", "Pevné topánky na výpravy po ostrove.", WardrobeSlot.Boots, 14, 85),
            new WardrobeItem("high-tops", "Členkové tenisky", "Tenisky so svetlou podrážkou.", WardrobeSlot.Boots, 15, 70),
            new WardrobeItem("skyship-cap", "Šiltovka vzducholode", "Tmavomodrý šilt so šafranovým znakom posádky.", WardrobeSlot.Head, 16, 85),
            new WardrobeItem("sunwatch-helm", "Prilba slnečnej hliadky", "Medený hrebeň pripomína prvé lúče nad Akadémiou.", WardrobeSlot.Head, 17, 210),
            new WardrobeItem("survey-visor", "Prieskumný priezor", "Jantárový priezor na pozorovanie krištáľových jaskýň.", WardrobeSlot.Face, 18, 105),
            new WardrobeItem("jade-monocle", "Nefritový monokel", "Nefritové sklíčko v úzkom mosadznom ráme.", WardrobeSlot.Face, 19, 125),
            new WardrobeItem("wind-braid", "Vrkoč vetra", "Pletená šatka vo farbách jesenného pobrežia.", WardrobeSlot.Neck, 20, 75),
            new WardrobeItem("compass-locket", "Medailón kompasu", "Mosadzná strelka pod sklíčkom ukazuje na sever.", WardrobeSlot.Neck, 21, 120),
            new WardrobeItem("cartographer-satchel", "Kartografický vak", "Tyrkysový vak s puzdrom na zrolované mapy.", WardrobeSlot.Back, 22, 135),
            new WardrobeItem("expedition-astrolabe", "Astroláb prieskumníka", "Bronzové kruhy malého astrolábu na chrbát.", WardrobeSlot.Back, 23, 240),
            new WardrobeItem("polaris-coat", "Bunda Polárky", "Tmavá bunda so svetlou obrubou a znakom Polárky.", WardrobeSlot.Jacket, 24, 185),
            new WardrobeItem("herbarium-coat", "Bunda herbára", "Šalviový kabát s výšivkou popínavej rastliny.", WardrobeSlot.Jacket, 25, 155),
            new WardrobeItem("copperwatch-boots", "Topánky medenej hliadky", "Pevné expedičné topánky s medenými prackami.", WardrobeSlot.Boots, 26, 130),
            new WardrobeItem("sandtrail-boots", "Pieskové čižmy", "Pieskovcový odtieň a hrubá podrážka do skalnatých terénov.", WardrobeSlot.Boots, 27, 115),
            new WardrobeItem("meridian-hat", "Navigátorov klobúk", "Široký lem chráni pred žiarou majáka a ihla na stužke ukazuje domov.",
                WardrobeSlot.Head, 28, 0, "signal"),
            new WardrobeItem("mirror-goggles", "Zrkadlové okuliare", "Delené brúsené sklá sa stretávajú presne na osi súmernosti.",
                WardrobeSlot.Face, 29, 0, "mirror"),
            new WardrobeItem("tide-knot", "Uzol prílivu", "Hliadka na hrádzi viaže týmto uzlom všetky záchranné laná.",
                WardrobeSlot.Neck, 30, 0, "weir"),
            new WardrobeItem("mirror-prism", "Zrkadlový hranol", "Sklopné mosadzné krídla ukrývajú odrazovú mapu archívu.",
                WardrobeSlot.Back, 31, 205, "mirror"),
            new WardrobeItem("meridian-coat", "Kabát poludníka", "Jantárové lemy pripomínajú štyri svetlá nad nočným pobrežím.",
                WardrobeSlot.Jacket, 32, 230, "signal"),
            new WardrobeItem("tidal-boots", "Prílivové čižmy", "Gumené nášľapy sa držia aj na mokrých schodoch pod hrádzou.",
                WardrobeSlot.Boots, 33, 145, "weir"),
            new WardrobeItem("echo-cuffs", "Náušnice ozveny", "Dve zlaté obrúčky s tyrkysovými kvapkami zo zvonárskej dielne.", WardrobeSlot.Face, 34, 65),
            new WardrobeItem("tuning-fork", "Ladička na šnúrke", "Vidlicová ladička na tmavej šnúrke s jantárovým korálikom.", WardrobeSlot.Neck, 35, 90),
            new WardrobeItem("reed-organ", "Píšťalový batoh", "Päť píšťal vyrástlo z jedného kusa orechového dreva. Každá hrá iný tón.", WardrobeSlot.Back, 36, 175)
        });

        public static WardrobeItem Find(int accessory)
        {
            foreach (var item in Items) if (item.Accessory == accessory) return item;
            return null;
        }

        public static bool IsOwned(ICollection<string> purchases, int accessory)
        {
            if (accessory == 0) return true;
            var item = Find(accessory);
            return item != null && (item.Cost == 0 ? IsChapterUnlocked(purchases, item) : purchases?.Contains(item.Receipt) == true);
        }

        public static AcademyStoryChapter RequiredChapter(WardrobeItem item)
        {
            if (item?.ChapterId == null) return null;
            foreach (var chapter in AcademyStoryRules.Chapters)
                if (chapter.Id == item.ChapterId) return chapter;
            return null;
        }

        public static bool IsChapterUnlocked(ICollection<string> purchases, WardrobeItem item)
            => item != null && (item.ChapterId == null || AcademyStoryRules.IsComplete(RequiredChapter(item), purchases));

        public static int GetSlot(int appearance, WardrobeSlot slot)
        {
            int index = (int)slot;
            if (index < 0 || index >= SlotItems.Length) return 0;
            var items = SlotItems[index];
            if (!IsCombined(appearance))
            {
                int legacy = Math.Clamp(appearance, 0, LegacyMaxAccessory);
                return Array.IndexOf(items, legacy) >= 0 ? legacy : 0;
            }
            int code = (appearance >> (index * 3)) & 7;
            return code < items.Length ? items[code] : 0;
        }

        public static int WithSlot(int appearance, WardrobeSlot slot, int itemId)
        {
            int index = (int)slot;
            if (index < 0 || index >= SlotItems.Length || Array.IndexOf(SlotItems[index], itemId) < 0)
                return SanitizeAppearance(appearance);
            return EncodeLook(appearance, index, itemId);
        }

        public static int SanitizeAppearance(int appearance) => IsCombined(appearance)
            ? EncodeLook(appearance, -1, 0)
            : Math.Clamp(appearance, 0, LegacyMaxAccessory);

        public static bool IsLookOwned(ICollection<string> purchases, int appearance)
        {
            if (SanitizeAppearance(appearance) != appearance) return false;
            for (int i = 0; i < SlotItems.Length; i++)
                if (!IsOwned(purchases, GetSlot(appearance, (WardrobeSlot)i))) return false;
            return true;
        }

        private static bool IsCombined(int appearance) => appearance >= CombinedMarker && appearance < CombinedMarker * 2;

        private static int EncodeLook(int appearance, int overrideSlot, int overrideItem)
        {
            int encoded = CombinedMarker, count = 0, last = 0;
            for (int i = 0; i < SlotItems.Length; i++)
            {
                int item = i == overrideSlot ? overrideItem : GetSlot(appearance, (WardrobeSlot)i);
                if (item == 0) continue;
                encoded |= Array.IndexOf(SlotItems[i], item) << (i * 3);
                last = item;
                count++;
            }
            // Keep the original wire/save values for their original single-item looks.
            return count <= 1 && last <= LegacyMaxAccessory ? last : encoded;
        }

        /// <summary>Only the first successful purchase debits coins; rejected requests leave both inputs untouched.</summary>
        public static bool TryPurchase(PlayerProgress progress, List<string> purchases, int accessory, out string message)
        {
            var item = Find(accessory);
            if (item == null || item.Cost == 0) { message = "Tento doplnok sa nekupuje."; return false; }
            if (progress == null || purchases == null) { message = "Profil doplnkov ešte nie je pripravený."; return false; }
            if (IsOwned(purchases, accessory)) { message = "Doplnok už máš. Môžeš si ho obliecť bez ďalšej platby."; return false; }
            if (!IsChapterUnlocked(purchases, item))
            {
                message = "Najprv dokonči kapitolu „" + (RequiredChapter(item)?.Title ?? "Príbeh Akadémie") + "“.";
                return false;
            }
            if (progress.Coins < item.Cost) { message = "Na tento doplnok potrebuješ " + item.Cost + " herných mincí."; return false; }
            // Add can fail before any debit; after it succeeds, bounded integer subtraction cannot overflow.
            purchases.Add(item.Receipt);
            progress.Coins -= item.Cost;
            message = "V šatníku máš „" + item.Name + "“.";
            return true;
        }
    }
}
