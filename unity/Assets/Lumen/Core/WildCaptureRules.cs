using System;
using System.Collections.Generic;
using System.Linq;

namespace Lumen.Core
{
    public static class WildCaptureRules
    {
        public static string Receipt(string speciesId) => "wild-catch:" + speciesId;

        public static bool HasCaught(IReadOnlyCollection<string> receipts, string speciesId) =>
            receipts?.Contains(Receipt(speciesId)) == true;

        public static float WindowCenter(string speciesId)
        {
            int slot = Array.FindIndex(CompanionRules.Species, species => species.Id == speciesId);
            return .39f + .045f * (Math.Max(0, slot) % 6);
        }

        public const int WeakeningPercent = 60;

        public static float WindowRadius(bool rare, bool weakened = false) =>
            (rare ? .112f : .19f) + (weakened ? .10f : 0f);

        public static bool IsOnTarget(string speciesId, bool rare, float aim, bool weakened = false) =>
            float.IsFinite(aim) && Math.Abs(aim - WindowCenter(speciesId)) <= WindowRadius(rare, weakened);

        public static PetBattleState CreateBattle(CompanionProgress equipped, string wildSpecies, string battleId, int seed = 1)
        {
            var ally = CompanionRules.Find(equipped?.SpeciesId);
            var wild = CompanionRules.Find(wildSpecies);
            if (ally == null || wild == null || string.IsNullOrWhiteSpace(battleId) || battleId.Length > 128) return null;
            var battle = PetBattleRules.Create(battleId, new[] { ally.Id }, new[] { wild.Id }, seed);
            battle.Teams[0].Name = "Tvoj spoločník";
            battle.Teams[1].Name = wild.Name;
            battle.Teams[0].Fighter.Nickname = string.IsNullOrWhiteSpace(equipped.Nickname)
                ? ally.Name : ProfileRules.CleanName(equipped.Nickname);
            battle.Log = new[] { wild.Name + " sa pripravuje na obranu." };
            return battle;
        }

        public static PetBattleCommand ChooseWildMove(PetBattleState battle, bool rare)
        {
            var command = PetBattleRules.ChooseAi(battle, 1);
            if (command == null) return null;
            // Wild opponents keep fighting after weakening. Their healing never clears a capture opportunity.
            if (command.Kind == PetBattleActionKind.Heal ||
                (!rare && battle.Round % 3 != 0) ||
                (rare && battle.Round % 4 == 1))
                command.Kind = PetBattleActionKind.QuickStrike;
            if (rare) command.Topic = (int)PetBattleRules.GetTopicAffinity(battle.Teams[1].Fighter.SpeciesId);
            return command;
        }

        public static bool IsWeakened(PetBattleState battle)
        {
            if (!PetBattleRules.IsValidState(battle) || battle.Teams[0].Fighter.KnockedOut ||
                (battle.Complete && battle.Winner != 0)) return false;
            var wild = battle.Teams[1].Fighter;
            return wild.HP * 100 <= wild.MaxHP * WeakeningPercent;
        }

        public static CompanionProgress TryCatch(CompanionCollection collection, List<string> receipts, string speciesId)
        {
            var species = CompanionRules.Find(speciesId);
            if (collection == null || receipts == null || species == null || HasCaught(receipts, speciesId))
                return null;

            collection.Owned ??= new List<CompanionProgress>();
            bool isStarter = !collection.Owned.Any(pet => pet != null && CompanionRules.Find(pet.SpeciesId) != null);
            var captured = collection.Owned.FirstOrDefault(pet => pet?.SpeciesId == speciesId);
            if (captured == null)
            {
                captured = new CompanionProgress { SpeciesId = speciesId, Nickname = species.Name };
                collection.Owned.Add(captured);
            }
            collection.StarterClaimed = true;
            if (isStarter) collection.EquippedId = speciesId;
            receipts.Add(Receipt(speciesId));
            return captured;
        }
    }
}
