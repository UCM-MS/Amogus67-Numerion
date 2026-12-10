using Lumen.Core;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        private void AddWildExpeditionJournal()
        {
            var stage = game.CurrentWildExpedition;
            var card = CompactCard(body, Mint);
            CompactLabel(card, $"{WildExpeditionRules.Title} · {game.WildExpeditionCompleted}/{WildExpeditionRules.Stages.Count}", 18, Brass);
            if (stage != null)
            {
                CompactLabel(card, stage.Objective, 24, Ink);
                CompactLabel(card, stage.Briefing, 17, Ink);
            }
            else
            {
                CompactLabel(card, "Mapa výpravy je doplnená", 24, Ink);
                CompactLabel(card, WildExpeditionRules.Stages[WildExpeditionRules.Stages.Count - 1].Finding, 17, Ink);
            }

            if (!game.WildWorldActive)
                CompactButton(card, game.SharedConnected ? "Vstúpiť do spoločnej Divočiny" : "Vyraziť do Divočiny", game.EnterWildWorld, Lime, 18);
            else
                CompactButton(card, stage != null ? "Ukázať trasu na mape" : "Mapa Divočiny", ShowWildWorldMap, Lime, 18);
        }

        internal void ShowWildExpeditionMarker(WildExpeditionStage stage, bool discovered, bool earned)
        {
            Open(stage.Title, stage.Region.ToUpperInvariant());
            FeaturePanel = "WILD-EXPEDITION";
            var card = CompactCard(body, Mint);
            CompactLabel(card, discovered ? stage.Finding : game.WildExpeditionObjective, 20, Ink);
            if (!discovered) CompactLabel(card, "K tomuto zápisu ťa dovedie výprava Za hranicou mapy.", 16, Muted);
            if (earned) CompactLabel(card, $"Zápis pridaný · +{stage.XP} XP · +{stage.Coins} mincí", 16, Brass);
            CompactButton(body, "Pokračovať v prieskume", CloseModal, Lime, 18);
            CompactButton(body, "Denník Divočiny", ShowWildWorld, Lavender, 16);
            ApplyViewportLayout(true);
        }

        private void ShowOriginalWildTrail()
        {
            Open("Stopy severnej žiary", "DIVOČINA");
            FeaturePanel = "WILD-EXPEDITION";
            var stage = game.CurrentWildTrailStage;
            var card = CompactCard(body, Mint);
            CompactLabel(card, $"{game.WildTrailCompleted}/{WildWorldRules.Trail.Count} vyriešených stôp", 18, Brass);
            CompactLabel(card, stage?.Title ?? "Výprava dokončená", 24, Ink);
            CompactLabel(card, stage?.Observation ?? "Gesto Svetlo hviezd nájdeš v zbierke gest.", 17, Ink);
            if (stage != null)
            {
                CompactLabel(card, stage.Encounter.Clue, 16, Ink);
                CompactLabel(card, $"Odmena · {stage.XP} XP · {stage.Coins} mincí", 16, Brass);
            }
            if (!WildWorldRules.CanRecruit(game.Save.Companions))
                CompactButton(card, "Vybrať prvého spoločníka", ShowPets, Lavender, 17);
            CompactButton(body, "Denník Divočiny", ShowWildWorld, Lime, 18);
            ApplyViewportLayout(true);
        }
    }
}
