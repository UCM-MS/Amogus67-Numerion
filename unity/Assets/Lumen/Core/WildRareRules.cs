using System;
using System.Collections.Generic;
using System.Linq;

namespace Lumen.Core
{
    public sealed class WildRareSighting
    {
        public string SpeciesId { get; }
        public string AreaName { get; }
        public string SiteName { get; }
        public string Clue { get; }
        public string Milestone { get; }
        public CompanionSpecies Species => CompanionRules.Find(SpeciesId);

        internal WildRareSighting(string speciesId, string areaName, string siteName, string clue, string milestone)
        {
            SpeciesId = speciesId;
            AreaName = areaName;
            SiteName = siteName;
            Clue = clue;
            Milestone = milestone;
        }
    }

    public static class WildRareRules
    {
        public static readonly IReadOnlyList<WildRareSighting> Sightings = Array.AsReadOnly(new[]
        {
            new WildRareSighting("bolt", "Hmlistý les", "Svetlé jazierko",
                "Od lesného pozorovacieho bodu sa vydaj na západ. Pri svetlom jazierku hľadaj tyrkysový signál.",
                WildExpeditionRules.Receipt("forest")),
            new WildRareSighting("astra", "Krištáľová kotlina", "Hviezdna vyhliadka",
                "Od kryštálových značiek pokračuj na severozápad. Nad fialovými skalami hľadaj zlatú hviezdu.",
                WildExpeditionRules.Receipt("basin"))
        });

        public static bool CanFind(WildRareSighting sighting, IReadOnlyCollection<string> purchases) =>
            sighting != null && purchases != null && purchases.Contains(sighting.Milestone);

        public static bool ShouldEmerge(bool alreadyPresent, float horizontalDistanceSquared, float heightDifference) =>
            Math.Abs(heightDifference) < 2.6f && horizontalDistanceSquared <= (alreadyPresent ? 196f : 81f);
    }
}
