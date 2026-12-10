#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using Lumen.Content;
using Lumen.Core;
using UnityEngine;

namespace Lumen.Editor
{
    internal static class LessonAuthoringFile
    {
        internal const string LessonsAssetPath = "Assets/Lumen/Resources/Content/lessons.json";
        internal const string SchoolLessonsAssetPath = "Assets/Lumen/Resources/Content/school-lessons.json";

        internal static string AssetPath(bool school) => school ? SchoolLessonsAssetPath : LessonsAssetPath;
        internal static string ReadLessons(bool school = false) => CurriculumAuthoringDocument.ReadAsset(AssetPath(school));

        internal static UnityCurriculum ReadCurriculum(string lessonsJson, bool school = false)
        {
            string questions = CurriculumAuthoringDocument.WithoutBom(QuestionAuthoringFile.ReadQuestions(school));
            string lessons = CurriculumAuthoringDocument.WithoutBom(lessonsJson);
            return school ? UnityCurriculum.ReadSchool(questions, lessons) : UnityCurriculum.Read(questions, lessons);
        }

        internal static string Update(string lessonsJson, string originalId, Lesson draft)
        {
            if (lessonsJson == null) throw new ArgumentNullException(nameof(lessonsJson));
            if (draft == null) throw new ArgumentNullException(nameof(draft));
            if (!string.IsNullOrEmpty(originalId) && !string.Equals(originalId, draft.Id, StringComparison.Ordinal))
                throw new InvalidOperationException("ID existujúcej kapitoly je trvalé.");
            var lessons = JsonUtility.FromJson<LessonFile>(CurriculumAuthoringDocument.WithoutBom(lessonsJson))?.Lessons;
            return CurriculumAuthoringDocument.Update(lessonsJson, "Lessons", "LessonCount", lessons, lesson => lesson.Id, originalId, draft);
        }

        internal static Lesson CreateDraft(UnityCurriculum curriculum, int grade, Subject subject)
        {
            if (curriculum == null) throw new ArgumentNullException(nameof(curriculum));
            if (grade < 7 || grade > 9) throw new ArgumentOutOfRangeException(nameof(grade));
            if (!Enum.IsDefined(typeof(Subject), subject)) throw new ArgumentOutOfRangeException(nameof(subject));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var question in curriculum.Catalog.Questions) ids.Add(question.Id);
            foreach (var section in curriculum.Catalog.Sections)
            {
                ids.Add(section.Id);
                for (int year = 7; year <= 9; year++)
                    foreach (var lesson in curriculum.LessonsFor(year, section.Subject)) ids.Add(lesson.Id);
            }

            string prefix = "lesson-g" + grade.ToString(CultureInfo.InvariantCulture) + "-s" + ((int)subject).ToString(CultureInfo.InvariantCulture);
            int number = curriculum.LessonsFor(grade, subject).Count + 1;
            string id;
            do { id = prefix + "-" + (number++).ToString("00", CultureInfo.InvariantCulture); }
            while (ids.Contains(id));

            return new Lesson { Id = id, Grade = grade, Subject = subject, Title = "", Explanation = "",
                WorkedExample = "", Takeaway = "", SourceUrl = "" };
        }

        internal static void Save(string originalJson, string updatedJson, bool school = false)
        {
            ReadCurriculum(updatedJson, school);
            CurriculumAuthoringDocument.SaveAsset(AssetPath(school), originalJson, updatedJson);
        }

        [Serializable]
        private sealed class LessonFile
        {
            public Lesson[] Lessons = null; // Filled by JsonUtility.
        }
    }
}
#endif
