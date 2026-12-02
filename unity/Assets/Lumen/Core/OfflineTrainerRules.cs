using System;
using System.Globalization;
using System.Linq;

namespace Lumen.Core
{
    /// <summary>First-party practice opponents. Uses the existing battle/save shape; no network service or new save fields.</summary>
    public sealed class OfflineTrainer
    {
        public string Id { get; }
        public string Name { get; }
        public string Title { get; }
        public string Tactic { get; }
        public string Introduction { get; }
        public Subject Topic { get; }
        private readonly string[] roster;
        public string LeadSpecies => roster[0];
        internal string[] Party(int count) => roster.Take(Math.Clamp(count, 1, 3)).ToArray();
        internal OfflineTrainer(string id, string name, string title, Subject topic, string tactic, string introduction, params string[] pets)
        { Id = id; Name = name; Title = title; Topic = topic; Tactic = tactic; Introduction = introduction; roster = pets; }
    }

    public static class OfflineTrainerRules
    {
        private static readonly OfflineTrainer[] trainers = {
            new OfflineTrainer("tobi", "Tobi", "Pokojný tréning", Subject.Mathematics,
                "Častejšie bráni a obnovuje sily. Vyskúšaj si energiu a správne načasovaný útok.",
                "Najprv nájdi spoločný menovateľ. V súboji sa tiež oplatí pripraviť ďalší krok.", "zlomko", "ratio", "percenta"),
            new OfflineTrainer("klara", "Klára", "Sústredená taktika", Subject.Nature,
                "Pripravuje posilnený útok. Sleduj sústredenie a premysli si obranu.",
                "Na oboch stranách rovnice urob tú istú operáciu. A pred silným útokom si priprav energiu.", "rovnik", "bolt", "datax"),
            new OfflineTrainer("ema", "Ema", "Arénová výzva", Subject.History,
                "Využíva typové výhody a výmeny. Vyber zostavu, ktorá sa navzájom dopĺňa.",
                "Pozoruj typy oboch tímov. Silu útoku určí dobrá zostava aj správne riešenie.", "geora", "rovnik", "ratio")
        };
        public static System.Collections.Generic.IReadOnlyList<OfflineTrainer> Trainers => trainers;
        public static OfflineTrainer Find(string id) => trainers.FirstOrDefault(t => t.Id == id);

        public static PetBattleState Create(CompanionCollection owned, string trainerId, int grade, Subject topic, string nonce, int seed)
        {
            var trainer = Find(trainerId);
            if (trainer == null || string.IsNullOrWhiteSpace(nonce) || nonce.Length > 48 || nonce.Any(c => !char.IsLetterOrDigit(c) && c != '-')) return null;
            if (grade < 7 || grade > 9 || (int)topic < 0 || (int)topic > 5) return null;
            string id = "trainer:v1:" + trainer.Id + ":" + grade.ToString(CultureInfo.InvariantCulture) + ":" + ((int)topic).ToString(CultureInfo.InvariantCulture) + ":" + nonce;
            var state = PetBattleRules.CreatePractice(owned, id, seed);
            if (state == null) return null;
            // The opponent has exactly as many pets as the player's actual selected party.
            state.Teams[1] = PetBattleRules.Create(id, new[] { state.Teams[0].Pets[0].SpeciesId }, trainer.Party(state.Teams[0].Pets.Length), seed).Teams[1];
            state.Teams[1].Name = trainer.Name;
            state.Log = new[] { trainer.Name + ": „" + trainer.Introduction + "“" };
            return state;
        }

        /// <summary>The stable practice ID preserves trainer, grade and topic in old-compatible save storage.</summary>
        public static bool TryRead(PetBattleState state, out OfflineTrainer trainer, out int grade, out Subject topic)
        {
            trainer = null; grade = 7; topic = Subject.Mathematics;
            if (state == null || !state.IsPractice || !PetBattleRules.IsValidState(state)) return false;
            string[] parts = (state.Id ?? "").Split(':');
            if (parts.Length != 6 || parts[0] != "trainer" || parts[1] != "v1" || string.IsNullOrWhiteSpace(parts[5])
                || !int.TryParse(parts[3], NumberStyles.None, CultureInfo.InvariantCulture, out int parsedGrade) || parsedGrade < 7 || parsedGrade > 9
                || !int.TryParse(parts[4], NumberStyles.None, CultureInfo.InvariantCulture, out int parsedTopic) || parsedTopic < 0 || parsedTopic > 5) return false;
            trainer = Find(parts[2]); if (trainer == null) return false;
            grade = parsedGrade; topic = (Subject)parsedTopic; return true;
        }

        /// <summary>Uses only public fighter state and round/seed, never reads the player's committed action.</summary>
        public static PetBattleCommand Choose(PetBattleState state)
        {
            if (!TryRead(state, out var trainer, out _, out _) || state.Complete || state.PendingActions[1] != null) return null;
            var fighter = state.Teams[1].Fighter;
            var kind = PetBattleActionKind.Strike; int target = 0;
            if (trainer.Id == "tobi")
            {
                if (fighter.HP <= 55 && PetBattleRules.CanUse(state, 1, PetBattleActionKind.Heal)) kind = PetBattleActionKind.Heal;
                else if (fighter.Energy <= 2 || state.Round % 4 == 2) kind = PetBattleActionKind.Guard;
            }
            else if (trainer.Id == "klara")
            {
                if (fighter.HP <= 35 && PetBattleRules.CanUse(state, 1, PetBattleActionKind.Heal)) kind = PetBattleActionKind.Heal;
                else if (fighter.Energy < 2) kind = PetBattleActionKind.Guard;
                else if (fighter.Energy >= 4 && state.Round % 3 == 1 && PetBattleRules.CanUse(state, 1, PetBattleActionKind.Focus)) kind = PetBattleActionKind.Focus;
            }
            else
            {
                int next = BetterCounter(state);
                if (state.Round % 3 == 0 && next >= 0) { kind = PetBattleActionKind.Switch; target = next; }
                else if (fighter.HP <= 30 && PetBattleRules.CanUse(state, 1, PetBattleActionKind.Heal)) kind = PetBattleActionKind.Heal;
                else if (fighter.Energy < 2) kind = PetBattleActionKind.Guard;
                else if (fighter.Energy >= 4 && state.Round % 5 == 1 && PetBattleRules.CanUse(state, 1, PetBattleActionKind.Focus)) kind = PetBattleActionKind.Focus;
            }
            if (!PetBattleRules.CanUse(state, 1, kind, target))
            {
                var fallback = PetBattleRules.ChooseAi(state, 1);
                if (fallback == null) return null;
                kind = fallback.Kind; target = fallback.TargetSlot;
            }
            // Fixed, reproducible accuracy makes the three styles distinct without increasing HP/damage.
            uint roll = unchecked((uint)state.Seed * 17u + (uint)state.Round * 11u) & 15u;
            uint misses = trainer.Id == "tobi" ? 4u : trainer.Id == "klara" ? 3u : 2u;
            return new PetBattleCommand { Kind = kind, TargetSlot = target, Correct = roll >= misses,
                Topic = (int)PetBattleRules.GetTopicAffinity(fighter.SpeciesId), ActionId = PetBattleRules.ActionId(state, 1) };
        }

        private static int BetterCounter(PetBattleState state)
        {
            var team = state.Teams[1]; string enemy = state.Teams[0].Fighter.SpeciesId;
            int current = PetBattleRules.Effectiveness(team.Fighter.SpeciesId, enemy);
            for (int i = 0; i < team.Pets.Length; i++)
                if (i != team.Active && !team.Pets[i].KnockedOut && team.Pets[i].StrikePP > 0
                    && PetBattleRules.Effectiveness(team.Pets[i].SpeciesId, enemy) > current) return i;
            return -1;
        }
    }
}
