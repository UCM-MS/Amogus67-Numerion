using System;

namespace Lumen.Core
{
    public enum AcademyPrologueShot
    {
        None,
        Awakening,
        Escape
    }

    public sealed class AcademyPrologue
    {
        private const string BattlePrefix = "academy-prologue:";

        public PetBattleState Battle { get; }
        public Question CompassQuestion { get; } = new Question
        {
            Id = "prologue-compass",
            Subject = Subject.Mathematics,
            AgeBand = AgeBand.Ages13To15,
            Grade = 7,
            Difficulty = 1,
            Prompt = "Kompas je nabitý na 3/4. Záblesk spotrebuje 1/4 z jeho plnej kapacity. Aká časť plnej kapacity zostane?",
            Options = new[] { "1/4", "1/2", "3/4", "1" },
            CorrectOption = 1,
            Explanation = "Menovatele sú rovnaké. Odpočítaj čitatele: 3/4 − 1/4 = 2/4 = 1/2."
        };
        public int AnswerIndex { get; private set; } = -1;
        public PetBattleActionKind? OpeningTactic { get; private set; }
        private bool openingSeen;

        public AcademyPrologueShot Shot => Battle.Complete ? AcademyPrologueShot.Escape
            : !openingSeen && Battle.Round == 1 ? AcademyPrologueShot.Awakening : AcademyPrologueShot.None;

        public AcademyPrologue()
        {
            Battle = PetBattleRules.Create(BattlePrefix + Guid.NewGuid().ToString("N"), new[] { "ember" }, new[] { "prizma" });
            Battle.Teams[0].Name = "Mira a Iskra";
            Battle.Teams[1].Name = "Strážca prahu";
            Battle.Teams[1].Fighter.Nickname = Battle.Teams[1].Name;
            PetBattleRules.SetLoadoutBonus(Battle, 1, 0, 20, 3);
            Battle.Log = new[] { "Strážca zablokoval Prasknutú bránu. Mira potrebuje čas, aby ju otvorila." };
            // This encounter is isolated from the persistent and online reward paths.
            Battle.RewardClaimed[0] = true;
            Battle.RewardClaimed[1] = true;
        }

        public static bool IsBattle(string id) => id?.StartsWith(BattlePrefix, StringComparison.Ordinal) == true;

        public bool ContinueOpening()
        {
            if (Shot != AcademyPrologueShot.Awakening) return false;
            openingSeen = true;
            return true;
        }

        public bool Choose(PetBattleActionKind move)
        {
            if (Battle.Round != 1 || (move != PetBattleActionKind.Guard && move != PetBattleActionKind.QuickStrike)) return false;
            if (!Resolve(move, true, PetBattleActionKind.Strike)) return false;
            OpeningTactic = move;
            return true;
        }

        public bool Answer(int index)
        {
            if (Battle.Round != 2 || index < 0 || index >= CompassQuestion.Options.Length) return false;
            if (!Resolve(PetBattleActionKind.Strike, index == CompassQuestion.CorrectOption, PetBattleActionKind.Guard)) return false;
            AnswerIndex = index;
            return true;
        }

        public bool Retreat()
        {
            if (Battle.Complete || Battle.Round != 3 || AnswerIndex < 0) return false;
            // The player has bought enough time to open the gate by this point. The surge is a scripted story beat.
            Battle.Teams[1].Fighter.StrikePP--;
            Battle.Teams[0].Fighter.HP = 0;
            Battle.Phase = PetBattlePhase.Complete;
            Battle.Winner = 1;
            Battle.RoundsResolved++;
            Battle.Log = new[] { "Strážca zlomil ochranný kruh. Mira ťa s Iskrou previedla bránou." };
            return true;
        }

        private bool Resolve(PetBattleActionKind playerMove, bool correct, PetBattleActionKind opponentMove)
        {
            if (!PetBattleRules.CanUse(Battle, 0, playerMove) || !PetBattleRules.CanUse(Battle, 1, opponentMove)) return false;
            int round = Battle.Round;
            var player = PetBattleRules.Submit(Battle, 0, round, new PetBattleCommand
            {
                Kind = playerMove, Correct = correct, ActionId = PetBattleRules.ActionId(Battle, 0)
            });
            if (!player.Accepted) return false;
            return PetBattleRules.Submit(Battle, 1, round, new PetBattleCommand
            {
                Kind = opponentMove, Correct = true, ActionId = PetBattleRules.ActionId(Battle, 1)
            }).RoundResolved;
        }
    }
}
