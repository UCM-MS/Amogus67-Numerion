using System;
using System.Collections.Generic;
using Lumen.Core;
using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        private enum WildAtlasFilter { All, Uncaught, Caught }

        private readonly struct WildAtlasEntry
        {
            public readonly CompanionSpecies Species;
            public readonly string Habitat, Region, Clue;
            public readonly Vector3 Position;
            public readonly WildEncounter Encounter;
            public readonly WildRareSighting Rare;

            public WildAtlasEntry(WildEncounter encounter, Vector3 position)
            {
                Species = encounter.Species;
                Habitat = encounter.Habitat;
                Region = LumenWildMap.Locate(position);
                Clue = encounter.Clue;
                Position = position;
                Encounter = encounter;
                Rare = null;
            }

            public WildAtlasEntry(WildRareSighting rare, Vector3 position)
            {
                Species = rare.Species;
                Habitat = rare.SiteName;
                Region = rare.AreaName;
                Clue = rare.Clue;
                Position = position;
                Encounter = null;
                Rare = rare;
            }
        }

        private WildAtlasEntry? wildAtlasPin;
        private WildFieldSite wildFieldPin;
        private GameSave wildWaypointProfile;
        private WildAtlasEntry? WildAtlasPin => ReferenceEquals(wildWaypointProfile, game.Save) ? wildAtlasPin : null;
        private WildFieldSite WildFieldPin => ReferenceEquals(wildWaypointProfile, game.Save) ? wildFieldPin : null;

        private void ShowWildAtlasFromJournal() => ShowWildAtlas(WildAtlasFilter.All, ShowWildWorld);
        private void ShowWildAtlasFromMap() => ShowWildAtlas(WildAtlasFilter.All, ShowWildWorldMap);

        private static IEnumerable<WildAtlasEntry> WildAtlasEntries()
        {
            for (int index = 0; index < WildWorldRules.Encounters.Count; index++)
                yield return new WildAtlasEntry(WildWorldRules.Encounters[index], AcademyWorld.WildEncounterPosition(index));
            for (int index = 0; index < WildRareRules.Sightings.Count; index++)
                yield return new WildAtlasEntry(WildRareRules.Sightings[index], AcademyWorld.WildRarePosition(index));
        }

        private void ShowWildAtlas(WildAtlasFilter filter, Action back)
        {
            Open("Atlas spoločníkov", "");
            FeaturePanel = "WILD-ATLAS";
            WildAtlasBack(back);
            int total = 0, observed = 0, caught = 0;
            var entries = new List<(WildAtlasEntry Entry, WildAtlasStatus Status)>();
            foreach (var entry in WildAtlasEntries())
            {
                total++;
                string speciesId = entry.Species.Id;
                WildAtlasStatus status = WildAtlasRules.Status(game.Save.Purchases, game.Save.Companions, speciesId);
                if (WildAtlasRules.WasObserved(game.Save.Purchases, speciesId)) observed++;
                bool fieldCaught = status == WildAtlasStatus.Caught;
                if (fieldCaught) caught++;
                if (filter == WildAtlasFilter.All || fieldCaught == (filter == WildAtlasFilter.Caught))
                    entries.Add((entry, status));
            }

            var summary = CompactCard(body, Mint);
            CompactLabel(summary, $"Chytené {caught}/{total} · Pozorované {observed}/{total}", 19, Ink);
            var tabs = CSSRow(body, MinimumTargetSize, true);
            AtlasFilterTab(tabs, "Všetky", WildAtlasFilter.All, filter, back);
            AtlasFilterTab(tabs, "Na odchyt", WildAtlasFilter.Uncaught, filter, back);
            AtlasFilterTab(tabs, "Chytené", WildAtlasFilter.Caught, filter, back);

            RectTransform row = null;
            for (int index = 0; index < entries.Count; index++)
            {
                if (index % 2 == 0) row = CSSRow(body, 56f, true);
                var (entry, status) = entries[index];
                var choice = CompactButton(row, $"{entry.Species.Name}\n{WildAtlasStatusLabel(status)}",
                    () => ShowWildAtlasEntry(entry, filter, back), status == WildAtlasStatus.Caught ? Mint : Lavender, 17);
                SetHeight(choice.GetComponent<RectTransform>(), 56f);
            }
            if (entries.Count == 0)
                CompactLabel(body, filter == WildAtlasFilter.Caught ? "Zatiaľ nemáš žiadny terénny úlovok." : "Všetky náleziská máš zaznamenané.", 18, Ink);
            ApplyViewportLayout(true);
        }

        private void AtlasFilterTab(Transform parent, string text, WildAtlasFilter tab, WildAtlasFilter active, Action back) =>
            CompactButton(parent, text, () => ShowWildAtlas(tab, back), tab == active ? Selected : Lavender, 16);

        private void ShowWildAtlasEntry(WildAtlasEntry entry, WildAtlasFilter filter, Action back)
        {
            Open(entry.Species.Name, "");
            FeaturePanel = "WILD-ATLAS-ENTRY";
            WildAtlasBack(() => ShowWildAtlas(filter, back));
            WildAtlasStatus status = WildAtlasRules.Status(game.Save.Purchases, game.Save.Companions, entry.Species.Id);
            var header = CSSRow(body, 92f, true);
            SetWidth(PetPortrait(header, entry.Species.Id, status == WildAtlasStatus.Unknown, 92f), 92f);
            var details = TextColumn(header);
            CompactLabel(details, WildAtlasStatusLabel(status), 20, Ink);
            CompactLabel(details, entry.Region, 16, Muted);
            CompactLabel(details, entry.Habitat, 20, Ink);
            var clue = CompactCard(body, Mint);
            CompactLabel(clue, entry.Clue, 18, Ink);
            if (entry.Rare != null && !WildRareRules.CanFind(entry.Rare, game.Save.Purchases))
                CompactLabel(clue, $"Vzácny výskyt odomkneš prieskumným zápisom v oblasti {entry.Region}.", 16, Muted);
            if (entry.Encounter?.SpeciesId == "prizma" && WildWorldRules.IsTrailEncounterLocked(game.Save.Purchases, entry.Encounter))
                CompactLabel(clue, "Prizma sa objaví počas výpravy Stopy severnej žiary.", 16, Muted);
            if (WildAtlasPin?.Species.Id == entry.Species.Id)
            {
                if (game.WildWorldActive) CompactButton(body, "Ukázať značku na mape", ShowWildWorldMap, Lime, 18);
                else CompactLabel(body, "Značka je pripravená na ďalšiu výpravu.", 16, Brass);
                CompactButton(body, "Zrušiť značku", () =>
                {
                    ClearWildWaypoint();
                    ShowWildAtlasEntry(entry, filter, back);
                }, Lavender, 16);
            }
            else CompactButton(body, game.WildWorldActive ? "Označiť na mape" : "Označiť pre výpravu",
                () =>
                {
                    ClearWildWaypoint();
                    wildAtlasPin = entry;
                    wildWaypointProfile = game.Save;
                    if (game.WildWorldActive) ShowWildWorldMap();
                    else ShowWildAtlasEntry(entry, filter, back);
                }, Lime, 18);
            ApplyViewportLayout(true);
        }

        private void WildAtlasBack(Action back)
        {
            modalClose.onClick.RemoveAllListeners();
            modalClose.onClick.AddListener(() => { game.Audio?.Click(); back(); });
        }

        private void ClearWildWaypoint()
        {
            wildAtlasPin = null;
            wildFieldPin = null;
            wildWaypointProfile = null;
        }

        private static string WildAtlasStatusLabel(WildAtlasStatus status) => status switch
        {
            WildAtlasStatus.Caught => "Chytený",
            WildAtlasStatus.Owned => "V zbierke",
            WildAtlasStatus.Observed => "Pozorovaný",
            _ => "Neobjavený"
        };
    }
}
