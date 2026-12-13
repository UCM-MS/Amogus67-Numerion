using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Lumen.Core;

internal static class Program
{
    private static int checks;
    private static readonly DateTime Now = new DateTime(2026, 11, 2, 12, 0, 0, DateTimeKind.Utc);
    private static void Check(bool value, string message) { checks++; if (!value) throw new Exception(message); }
    private static string Snapshot(PlayerProgress p) => p.XP + ":" + p.Coins + ":" + p.PetXP + ":" + p.Attempts.Count;

    public static void Main()
    {
        var catalog = ContentCatalog.CreateDefault(); var learning = new LearningService(catalog);
        Check(catalog.Questions.Count == 216 && catalog.Sections.Count == 6, "216 mathematics challenges and six strands");
        Check(catalog.Questions.Select(q => q.Id).Distinct().Count() == catalog.Questions.Count, "unique stable question IDs");
        Check(catalog.Questions.All(q => q.Id.StartsWith("math-g") && q.Grade >= 7 && q.Grade <= 9), "all questions belong to the new math curriculum");
        Check(LessonCatalog.All.Length == 18, "eighteen textbook chapters");
        foreach (var lesson in LessonCatalog.All)
        {
            Check(lesson.Explanation.Length > 280 && lesson.WorkedExample.Length > 90 && lesson.Takeaway.Length > 35,
                "substantive lesson and worked example: " + lesson.Id);
            Check(LessonCatalog.GetLessons(lesson.Grade, lesson.Subject).Count == 1, "lesson is discoverable by grade and strand");
        }

        foreach (int grade in new[] { 7, 8, 9 })
        {
            Check(catalog.Questions.Count(q => q.Grade == grade) == 72, "72 questions per grade");
            for (int i = 0; i < 4; i++) Check(catalog.Questions.Count(q => q.Grade == grade && q.CorrectOption == i) == 18, "balanced answer positions");
            foreach (Subject strand in CurriculumLabels.MathTopics)
            {
                var pool = catalog.Questions.Where(q => q.Grade == grade && q.Subject == strand).ToArray();
                Check(pool.Length == 12 && pool.Select(q => q.Difficulty).Distinct().Count() == 4, "topic has twelve questions across four difficulty levels");
                var p = new PlayerProfile { Grade = grade };
                var seen = new HashSet<string>();
                for (int n = 0; n < pool.Length; n++)
                {
                    var q = learning.BeginQuestion(p, strand, Now);
                    Check(q != null && q.Grade == grade && q.Subject == strand && seen.Add(q.Id), "adaptive selection stays in grade/topic without repeating");
                    var outside = catalog.Questions.First(x => x.Id != q.Id);
                    Check(!learning.SubmitAnswer(p, outside.Id, outside.CorrectOption, Now).Accepted, "unopened question rejected");
                    var answer = learning.SubmitAnswer(p, q.Id, q.CorrectOption, Now);
                    Check(answer.Accepted && answer.Correct && answer.XpAwarded > 0 && !string.IsNullOrEmpty(answer.Explanation), "first answer earns explained reward");
                    var before = Snapshot(p.Progress);
                    Check(!learning.SubmitAnswer(p, q.Id, q.CorrectOption, Now).Accepted && Snapshot(p.Progress) == before, "answer replay cannot mint rewards");
                }
                Check(learning.BeginQuestion(p, strand, Now) == null, "completed topic has no new questions");
                var practice = learning.BeginQuestion(p, strand, Now, true); var beforePractice = Snapshot(p.Progress);
                var practiceAnswer = learning.SubmitAnswer(p, practice.Id, practice.CorrectOption, Now);
                Check(practiceAnswer.Accepted && practiceAnswer.Practice && Snapshot(p.Progress) == beforePractice, "practice provides explanation but no XP/currency/attempt farming");
                var quest = learning.GetQuests(p, Now).First(q => q.Id == "math.g" + grade + ".s" + (int)strand);
                Check(quest.Complete && learning.ClaimQuest(p, quest.Id, Now).Claimed, "grade/topic expedition reward available");
                Check(!learning.ClaimQuest(p, quest.Id, Now).Claimed, "topic expedition reward exactly once");
                int mastery = learning.GetMastery(p, strand).TotalAnswers;
                p.Grade = grade == 9 ? 7 : grade + 1;
                Check(learning.GetMastery(p, strand).TotalAnswers == 0 && mastery == pool.Length, "mastery is independent between grades");

                // A real content upgrade must keep completed saves useful without
                // reopening their old rewards or losing the eight historical IDs.
                var imported = new PlayerProfile { Grade = grade, SchemaVersion = 2 };
                imported.Progress.XP = 410; imported.Progress.Coins = 217;
                string questId = "math.g" + grade + ".s" + (int)strand;
                imported.Progress.ClaimedQuestIds.Add(questId);
                string questionPrefix = "math-g" + grade + "-s" + (int)strand + "-";
                var originalIds = Enumerable.Range(1, 8).Select(i => questionPrefix + i.ToString("00")).ToArray();
                var additions = Enumerable.Range(9, 4).Select(i => questionPrefix + i.ToString("00")).ToHashSet();
                foreach (string id in originalIds)
                    imported.Progress.Attempts.Add(new QuestionAttempt { QuestionId = id, Grade = grade, Subject = strand, Correct = true });
                var newIds = new HashSet<string>();
                for (int i = 0; i < additions.Count; i++)
                {
                    var added = learning.BeginQuestion(imported, strand, Now);
                    Check(added != null && additions.Contains(added.Id) && newIds.Add(added.Id),
                        "completed legacy topic receives only distinct added tasks");
                    Check(learning.SubmitAnswer(imported, added.Id, added.CorrectOption, Now).Correct,
                        "new task remains rewardable after importing original answers");
                }
                Check(learning.BeginQuestion(imported, strand, Now) == null && imported.Progress.Attempts.Count == pool.Length,
                    "expanded pool completes after four added answers without replaying original work");
                Check(originalIds.All(id => imported.Progress.Attempts.Count(a => a.QuestionId == id) == 1)
                    && imported.Progress.XP > 410 && imported.Progress.Coins > 217,
                    "upgrade preserves historical answers and existing balances");
                var importedBalance = Snapshot(imported.Progress);
                Check(!learning.ClaimQuest(imported, questId, Now).Claimed && Snapshot(imported.Progress) == importedBalance,
                    "catalog expansion cannot reopen an already claimed topic reward");
            }
        }

        var legacy = new PlayerProfile { Grade = 0, SchemaVersion = 1 };
        legacy.Progress.XP = 73; legacy.Progress.Coins = 52;
        legacy.Progress.Attempts.Add(new QuestionAttempt { QuestionId = "old-question", Subject = Subject.Mathematics, Grade = 0 });
        ProfileRules.Normalize(legacy);
        Check(legacy.Grade == 7 && legacy.SchemaVersion == 2 && legacy.Progress.XP == 73 && legacy.Progress.Coins == 52,
            "legacy migration defaults grade while preserving earned progression");
        Check(learning.GetQuests(legacy, Now).First(q => q.Id == "math.g7.s0").Current == 0, "old non-math attempts do not complete new grade quests");
        var switchProfile = new PlayerProfile { Grade = 7 };
        var oldActive = learning.BeginQuestion(switchProfile, Subject.Mathematics, Now);
        switchProfile.Grade = 9;
        Check(!learning.SubmitAnswer(switchProfile, oldActive.Id, oldActive.CorrectOption, Now).Accepted, "grade switch invalidates an old active answer");
        Check(learning.BeginQuestion(switchProfile, Subject.Mathematics, Now).Grade == 9, "new grade selects its own content");

        var pendingLegacy = new PlayerProfile { Grade = 8 };
        foreach (int index in Enumerable.Range(1, 5))
            pendingLegacy.Progress.Attempts.Add(new QuestionAttempt { QuestionId = "math-g8-s2-" + index.ToString("00"),
                Grade = 8, Subject = Subject.Nature, Correct = true });
        pendingLegacy.Progress.ActiveQuestionId = "math-g8-s2-06";
        var pendingQuestion = learning.BeginQuestion(pendingLegacy, Subject.Nature, Now);
        Check(pendingQuestion.Id == "math-g8-s2-06", "an unanswered original active question survives the bank expansion");
        Check(learning.SubmitAnswer(pendingLegacy, pendingQuestion.Id, pendingQuestion.CorrectOption, Now).Accepted,
            "pending original question remains answerable under its stable mapping");
        var nextQuestion = learning.BeginQuestion(pendingLegacy, Subject.Nature, Now);
        Check(nextQuestion?.Grade == 8 && nextQuestion.Subject == Subject.Nature
            && pendingLegacy.Progress.Attempts.All(attempt => attempt.QuestionId != nextQuestion.Id),
            "finishing a pending original question continues with an unanswered task in the same grade and topic");

        var tests = new StudyTestService(catalog); var profile = new PlayerProfile { Grade = 8 };
        var test = tests.CreateTest(profile, Subject.History, 42);
        var same = tests.CreateTest(profile, Subject.History, 42);
        Check(test.QuestionIds.SequenceEqual(same.QuestionIds) && test.Id != same.Id, "seed reproduces order but sessions have separate IDs");
        Check(!tests.Results(test).Completed && tests.Results(test).WrongAnswers.Length == 0, "unfinished test does not expose a final answer review");
        Check(!tests.Submit(test, test.QuestionIds[5], 0).Accepted, "out-of-order test answer rejected");
        Check(!tests.Submit(test, "unknown", 0).Accepted && !tests.Submit(test, test.QuestionIds[0], 4).Accepted, "invalid test inputs rejected");
        for (int i = 0; i < 6; i++)
        {
            var q = tests.CurrentQuestion(test); int choice = i == 2 ? (q.CorrectOption + 1) % 4 : q.CorrectOption;
            Check(tests.Submit(test, q.Id, choice).Accepted, "ordered test answer accepted");
            Check(tests.Submit(test, q.Id, choice).AlreadyAnswered, "test replay rejected");
        }
        var result = tests.Results(test);
        Check(result.Completed && result.CorrectCount == 5 && result.Percent == 83 && result.Passed, "computed test result uses submitted answers");
        Check(result.WrongAnswers.Length == 1 && result.WrongAnswers[0].Explanation.Length > 35
            && result.WrongAnswers[0].CorrectAnswer != result.WrongAnswers[0].SelectedAnswer, "wrong answer review includes solution and selected answer");
        Check(tests.ClaimReward(profile, test).Claimed, "first passed full test earns reward");
        var after = Snapshot(profile.Progress);
        Check(!tests.ClaimReward(profile, test).Claimed && Snapshot(profile.Progress) == after, "test reward replay cannot change balance");
        var repeat = tests.CreateTest(profile, Subject.History, 99);
        Complete(tests, repeat, true);
        Check(!tests.ClaimReward(profile, repeat).Claimed && Snapshot(profile.Progress) == after, "new seed/session cannot farm grade/topic reward");
        var failed = tests.CreateTest(profile, Subject.Languages, 10); Complete(tests, failed, false);
        Check(!tests.Results(failed).Passed && !tests.ClaimReward(profile, failed).Claimed, "failed test gives no pass reward");
        var shortTest = tests.CreateTest(profile, Subject.Nature, 3, 1); Complete(tests, shortTest, true);
        Check(!tests.ClaimReward(profile, shortTest).Claimed, "single-question practice cannot claim full-test reward");
        var malformed = tests.CreateTest(profile, Subject.Nature, 4); malformed.QuestionIds[1] = malformed.QuestionIds[0];
        Check(tests.CurrentQuestion(malformed) == null && !tests.Results(malformed).Completed, "duplicate test question IDs rejected");
        var invalidAnswer = tests.CreateTest(profile, Subject.Nature, 4); invalidAnswer.Answers[0] = 5;
        Check(!tests.Results(invalidAnswer).Completed && tests.CurrentQuestion(invalidAnswer) == null, "tampered option index rejected before review indexing");
        var another = tests.CreateTest(profile, Subject.Nature, 8); Complete(tests, another, true); profile.Grade = 7;
        Check(!tests.ClaimReward(profile, another).Claimed, "test cannot award under the wrong grade");
        profile.Grade = 8; Check(tests.ClaimReward(profile, another).Claimed, "returning to test grade permits its legitimate first pass reward");

        var oldStudy = new StudyTest { Id = "saved-before-numerion-expansion", Grade = 7, Subject = Subject.Mathematics,
            QuestionIds = Enumerable.Range(1, 6).Select(i => "math-g7-s0-" + i.ToString("00")).ToArray(),
            Answers = Enumerable.Repeat(-1, 6).ToArray() };
        Check(tests.CurrentQuestion(oldStudy)?.Id == "math-g7-s0-01", "saved six-question test remains valid in the expanded pool");
        Complete(tests, oldStudy, true);
        Check(tests.Results(oldStudy).CorrectCount == 6 && tests.Results(oldStudy).Percent == 100,
            "saved original test grades against unchanged historical question values");
        var oldStudyProfile = new PlayerProfile { Grade = 7 };
        Check(tests.ClaimReward(oldStudyProfile, oldStudy).Claimed, "completed pre-expansion test still receives its legitimate first reward");
        var oldRewardBalance = Snapshot(oldStudyProfile.Progress);
        var replacement = tests.CreateTest(oldStudyProfile, Subject.Mathematics, 91); Complete(tests, replacement, true);
        Check(!tests.ClaimReward(oldStudyProfile, replacement).Claimed && Snapshot(oldStudyProfile.Progress) == oldRewardBalance,
            "added question IDs cannot farm the old grade-topic test reward");
        var sampled = new HashSet<string>();
        for (int seed = 1; seed <= 32; seed++)
        {
            var sample = tests.CreateTest(new PlayerProfile { Grade = 9 }, Subject.History, seed);
            Check(sample.QuestionIds.Length == 6 && sample.QuestionIds.Distinct().Count() == 6,
                "default topic tests remain six unique questions after bank expansion");
            foreach (string id in sample.QuestionIds) sampled.Add(id);
        }
        Check(sampled.SetEquals(catalog.Questions.Where(q => q.Grade == 9 && q.Subject == Subject.History).Select(q => q.Id)),
            "seeded topic tests can draw each of the twelve questions in their grade and topic");
        var boundaryProfile = new PlayerProfile { Grade = 9 };
        var boundary = tests.CreateTest(boundaryProfile, Subject.Science, 13);
        for (int i = 0; i < 6; i++)
        {
            var q = tests.CurrentQuestion(boundary);
            Check(tests.Submit(boundary, q.Id, i < 4 ? q.CorrectOption : (q.CorrectOption + 1) % 4).Accepted,
                "boundary test records four correct and two incorrect answers");
        }
        Check(tests.Results(boundary).Percent == 66 && !tests.Results(boundary).Passed && !tests.ClaimReward(boundaryProfile, boundary).Claimed,
            "four of six remains below the unchanged seventy-percent reward threshold");
        ValidateFieldBooks();
        Console.WriteLine("NUMERION_MATH_HARNESS_PASS: " + checks + " assertions, core math, field textbooks, saved tests and rewards.");
    }

    private static void ValidateFieldBooks()
    {
        var expected = new (string chapter, string a, string b)[]
        {
            ("g7-s0-strazcova-nadrz", "7/12", "1/2"), ("g8-s2-vahy-v-brane", "7 kg", "3x = 21"),
            ("g9-s3-lano-nad-roklinou", "17 m", "26,5 m"),
            ("g7-s1-dve-mierky", "80 m", "4 cm"), ("g8-s4-casomiera", "48 s", "38 s"),
            ("g9-s1-dve-zlavy", "96 mincí", "81 %"), ("chemistry-g7-slane-jazierko", "3 g", "8 %"),
            ("chemistry-g8-znacky-modelov", "8", "6"), ("chemistry-g9-materialy", "Priehľadnosť a odolnosť proti nárazu", "Veľká molekula s opakujúcimi sa stavebnými jednotkami"),
            ("physics-g7-ranna-hmla", "Kondenzáciu", "Rozptyľujú v nej svetlo drobné kvapky vody."),
            ("physics-g8-cesta-do-depa", "3 m/s", "4 m/s"), ("physics-g9-svetlo-majaka", "0,6 kWh", "100 W počas 4 h"),
            ("biology-g7-cesta-krvi", "Pľúcna žila", "Smer toku krvi vzhľadom na srdce"),
            ("biology-g8-potravova-siet", "Od kôrovca k rybe", "Producent"), ("biology-g9-skalny-zaznam", "A", "Vznikla po oboch preťatých vrstvách."),
            ("geography-g7-svah", "80 m", "Na svahu s vrstevnicami bližšie pri sebe"), ("geography-g8-rozvodie", "Rozvodie", "Aj povodie potoka B"),
            ("geography-g9-porovnanie-map", "10 km", "Nemôže byť kratšia než priama spojnica."),
            ("history-g7-dielna-pramenov", "Že mesto o výstavbu požiadalo", "Datované rozhodnutie príjemcu o tej istej žiadosti"),
            ("history-g8-tovarenska-brana", "V zábere pri stroji je jedna osoba.", "Dochádzková kniha tejto továrne pre daný deň"),
            ("history-g9-dve-svedectva", "Čas a miesto oboch pozorovaní", "Stále vychádzajú z jediného pôvodného svedectva.")
        };
        var questions = ReadRows<Question>("curriculum", "Questions");
        var lessons = ReadRows<Lesson>("lessons", "Lessons");
        foreach (var (chapter, a, b) in expected)
        {
            var lesson = lessons.Single(item => item.Id == "lesson-" + chapter);
            var pages = LessonBook.Create(lesson, questions, 3);
            Check(pages[0].Label == "Výklad" && pages.Last().Label == "Zhrnutie" && pages.Any(page => page.Label == "Riešený príklad"),
                "authored field chapter renders a lesson, example and summary: " + chapter);
            var exercises = pages.Where(page => page.Options.Length > 0).ToArray();
            Check(exercises.Length == 2, "two linked exercises for " + chapter);
            for (int i = 0; i < 2; i++)
            {
                string id = (CurriculumLabels.IsMathTopic(lesson.Subject) ? "math-" : "") + chapter + "-" + (i + 1);
                var question = questions.Single(item => item.Id == id);
                Check(exercises[i].Text == question.Prompt && exercises[i].Answer == question.Explanation
                    && exercises[i].Options[exercises[i].CorrectOption] == (i == 0 ? a : b),
                    "the correct authored question, answer and explanation reach the student: " + id);
            }
        }
    }

    private static T[] ReadRows<T>(string file, string property)
    {
        var options = new JsonSerializerOptions { IncludeFields = true };
        var result = new List<T>();
        foreach (string prefix in new[] { "", "school-" })
        {
            string path = Path.Combine(AppContext.BaseDirectory, "Content", prefix + file + ".json");
            using var document = JsonDocument.Parse(File.ReadAllBytes(path));
            result.AddRange(JsonSerializer.Deserialize<T[]>(document.RootElement.GetProperty(property).GetRawText(), options));
        }
        return result.ToArray();
    }

    private static void Complete(StudyTestService tests, StudyTest test, bool correct)
    {
        while (!test.Completed)
        {
            var q = tests.CurrentQuestion(test);
            var answer = tests.Submit(test, q.Id, correct ? q.CorrectOption : (q.CorrectOption + 1) % 4);
            Check(answer.Accepted, "helper completes a valid ordered test");
        }
    }
}
