using System;
using System.Collections.Generic;
using System.Globalization;

namespace Lumen.Core
{
    public sealed class OfflineFieldPoint
    {
        public int Island { get; }
        public int Step { get; }
        public string StationId => "expedition-field-" + Island.ToString(CultureInfo.InvariantCulture) + "-" + Step.ToString(CultureInfo.InvariantCulture);
        public float LocalX { get; }
        public float LocalZ { get; }
        public string Label { get; }
        public string Observation { get; }
        internal OfflineFieldPoint(int island, int step, float x, float z, string label, string observation)
        { Island = island; Step = step; LocalX = x; LocalZ = z; Label = label; Observation = observation; }
    }

    public sealed class OfflineFieldExpeditionMission
    {
        public int Island { get; }
        public string Title { get; }
        public Subject Topic { get; }
        /// <summary>Code-only location metadata; -1 keeps the original three expedition-island locations.</summary>
        public int AcademySection { get; }
        public IReadOnlyList<OfflineFieldPoint> Points { get; }
        internal OfflineFieldExpeditionMission(int island, string title, Subject topic, params OfflineFieldPoint[] points)
            : this(island, title, topic, -1, points) { }
        internal OfflineFieldExpeditionMission(int island, string title, Subject topic, int academySection, params OfflineFieldPoint[] points)
        { Island = island; Title = title; Topic = topic; AcademySection = academySection; Points = Array.AsReadOnly(points); }
    }

    /// <summary>Six physical field activities. Only existing purchase receipts persist; browsing a page never records evidence.</summary>
    public static class OfflineFieldExpeditionRules
    {
        public const float InteractionRadius = 1.35f;
        public const int RewardXP = 25, RewardCoins = 45, RewardPetXP = 10;
        private static readonly OfflineFieldExpeditionMission[] missions = {
            new OfflineFieldExpeditionMission(0, "Tajomstvo prílivového bazéna", Subject.Mathematics,
                new OfflineFieldPoint(0, 0, 0, .1f, "A · Prílivový bazén", "Bazén je rozdelený na 8 rovnakých dielov. Medené diely predstavujú 3/8 celku."),
                new OfflineFieldPoint(0, 1, -6, 1.6f, "B · Archív rovnakých častí", "Archív ukazuje 1/4 = 2/8. Zlomky môžeš sčítať po prevode na rovnakého menovateľa.")),
            new OfflineFieldExpeditionMission(1, "Geodetova stratená mierka", Subject.History,
                new OfflineFieldPoint(1, 0, 0, 1.7f, "A · Zameraná základňa", "Merací náčrt má navzájom kolmé strany dlhé 3 a 4 jednotky. Pravý uhol je medzi nimi."),
                new OfflineFieldPoint(1, 1, 0, 7.8f, "B · Vrchol trojuholníka", "Tretia strana náčrtu má 5 jednotiek: 3² + 4² = 5². Pri zväčšení sa všetky dĺžky násobia rovnakým číslom.")),
            new OfflineFieldExpeditionMission(2, "Kalibrácia observatória", Subject.Nature,
                new OfflineFieldPoint(2, 0, 0, -.1f, "A · Rovnovážny prístroj", "Prístroj zobrazuje rovnicu 2x + 3 = 11. Rovnosť zachováš rovnakou operáciou na oboch stranách."),
                new OfflineFieldPoint(2, 1, -5.4f, -1.6f, "B · Archív neznámych", "Z oboch strán odčítaj 3: 2x = 8. Obe strany vydeľ 2: x = 4. Výsledok over dosadením.")),
            new OfflineFieldExpeditionMission(3, "Zásoby pre výpravu", Subject.Science, 1,
                new OfflineFieldPoint(3, 0, -6.4f, 4, "A · Vzorka zásob 2 : 3", "Vo vzorke sú 2 modré a 3 zlaté diely. Pomer je 2 : 3; spolu ide o 5 rovnakých pomerových dielov."),
                new OfflineFieldPoint(3, 1, 6.4f, 4, "B · Cenník zásob", "Balík zásob stojí 80 mincí. Kupón znižuje cenu o 25 %. Štvrtina z 80 je 20, takže po zľave zaplatíš 60 mincí.")),
            new OfflineFieldExpeditionMission(4, "Architektov sklad modelov", Subject.History, 3,
                new OfflineFieldPoint(4, 0, -6.4f, 4, "A · Kocka s hranou 2 cm", "Kocka má 6 zhodných štvorcových stien. Pri hrane 2 cm má jedna stena obsah 4 cm². Povrch a objem sú rozdielne veličiny."),
                new OfflineFieldPoint(4, 1, 6.4f, 4, "B · Kváder 3 × 4 × 5 cm", "Rozmery modelu kvádra sú 3 cm, 4 cm a 5 cm. Objem je súčin troch rozmerov; pri zdvojnásobení všetkých hrán sa objem zväčší osemkrát.")),
            new OfflineFieldExpeditionMission(5, "Záhada výskumných dát", Subject.Languages, 4,
                new OfflineFieldPoint(5, 0, -6.4f, 4, "A · Štyri merania", "Stĺpce ukazujú hodnoty 2, 4, 4 a 6. Súčet je 16. Priemer delí súčet počtom meraní; modus je najčastejšia hodnota."),
                new OfflineFieldPoint(5, 1, 6.4f, 4, "B · Vrecko výskumníka", "Vo vrecku sú 3 modré a 2 zlaté žetóny. Pri vyťahovaní bez vrátenia sa mení počet zostávajúcich žetónov aj ďalšia pravdepodobnosť."))
        };
        public static IReadOnlyList<OfflineFieldExpeditionMission> Missions => Array.AsReadOnly(missions);
        public static OfflineFieldExpeditionMission Find(int island) => island >= 0 && island < missions.Length ? missions[island] : null;
        public static bool Valid(int grade, int island) => grade >= 7 && grade <= 9 && Find(island) != null;
        public static string Key(int grade, int island, string step) => Valid(grade, island)
            ? "field.v1." + step + ".g" + grade.ToString(CultureInfo.InvariantCulture) + ".i" + island.ToString(CultureInfo.InvariantCulture) : "";
        public static string RewardKey(int grade, int island) => Key(grade, island, "complete");
        public static bool Observed(IList<string> journal, int grade, int island, int step)
            => step >= 0 && step < 2 && Has(journal, grade, island, "observe" + step.ToString(CultureInfo.InvariantCulture));
        public static bool Solved(IList<string> journal, int grade, int island) => Has(journal, grade, island, "solve");
        public static bool Claimed(IList<string> journal, int grade, int island) => Has(journal, grade, island, "complete");
        public static int Steps(IList<string> journal, int grade, int island) => !Valid(grade, island) ? 0
            : (Observed(journal, grade, island, 0) ? 1 : 0) + (Observed(journal, grade, island, 1) ? 1 : 0) + (Solved(journal, grade, island) ? 1 : 0);
        public static bool CanClaim(IList<string> journal, int grade, int island) => Steps(journal, grade, island) == 3 && !Claimed(journal, grade, island);
        public static bool NearPoint(int island, int step, string stationId, int activeIsland, float distance)
        {
            var mission = Find(island);
            return mission != null && step >= 0 && step < 2 && mission.Points[step].StationId == stationId && activeIsland == island
                && float.IsFinite(distance) && distance >= 0 && distance <= InteractionRadius;
        }
        public static bool RecordObservation(IList<string> journal, int grade, int island, int step, string stationId, int activeIsland, float distance)
        {
            if (!Valid(grade, island) || journal == null || !NearPoint(island, step, stationId, activeIsland, distance)
                || Observed(journal, grade, island, step) || step == 1 && !Observed(journal, grade, island, 0)) return false;
            journal.Add(Key(grade, island, "observe" + step.ToString(CultureInfo.InvariantCulture))); return true;
        }
        public static bool RecordAnswer(IList<string> journal, int grade, int island, string questionId, int answer, string stationId, int activeIsland, float distance)
        {
            if (!Valid(grade, island) || journal == null || !Observed(journal, grade, island, 0) || !Observed(journal, grade, island, 1)
                || Solved(journal, grade, island) || !NearPoint(island, 1, stationId, activeIsland, distance)) return false;
            var question = Question(grade, island);
            if (question.Id != questionId || answer < 0 || answer >= question.Options.Length || answer != question.CorrectOption) return false;
            journal.Add(Key(grade, island, "solve")); return true;
        }
        public static bool TryParseStation(string id, out int island, out int step)
        {
            island = step = -1;
            if (id == null) return false;
            foreach (var mission in missions) foreach (var point in mission.Points)
                if (id == point.StationId) { island = point.Island; step = point.Step; return true; }
            return false;
        }
        private static bool Has(IList<string> journal, int grade, int island, string step) => journal != null && Valid(grade, island) && journal.Contains(Key(grade, island, step));

        public static Question Question(int grade, int island)
        {
            if (!Valid(grade, island)) return null;
            if (island >= 3) return AcademyQuestion(grade, island);
            string prompt, explanation; string[] options;
            if (island == 0 && grade == 7) {
                prompt = "V bazéne sú 3/8 celku. Pridáš ešte 1/4 celku. Akú časť celku teraz predstavujú spolu?";
                options = new[] { "5/8", "4/12", "1/2", "3/32" };
                explanation = "Archív ukazuje 1/4 = 2/8. Preto 3/8 + 2/8 = 5/8. Sčítajú sa čitatele pri rovnakom menovateli.";
            } else if (island == 0 && grade == 8) {
                prompt = "Tri osminy objemu bazéna predstavujú 18 litrov. Koľko litrov pojme celý bazén?";
                options = new[] { "48 l", "54 l", "36 l", "24 l" };
                explanation = "Jedna osmina je 18 : 3 = 6 litrov. Osem osmín má 8 × 6 = 48 litrov.";
            } else if (island == 0) {
                prompt = "Bazén pojme 64 litrov a je naplnený do 3/8 objemu. Koľko litrov treba pridať, aby bol naplnený do 3/4?";
                options = new[] { "24 l", "16 l", "32 l", "40 l" };
                explanation = "Teraz obsahuje 64 × 3/8 = 24 litrov. Tri štvrtiny sú 48 litrov, takže treba pridať 48 − 24 = 24 litrov.";
            } else if (island == 1 && grade == 7) {
                prompt = "Merací trojuholník má strany dlhé 3 m, 4 m a 5 m. Aký dlhý povraz obopne celý jeho obvod?";
                options = new[] { "12 m", "7 m", "6 m", "20 m" };
                explanation = "Obvod je súčet všetkých troch strán: 3 + 4 + 5 = 12 metrov.";
            } else if (island == 1 && grade == 8) {
                prompt = "Náčrt 3 : 4 : 5 zväčšíš dvakrát. Kolmé strany majú 6 m a 8 m. Aká dlhá je prepona?";
                options = new[] { "10 m", "14 m", "12 m", "100 m" };
                explanation = "Prepona sa tiež zdvojnásobí: 2 × 5 = 10 m. Overenie: 6² + 8² = 36 + 64 = 100, odmocnina zo 100 je 10.";
            } else if (island == 1) {
                prompt = "Pravouhlý náčrt má odvesny 3 m a 4 m. Skutočný trojuholník je trikrát väčší vo všetkých dĺžkach. Aký má obsah?";
                options = new[] { "54 m²", "18 m²", "36 m²", "108 m²" };
                explanation = "Skutočné odvesny majú 9 m a 12 m. Obsah je 9 × 12 : 2 = 54 m². Trojnásobné dĺžky dávajú deväťnásobný obsah.";
            } else if (grade == 7) {
                prompt = "Prístroj zobrazuje 2x + 3 = 11. Ktorá kontrola správne overuje hodnotu x = 4?";
                options = new[] { "2 × 4 + 3 = 11", "2 + 4 + 3 = 11", "4 + 3 = 11", "2 × 4 = 11" };
                explanation = "Za každé x dosaď 4. Ľavá strana je 2 × 4 + 3 = 8 + 3 = 11, teda sa rovná pravej strane.";
            } else if (grade == 8) {
                prompt = "Po kalibrácii prístroj ukazuje 3x + 5 = 20. Ktorá hodnota x zachová rovnováhu?";
                options = new[] { "5", "3", "8", "15" };
                explanation = "Odčítaj 5 na oboch stranách: 3x = 15. Vydeľ obe strany 3: x = 5. Kontrola: 3 × 5 + 5 = 20.";
            } else {
                prompt = "Archív žiada kalibráciu podľa rovnice 2(x + 3) = 3x − 2. Aká hodnota x zachová rovnováhu?";
                options = new[] { "8", "4", "−8", "2" };
                explanation = "Roznásob zátvorku: 2x + 6 = 3x − 2. Odčítaj 2x a pripočítaj 2 na oboch stranách: x = 8. Kontrola: 22 = 22.";
            }
            return BuildQuestion(grade, island, prompt, options, explanation);
        }

        private static Question AcademyQuestion(int grade, int island)
        {
            string prompt, explanation; string[] options;
            if (island == 3 && grade == 7) {
                prompt = "Modré a zlaté zásoby rozdelíš v pomere 2 : 3. Spolu máš 25 zásob. Koľko z nich bude modrých?";
                options = new[] { "10", "15", "5", "12" };
                explanation = "Pomer má spolu 2 + 3 = 5 dielov. Jeden diel je 25 : 5 = 5 zásob, takže modrých je 2 × 5 = 10.";
            } else if (island == 3 && grade == 8) {
                prompt = "Balík zásob stojí 80 mincí. Použiješ kupón na zľavu 25 %. Koľko mincí zaplatíš?";
                options = new[] { "60 mincí", "55 mincí", "20 mincí", "75 mincí" };
                explanation = "Zľava je 0,25 × 80 = 20 mincí. Nová cena je 80 − 20 = 60 mincí, teda 75 % pôvodnej ceny.";
            } else if (island == 3) {
                prompt = "Cena balíka 80 mincí najprv klesne o 25 % a potom sa nová cena zvýši o 20 %. Aká je výsledná cena?";
                options = new[] { "72 mincí", "76 mincí", "80 mincí", "64 mincí" };
                explanation = "Po zľave je cena 80 × 0,75 = 60 mincí. Zvýšenie sa počíta z nového základu: 60 × 1,20 = 72 mincí. Percentá sa tu neodčítajú od pôvodných 80.";
            } else if (island == 4 && grade == 7) {
                prompt = "Model kocky má hranu 2 cm. Aký je súčet obsahov všetkých jej stien?";
                options = new[] { "24 cm²", "8 cm²", "12 cm²", "4 cm²" };
                explanation = "Jedna stena má obsah 2 × 2 = 4 cm². Kocka má 6 stien, preto je povrch 6 × 4 = 24 cm².";
            } else if (island == 4 && grade == 8) {
                prompt = "Model kvádra má rozmery 3 cm, 4 cm a 5 cm. Aký je jeho objem?";
                options = new[] { "60 cm³", "47 cm³", "12 cm³", "120 cm³" };
                explanation = "Objem kvádra je V = a × b × c. Preto 3 × 4 × 5 = 60 cm³. Objem zapisujeme v kubických jednotkách.";
            } else if (island == 4) {
                prompt = "Kváder s rozmermi 3 cm, 4 cm a 5 cm zväčšíš tak, že každú hranu zdvojnásobíš. Aký bude nový objem?";
                options = new[] { "480 cm³", "120 cm³", "240 cm³", "60 cm³" };
                explanation = "Nové rozmery sú 6 cm, 8 cm a 10 cm. Objem je 6 × 8 × 10 = 480 cm³, teda 2³ = 8-násobok pôvodných 60 cm³.";
            } else if (grade == 7) {
                prompt = "Výskumník nameral hodnoty 2, 4, 4 a 6. Aký je ich aritmetický priemer?";
                options = new[] { "4", "16", "6", "3" };
                explanation = "Súčet je 2 + 4 + 4 + 6 = 16. Merania sú štyri, preto priemer je 16 : 4 = 4.";
            } else if (grade == 8) {
                prompt = "V dátach 2, 4, 4 a 6 hľadáš modus, teda najčastejšiu hodnotu. Ktorá to je?";
                options = new[] { "4", "2", "6", "16" };
                explanation = "Hodnota 4 sa vyskytuje dvakrát; ostatné iba raz. Modus je preto 4. Nie je to názov pre súčet hodnôt.";
            } else {
                prompt = "Vo vrecku sú 3 modré a 2 zlaté žetóny. Náhodne vytiahneš dva bez vrátenia. Aká je pravdepodobnosť, že oba budú modré?";
                options = new[] { "3/10", "9/25", "3/5", "1/2" };
                explanation = "Prvý modrý má pravdepodobnosť 3/5. Po jeho vytiahnutí zostanú 2 modré zo 4 žetónov: 2/4. Súčin je 3/5 × 2/4 = 6/20 = 3/10.";
            }
            return BuildQuestion(grade, island, prompt, options, explanation);
        }
        private static Question BuildQuestion(int grade, int island, string prompt, string[] options, string explanation)
        {
            int correct = (grade + island) % 4; var shuffled = new string[4];
            for (int i = 0; i < options.Length; i++) shuffled[(i + correct) % 4] = options[i];
            return new Question { Id = "field.v1.g" + grade.ToString(CultureInfo.InvariantCulture) + ".i" + island.ToString(CultureInfo.InvariantCulture),
                Grade = grade, Subject = Find(island).Topic, AgeBand = AgeBand.Ages13To15, Difficulty = grade - 6, SectionId = "field-expedition-" + island,
                Prompt = prompt, Options = shuffled, CorrectOption = correct, Explanation = explanation };
        }
    }
}
