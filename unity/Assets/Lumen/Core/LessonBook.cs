using System;
using System.Collections.Generic;
using System.Linq;

namespace Lumen.Core
{
    public sealed class LessonBookPage
    {
        public string Label { get; }
        public string Title { get; }
        public string Text { get; }
        public string[] Options { get; }
        public int CorrectOption { get; }
        public string Answer { get; }

        internal LessonBookPage(string label, string title, string text, Question question = null)
        {
            Label = label;
            Title = title;
            Text = text;
            Options = question?.Options ?? Array.Empty<string>();
            CorrectOption = question?.CorrectOption ?? -1;
            Answer = question?.Explanation ?? "";
        }
    }

    public static class LessonBook
    {
        private const int PageCharacters = 540;

        public static LessonBookPage[] Create(Lesson lesson, IEnumerable<Question> questions, int chapterIndex = 0)
        {
            if (lesson == null) return Array.Empty<LessonBookPage>();
            var pages = new List<LessonBookPage>();
            Append(pages, "Výklad", lesson.Title, lesson.Explanation);
            Append(pages, "Riešený príklad", "Pozri sa na postup", lesson.WorkedExample);

            var practice = questions?.Where(question => question != null && question.Grade == lesson.Grade
                && question.Subject == lesson.Subject && question.Options?.Length == 4
                && question.CorrectOption >= 0 && question.CorrectOption < 4)
                .OrderBy(question => question.Difficulty).ThenBy(question => question.Id, StringComparer.Ordinal).ToArray();
            if (practice?.Length > 0)
            {
                int start = chapterIndex > 0 && practice.Length >= 4
                    ? Math.Max(2, practice.Length - 2 * chapterIndex) : 0;
                var curated = CuratedExercises(lesson, practice);
                var exercise = curated.first ?? practice[start];
                pages.Add(new LessonBookPage("Cvičenie", "Skús vyriešiť", exercise.Prompt, exercise));
                var followUp = curated.second ?? practice.Skip(start + 1).FirstOrDefault(question => question.Difficulty > exercise.Difficulty)
                    ?? practice.Skip(start + 1).FirstOrDefault();
                if (followUp != null)
                    pages.Add(new LessonBookPage("Cvičenie", "Over si postup", followUp.Prompt, followUp));
            }
            Append(pages, "Zhrnutie", "Zapamätaj si", lesson.Takeaway);
            return pages.ToArray();
        }

        private static (Question first, Question second) CuratedExercises(Lesson lesson, Question[] practice)
        {
            const string lessonPrefix = "lesson-";
            if (lesson.Id?.StartsWith(lessonPrefix, StringComparison.Ordinal) == true)
            {
                // Authors can attach a pair to a chapter by giving the questions its key plus -1 and -2.
                string key = (CurriculumLabels.IsMathTopic(lesson.Subject) ? "math-" : "") + lesson.Id.Substring(lessonPrefix.Length);
                var opener = Array.Find(practice, question => question.Id == key + "-1");
                var followUp = Array.Find(practice, question => question.Id == key + "-2");
                if (opener != null && followUp != null) return (opener, followUp);
            }
            if (CurriculumLabels.IsSchoolTopic(lesson.Subject))
                return SchoolExercises(lesson, practice);

            string group = FormattableString.Invariant($"g{lesson.Grade}-s{(int)lesson.Subject}");
            string chapterId = "lesson-" + group;
            // The built-in chapters link to authored examples by stable ID. Imported books
            // and replacement question banks can still use the existing topic-based practice.
            string exerciseNumber, followUpNumber;
            if (lesson.Id == chapterId) { exerciseNumber = "09"; followUpNumber = "10"; }
            else if (lesson.Id == chapterId + "-02") { exerciseNumber = "11"; followUpNumber = "12"; }
            else return default;

            string prefix = "math-" + group + "-";
            var first = Array.Find(practice, question => question.Id == prefix + exerciseNumber);
            var second = Array.Find(practice, question => question.Id == prefix + followUpNumber);
            return first != null && second != null ? (first, second) : default;
        }

        private static (Question first, Question second) SchoolExercises(Lesson lesson, Question[] practice)
        {
            const string marker = "school-";
            var section = practice[0].SectionId;
            if (section == null || !section.StartsWith(marker, StringComparison.Ordinal)) return default;
            string slug = section.Substring(marker.Length);
            if (!CurriculumLabels.TrySchoolTopic(slug, out var topic) || topic != lesson.Subject) return default;

            // Shipped chapters keep their examples when a teacher adds or reorders material.
            string prefix = FormattableString.Invariant($"{slug}-g{lesson.Grade}-");
            string builtInChapter = "lesson-" + prefix;
            int a, b;
            if (lesson.Subject == Subject.Chemistry && lesson.Grade == 9)
            {
                if (lesson.Id == builtInChapter + "01") { a = 1; b = 3; }
                else if (lesson.Id == builtInChapter + "02") { a = 4; b = 5; }
                else if (lesson.Id == builtInChapter + "03") { a = 6; b = 7; }
                else return default;
            }
            else
            {
                bool threeChapters = lesson.Subject == Subject.Chemistry || (lesson.Subject == Subject.Geography && lesson.Grade == 9);
                if (lesson.Id == builtInChapter + "01") a = 1;
                else if (lesson.Id == builtInChapter + "02") a = threeChapters ? 3 : 4;
                else if (lesson.Id == builtInChapter + "03" && threeChapters) a = 5;
                else return default;
                b = a + 1;
            }
            var firstId = FormattableString.Invariant($"{prefix}{a:00}");
            var secondId = FormattableString.Invariant($"{prefix}{b:00}");
            var first = Array.Find(practice, question => question.Id == firstId);
            var second = Array.Find(practice, question => question.Id == secondId);
            return first != null && second != null ? (first, second) : default;
        }

        private static void Append(List<LessonBookPage> pages, string label, string title, string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            var blocks = text.Replace("\r\n", "\n").Replace('\r', '\n').Split(
                new[] { "\n\n" }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string block in blocks)
            {
                string remaining = block.Trim();
                while (remaining.Length > PageCharacters)
                {
                    int end = remaining.LastIndexOf('\n', PageCharacters, PageCharacters / 2);
                    if (end < 0) end = remaining.LastIndexOf(' ', PageCharacters, PageCharacters / 2);
                    if (end < 0) end = PageCharacters;
                    pages.Add(new LessonBookPage(label, title, remaining.Substring(0, end).TrimEnd()));
                    remaining = remaining.Substring(end).TrimStart();
                }
                if (remaining.Length > 0) pages.Add(new LessonBookPage(label, title, remaining));
            }
        }
    }
}
