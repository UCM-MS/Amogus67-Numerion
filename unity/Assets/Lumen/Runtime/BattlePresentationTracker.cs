using System;
using System.Collections.Generic;
using Lumen.Core;

namespace Lumen.Runtime
{
    [Flags]
    public enum BattleVisualCue { None = 0, Strike = 1, Hit = 2, Heal = 4, Guard = 8, Focus = 16, Switch = 32, Defeat = 64, Finish = 128, ShieldBlock = 256, ShieldBreak = 512 }

    /// <summary>One shared presentation timeline: anticipation, travel, contact and recovery. No rule time is delayed.</summary>
    public static class BattleVisualTiming
    {
        public const float Release = .16f;
        public const float Impact = .42f;
        public const float Recovery = .88f;
        public const float NumberEnd = 1.55f;
    }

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
        private readonly int[] hpDelta = new int[2], hpBeforeRound = new int[2];
        private readonly string[] actingSpecies = new string[2];
        private string id;
        private int round, resolved;
        private bool complete;
        public int EventSerial { get; private set; }
        public int ObservedSnapshots { get; private set; }
        public string BattleId => id;
        internal int ResolvedRounds => resolved;
        public BattleVisualCue Cue(int side) => side >= 0 && side < 2 ? cues[side] : BattleVisualCue.None;
        public int HPDelta(int side) => side >= 0 && side < 2 ? hpDelta[side] : 0;
        public string Species(int side) => id != null && side >= 0 && side < 2 ? previous[side, active[side]].Species : "";
        public int CurrentHP(int side) => id != null && side >= 0 && side < 2 ? previous[side, active[side]].HP : 0;
        public int MaximumHP(int side) => id != null && side >= 0 && side < 2 ? previous[side, active[side]].MaxHP : 1;
        /// <summary>The same active pet's pre-round HP. Incoming replacements deliberately start at their own actual HP.</summary>
        public int HPBeforeRound(int side) => side >= 0 && side < 2 ? hpBeforeRound[side] : 0;
        public string ActingSpecies(int side) => side >= 0 && side < 2 ? actingSpecies[side] ?? Species(side) : "";
        public string Summary { get; private set; } = "Obaja tréneri vyberajú ťah súčasne.";

        public bool Observe(PetBattleState state)
        {
            if (!PetBattleRules.IsValidState(state)) return false;
            if (!string.Equals(id, state.Id, StringComparison.Ordinal))
            {
                id = state.Id; Array.Clear(cues, 0, cues.Length); Array.Clear(hpDelta, 0, hpDelta.Length);
                Summary = state.Complete ? "Súboj je ukončený."
                    : state.Id.StartsWith("wild-field-", StringComparison.Ordinal) && state.Log?.Length > 0
                        ? state.Log[0]
                        : "Obaja tréneri vyberajú ťah súčasne.";
                Capture(state); for (int side = 0; side < 2; side++) { hpBeforeRound[side] = CurrentHP(side); actingSpecies[side] = Species(side); } return false;
            }
            // A delayed HTTP poll must not rewind a more recent resolved presentation.
            if (state.RoundsResolved < resolved || state.Round < round) return false;
            bool advanced = state.RoundsResolved > resolved, finished = state.Complete && !complete;
            if (!advanced && !finished)
            {
                if (!SameFighters(state)) { Capture(state); for (int side = 0; side < 2; side++) { hpBeforeRound[side] = CurrentHP(side); actingSpecies[side] = Species(side); } }
                return false;
            }
            bool contiguous = state.RoundsResolved == resolved + 1;
            Array.Clear(cues, 0, cues.Length); Array.Clear(hpDelta, 0, hpDelta.Length);
            for (int side = 0; side < 2; side++)
            {
                var team = state.Teams[side]; int oldSlot = active[side];
                if (oldSlot >= team.Pets.Length) continue;
                Fighter old = previous[side, oldSlot]; var after = team.Pets[oldSlot]; actingSpecies[side] = old.Species;
                hpBeforeRound[side] = team.Active == oldSlot && old.Species == team.Fighter.SpeciesId ? old.HP : team.Fighter.HP;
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
            if (advanced && contiguous)
                for (int side = 0; side < 2; side++)
                {
                    bool guarded = (cues[side] & BattleVisualCue.Guard) != 0;
                    bool incomingAttack = (cues[1 - side] & BattleVisualCue.Strike) != 0;
                    bool samePet = (cues[side] & BattleVisualCue.Switch) == 0;
                    // Guard and heal are mutually exclusive in one resolved round. A confirmed incoming attack
                    // plus that defender's net HP therefore distinguishes a full block from a pierced shield.
                    // Ambiguous nicknames/skipped rounds never guess that contact happened.
                    if (guarded && incomingAttack && samePet && hpDelta[side] <= 0)
                        cues[side] |= hpDelta[side] == 0 ? BattleVisualCue.ShieldBlock : BattleVisualCue.ShieldBreak;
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
        public const int DesktopTargetWidth = 1600, DesktopTargetHeight = 768;
        public const int TouchTargetWidth = 960, TouchTargetHeight = 480;

        /// <summary>Use physical canvas pixels, then cap the target without distorting the view's aspect.</summary>
        public static (int width, int height) TargetPixels(float width, float height, float canvasScale, bool touch)
        {
            if (!float.IsFinite(width) || !float.IsFinite(height) || width <= 0 || height <= 0) return (0, 0);
            int maxWidth = touch ? TouchTargetWidth : DesktopTargetWidth;
            int maxHeight = touch ? TouchTargetHeight : DesktopTargetHeight;
            float density = float.IsFinite(canvasScale) && canvasScale > 0 ? canvasScale : 1;
            float scale = Math.Min(density, Math.Min(maxWidth / width, maxHeight / height));
            // Reallocate in small steps so fractional changes from live layout do not churn GPU textures.
            int PixelSize(float logical, int maximum)
            {
                int pixels = (int)Math.Round(logical * scale);
                return Math.Clamp((pixels + 15) / 16 * 16, 16, maximum);
            }
            return (PixelSize(width, maxWidth), PixelSize(height, maxHeight));
        }

        /// <summary>Let the arena lead between questions, and give answers room on short displays.</summary>
        public static float PreviewCssHeight(float width, float height, bool question)
        {
            if (!float.IsFinite(width) || !float.IsFinite(height) || width < 360 || height < 320) return 0;
            if (question) return width >= 620 && height >= 960 ? 100 : 0;
            if (width < 620) return height >= 620 ? Math.Clamp(height * .29f, 175, 240) : 0;
            return Math.Clamp(height * .47f, 140, 470);
        }
    }
}
