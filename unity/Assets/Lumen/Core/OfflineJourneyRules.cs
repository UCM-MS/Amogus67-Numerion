using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Lumen.Core
{
    /// <summary>Code-only challenge definitions. Progress uses existing purchase receipts; battles use existing trainer IDs.</summary>
    public sealed class OfflineJourneyStage
    {
        public int Index { get; }
        public string Title { get; }
        public string TrainerId { get; }
        public Subject Topic { get; }
        internal OfflineJourneyStage(int index, string title, string trainerId, Subject topic)
        { Index = index; Title = title; TrainerId = trainerId; Topic = topic; }
    }

    public sealed class OfflineJourneyClear
    {
        public bool Eligible { get; internal set; }
        public bool AlreadyCleared { get; internal set; }
        public int Grade { get; internal set; }
        public OfflineJourneyStage Stage { get; internal set; }
        public string Receipt { get; internal set; } = "";
        public string Reason { get; internal set; } = "";
        public int XP => Eligible ? OfflineJourneyRules.ClearXP : 0;
        public int Coins => Eligible ? OfflineJourneyRules.ClearCoins : 0;
        public int PetXP => Eligible ? OfflineJourneyRules.ClearPetXP : 0;
    }

    public static class OfflineJourneyRules
    {
        public const int MinimumCorrectAnswers = 2;
        public const int ClearXP = 25, ClearCoins = 40, ClearPetXP = 15;
        private static readonly OfflineJourneyStage[] stages = {
            new OfflineJourneyStage(0, "Prístav zlomkov", "tobi", Subject.Mathematics),
            new OfflineJourneyStage(1, "Trh pomerov", "tobi", Subject.Science),
            new OfflineJourneyStage(2, "Skúška rovnováhy", "klara", Subject.Nature),
            new OfflineJourneyStage(3, "Geometrická výzva", "ema", Subject.History),
            new OfflineJourneyStage(4, "Tajomstvo dát", "klara", Subject.Languages),
            new OfflineJourneyStage(5, "Majstrovská skúška", "ema", Subject.Technology)
        };
        public static IReadOnlyList<OfflineJourneyStage> Stages => stages;
        public static OfflineJourneyStage Find(int index) => index >= 0 && index < stages.Length ? stages[index] : null;
        public static string Receipt(int grade, int index) => grade >= 7 && grade <= 9 && Find(index) != null
            ? "journey:v1:g" + grade.ToString(CultureInfo.InvariantCulture) + ":s" + index.ToString(CultureInfo.InvariantCulture) : "";
        public static int Progress(IEnumerable<string> receipts, int grade)
        {
            if (receipts == null || grade < 7 || grade > 9) return 0;
            var present = new HashSet<string>(receipts, StringComparer.Ordinal); int next = 0;
            while (next < stages.Length && present.Contains(Receipt(grade, next))) next++;
            return next;
        }
        public static bool IsUnlocked(IEnumerable<string> receipts, int grade, int index)
            => Find(index) != null && grade >= 7 && grade <= 9 && index <= Progress(receipts, grade);

        public static PetBattleState Create(CompanionCollection owned, int index, int grade, IEnumerable<string> receipts, string nonce, int seed)
        {
            var stage = Find(index);
            if (stage == null || !IsUnlocked(receipts, grade, index) || !ValidNonce(nonce)) return null;
            return OfflineTrainerRules.Create(owned, stage.TrainerId, grade, stage.Topic, "journey-s" + index.ToString(CultureInfo.InvariantCulture) + "-" + nonce, seed);
        }

        /// <summary>Guided journey only: existing tactics, 75% deterministic accuracy and no trainer topic bonus.
        /// Free practice and player duels keep their original AI/rules.</summary>
        public static PetBattleCommand Choose(PetBattleState state)
        {
            if (!TryRead(state, out _, out _)) return null;
            var command = OfflineTrainerRules.Choose(state); if (command == null) return null;
            command.Topic = -1;
            command.Correct = (unchecked((uint)state.Seed * 17u + (uint)state.Round * 11u) & 15u) >= 4u;
            return command;
        }

        public static bool TryRead(PetBattleState state, out OfflineJourneyStage stage, out int grade)
        {
            stage = null; grade = 7;
            if (!OfflineTrainerRules.TryRead(state, out var trainer, out int parsedGrade, out var topic)) return false;
            string nonce = state.Id.Split(':')[5];
            if (nonce.Length != 43 || !nonce.StartsWith("journey-s", StringComparison.Ordinal) || nonce[10] != '-'
                || nonce[9] < '0' || nonce[9] > '5' || !ValidNonce(nonce.Substring(11))) return false;
            var candidate = Find(nonce[9] - '0');
            if (candidate == null || candidate.TrainerId != trainer.Id || candidate.Topic != topic) return false;
            stage = candidate; grade = parsedGrade; return true;
        }

        /// <summary>Pure evaluation. The runtime grants this receipt through its existing idempotent reward writer.</summary>
        public static OfflineJourneyClear EvaluateCompletion(PetBattleState state, IEnumerable<string> receipts)
        {
            var result = new OfflineJourneyClear();
            if (!TryRead(state, out var stage, out int grade)) { result.Reason = "Tento súboj nepatrí do Cesty poznania."; return result; }
            result.Stage = stage; result.Grade = grade; result.Receipt = Receipt(grade, stage.Index);
            int progress = Progress(receipts, grade);
            if (stage.Index > progress) { result.Reason = "Najprv dokonči predchádzajúcu výzvu."; return result; }
            if (stage.Index < progress) { result.AlreadyCleared = true; result.Reason = "Bonus za prvé zvládnutie už máš."; return result; }
            if (!state.Complete || state.Winner != 0) { result.Reason = "Na splnenie výzvy potrebuješ vyhrať súboj."; return result; }
            if (state.CorrectAnswers[0] < MinimumCorrectAnswers || state.RoundsResolved < MinimumCorrectAnswers)
            { result.Reason = "Vyhraj s aspoň dvoma správnymi matematickými odpoveďami."; return result; }
            result.Eligible = true; return result;
        }
        private static bool ValidNonce(string nonce) => nonce != null && nonce.Length == 32 && nonce.All(Uri.IsHexDigit);
    }
}
