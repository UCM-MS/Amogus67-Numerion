using System;
using Lumen.Core;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class LumenGame
    {
        internal const string WildBattlePanel = "WILD-BATTLE";
        private FieldCapture wildBattleEncounter;
        private Transform weakenedCreature;
        private int wildBattleSequence;

        internal PetBattleState WildBattleState { get; private set; }
        internal Question WildBattleQuestion { get; private set; }
        internal PetBattleActionKind WildBattleMove { get; private set; }
        internal string WildBattleExplanation { get; private set; } = "";
        internal bool CanFightWild => Save?.Companions?.Equipped != null;
        internal bool CanCaptureFromWildBattle => WildCaptureRules.IsWeakened(WildBattleState)
            && wildBattleEncounter != null && CanFieldCatch(wildBattleEncounter.SpeciesId);
        internal WildBattleBiome CurrentWildBattleBiome { get; private set; }

        internal void BeginOrdinaryWildBattle(WildEncounter encounter)
        {
            if (OrdinaryWildCapture(encounter) is FieldCapture field) BeginWildBattle(field);
        }

        private void BeginWildBattle(FieldCapture field)
        {
            if (!CanThrowWildCapsule(field) || capsuleInFlight) return;
            if (!CanFightWild)
            {
                Notify("Na súboj potrebuješ aktívneho spoločníka. Môžeš ho najprv chytiť kapsulou.");
                return;
            }
            if (Online?.Battle?.status == "active")
            {
                Notify("Najprv dokonči prebiehajúci duel.");
                return;
            }

            var equipped = Save.Companions.Equipped;
            wildBattleSequence = wildBattleSequence == int.MaxValue ? 1 : wildBattleSequence + 1;
            var state = WildCaptureRules.CreateBattle(equipped, field.SpeciesId,
                "wild-field-" + wildBattleSequence, wildBattleSequence);
            if (!PetBattleRules.IsValidState(state)) return;

            var bonus = ArtifactRules.Bonus(Save.Artifacts, equipped.SpeciesId);
            PetBattleRules.SetLoadoutBonus(state, 0, 0, bonus.HP, bonus.Attack);
            wildBattleEncounter = field;
            WildBattleState = state;
            CurrentWildBattleBiome = LumenBattlePresentation.BiomeAt(field.Creature.position);
            WildBattleQuestion = null;
            WildBattleExplanation = "";
            pendingWildEncounter = null;
            pendingWildQuestion = null;
            Hud.ShowWildBattle();
        }

        internal void ChooseWildBattleMove(PetBattleActionKind kind, int slot)
        {
            if (!ValidateWildBattleInput() || WildBattleQuestion != null) return;
            var state = WildBattleState;
            if (!PetBattleRules.CanUse(state, 0, kind, slot)) return;

            WildBattleMove = kind;
            WildBattleExplanation = "";
            if (!PetBattleRules.RequiresAnswer(kind))
            {
                ResolveWildBattleTurn(false, -1, slot);
                return;
            }

            var topic = PetBattleRules.GetTopicAffinity(state.Teams[0].Fighter.SpeciesId);
            WildBattleQuestion = Learning.BeginQuestion(Profile, topic, DateTime.UtcNow, true);
            if (WildBattleQuestion != null) Hud.ShowWildBattle();
            else Notify("Úloha nie je dostupná. Môžeš použiť rýchly výpad.");
        }

        internal void SubmitWildBattleAnswer(int option)
        {
            if (!ValidateWildBattleInput() || WildBattleQuestion is not Question question ||
                option < 0 || option >= question.Options.Length) return;

            var result = Learning.SubmitAnswer(Profile, question.Id, option, DateTime.UtcNow);
            if (!result.Accepted) { Notify(result.Error); return; }
            CurrentSubject = question.Subject;
            WildBattleExplanation = (result.Correct ? "Správne. " : "Správne riešenie: " + question.Options[result.CorrectOption] + ". ")
                + result.Explanation;
            RewardCompanionAnswer(result);
            ProfileStore.Save(Save);
            WildBattleQuestion = null;
            ResolveWildBattleTurn(result.Correct, (int)question.Subject);
        }

        internal void CancelWildBattleQuestion() => WildBattleQuestion = null;

        private void ResolveWildBattleTurn(bool correct, int topic, int slot = 0)
        {
            var state = WildBattleState;
            int round = state.Round;
            var response = WildCaptureRules.ChooseWildMove(state, wildBattleEncounter.Rare);
            if (response == null) return;

            var command = new PetBattleCommand
            {
                Kind = WildBattleMove,
                TargetSlot = slot,
                Correct = correct,
                Topic = topic,
                ActionId = PetBattleRules.ActionId(state, 0)
            };
            if (!PetBattleRules.Submit(state, 0, round, command).Accepted) return;
            PetBattleRules.Submit(state, 1, round, response);
            Hud.ShowWildBattle();
        }

        private bool ValidateWildBattleInput()
        {
            if (wildBattleEncounter == null || WildBattleState == null || WildBattleState.Complete ||
                Hud.FeaturePanel != WildBattlePanel || Hud.IsBattlePlaybackBusy(WildBattleState.Id)) return false;
            if (CanThrowWildCapsule(wildBattleEncounter)) return true;

            LeaveWildBattle(false);
            Hud.CloseModal();
            Notify("Divoký spoločník sa vzdialil. Priblíž sa a skús to znova.");
            return false;
        }

        internal void CaptureFromWildBattle()
        {
            if (!CanCaptureFromWildBattle || Hud.IsBattlePlaybackBusy(WildBattleState.Id)) return;

            var field = wildBattleEncounter;
            LeaveWildBattle(true);
            OpenWildCapture(field);
        }

        internal void ReturnFromWildBattle()
        {
            var field = wildBattleEncounter;
            LeaveWildBattle(true);
            if (field == null || !CanThrowWildCapsule(field)) { Hud.CloseModal(); return; }
            if (field.Reopen != null) field.Reopen();
            else ShowWildFieldMenu(field);
        }

        internal void CancelWildBattle() => LeaveWildBattle(true);

        private void LeaveWildBattle(bool rememberWeakening)
        {
            if (rememberWeakening && CanCaptureFromWildBattle && CanThrowWildCapsule(wildBattleEncounter))
                weakenedCreature = wildBattleEncounter.Creature;
            wildBattleEncounter = null;
            WildBattleState = null;
            WildBattleQuestion = null;
            WildBattleExplanation = "";
            CurrentWildBattleBiome = default;
        }
    }
}
