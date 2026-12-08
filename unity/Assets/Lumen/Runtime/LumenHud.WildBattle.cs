using System;
using Lumen.Core;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        internal const string WildFieldPanel = "WILD-FIELD-ENCOUNTER";

        internal void ShowWildFieldMenu(CompanionSpecies species, string habitat, bool rare, Action capture, Action battle)
        {
            Open(species.Name, "");
            FeaturePanel = WildFieldPanel;
            var identity = CSSRow(body, 0, true);
            SetWidth(PetPortrait(identity, species.Id, false, 70), 70);
            var description = TextColumn(identity);
            CompactLabel(description, habitat, 18, Ink);
            if (rare) CompactLabel(description, "Vzácne stretnutie", 16, Brass);
            CompactButton(body, "Chytiť spoločníka", capture, Lime, 18);
            AddWildBattleEntry(body, battle);
            ApplyViewportLayout(true);
        }

        private void AddWildBattleEntry(Transform parent, Action fight)
        {
            if (game.CanFightWild)
                CompactButton(parent, "Bojovať pred odchytom", fight, Lavender, 17);
            else
                CompactLabel(parent, "Na súboj potrebuješ aktívneho spoločníka.", 15, Muted);
        }

        internal void ShowWildBattle()
        {
            var state = game.WildBattleState;
            if (!PetBattleRules.IsValidState(state)) { CloseModal(); return; }

            rebuildingBattleFrame = true;
            try { Open("Divoký súboj · " + state.Teams[1].Fighter.Nickname, ""); }
            finally { rebuildingBattleFrame = false; }
            FeaturePanel = LumenGame.WildBattlePanel;
            windowKind = WindowKind.Battle;

            bool answering = game.WildBattleQuestion != null;
            BuildBattleFrame(body, state, 0, state.Complete ? "SÚBOJ UKONČENÝ" : answering ? "VYRIEŠ ÚLOHU" : "VYBER ŤAH");
            bool playing = IsBattlePlaybackBusy(state.Id);
            if (game.CanCaptureFromWildBattle)
            {
                CompactLabel(body, "Spoločník je oslabený. Zóna hodu je širšia.", 17, Ink);
                var capture = CompactButton(body, "Hodiť kapsulu", game.CaptureFromWildBattle, Lime, 18);
                capture.interactable = !playing;
            }
            else if (state.Complete)
                CompactLabel(body, "Tvoj spoločník si potrebuje oddýchnuť. Pri ďalšom stretnutí môžeš skúsiť priamy odchyt.", 17, Ink);
            else if (state.Round == 1 && !answering)
                CompactLabel(body, "Zníž zdravie divokého spoločníka na " + WildCaptureRules.WeakeningPercent + " % a hoď kapsulu.", 16, Muted);

            if (!state.Complete && answering)
            {
                BuildBattleQuestionContent(body, game.WildBattleQuestion,
                    PetBattleRules.MoveLabel(game.WildBattleMove, state.Teams[0].Fighter.SpeciesId), SubmitWildBattleAnswerFromUI);
                CompactButton(body, "Zmeniť ťah", () => { game.CancelWildBattleQuestion(); ShowWildBattle(); }, Lavender, 16);
            }
            else if (!state.Complete)
                BuildBattleActions(body, state, 0, game.ChooseWildBattleMove);

            if (!answering && !string.IsNullOrEmpty(game.WildBattleExplanation))
                CompactLabel(body, game.WildBattleExplanation, 16, Muted);
            CompactButton(body, "Späť k stretnutiu", game.ReturnFromWildBattle, Lavender, 16);
            ApplyViewportLayout(true);
            RefreshBattleViewport();
        }

        private void SubmitWildBattleAnswerFromUI(int option)
        {
            game.SubmitWildBattleAnswer(option);
            if (game.WildBattleQuestion != null && body)
                foreach (var button in body.GetComponentsInChildren<UnityEngine.UI.Button>())
                    if (button.name.StartsWith("Answer ", StringComparison.Ordinal)) button.interactable = true;
        }
    }
}
