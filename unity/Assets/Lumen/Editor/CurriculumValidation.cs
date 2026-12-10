#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Lumen.Content;
using Lumen.Core;
using Lumen.Runtime;
using UnityEditor;
using UnityEngine;

namespace Lumen.Editor
{
    public static class CurriculumValidation
    {
        [MenuItem("Numerion/Validate Curriculum")]
        public static void Run()
        {
            var notationFont = Resources.Load<Font>("Fonts/DejaVuSansCondensed");
            const string notation = "CO₂ Na⁺ Na⁻ H₂O → ⇌ ₀₁₂₃₄₅₆₇₈₉ ⁰¹²³⁴⁵⁶⁷⁸⁹ ⁿₙₚ √ × ÷ − ≤ ≥ Δ";
            Require(notationFont != null && notation.Where(c => !char.IsWhiteSpace(c)).All(notationFont.HasCharacter),
                "The bundled study font keeps indices, charges, reaction arrows and math notation readable.");
            var baseline = UnityCurriculum.LoadResources();
            string questions = Resources.Load<TextAsset>("Content/curriculum").text;
            string lessons = Resources.Load<TextAsset>("Content/lessons").text;
            var first = baseline.Catalog.Questions[0];
            string firstLessonId = Regex.Match(lessons, "\"Id\"\\s*:\\s*\"([A-Za-z0-9._-]+)\"").Groups[1].Value;
            var chapter = Enumerable.Range(7, 3).SelectMany(grade => baseline.Catalog.Sections
                .SelectMany(section => baseline.LessonsFor(grade, section.Subject))).Single(lesson => lesson.Id == firstLessonId);
            string newQuestion = UniqueFixtureId(baseline, "validation-custom-question");
            string newLesson = UniqueFixtureId(baseline, "validation-custom-lesson");
            const string newPrompt = "Autorská zmena otázky.", newTitle = "Autorská zmena lekcie";
            string editedQuestions = ReplaceFirstText(questions.Replace(Quote(first.Id), Quote(newQuestion)), "Prompt", newPrompt);
            string editedLessons = ReplaceFirstText(lessons.Replace(Quote(chapter.Id), Quote(newLesson)), "Title", newTitle);
            var edited = UnityCurriculum.Read(editedQuestions, editedLessons);
            Require(edited.Catalog.Find(first.Id) == null && edited.Catalog.Find(newQuestion)?.Prompt == newPrompt,
                "An edited question ID and prompt come from the JSON.");
            var updatedChapter = edited.LessonsFor(chapter.Grade, chapter.Subject)[0];
            Require(updatedChapter.Id == newLesson && updatedChapter.Title == newTitle,
                "An edited lesson ID and title come from its independent JSON.");

            var save = new GameSave();
            save.Profile.Grade = first.Grade;
            save.Profile.Progress.Coins = 37;
            save.Profile.Progress.ClaimedQuestIds.Add("validation-claim");
            save.Profile.Progress.ActiveQuestionId = newQuestion;
            save.Profile.Progress.ActiveQuestionIsPractice = true;
            save.ActiveStudyTest = new StudyTest { Id = "validation-test", Grade = first.Grade, Subject = first.Subject,
                QuestionIds = new[] { newQuestion }, Answers = new[] { -1 } };
            SaveNormalization.ValidateCurriculumProgress(save, edited);
            Require(save.ActiveStudyTest != null && save.Profile.Progress.ActiveQuestionId == newQuestion,
                "A save can continue an active question and test from the edited catalog.");
            SaveNormalization.ValidateCurriculumProgress(save, baseline);
            Require(save.ActiveStudyTest == null && save.Profile.Progress.ActiveQuestionId == "" && !save.Profile.Progress.ActiveQuestionIsPractice
                && save.Profile.Progress.Coins == 37 && save.Profile.Progress.ClaimedQuestIds.Contains("validation-claim"),
                "Removing an active ID discards only the affected in-flight entries.");

            for (int grade = 7; grade <= 9; grade++)
            foreach (var section in edited.Catalog.Sections)
            {
                var profile = new PlayerProfile { Grade = grade };
                var test = edited.StudyTests.CreateTest(profile, section.Subject, 17);
                var practice = new LearningService(edited.Catalog).BeginQuestion(profile, section.Subject, DateTime.UtcNow, true);
                Require(test.QuestionIds.Length == 6 && test.QuestionIds.All(id =>
                        edited.Catalog.Find(id)?.Grade == grade && edited.Catalog.Find(id)?.Subject == section.Subject)
                    && practice?.Grade == grade && practice?.Subject == section.Subject && edited.LessonsFor(grade, section.Subject).Count > 0,
                    "Practice, test and lesson lookup cover " + grade + "/" + section.Subject);
            }

            string missingCorrectOption = new Regex("\"CorrectOption\"\\s*:").Replace(questions, "\"FixtureMissingCorrectOption\":", 1);
            ExpectFailure(missingCorrectOption, lessons, "CorrectOption");
            ExpectFailure(questions.Replace(Quote(first.Id), Quote(baseline.Catalog.Questions[1].Id)), lessons, "Duplicitné Id");
            ValidateQuestionAuthoring(baseline, lessons);
            ValidateLessonAuthoring(baseline, chapter);
            ValidateBookPages(baseline);
            ValidateConfiguredStudyTests(baseline, questions, lessons);
            ValidateSchoolPack(baseline);
            Debug.Log("NUMERION_CURRICULUM_PASS: canonical Resources, authored IDs, 18 grade/subject groups and safe save continuation.");
        }

        private static void ValidateSchoolPack(UnityCurriculum math)
        {
            var school = UnityCurriculum.LoadSchoolResources();
            Require(math.Catalog.Sections.Select(section => section.Subject).SequenceEqual(CurriculumLabels.MathTopics)
                && school.Catalog.Sections.Select(section => section.Subject).ToHashSet().SetEquals(CurriculumLabels.SchoolTopics)
                && !school.Catalog.Questions.Any(question => math.Catalog.Find(question.Id) != null),
                "School content must not change the topics or question IDs available to math and online duels.");

            int chapterCount = 0;
            foreach (int grade in Enumerable.Range(7, 3))
            foreach (var section in school.Catalog.Sections)
            {
                var chapters = school.LessonsFor(grade, section.Subject);
                foreach (var chapter in chapters)
                {
                    var practice = LessonBook.Create(chapter, school.Catalog.Questions).Where(page => page.Options.Length > 0).ToArray();
                    Require(practice.Length == 2 && practice.All(page => school.Catalog.Questions.Any(question => question.Grade == grade
                        && question.Subject == section.Subject && question.Prompt == page.Text && question.Explanation == page.Answer)),
                        "Study pages show practice from the same school subject and grade.");
                    chapterCount++;
                }
                var save = new GameSave();
                save.Profile.Grade = grade;
                var service = school.StudyTests;
                save.ActiveStudyTest = service.CreateTest(save.Profile, section.Subject, 19);
                var first = service.CurrentQuestion(save.ActiveStudyTest);
                Require(first != null && first.Grade == grade && first.Subject == section.Subject && !math.StudyTests.IsValid(save.ActiveStudyTest),
                    "School tests use their own grade and subject pack.");
                int wrongOption = (first.CorrectOption + 1) % first.Options.Length;
                var answer = service.Submit(save.ActiveStudyTest, first.Id, wrongOption);
                Require(answer.Accepted && !answer.Correct && answer.Explanation == first.Explanation, "Wrong answers explain the solution.");
                save = SaveNormalization.NormalizeSaveJson(SaveNormalization.ToJson(save));
                var test = save.ActiveStudyTest;
                Require(test != null && test.NextIndex == 1 && test.Answers[0] == wrongOption,
                    "A saved school test retains its unfinished attempt and submitted answer.");
                while (service.CurrentQuestion(test) is Question question)
                    Require(service.Submit(test, question.Id, question.CorrectOption).Correct, "School test accepts its expected answers.");
                var result = service.Results(test);
                Require(result.Passed && result.CorrectCount == 5 && result.TotalCount == 6
                    && result.WrongAnswers.Length == 1 && result.WrongAnswers[0].QuestionId == first.Id,
                    "The review counts answers and keeps the right mistake.");
                Require(service.ClaimReward(save.Profile, test).Claimed && !service.ClaimReward(save.Profile, test).Claimed,
                    "A school test gives its first pass reward once.");
            }

            var templateTopic = school.Catalog.Sections[0].Subject;
            const int templateGrade = 8;
            int count = UnityCurriculum.StudyTestQuestionCount;
            var template = new StudyTest
            {
                Id = UnityCurriculum.StudyTestAssetName(templateGrade, templateTopic), Grade = templateGrade, Subject = templateTopic,
                QuestionIds = school.Catalog.Questions.Where(q => q.Grade == templateGrade && q.Subject == templateTopic)
                    .Take(count).Reverse().Select(q => q.Id).ToArray(),
                Answers = Enumerable.Repeat(-1, count).ToArray()
            };
            string questions = Resources.Load<TextAsset>(UnityCurriculum.SchoolQuestionPath).text;
            string lessons = Resources.Load<TextAsset>(UnityCurriculum.SchoolLessonPath).text;
            var configured = ReadTemplate().StudyTests.CreateTest(new PlayerProfile { Grade = templateGrade }, templateTopic, 73);
            Require(configured.QuestionIds.SequenceEqual(template.QuestionIds), "School tests preserve the teacher's chosen order.");
            template.QuestionIds[0] = school.Catalog.Questions.First(q => q.Grade == templateGrade && q.Subject != templateTopic).Id;
            bool rejected = false;
            try { ReadTemplate(); }
            catch (InvalidOperationException error) when (error.Message.Contains(UnityCurriculum.SchoolStudyTestResourceFolder)) { rejected = true; }
            Require(rejected, "School test settings reject a question from another subject.");
            Debug.Log("NUMERION_SCHOOL_PACK_PASS: " + school.Catalog.Questions.Count + " questions, " + chapterCount
                + " chapters, grade-filtered assessment, save continuation and editable templates.");

            UnityCurriculum ReadTemplate() => UnityCurriculum.ReadSchool(questions, lessons,
                new[] { new KeyValuePair<string, string>(template.Id, JsonUtility.ToJson(template)) });
        }

        private static void ValidateBookPages(UnityCurriculum curriculum)
        {
            int count = 0;
            foreach (int grade in Enumerable.Range(7, 3))
            foreach (var section in curriculum.Catalog.Sections)
            {
                var chapters = curriculum.LessonsFor(grade, section.Subject);
                for (int index = 0; index < chapters.Count; index++)
                {
                    var pages = LessonBook.Create(chapters[index], curriculum.Catalog.Questions, index);
                    Require(pages.Length >= 5 && pages[0].Label == "Výklad" && pages.Last().Label == "Zhrnutie"
                        && pages.Any(page => page.Label == "Riešený príklad") && pages.All(page => page.Text.Length > 0),
                        "Lessons include dedicated theory, example and summary pages.");
                    var practice = pages.Where(page => page.Options.Length > 0).ToArray();
                    Require(practice.Length == 2 && practice[0].Text != practice[1].Text &&
                        practice.All(page => curriculum.Catalog.Questions.Any(question => question.Grade == grade &&
                            question.Subject == section.Subject && question.Prompt == page.Text &&
                            question.CorrectOption == page.CorrectOption && question.Explanation == page.Answer)),
                        "Book exercises have the right grade, topic and solution.");
                    count++;
                }
            }
            var longText = string.Join(" ", Enumerable.Repeat("Príklad", 200));
            var imported = LessonBook.Create(new Lesson { Title = "Autorská kapitola", Explanation = longText }, null);
            Require(imported.Length > 1 && string.Join(" ", imported.Select(page => page.Text)) == longText,
                "Long single-paragraph lessons are paginated without losing words.");
            ValidateCuratedBookExercises();
            Debug.Log("NUMERION_LESSON_BOOK_PASS: " + count + " chapters, separate pages and matching practice.");
        }

        private static void ValidateCuratedBookExercises()
        {
            var chapter = new Lesson { Id = "lesson-g7-s0-02", Grade = 7, Subject = Subject.Mathematics };
            var bank = Enumerable.Range(7, 6).Select(number => new Question
            {
                Id = "math-g7-s0-" + number.ToString("00"), Grade = 7, Subject = Subject.Mathematics,
                Prompt = "Cvičenie " + number, Options = new[] { "1", "2", "3", "4" }, CorrectOption = 0,
                Explanation = "Postup " + number, Difficulty = number % 3 + 1,
            }).ToArray();

            var exercises = LessonBook.Create(chapter, bank).Select(page => page.Text);
            Require(exercises.SequenceEqual(new[] { bank[4].Prompt, bank[5].Prompt }),
                "The assigned exercises follow a built-in chapter after its order or difficulty changes.");

            var changedBank = bank.Take(5).ToArray();
            var fallback = LessonBook.Create(chapter, changedBank).Select(page => page.Text).ToArray();
            chapter.Id = "teacher-fractions";
            var teacherBook = LessonBook.Create(chapter, changedBank).Select(page => page.Text);
            Require(fallback.Length == 2 && fallback.SequenceEqual(teacherBook),
                "A replaced question bank supplies the same topic-based exercises as a teacher-authored chapter.");
        }

        private static void ValidateLessonAuthoring(UnityCurriculum baseline, Lesson chapter)
        {
            string original = LessonAuthoringFile.ReadLessons();
            var draft = LessonAuthoringFile.CreateDraft(baseline, chapter.Grade, chapter.Subject);
            draft.Title = "Priama úmera";
            draft.Explanation = "Ak počet zdvojnásobíme, zdvojnásobí sa aj cena.";
            draft.WorkedExample = "2 zošity stoja 4 €.\n4 zošity stoja 8 €.";
            draft.Takeaway = "Cena za jeden kus zostáva rovnaká.";
            draft.SourceUrl = chapter.SourceUrl;
            string added = LessonAuthoringFile.Update(original, null, draft);
            var chapters = LessonAuthoringFile.ReadCurriculum(added).LessonsFor(chapter.Grade, chapter.Subject);
            Require(chapters.Count == baseline.LessonsFor(chapter.Grade, chapter.Subject).Count + 1
                && chapters.Last().Id == draft.Id && chapters.Last().WorkedExample == draft.WorkedExample,
                "The textbook editor appends a chapter with a unique ID and preserves multiline examples.");
            string priorChapter = JsonUtility.ToJson(chapters[0]);
            draft.Title = "Cena za jeden kus";
            string updated = LessonAuthoringFile.Update(added, draft.Id, draft);
            var result = LessonAuthoringFile.ReadCurriculum(updated).LessonsFor(chapter.Grade, chapter.Subject);
            Require(result.Last().Title == draft.Title && JsonUtility.ToJson(result[0]) == priorChapter,
                "A chapter edit preserves the ID and other chapters.");
            Require(LessonAuthoringFile.ReadLessons() == original, "Textbook validation leaves the source file unchanged.");
            Debug.Log("NUMERION_TEXTBOOK_EDITOR_PASS: append, edit, multiline fields and preservation.");
        }

        private static void ValidateConfiguredStudyTests(UnityCurriculum baseline, string questions, string lessons)
        {
            var first = baseline.Catalog.Questions[0];
            int count = UnityCurriculum.StudyTestQuestionCount;
            var fixture = new StudyTest
            {
                Id = UnityCurriculum.StudyTestAssetName(first.Grade, first.Subject), Grade = first.Grade, Subject = first.Subject,
                QuestionIds = baseline.Catalog.Questions.Where(q => q.Grade == first.Grade && q.Subject == first.Subject)
                    .Take(count).Reverse().Select(q => q.Id).ToArray(),
                Answers = Enumerable.Repeat(-1, count).ToArray()
            };
            var profile = new PlayerProfile { Grade = first.Grade };
            var configured = WithTest(fixture).StudyTests;
            var test = configured.CreateTest(profile, first.Subject, 19);
            var next = configured.CreateTest(profile, first.Subject, 71);
            Require(test.Id != next.Id && test.QuestionIds.SequenceEqual(fixture.QuestionIds)
                && next.QuestionIds.SequenceEqual(fixture.QuestionIds) && next.Answers.All(answer => answer == -1),
                "Each pupil gets a new test with the teacher's questions in the saved order.");
            var firstQuestion = configured.CurrentQuestion(test);
            Require(configured.Submit(test, firstQuestion.Id, firstQuestion.CorrectOption).Correct && next.NextIndex == 0,
                "Answering an authored test does not change the template or another pupil's test.");
            Require(configured.CreateTest(profile, first.Subject, 19, 1).QuestionIds.Length == 1,
                "A separate short practice test keeps its requested size.");

            var duplicate = JsonUtility.FromJson<StudyTest>(JsonUtility.ToJson(fixture));
            duplicate.QuestionIds[0] = duplicate.QuestionIds[1];
            ExpectInvalidTemplate(duplicate);
            var mixedGrade = JsonUtility.FromJson<StudyTest>(JsonUtility.ToJson(fixture));
            mixedGrade.QuestionIds[0] = baseline.Catalog.Questions.First(q => q.Grade != first.Grade).Id;
            ExpectInvalidTemplate(mixedGrade);

            fixture.QuestionIds = Array.Empty<string>();
            fixture.Answers = Array.Empty<int>();
            var automatic = WithTest(fixture).StudyTests;
            var fallback = UnityCurriculum.Read(questions, lessons).StudyTests;
            Require(automatic.CreateTest(profile, first.Subject, 19).QuestionIds.SequenceEqual(
                    fallback.CreateTest(profile, first.Subject, 19).QuestionIds)
                && automatic.IsValid(test), "Automatic selection resumes and existing tests retain their progress.");
            Debug.Log("NUMERION_TEACHER_TESTS_PASS: ordered selection, independent attempts, validation and automatic fallback.");

            UnityCurriculum WithTest(StudyTest definition) => UnityCurriculum.Read(questions, lessons,
                new[] { new KeyValuePair<string, string>(definition.Id, JsonUtility.ToJson(definition)) });

            void ExpectInvalidTemplate(StudyTest invalid)
            {
                try { WithTest(invalid); }
                catch (InvalidOperationException error) when (error.Message.Contains("šesť rôznych otázok")) { return; }
                throw new InvalidOperationException("Invalid teacher test was not rejected.");
            }
        }

        private static void ValidateQuestionAuthoring(UnityCurriculum baseline, string lessons)
        {
            string original = QuestionAuthoringFile.ReadQuestions();
            var first = baseline.Catalog.Questions[0];
            string id = UniqueFixtureId(baseline, "validation-question-editor");
            var draft = new Question
            {
                Id = id, Grade = first.Grade, Subject = first.Subject, SectionId = first.SectionId,
                AgeBand = first.AgeBand, Difficulty = first.Difficulty, Prompt = "Koľko je 2 + 2?",
                Options = new[] { "1", "2", "3", "4" }, CorrectOption = 3,
                Explanation = "Sčítame dve dvojky.", SourceUrl = first.SourceUrl
            };
            string added = QuestionAuthoringFile.Update(original, "", draft);
            var catalog = QuestionAuthoringFile.ReadCatalog(added);
            Require(catalog.Questions.Count == baseline.Catalog.Questions.Count + 1
                && catalog.Find(id)?.Options[3] == "4" && catalog.Find(id).CorrectOption == 3,
                "The question editor appends a valid question to the existing bank.");

            draft.Explanation = "Dve dvojky sú spolu štyri.\nSkontroluj súčet.";
            string edited = QuestionAuthoringFile.Update(added, id, draft);
            catalog = QuestionAuthoringFile.ReadCatalog(edited);
            Require(catalog.Questions.Count == baseline.Catalog.Questions.Count + 1
                && catalog.Find(id)?.Explanation == draft.Explanation
                && JsonUtility.ToJson(catalog.Find(first.Id)) == JsonUtility.ToJson(first),
                "Editing keeps the ID, multiline Slovak text and other questions intact.");

            draft.Options[0] = draft.Options[3];
            ExpectFailure(QuestionAuthoringFile.Update(added, id, draft), lessons, "štyri rôzne");
            Require(QuestionAuthoringFile.ReadQuestions() == original, "Authoring validation leaves the source file unchanged.");
            ValidateQuestionFileWrite(original, edited);
            Debug.Log("NUMERION_QUESTION_EDITOR_PASS: add, edit, validation, file replacement and stale change protection.");
        }

        private static void ValidateQuestionFileWrite(string original, string edited)
        {
            string path = Path.GetTempFileName();
            try
            {
                File.WriteAllText(path, original);
                Require(QuestionAuthoringFile.ReplaceFile(path, original, edited)
                    && Encoding.UTF8.GetString(File.ReadAllBytes(path)) == edited,
                    "The editor writes the complete updated file.");

                bool rejectedStaleDraft = false;
                try { QuestionAuthoringFile.ReplaceFile(path, original, original); }
                catch (InvalidOperationException) { rejectedStaleDraft = true; }
                Require(rejectedStaleDraft && Encoding.UTF8.GetString(File.ReadAllBytes(path)) == edited,
                    "A stale draft leaves the newer file unchanged.");
            }
            finally { File.Delete(path); }
        }

        private static string Quote(string value) => "\"" + value + "\"";

        private static string ReplaceFirstText(string json, string field, string value)
        {
            var property = new Regex(Quote(field) + "\\s*:\\s*\"(?:\\\\.|[^\"\\\\])*\"");
            return property.Replace(json, Quote(field) + ": " + Quote(value), 1);
        }

        private static string UniqueFixtureId(UnityCurriculum curriculum, string prefix)
        {
            string id = prefix;
            while (curriculum.Catalog.Find(id) != null || curriculum.Catalog.Sections.Any(section => section.Id == id)
                || Enumerable.Range(7, 3).Any(grade => curriculum.Catalog.Sections.Any(section =>
                    curriculum.LessonsFor(grade, section.Subject).Any(lesson => lesson.Id == id))))
                id += "-x";
            return id;
        }

        private static void ExpectFailure(string questions, string lessons, string message)
        {
            try { UnityCurriculum.Read(questions, lessons); }
            catch (InvalidOperationException error) when (error.Message.Contains(message)) { return; }
            throw new InvalidOperationException("Invalid curriculum was not rejected for " + message);
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("Curriculum validation: " + message);
        }
    }
}
#endif
