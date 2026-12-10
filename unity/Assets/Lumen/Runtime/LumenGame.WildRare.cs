using Lumen.Core;
using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class LumenGame
    {
        private RareWildSite[] wildRareSites;

        private void AddWildRareSites()
        {
            wildRareSites ??= AcademyWorld.BuildRareWildSites(wildWorld.Root.transform);
        }

        private void RemoveWildRareSites()
        {
            if (wildRareSites == null) return;
            foreach (var site in wildRareSites)
            {
                site.Hide();
                RegisterWildRareStation(site, false);
            }
        }

        private void AdvanceWildRareSites(Vector3 player, float deltaTime)
        {
            if (wildRareSites == null) return;
            foreach (var site in wildRareSites)
            {
                bool allowed = WildRareRules.CanFind(site.Sighting, Save.Purchases)
                    && !WildCaptureRules.HasCaught(Save.Purchases, site.Sighting.SpeciesId);
                float step = site.Station.transform == wildWorld.EngagedCreature ? 0f : deltaTime;
                RegisterWildRareStation(site, site.Advance(player, step, allowed));
            }
        }

        private void RegisterWildRareStation(RareWildSite site, bool registered)
        {
            if (site.Registered == registered) return;
            site.Registered = registered;
            if (registered) world.Stations.Add(site.Station);
            else world.Stations.Remove(site.Station);
        }

        private bool TryInteractWildRare(InteractiveStation station)
        {
            if (wildRareSites == null) return false;
            foreach (var site in wildRareSites)
            {
                if (site.Station != station) continue;
                if (site.IsWithinReach(PlayerPosition))
                    ShowWildFieldEncounter(site.Sighting.SpeciesId, site.Sighting.SiteName, site.Station.transform,
                        () => site.IsWithinReach(PlayerPosition, .85f), rare: true);
                return true;
            }
            return false;
        }
    }
}
