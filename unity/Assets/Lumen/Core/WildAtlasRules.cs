using System.Collections.Generic;
using System.Linq;

namespace Lumen.Core
{
    public enum WildAtlasStatus
    {
        Unknown,
        Observed,
        Owned,
        Caught
    }

    public static class WildAtlasRules
    {
        private static string Sighting(string speciesId) => "wild-seen:" + speciesId;

        public static bool RecordSighting(List<string> receipts, string speciesId)
        {
            if (receipts == null || CompanionRules.Find(speciesId) == null
                || WasObserved(receipts, speciesId)) return false;
            receipts.Add(Sighting(speciesId));
            return true;
        }

        public static bool WasObserved(IReadOnlyCollection<string> receipts, string speciesId) =>
            WildCaptureRules.HasCaught(receipts, speciesId) || receipts?.Contains(Sighting(speciesId)) == true;

        public static WildAtlasStatus Status(IReadOnlyCollection<string> receipts, CompanionCollection collection, string speciesId)
        {
            if (WildCaptureRules.HasCaught(receipts, speciesId)) return WildAtlasStatus.Caught;
            if (collection?.Owned?.Any(pet => pet?.SpeciesId == speciesId) == true) return WildAtlasStatus.Owned;
            return WasObserved(receipts, speciesId) ? WildAtlasStatus.Observed : WildAtlasStatus.Unknown;
        }
    }
}
