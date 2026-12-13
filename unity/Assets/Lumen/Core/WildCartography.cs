using System.Collections.Generic;

namespace Lumen.Core
{
    public enum FieldAnswer { Unavailable, Incorrect, Recorded, AlreadyRecorded }

    public static class WildCartography
    {
        public const string Title = "Po stopách kartografa";
        public const int XP = 20;
        public const int Coins = 15;
        public const int Satchel = 22;
        public const int ChartSize = 3;

        private static readonly Dictionary<string, Question[]> Surveys = new Dictionary<string, Question[]>
        {
            ["wind-leaves"] = new[]
            {
                Survey("wind-leaves", 7, Subject.Science, "Na vyhliadke si vietor sledoval 20 minút. Zo severu fúkal 15 minút. Koľko percent času to bolo?",
                    1, "15 z 20 minút sú tri štvrtiny času. Tri štvrtiny zo 100 % sú 75 %.", "15 %", "75 %", "80 %"),
                Survey("wind-leaves", 8, Subject.Languages, "Štyri merania vetra dali 3, 5, 4 a 8 m/s. Akú priemernú rýchlosť zapíšeš?",
                    2, "Rýchlosti spolu dávajú 20 m/s. Delíme počtom meraní, takže 20 ÷ 4 = 5 m/s.", "4 m/s", "8 m/s", "5 m/s"),
                Survey("wind-leaves", 9, Subject.History, "Od smerovky vedie chodník 6 m na východ a potom 8 m na sever. Koľko metrov ušetríš priamou cestou?",
                    0, "Chodník má 14 m. Priama cesta je prepona s dĺžkou √(6² + 8²) = 10 m. Ušetríš 4 m.", "4 m", "10 m", "2 m")
            },
            ["copper-meridian"] = new[]
            {
                Survey("copper-meridian", 7, Subject.Science, "Na pláne terás v mierke 1 : 200 má medený kruh priemer 3 cm. Aký má skutočný priemer?",
                    2, "Každý centimeter plánu zodpovedá 200 cm v teréne. Tri centimetre sú 600 cm, teda 6 m.", "60 m", "1,5 m", "6 m"),
                Survey("copper-meridian", 8, Subject.History, "Na kruh s polomerom 2 m ukladáš medenú obruč. Aká musí byť dlhá? Použi π ≈ 3,14.",
                    0, "Obvod kruhu je 2 × π × r. Pre r = 2 m dostaneš 2 × 3,14 × 2 = 12,56 m.", "12,56 m", "6,28 m", "25,12 m"),
                Survey("copper-meridian", 9, Subject.History, "Kruhové terasy majú polomery 3 m a 6 m. Akú plochu zaberá pás medzi nimi? Výsledok nechaj v násobkoch π.",
                    1, "Od obsahu väčšieho kruhu odčítame menší. Rozdiel je π × (6² − 3²) = 27π m².", "9π m²", "27π m²", "36π m²")
            },
            ["tide-crown"] = new[]
            {
                Survey("tide-crown", 7, Subject.Mathematics, "Hladina pri značke stúpla o 3/4 m a potom klesla o 1/3 m. O koľko je vyššia než na začiatku?",
                    0, "Spoločný menovateľ je 12. Deväť dvanástin mínus štyri dvanástiny je päť dvanástin metra.", "5/12 m", "2/7 m", "1/2 m"),
                Survey("tide-crown", 8, Subject.Nature, "Voda teraz siaha do výšky 36 cm. Každých desať minút stúpne o 6 cm. Za koľko minút dosiahne značku 54 cm?",
                    1, "Chýba 18 cm. To sú tri prírastky po 6 cm. Každý trvá desať minút, spolu 30 minút.", "18 min", "30 min", "90 min"),
                Survey("tide-crown", 9, Subject.History, "Morskú vodu zachytáva valcová nádoba. Obsah dna je 50 cm² a hladina stúpla o 12 cm. Koľko litrov pribudlo?",
                    2, "Objem pribudnutej vody je 50 × 12 = 600 cm³. Jeden liter má 1 000 cm³, takže pribudlo 0,6 l.", "6 l", "0,06 l", "0,6 l")
            }
        };

        private static Question Survey(string site, int grade, Subject subject, string prompt, int answer, string explanation, params string[] options)
            => new Question { Id = $"wild-cartography:{site}:{grade}", Grade = grade, Subject = subject,
                Prompt = prompt, CorrectOption = answer, Explanation = explanation, Options = options };

        public static string DiscoveryReceipt(string site) => "wild-field-note:" + site;

        public static Question Find(string site, int grade) =>
            site != null && Surveys.TryGetValue(site, out var questions)
                ? questions[CurriculumLabels.NormalizeGrade(grade) - 7] : null;

        public static int Recorded(ICollection<string> receipts, int grade)
        {
            if (receipts == null) return 0;
            int count = 0;
            int index = CurriculumLabels.NormalizeGrade(grade) - 7;
            foreach (var questions in Surveys.Values)
                if (receipts.Contains(questions[index].Id)) count++;
            return count;
        }

        public static FieldAnswer Submit(PlayerProfile profile, List<string> receipts, string site, string questionId, int option)
        {
            if (profile?.Progress == null || receipts == null || !receipts.Contains(DiscoveryReceipt(site)))
                return FieldAnswer.Unavailable;
            Question question = Find(site, profile.Grade);
            if (question == null || question.Id != questionId || (uint)option >= question.Options.Length)
                return FieldAnswer.Unavailable;
            if (option != question.CorrectOption) return FieldAnswer.Incorrect;
            if (receipts.Contains(question.Id)) return FieldAnswer.AlreadyRecorded;

            receipts.Add(question.Id);
            profile.Progress.XP += XP;
            profile.Progress.Coins += Coins;
            if (Recorded(receipts, profile.Grade) == ChartSize && !WardrobeCatalog.IsOwned(receipts, Satchel))
                receipts.Add(WardrobeCatalog.Find(Satchel).Receipt);
            return FieldAnswer.Recorded;
        }
    }
}
