using System;
using System.Collections.Generic;
using System.Linq;
using Lumen.Core;

internal static class Program
{
    private static int checks;
    private static void Check(bool value, string message) { checks++; if (!value) throw new InvalidOperationException(message); }
    private static void Main()
    {
        string[,] correct = { { "5/8", "48 l", "24 l" }, { "12 m", "10 m", "54 m²" }, { "2 × 4 + 3 = 11", "5", "8" },
            { "10", "60 mincí", "72 mincí" }, { "24 cm²", "60 cm³", "480 cm³" }, { "4", "4", "3/10" } };
        Check(OfflineFieldExpeditionRules.Missions.Count == 6, "Three original and three additional physical missions.");
        Check(OfflineFieldExpeditionRules.Missions.SelectMany(m => m.Points).Select(p => p.StationId).Distinct().Count() == 12, "Twelve unique physical nodes.");
        Check(OfflineFieldExpeditionRules.Missions.Take(3).All(m => m.AcademySection == -1), "Original expedition-island locations remain unchanged.");
        Check(OfflineFieldExpeditionRules.Missions.Skip(3).Select(m => m.AcademySection).SequenceEqual(new[] { 1, 3, 4 }), "New missions match the actual percentage/geometry/data teaching islands.");
        Check(OfflineFieldExpeditionRules.RewardKey(7, 0) == "field.v1.complete.g7.i0" && OfflineFieldExpeditionRules.Question(7, 0).Id == "field.v1.g7.i0", "Old receipt and question identities remain stable.");
        Check(ContentCatalog.CreateDefault().Questions.Count == 144, "Field applications do not replace or alter the existing144-question learning bank.");
        var optionSlots = new HashSet<int>();
        foreach (var mission in OfflineFieldExpeditionRules.Missions)
        for (int grade = 7; grade <= 9; grade++)
        {
            int island = mission.Island; var journal = new List<string>(); var a = mission.Points[0]; var b = mission.Points[1];
            Check(Math.Pow(a.LocalX - b.LocalX, 2) + Math.Pow(a.LocalZ - b.LocalZ, 2) > 25, "The two real inspection sites require a walking route.");
            Check(OfflineFieldExpeditionRules.TryParseStation(a.StationId, out int parsed, out int step) && parsed == island && step == 0, "Exact station identity parses.");
            Check(!OfflineFieldExpeditionRules.TryParseStation(a.StationId + "-extra", out _, out _), "Lookalike station rejected.");
            var q = OfflineFieldExpeditionRules.Question(grade, island); optionSlots.Add(q.CorrectOption);
            Check(q != null && q.Grade == grade && q.Subject == mission.Topic && q.Options.Length == 4 && q.Options.Distinct().Count() == 4, "Grade-matched field question has four distinct options.");
            Check(q.Options[q.CorrectOption] == correct[island, grade - 7] && !string.IsNullOrWhiteSpace(q.Explanation), "Independent mathematical answer key and explanation match.");
            Check(!OfflineFieldExpeditionRules.RecordAnswer(journal, grade, island, q.Id, q.CorrectOption, b.StationId, island, 0), "Correct answer without physical observations is insufficient.");
            Check(!OfflineFieldExpeditionRules.RecordObservation(journal, grade, island, 1, b.StationId, island, 0), "B cannot precede A.");
            foreach (float invalid in new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity, -.1f, 1.351f, 50 })
                Check(!OfflineFieldExpeditionRules.RecordObservation(journal, grade, island, 0, a.StationId, island, invalid), "Invalid/remote evidence rejected.");
            Check(!OfflineFieldExpeditionRules.RecordObservation(journal, grade, island, 0, a.StationId, (island + 1) % 3, 0), "Wrong actual island rejected.");
            Check(!OfflineFieldExpeditionRules.RecordObservation(journal, grade, island, 0, b.StationId, island, 0), "Wrong actual station rejected.");
            Check(OfflineFieldExpeditionRules.RecordObservation(journal, grade, island, 0, a.StationId, island, .5f), "Actual first inspection recorded.");
            Check(!OfflineFieldExpeditionRules.RecordObservation(journal, grade, island, 0, a.StationId, island, .5f) && journal.Count == 1, "Repeated inspection is idempotent.");
            Check(!OfflineFieldExpeditionRules.RecordAnswer(journal, grade, island, q.Id, q.CorrectOption, b.StationId, island, 0), "One observation still cannot replace the route.");
            Check(OfflineFieldExpeditionRules.RecordObservation(journal, grade, island, 1, b.StationId, island, .5f), "Second location inspection recorded.");
            Check(OfflineFieldExpeditionRules.Steps(journal, grade, island) == 2 && !OfflineFieldExpeditionRules.CanClaim(journal, grade, island), "Walking/reading alone grants no reward.");
            for (int option = 0; option < 4; option++) if (option != q.CorrectOption)
                Check(!OfflineFieldExpeditionRules.RecordAnswer(journal, grade, island, q.Id, option, b.StationId, island, 0), "Wrong mathematical answer rejected.");
            Check(!OfflineFieldExpeditionRules.RecordAnswer(journal, grade, island, q.Id + "-wrong", q.CorrectOption, b.StationId, island, 0), "Foreign question identity rejected.");
            Check(!OfflineFieldExpeditionRules.RecordAnswer(journal, grade, island, q.Id, q.CorrectOption, b.StationId, island, 2), "Answer from outside the physical station rejected.");
            Check(OfflineFieldExpeditionRules.RecordAnswer(journal, grade, island, q.Id, q.CorrectOption, b.StationId, island, .5f), "Correct in-field application solves the mission.");
            Check(!OfflineFieldExpeditionRules.RecordAnswer(journal, grade, island, q.Id, q.CorrectOption, b.StationId, island, .5f), "Duplicate answer cannot repeat progress.");
            Check(OfflineFieldExpeditionRules.CanClaim(journal, grade, island), "Two inspections plus correct math unlock the one-time claim.");
            journal.Add(OfflineFieldExpeditionRules.RewardKey(grade, island));
            Check(OfflineFieldExpeditionRules.Steps(journal, grade, island) == 3 && !OfflineFieldExpeditionRules.CanClaim(journal, grade, island), "Reward receipt prevents repeated claim.");
            Check(OfflineFieldExpeditionRules.Steps(journal, grade == 9 ? 7 : grade + 1, island) == 0, "Each grade resumes independently.");
            Check(OfflineFieldExpeditionRules.Steps(journal, grade, (island + 1) % 3) == 0, "Other islands retain independent progress.");
        }
        Check(optionSlots.Count == 4, "Answer slots vary rather than exposing one fixed correct button.");
        Check((3 * 4 + 1 * 8) * 8 == 5 * (8 * 4), "Fraction arithmetic identity: 3/8 + 1/4 = 5/8 (cross multiplied).");
        Check(18 * 8 / 3 == 48 && 64 * 3 / 4 - 64 * 3 / 8 == 24, "Volume application identities.");
        Check(3 + 4 + 5 == 12 && 6 * 6 + 8 * 8 == 10 * 10 && 9 * 12 / 2 == 54, "Geometry application identities.");
        Check(2 * 4 + 3 == 11 && 3 * 5 + 5 == 20 && 2 * (8 + 3) == 3 * 8 - 2, "Equation substitution identities.");
        Check(25 / (2 + 3) * 2 == 10 && 80m * .75m == 60m && 80m * .75m * 1.20m == 72m, "Ratio and successive-percent application identities.");
        Check(6 * 2 * 2 == 24 && 3 * 4 * 5 == 60 && 6 * 8 * 10 == 480, "Solid surface/volume/scaling identities.");
        Check((2 + 4 + 4 + 6) / 4m == 4m && new[] { 2, 4, 4, 6 }.GroupBy(x => x).OrderByDescending(g => g.Count()).First().Key == 4
            && (3m / 5m * 2m / 4m) == .3m, "Mean, mode and dependent-draw application identities.");
        Console.WriteLine("Field expeditions: " + checks + " checks passed across6physicalregions×grades7–9; twelve observation nodes, eighteen original application questions, old receipts preserved, no remote/order/wrong-answer/repeat rewards. Actual world movement and Unity persistence are separate Editor checks.");
    }
}
