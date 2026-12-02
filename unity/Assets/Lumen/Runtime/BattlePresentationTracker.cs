using System;
using System.Collections.Generic;
using Lumen.Core;

namespace Lumen.Runtime
{
    [Flags]
    public enum BattleVisualCue { None = 0, Strike = 1, Hit = 2, Heal = 4, Guard = 8, Focus = 16, Switch = 32, Defeat = 64, Finish = 128 }

    /// <summary>Read-only comparison of authoritative battle snapshots. Never submits actions or changes a fighter.</summary>
    public sealed class BattlePresentationTracker
    {
        private struct Fighter
        {
            public string Species, Nickname;
            public int HP, MaxHP, Energy, StrikePP, HealPP, FocusPP, Shield;
            public bool Focused;
        }
        private readonly Fighter[,] previous = new Fighter[2, 3];
        private readonly int[] active = new int[2], sizes = new int[2];
        private readonly BattleVisualCue[] cues = new BattleVisualCue[2];
        private readonly int[] hpDelta = new int[2];
        private string id;
        private int round, resolved;
        private bool complete;
        public int EventSerial { get; private set; }
        public int ObservedSnapshots { get; private set; }
        public string BattleId => id;
        public BattleVisualCue Cue(int side) => side >= 0 && side < 2 ? cues[side] : BattleVisualCue.None;
        public int HPDelta(int side) => side >= 0 && side < 2 ? hpDelta[side] : 0;
        public string Species(int side) => id != null && side >= 0 && side < 2 ? previous[side, active[side]].Species : "";
        public int CurrentHP(int side) => id != null && side >= 0 && side < 2 ? previous[side, active[side]].HP : 0;
        public string Summary { get; private set; } = "Obaja tréneri vyberajú ťah súčasne.";

        public bool Observe(PetBattleState state)
        {
            if (!PetBattleRules.IsValidState(state)) return false;
            if (!string.Equals(id, state.Id, StringComparison.Ordinal))
            {
                id = state.Id; Array.Clear(cues, 0, cues.Length); Array.Clear(hpDelta, 0, hpDelta.Length);
                Summary = state.Complete ? "Súboj je ukončený." : "Obaja tréneri vyberajú ťah súčasne.";
                Capture(state); return false;
            }
            // A delayed HTTP poll must not rewind a more recent resolved presentation.
            if (state.RoundsResolved < resolved || state.Round < round) return false;
            bool advanced = state.RoundsResolved > resolved, finished = state.Complete && !complete;
            if (!advanced && !finished) { if (!SameFighters(state)) Capture(state); return false; }
            bool contiguous = state.RoundsResolved == resolved + 1;
            Array.Clear(cues, 0, cues.Length); Array.Clear(hpDelta, 0, hpDelta.Length);
            for (int side = 0; side < 2; side++)
            {
                var team = state.Teams[side]; int oldSlot = active[side];
                if (oldSlot >= team.Pets.Length) continue;
                Fighter old = previous[side, oldSlot]; var after = team.Pets[oldSlot];
                for (int slot = 0; slot < Math.Min(sizes[side], team.Pets.Length); slot++)
                    if (previous[side, slot].Species == team.Pets[slot].SpeciesId) hpDelta[side] += team.Pets[slot].HP - previous[side, slot].HP;
                if (team.Active != oldSlot || old.Species != team.Fighter.SpeciesId) cues[side] |= BattleVisualCue.Switch;
                if (old.HP > 0 && after.HP == 0) cues[side] |= BattleVisualCue.Defeat;
                if (hpDelta[side] < 0) cues[side] |= BattleVisualCue.Hit;
                if (hpDelta[side] > 0) cues[side] |= BattleVisualCue.Heal;
                if (advanced && contiguous && after.SpeciesId == old.Species)
                {
                    if (after.StrikePP < old.StrikePP || UniqueLog(state, side, old.Nickname, " používa rýchly výpad:")) cues[side] |= BattleVisualCue.Strike;
                    if (after.HealPP < old.HealPP) cues[side] |= BattleVisualCue.Heal;
                    if (after.FocusPP < old.FocusPP) cues[side] |= BattleVisualCue.Focus;
                    if (after.Shield > old.Shield || UniqueLog(state, side, old.Nickname, " vytvára ochranný štít")) cues[side] |= BattleVisualCue.Guard;
                }
                if (finished) cues[side] |= BattleVisualCue.Finish;
            }
            // Positive HP changes can be cancelled by a hit in the same round; attack attribution
            // therefore uses spent PP or an unambiguous actual log, not a guessed damage formula.
            Summary = state.Log != null && state.Log.Length > 0 ? state.Log[state.Log.Length - 1] : "Kolo bolo vyhodnotené.";
            EventSerial++; Capture(state); return true;
        }

        private bool UniqueLog(PetBattleState state, int side, string nickname, string suffix)
        {
            if (string.IsNullOrEmpty(nickname) || state.Log == null) return false;
            Fighter other = previous[1 - side, active[1 - side]];
            if (string.Equals(other.Nickname, nickname, StringComparison.Ordinal)) return false;
            string prefix = nickname + suffix;
            foreach (string line in state.Log) if (line != null && line.StartsWith(prefix, StringComparison.Ordinal)) return true;
            return false;
        }
        private void Capture(PetBattleState state)
        {
            round = state.Round; resolved = state.RoundsResolved; complete = state.Complete; ObservedSnapshots++;
            for (int side = 0; side < 2; side++)
            {
                var team = state.Teams[side]; active[side] = team.Active; sizes[side] = team.Pets.Length;
                for (int slot = 0; slot < team.Pets.Length; slot++)
                {
                    var pet = team.Pets[slot]; previous[side, slot] = new Fighter { Species = pet.SpeciesId, Nickname = pet.Nickname,
                        HP = pet.HP, MaxHP = pet.MaxHP, Energy = pet.Energy, StrikePP = pet.StrikePP, HealPP = pet.HealPP,
                        FocusPP = pet.FocusPP, Shield = pet.Shield, Focused = pet.Focused };
                }
            }
        }
        private bool SameFighters(PetBattleState state)
        {
            for (int side = 0; side < 2; side++)
            {
                var team = state.Teams[side];
                if (team.Active != active[side] || team.Pets.Length != sizes[side]) return false;
                for (int slot = 0; slot < team.Pets.Length; slot++)
                {
                    Fighter old = previous[side, slot]; var pet = team.Pets[slot];
                    if (old.Species != pet.SpeciesId || old.Nickname != pet.Nickname || old.HP != pet.HP || old.MaxHP != pet.MaxHP || old.Energy != pet.Energy
                        || old.StrikePP != pet.StrikePP || old.HealPP != pet.HealPP || old.FocusPP != pet.FocusPP || old.Shield != pet.Shield || old.Focused != pet.Focused) return false;
                }
            }
            return true;
        }
    }

    public static class BattleArenaLayout
    {
        /// <summary>The teaching surface takes priority over decorative 3D, especially on phones and short windows.</summary>
        public static float PreviewCssHeight(float width, float height, bool question)
        {
            if (!float.IsFinite(width) || !float.IsFinite(height) || width < 620 || height < 560 || question && height < 960) return 0;
            return question ? 100 : height >= 840 ? 164 : 112;
        }
    }
}
