using System;
using System.Collections.Generic;

namespace Lumen.Core
{
    public enum EmoteOfferState { Unavailable, Owned, QuestReward, LevelRequired, CoinsRequired, Available }

    public sealed class AcademyEmoteOffer
    {
        internal AcademyEmoteOffer(string id, string description, int level, int coins, bool rare = false, bool questReward = false)
        { Id = id; Description = description; Level = level; Coins = coins; Rare = rare; QuestReward = questReward; }

        public string Id { get; }
        public string Description { get; }
        public int Level { get; }
        public int Coins { get; }
        public bool Rare { get; }
        public bool QuestReward { get; }
        internal string Receipt => "academy-emote.v1:" + Id;
    }

    public static class AcademyUnlocks
    {
        public const string WildQuestEmote = "starlight";
        public const string GalleryExclusiveEmote = "orbit";
        public static IReadOnlyList<AcademyEmoteOffer> Emotes { get; } = Array.AsReadOnly(new[]
        {
            new AcademyEmoteOffer("victory", "Tri víťazné gestá zakončené pózou.", 1, 55),
            new AcademyEmoteOffer("drumroll", "Zahraj krátke sólo na neviditeľných bicích.", 2, 85),
            new AcademyEmoteOffer(WildQuestEmote, "Pošli pozdrav hviezdam, ktoré ťa viedli Divočinou.", 1, 0, rare: true, questReward: true),
            new AcademyEmoteOffer(GalleryExclusiveEmote, "Tanečný krok s otočkou a vlastným rytmom.", 4, 165, rare: true),
            new AcademyEmoteOffer("field-flute", "Zahraj melódiu na drevenej píšťale z Divočiny.", 1, 70),
            new AcademyEmoteOffer("copper-step", "Vyťukaj rytmus pätami a zakonči ho dvojitým dupnutím.", 2, 105),
            new AcademyEmoteOffer("star-sketch", "Nakresli súhvezdie tromi ťahmi.", 3, 132),
            new AcademyEmoteOffer("portal-groove", "Preskoč pomyselný portál a otoč sa do synkopovaného rytmu.", 4, 185, rare: true)
        });

        public static IReadOnlyList<int> MilestoneAccessories { get; } = Array.AsReadOnly(new[] { 10, 12, 13 });

        public static AcademyEmoteOffer FindEmote(string id)
        {
            foreach (var offer in Emotes)
                if (offer.Id == id) return offer;
            return null;
        }

        public static bool OwnsEmote(ICollection<string> purchases, string id)
        {
            var offer = FindEmote(id);
            return offer != null && purchases != null && purchases.Contains(offer.Receipt);
        }

        public static EmoteOfferState GetEmoteState(PlayerProgress progress, ICollection<string> purchases, string id)
        {
            var offer = FindEmote(id);
            if (offer == null || progress == null || purchases == null) return EmoteOfferState.Unavailable;
            if (purchases.Contains(offer.Receipt)) return EmoteOfferState.Owned;
            if (offer.QuestReward) return EmoteOfferState.QuestReward;
            if (progress.Level < offer.Level) return EmoteOfferState.LevelRequired;
            return progress.Coins < offer.Coins ? EmoteOfferState.CoinsRequired : EmoteOfferState.Available;
        }

        public static bool TryBuyEmote(PlayerProgress progress, List<string> purchases, string id)
        {
            if (GetEmoteState(progress, purchases, id) != EmoteOfferState.Available) return false;
            var offer = FindEmote(id);
            purchases.Add(offer.Receipt);
            progress.Coins -= offer.Coins;
            return true;
        }

        public static bool GrantEmote(List<string> purchases, string id)
        {
            var offer = FindEmote(id);
            if (offer == null || !offer.QuestReward || purchases == null || purchases.Contains(offer.Receipt)) return false;
            purchases.Add(offer.Receipt);
            return true;
        }

        public static int MilestoneLevel(int accessory) => accessory switch
        {
            10 => 2,
            12 => 4,
            13 => 7,
            _ => 0
        };

        public static bool TryClaimAccessory(PlayerProgress progress, List<string> purchases, int accessory)
        {
            int level = MilestoneLevel(accessory);
            var item = WardrobeCatalog.Find(accessory);
            if (level == 0 || item == null || progress == null || purchases == null || progress.Level < level
                || WardrobeCatalog.IsOwned(purchases, accessory)) return false;
            purchases.Add(item.Receipt);
            return true;
        }
    }
}
