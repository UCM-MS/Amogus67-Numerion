using System;
using System.Collections.Generic;
using System.Globalization;
using Lumen.Core;

namespace Lumen.Runtime
{
    internal readonly struct ArtifactReveal
    {
        internal readonly string Receipt;
        internal readonly ArtifactItem Item;
        internal readonly int Dust;
        internal readonly bool Purchased;

        internal ArtifactReveal(string receipt, ArtifactItem item, int dust, bool purchased = false)
        {
            Receipt = receipt;
            Item = item;
            Dust = dust;
            Purchased = purchased;
        }
    }

    public sealed partial class LumenGame
    {
        private const string ArtifactRevealPrefix = "artifact-reveal:";
        private const string ExplorerRevealPrefix = ArtifactRevealPrefix + "market:";

        internal ArtifactChestPurchase BuyExplorerChest(Guid transaction, out string reveal)
        {
            reveal = null;
            if (Save?.HasCreatedProfile != true || !IsAtAcademyShop) return ArtifactChestPurchase.Unavailable;
            var status = ArtifactRules.BuyExplorerChest(Save.Artifacts, Save.Profile?.Progress, transaction, out var drop);
            if (status != ArtifactChestPurchase.Success) return status;
            reveal = RememberArtifactReward(drop, purchased: true);
            ProfileStore.Save(Save);
            return status;
        }

        private string RememberArtifactReward(ArtifactDrop drop, bool purchased = false)
        {
            Save.Purchases ??= new List<string>();
            // A legacy or retired artifact can leave a reveal receipt behind after its item is removed.
            // Clear only this feature's obsolete receipts. The award itself remains in ArtifactRules.
            Save.Purchases.RemoveAll(receipt =>
                receipt != null && receipt.StartsWith(ArtifactRevealPrefix, StringComparison.Ordinal)
                && !TryReadArtifactReward(receipt, out _));

            string outcome = drop.Item != null
                ? drop.Item.Id
                : "dust:" + Save.Artifacts.DropSequence.ToString(CultureInfo.InvariantCulture)
                    + ":" + drop.Dust.ToString(CultureInfo.InvariantCulture);
            string pending = (purchased ? ExplorerRevealPrefix : ArtifactRevealPrefix) + outcome;
            if (!Save.Purchases.Contains(pending)) Save.Purchases.Add(pending);
            return pending;
        }

        internal int PendingArtifactRewards(out ArtifactReveal next, bool purchasedOnly = false)
        {
            int count = 0;
            next = default;
            if (Save?.Purchases == null) return count;
            foreach (string receipt in Save.Purchases)
            {
                if (!TryReadArtifactReward(receipt, out ArtifactReveal reward) || (purchasedOnly && !reward.Purchased)) continue;
                if (count == 0) next = reward;
                count++;
            }
            return count;
        }

        internal bool OpenArtifactReward(string receipt)
        {
            if (!TryReadArtifactReward(receipt, out _) || !Save.Purchases.Remove(receipt)) return false;
            // Opening acknowledges a view of the already saved result.
            ProfileStore.Save(Save);
            return true;
        }

        internal bool PendingArtifactReward(string receipt, out ArtifactReveal reward)
        {
            reward = default;
            return Save?.Purchases?.Contains(receipt) == true && TryReadArtifactReward(receipt, out reward);
        }

        internal HashSet<string> PendingExplorerChestItems()
        {
            var items = new HashSet<string>(StringComparer.Ordinal);
            if (Save?.Purchases == null) return items;
            foreach (string receipt in Save.Purchases)
                if (receipt?.StartsWith(ExplorerRevealPrefix, StringComparison.Ordinal) == true)
                    items.Add(receipt.Substring(ExplorerRevealPrefix.Length));
            return items;
        }

        private bool TryReadArtifactReward(string receipt, out ArtifactReveal result)
        {
            result = default;
            if (receipt == null || !receipt.StartsWith(ArtifactRevealPrefix, StringComparison.Ordinal)) return false;
            bool purchased = receipt.StartsWith(ExplorerRevealPrefix, StringComparison.Ordinal);
            string outcome = receipt.Substring((purchased ? ExplorerRevealPrefix : ArtifactRevealPrefix).Length);
            if (!purchased && outcome.StartsWith("dust:", StringComparison.Ordinal))
            {
                int separator = outcome.LastIndexOf(':');
                if (separator <= 4 || !int.TryParse(outcome.Substring(separator + 1), NumberStyles.None,
                        CultureInfo.InvariantCulture, out int dust) || dust < 1 || dust > 18) return false;
                result = new ArtifactReveal(receipt, null, dust);
                return true;
            }

            var item = Save?.Artifacts?.Items?.Find(entry => entry != null && entry.Id == outcome);
            if (item == null) return false;
            result = new ArtifactReveal(receipt, item, 2, purchased);
            return true;
        }
    }
}
