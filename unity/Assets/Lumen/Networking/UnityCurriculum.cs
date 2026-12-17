using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Lumen.Core;
using UnityEngine;

namespace Lumen.Content
{
    /// <summary>Authored curriculum packs. The original math pack also serves native LAN hosts.</summary>
    public sealed class UnityCurriculum
    {
        private const string QuestionPath = "Content/curriculum", LessonPath = "Content/lessons";
        public const string SchoolQuestionPath = "Content/school-curriculum";
        public const string SchoolLessonPath = "Content/school-lessons";
        public const string SchoolStudyTestResourceFolder = "Content/SchoolStudyTests";
        public const string StudyTestResourceFolder = "Content/StudyTests";
        public const int StudyTestQuestionCount = 6;
        private static readonly Regex StableId = new Regex(@"\A[A-Za-z0-9._-]{1,100}\z");
        private static readonly Regex JsonTokens = new Regex(@"""(?:\\.|[^""\\])*""|[{}\[\]:]");
        private static UnityCurriculum current, school;
        private readonly IReadOnlyDictionary<(int Grade, Subject Topic), IReadOnlyList<Lesson>> lessons;

        public ContentCatalog Catalog { get; }
        public StudyTestService StudyTests { get; }
        public IReadOnlyList<Lesson> LessonsFor(int grade, Subject subject)
        {
            return lessons.TryGetValue((CurriculumLabels.NormalizeGrade(grade), subject), out var chapters)
                ? chapters : Array.Empty<Lesson>();
        }

        private UnityCurriculum(ContentCatalog catalog, Dictionary<(int Grade, Subject Topic), List<Lesson>> lessonGroups,
            IReadOnlyDictionary<(int Grade, Subject Topic), string[]> configuredQuestions)
        {
            Catalog = catalog;
            StudyTests = new StudyTestService(catalog, configuredQuestions);
            lessons = lessonGroups.ToDictionary(pair => pair.Key, pair => (IReadOnlyList<Lesson>)pair.Value.AsReadOnly());
        }

        public static UnityCurriculum Current => current ??= LoadResources();
        public static UnityCurriculum School => school ??= LoadSchoolResources();
        public static UnityCurriculum ForTopic(Subject topic) => CurriculumLabels.IsSchoolTopic(topic) ? School : Current;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { current = null; school = null; }

        public static UnityCurriculum LoadResources() => LoadPack(QuestionPath, LessonPath, StudyTestResourceFolder, CurriculumLabels.MathTopics);
        public static UnityCurriculum LoadSchoolResources() => LoadPack(SchoolQuestionPath, SchoolLessonPath,
            SchoolStudyTestResourceFolder, CurriculumLabels.SchoolTopics);

        private static UnityCurriculum LoadPack(string questionPath, string lessonPath, string testPath, IReadOnlyList<Subject> topics)
        {
            var questions = Resources.Load<TextAsset>(questionPath);
            var lessons = Resources.Load<TextAsset>(lessonPath);
            if (!questions || !lessons)
                throw new InvalidOperationException($"Chýba učivo. Skontroluj Resources/{questionPath}.json a Resources/{lessonPath}.json.");
            var testAssets = Resources.LoadAll<TextAsset>(testPath);
            return ReadPack(questions.text, lessons.text, testAssets.Select(asset =>
                new KeyValuePair<string, string>(asset.name, asset.text)), questionPath, lessonPath, testPath, topics);
        }

        public static UnityCurriculum Read(string questionJson, string lessonJson,
            IEnumerable<KeyValuePair<string, string>> testFiles = null) => ReadPack(questionJson, lessonJson, testFiles,
                QuestionPath, LessonPath, StudyTestResourceFolder, CurriculumLabels.MathTopics);

        public static UnityCurriculum ReadSchool(string questionJson, string lessonJson,
            IEnumerable<KeyValuePair<string, string>> testFiles = null) => ReadPack(questionJson, lessonJson, testFiles,
                SchoolQuestionPath, SchoolLessonPath, SchoolStudyTestResourceFolder, CurriculumLabels.SchoolTopics);

        private static UnityCurriculum ReadPack(string questionJson, string lessonJson,
            IEnumerable<KeyValuePair<string, string>> testFiles, string questionPath, string lessonPath, string testPath,
            IReadOnlyList<Subject> topics, int classroomGrade = 0)
        {
            var questions = ReadFile<QuestionFile>(questionJson, questionPath, 2);
            var chapters = ReadFile<LessonFile>(lessonJson, lessonPath, 1);
            // JsonUtility treats an omitted numeric field as zero, which is valid for several keys.
            RequireFields(questionJson, questionPath, "Sections", "Id", "Subject", "Name", "Description", "UnlockLevel");
            RequireFields(questionJson, questionPath, "Questions", "Id", "Grade", "Subject", "AgeBand", "Difficulty",
                "SectionId", "Prompt", "Options", "CorrectOption", "Explanation", "SourceUrl");
            RequireFields(lessonJson, lessonPath, "Lessons", "Id", "Grade", "Subject", "Title", "Explanation", "WorkedExample",
                "Takeaway", "SourceUrl");

            var catalog = new ContentCatalog();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var sectionIds = new Dictionary<Subject, string>();
            var questionCounts = new Dictionary<(int Grade, Subject Topic), int>();
            var lessonGroups = new Dictionary<(int Grade, Subject Topic), List<Lesson>>();
            foreach (var topic in topics)
            for (int grade = classroomGrade == 0 ? 7 : classroomGrade; grade <= (classroomGrade == 0 ? 9 : classroomGrade); grade++)
            {
                questionCounts.Add((grade, topic), 0);
                lessonGroups.Add((grade, topic), new List<Lesson>());
            }

            foreach (var section in questions.Sections ?? Array.Empty<Section>())
            {
                string context = questionPath + ".json Sections/" + section?.Id;
                CheckId(context, section?.Id, ids);
                var topic = section.Subject;
                Need(topics.Contains(topic), context, "Subject nepatrí do tohto učiva.");
                Need(!sectionIds.ContainsKey(topic), context, "Téma už má sekciu.");
                Need(Text(section.Name, section.Description) && section.UnlockLevel > 0, context, "Chýba názov, popis alebo platný UnlockLevel.");
                sectionIds[topic] = section.Id;
                catalog.Sections.Add(section);
            }
            Need(catalog.Sections.Count == topics.Count, questionPath + ".json", "Každá téma potrebuje jednu sekciu.");

            foreach (var question in questions.Questions ?? Array.Empty<Question>())
            {
                string context = questionPath + ".json Questions/" + question?.Id;
                CheckId(context, question?.Id, ids);
                var group = (question.Grade, question.Subject);
                Need(questionCounts.ContainsKey(group), context, "Otázka musí patriť k platnému ročníku a téme.");
                Need(question.SectionId == sectionIds[question.Subject], context, "SectionId musí označovať sekciu rovnakého Subject.");
                Need((int)question.AgeBand >= 0 && (int)question.AgeBand <= 3, context, "AgeBand musí byť 0–3.");
                Need(Text(question.Prompt, question.Explanation) && ValidSource(question.SourceUrl), context, "Chýba otázka, vysvetlenie alebo platný zdroj.");
                Need(question.Options != null && question.Options.Length == 4 && Text(question.Options)
                    && question.Options.Select(option => option.Trim()).Distinct(StringComparer.Ordinal).Count() == 4,
                    context, "Uveď štyri rôzne neprázdne možnosti.");
                Need(question.CorrectOption >= 0 && question.CorrectOption <= 3, context, "CorrectOption musí byť 0–3.");
                Need(question.Difficulty >= 1 && question.Difficulty <= 4, context, "Difficulty musí byť 1–4.");
                catalog.Add(question);
                questionCounts[group]++;
            }

            foreach (var lesson in chapters.Lessons ?? Array.Empty<Lesson>())
            {
                string context = lessonPath + ".json Lessons/" + lesson?.Id;
                CheckId(context, lesson?.Id, ids);
                var group = (lesson.Grade, lesson.Subject);
                Need(lessonGroups.TryGetValue(group, out var groupLessons), context, "Kapitola musí patriť k platnému ročníku a téme.");
                Need(Text(lesson.Title, lesson.Explanation, lesson.WorkedExample, lesson.Takeaway) && ValidSource(lesson.SourceUrl),
                    context, "Chýba názov, vysvetlenie, príklad, zhrnutie alebo zdroj http(s).");
                groupLessons.Add(lesson);
            }

            foreach (var group in questionCounts.Keys)
            {
                string label = group.Grade + ". ročník, " + CurriculumLabels.SubjectName(group.Topic);
                Need(questionCounts[group] >= StudyTestQuestionCount, questionPath + ".json", label + " potrebuje aspoň šesť otázok.");
                Need(lessonGroups[group].Count > 0, lessonPath + ".json", label + " potrebuje aspoň jednu lekciu.");
            }
            var configuredQuestions = new Dictionary<(int Grade, Subject Topic), string[]>();
            if (testFiles != null)
                foreach (var file in testFiles)
                {
                    var test = ReadStudyTest(file.Key, file.Value, catalog, testPath);
                    var group = (test.Grade, test.Subject);
                    Need(!configuredQuestions.ContainsKey(group), testPath + "/" + file.Key,
                        "Ročník a téma už majú nastavenie testu.");
                    configuredQuestions.Add(group, test.QuestionIds);
                }
            return new UnityCurriculum(catalog, lessonGroups, configuredQuestions);

            bool ValidSource(string url) => classroomGrade != 0 && string.IsNullOrEmpty(url) || WebUrl(url);
        }

        public static UnityCurriculum ReadClassroom(string questions, string lessons, string test, int grade, Subject topic)
        {
            Need(grade >= 7 && grade <= 9 && (CurriculumLabels.IsMathTopic(topic) || CurriculumLabels.IsSchoolTopic(topic)),
                "Test", "Vyber ročník 7 až 9 a platnú tému.");
            var course = ReadPack(questions, lessons, new[] { new KeyValuePair<string, string>(StudyTestAssetName(grade, topic), test) },
                "curriculum", "lessons", "StudyTests", new[] { topic }, grade);
            Need(course.Catalog.Questions.Count <= 100 && course.LessonsFor(grade, topic).Count <= 30,
                "Učivo", "Jeden balík môže mať najviac 100 otázok a 30 kapitol.");
            return course;
        }

        public static string StudyTestAssetName(int grade, Subject subject) => $"g{grade}-s{(int)subject}";

        public static StudyTest ReadStudyTest(string assetName, string json, ContentCatalog catalog, string testPath = StudyTestResourceFolder)
        {
            string context = testPath + "/" + assetName + ".json";
            Need(!string.IsNullOrWhiteSpace(json), context, "Chýba nastavenie testu.");
            StudyTest test;
            try { test = JsonUtility.FromJson<StudyTest>(json.TrimStart('\uFEFF')); }
            catch (ArgumentException error) { throw new InvalidOperationException(context + " · Neplatný JSON.", error); }
            Need(test != null, context, "Neplatný test.");
            RequireRootFields(json, context, "Id", "Grade", "Subject", "QuestionIds", "Answers", "RewardClaimed");
            Need(test.Grade >= 7 && test.Grade <= 9 && catalog.Sections.Any(section => section.Subject == test.Subject),
                context, "Neplatný ročník alebo téma pre toto učivo.");
            Need(test.Id == assetName && assetName == StudyTestAssetName(test.Grade, test.Subject),
                context, "Názov a ID testu musia zodpovedať ročníku a téme.");
            Need(test.QuestionIds != null && test.Answers != null && !test.RewardClaimed && test.Answers.All(answer => answer == -1),
                context, "Nastavenie nesmie obsahovať odpovede ani odmenu hráča.");
            bool automatic = test.QuestionIds.Length == 0 && test.Answers.Length == 0;
            Need(automatic || test.QuestionIds.Length == StudyTestQuestionCount && new StudyTestService(catalog).IsValid(test),
                context, "Vyber šesť rôznych otázok z tohto ročníka a témy.");
            return test;
        }

        private static void RequireRootFields(string json, string context, params string[] fields)
        {
            var tokens = JsonTokens.Matches(json);
            var names = new HashSet<string>(StringComparer.Ordinal);
            int depth = 0;
            for (int i = 0; i < tokens.Count; i++)
            {
                string token = tokens[i].Value;
                if (token == "{" || token == "[") depth++;
                else if (token == "}" || token == "]") depth--;
                else if (depth == 1 && token[0] == '"' && i + 1 < tokens.Count && tokens[i + 1].Value == ":")
                    Need(names.Add(token.Substring(1, token.Length - 2)), context, "Duplicitné pole " + token + ".");
            }
            foreach (string field in fields) Need(names.Contains(field), context, "Chýba pole " + field + ".");
        }

        private static void CheckId(string context, string id, HashSet<string> ids)
        {
            Need(id != null && StableId.IsMatch(id), context, "Id musí mať 1–100 znakov A–Z, a–z, 0–9, bodku, podčiarkovník alebo pomlčku.");
            Need(ids.Add(id), context, "Duplicitné Id: " + id);
        }

        private static bool Text(params string[] fields) => fields.All(field => !string.IsNullOrWhiteSpace(field));
        private static bool WebUrl(string value) => Uri.TryCreate(value, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp) && !string.IsNullOrEmpty(uri.Host);

        private static void Need(bool condition, string context, string message)
        {
            if (!condition) throw new InvalidOperationException(context + " · " + message);
        }

        private static T ReadFile<T>(string json, string path, int version) where T : CurriculumFile
        {
            T file;
            try { file = JsonUtility.FromJson<T>(json); }
            catch (ArgumentException error) { throw new InvalidOperationException(path + ".json · Neplatný JSON.", error); }
            Need(file != null && file.SchemaVersion == version, path + ".json", "Očakávaný SchemaVersion je " + version + ".");
            return file;
        }

        private static void RequireFields(string json, string path, string collection, params string[] fields)
        {
            var tokens = JsonTokens.Matches(json);
            int depth = 0, index = 0;
            bool inCollection = false;
            HashSet<string> names = null;
            for (int i = 0; i < tokens.Count; i++)
            {
                string token = tokens[i].Value;
                if (token == "{" || token == "[")
                {
                    depth++;
                    if (inCollection && depth == 3 && token == "{") names = new HashSet<string>(StringComparer.Ordinal);
                }
                else if (token == "}" || token == "]")
                {
                    if (inCollection && depth == 3 && names != null && token == "}")
                    {
                        foreach (string field in fields)
                            Need(names.Contains(field), path + ".json " + collection + "[" + index + "]", "Chýba pole " + field + ".");
                        index++;
                        names = null;
                    }
                    if (inCollection && depth == 2 && token == "]") return;
                    depth--;
                }
                else if (depth == 1 && token == "\"" + collection + "\"" && i + 2 < tokens.Count
                    && tokens[i + 1].Value == ":" && tokens[i + 2].Value == "[") inCollection = true;
                else if (names != null && depth == 3 && token[0] == '"' && i + 1 < tokens.Count && tokens[i + 1].Value == ":")
                    Need(names.Add(token.Substring(1, token.Length - 2)), path + ".json " + collection + "[" + index + "]", "Duplicitné pole " + token + ".");
            }
            Need(false, path + ".json", "Chýba pole " + collection + " s dátami.");
        }

        // These fields are populated by Unity's JSON serializer.
        #pragma warning disable 0649
        [Serializable] private class CurriculumFile { public int SchemaVersion; }
        [Serializable] private sealed class QuestionFile : CurriculumFile { public Section[] Sections; public Question[] Questions; }
        [Serializable] private sealed class LessonFile : CurriculumFile { public Lesson[] Lessons; }
        #pragma warning restore 0649
    }
}
