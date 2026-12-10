using System;
using Lumen.Core;
using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class LumenGame
    {
        private InteractiveStation[] wildExpeditionMarkers;

        internal int WildExpeditionCompleted => WildExpeditionRules.Completed(Save?.Purchases);
        internal WildExpeditionStage CurrentWildExpedition
        {
            get
            {
                int completed = WildExpeditionCompleted;
                return completed < WildExpeditionRules.Stages.Count ? WildExpeditionRules.Stages[completed] : null;
            }
        }
        internal string WildExpeditionObjective => CurrentWildExpedition?.Objective ?? "";
        internal string WildExpeditionRegion => CurrentWildExpedition?.Region ?? "";

        internal Vector3? WildExpeditionDestination
        {
            get
            {
                if (!WildWorldActive) return null;
                int step = WildExpeditionCompleted;
                if (step >= WildExpeditionRules.Stages.Count) return null;
                if (step != WildExpeditionRules.CatchStep) return AcademyWorld.WildExpeditionMarkerPosition(step);
                int target = WildExpeditionRules.CaptureTarget(Save.Purchases, Save.Companions);
                return target < 0 ? (Vector3?)null : AcademyWorld.WildEncounterPosition(target);
            }
        }

        private void AddWildExpeditionMarkers()
        {
            wildExpeditionMarkers ??= AcademyWorld.BuildWildExpeditionMarkers(wildWorld.Root.transform);
            foreach (var marker in wildExpeditionMarkers)
                if (marker) world.Stations.Add(marker);
        }

        private void RemoveWildExpeditionMarkers()
        {
            if (wildExpeditionMarkers == null) return;
            foreach (var marker in wildExpeditionMarkers)
                if (marker) world.Stations.Remove(marker);
        }

        private void CheckWildExpeditionCatch()
        {
            if (ModalOpen || PhotoMode || RaceActive || PulseArenaActive ||
                WildExpeditionCompleted != WildExpeditionRules.CatchStep ||
                WildExpeditionRules.CaptureTarget(Save.Purchases, Save.Companions) >= 0) return;
            var stage = WildExpeditionRules.Stages[WildExpeditionRules.CatchStep];
            ApplyProgressReward(stage.Receipt, stage.XP, stage.Coins, 0);
            Notify("Prvý úlovok zapísaný. Teraz pokračuj do Hmlistého lesa.");
        }

        private bool TryInteractWildExpeditionMarker(InteractiveStation target)
        {
            if (wildExpeditionMarkers == null) return false;
            int step = Array.IndexOf(wildExpeditionMarkers, target);
            if (step < 0) return false;
            if (RaceActive || PulseArenaActive || PhotoMode ||
                (PlayerPosition - target.transform.position).sqrMagnitude > target.InteractionRadius * target.InteractionRadius)
                return true;

            var stage = WildExpeditionRules.Stages[step];
            int completed = WildExpeditionCompleted;
            bool earned = step == completed;
            if (earned)
            {
                ApplyProgressReward(stage.Receipt, stage.XP, stage.Coins, 0);
                Audio?.PlayWildDiscoveryCue(step == 0 ? 0 : step == 2 ? 1 : 2);
            }
            Hud.ShowWildExpeditionMarker(stage, step <= completed, earned);
            return true;
        }
    }
}
