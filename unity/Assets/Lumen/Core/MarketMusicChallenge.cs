using System;

namespace Lumen.Core
{
    public static class MarketMusicChallenge
    {
        public const string RewardReceipt = "market-music.v1:first-score";
        public const int RewardCoins = 30;
        public const int RewardXP = 12;
        public const int RoundCount = 3;

        public sealed class Bar
        {
            public readonly string Question, Hint;
            public readonly int[] Values;
            public readonly int Correct;
            internal Bar(string question, string hint, int[] values, int correct)
            { Question = question; Hint = hint; Values = values; Correct = correct; }
        }

        public static Bar Create(int grade, int round, Random random)
        {
            int unit = random.Next(2, 7);
            int answer;
            string question, hint;
            switch (round)
            {
                case 0:
                    answer = unit * 4;
                    question = $"V jednom takte sú 4 údery. Koľko úderov zaznie za {unit} taktov?";
                    hint = $"Každý zo {unit} taktov trvá rovnako dlho. Spočítaj skupiny po 4.";
                    break;
                case 1:
                    answer = 3 * unit;
                    question = grade >= 8
                        ? $"Skladba má {4 * unit} dôb. Zvonkohra hrá 75 % skladby. Koľko dôb hrá?"
                        : $"Skladba má {4 * unit} dôb. Zvonkohra hrá tri štvrtiny skladby. Koľko dôb hrá?";
                    hint = grade >= 8 ? "75 % sú tri štvrtiny. Vypočítaj štvrtinu zo všetkých dôb a vynásob ju tromi."
                        : "Najprv nájdi štvrtinu celej skladby. Potom ju vezmi trikrát.";
                    break;
                case 2:
                    answer = unit + 2;
                    question = grade >= 9
                        ? $"V dvoch rovnakých frázach a v dohre so 4 údermi zaznie spolu {2 * answer + 4} úderov. Koľko ich má jedna fráza?"
                        : $"V dvoch rovnakých frázach zaznie spolu {2 * answer} úderov. Koľko ich má jedna fráza?";
                    hint = grade >= 9 ? "Od celku odrátaj 4 údery dohry. Zvyšok rozdeľ medzi obe frázy." : "Dve frázy si delia údery napoly.";
                    break;
                default: throw new ArgumentOutOfRangeException(nameof(round));
            }
            // Randomize the pitches of the right answers while keeping the three offered quantities ordered.
            int correct = random.Next(3);
            var values = new[] { answer - correct, answer + 1 - correct, answer + 2 - correct };
            return new Bar(question, hint, values, correct);
        }
    }
}
