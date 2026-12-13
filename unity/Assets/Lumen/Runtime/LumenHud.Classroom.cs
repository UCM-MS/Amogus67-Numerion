using System;
using System.IO;
using Lumen.Content;
using Lumen.Core;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        private ClassroomWorkbook classBook;
        private StudyTest classAttempt;
        private bool classLoaded;
        private string classProblem;
        private string ClassAttemptKey => BookPreference("class-test-" + classBook.Fingerprint + LiveAttemptSuffix);
        private static string ClassPath => Path.Combine(Path.GetDirectoryName(ProfileStore.SavePath), "classroom.zip");

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern string NumerionClassroomPackage();
#endif
        private void UseWorkbook(ClassroomWorkbook workbook)
        {
            StudyTest saved = null;
            string key = BookPreference("class-test-" + workbook.Fingerprint + LiveAttemptSuffix);
            var json = PlayerPrefs.GetString(key);
            if (!string.IsNullOrEmpty(json))
            {
                try { saved = JsonUtility.FromJson<StudyTest>(json); }
                catch (ArgumentException) { }
            }
            classBook = workbook;
            classAttempt = workbook.Course.StudyTests.IsValid(saved) ? saved : null;
            classProblem = null;
        }

        private static byte[] ReadWorkbookFile(string path)
        {
            if (!File.Exists(path)) throw new FileNotFoundException("Súbor sa nenašiel. Vyber ZIP z učiteľského editora.");
            using var input = File.OpenRead(path);
            if (input.Length < 1 || input.Length > ClassroomWorkbook.MaximumBytes)
                throw new InvalidDataException("Vyber ZIP do 1 MiB.");
            using var reader = new BinaryReader(input);
            return reader.ReadBytes((int)input.Length);
        }

        public void ShowClassroomShelf()
        {
            if (!classLoaded)
            {
                classLoaded = true;
                try
                {
#if UNITY_WEBGL && !UNITY_EDITOR
                    ReadBrowserClassSession();
                    string encoded = NumerionClassroomPackage();
                    if (!string.IsNullOrEmpty(encoded)) UseWorkbook(ClassroomWorkbook.Read(Convert.FromBase64String(encoded)));
                    if (liveClass != null)
                    {
                        PrepareLiveAttempt();
                        StartCoroutine(RefreshLiveClass(liveClass));
                    }
#else
                    if (File.Exists(ClassPath)) UseWorkbook(ClassroomWorkbook.Read(ReadWorkbookFile(ClassPath)));
#endif
                }
                catch (Exception error) { classBook = null; classAttempt = null; liveClass = null; classProblem = "Učivo sa nepodarilo otvoriť. " + error.Message; }
            }
            Open("Učivo od učiteľa", ""); FeaturePanel = "classroom";
            SetStudyBack(ShowSchoolStudy);
            if (liveClass != null) ShowLiveClassStatus();
            if (classBook != null)
            {
                var cover = CompactCard(body, StudyPaper);
                CompactLabel(cover, CurriculumLabels.Grade(classBook.Grade) + " · " + game.TopicName(classBook.Topic), 16, StudyMuted);
                CompactLabel(cover, classBook.Cover.Name, 24, StudyInk);
                CompactLabel(cover, classBook.Cover.Description, 17, StudyInk);
                foreach (var chapter in classBook.Chapters)
                {
                    var selected = chapter;
                    CompactButton(body, selected.Title, () => OpenClassroomChapter(selected), Cream, 18);
                }
                string testLabel = classAttempt == null || classAttempt.NextIndex == 0 ? "Spustiť test · 6 otázok"
                    : classAttempt.Completed ? "Pozrieť výsledok" : "Pokračovať v teste · " + classAttempt.NextIndex + "/6";
                CompactButton(body, testLabel, ShowClassroomTest, Lime, 18);
            }
            else CompactLabel(body, "Zadaj kód od učiteľa. Otvorí sa jeho učebnica a test.", 18, Ink);
            if (!string.IsNullOrEmpty(classProblem)) CompactLabel(body, classProblem, 16, Ink);
            if (liveClass != null)
                CompactButton(body, "Opustiť triednu hodinu", LeaveLiveClass, Cream, 16);
            else
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                CompactButton(body, "Pripojiť sa k hodine alebo otvoriť ZIP", NumerionGoToClassroom, Lavender, 17);
#else
            AddLiveJoinEntry();
            CompactButton(body, classBook == null ? "Vybrať súbor od učiteľa" : "Otvoriť ďalší balík", ShowClassroomImport, Lavender, 16);
#endif
            }
            ApplyViewportLayout(true);
        }

#if !UNITY_WEBGL || UNITY_EDITOR
        private void ShowClassroomImport()
        {
            Open("Otvoriť učivo", ""); FeaturePanel = "classroom-import";
            SetStudyBack(ShowClassroomShelf);
            var path = Input(body, "Cesta k súboru .zip", "", false, 1024);
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            CompactButton(body, "Vybrať ZIP z počítača", () =>
            {
                var file = ClassroomFilePicker.Choose();
                if (!string.IsNullOrEmpty(file)) ImportClassroomFile(file);
            }, Lime, 18);
#endif
            CompactButton(body, "Otvoriť zadanú cestu", () => ImportClassroomFile(path.text.Trim().Trim('"')), Lavender, 16);
            ApplyViewportLayout(true);
        }

        private void ImportClassroomFile(string path)
        {
            try
            {
                var bytes = ReadWorkbookFile(path);
                var workbook = ClassroomWorkbook.Read(bytes);
                Directory.CreateDirectory(Path.GetDirectoryName(ClassPath));
                string tmp = ClassPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    File.WriteAllBytes(tmp, bytes);
                    if (File.Exists(ClassPath)) File.Replace(tmp, ClassPath, null);
                    else File.Move(tmp, ClassPath);
                }
                finally { if (File.Exists(tmp)) File.Delete(tmp); }
                UseWorkbook(workbook);
            }
            catch (Exception error) { classProblem = "Import sa nepodaril. " + error.Message; }
            ShowClassroomShelf();
        }
#endif
        private void OpenClassroomChapter(Lesson chapter)
        {
            Open("Učebnica", ""); FeaturePanel = "classroom-chapter";
            SetStudyBack(ShowClassroomShelf);
            int index = 0;
            while (index < classBook.Chapters.Count && classBook.Chapters[index] != chapter) index++;
            var pages = LessonBook.Create(chapter, classBook.Course.Catalog.Questions, index);
            BuildTextbook(chapter, false, pages);
            ApplyViewportLayout(true);
        }

        private void SaveClassroomAttempt()
        {
            PlayerPrefs.SetString(ClassAttemptKey, JsonUtility.ToJson(classAttempt));
            PlayerPrefs.Save();
        }

        private void ShowClassroomTest()
        {
            if (classAttempt == null)
            {
                classAttempt = classBook.Course.StudyTests.CreateTest(new PlayerProfile { Grade = classBook.Grade },
                    classBook.Topic, unchecked((int)DateTime.UtcNow.Ticks));
                classAttempt.Id = "class-" + classBook.Fingerprint + "-" + classAttempt.Id;
                game.Audio?.OpenTest();
                SaveClassroomAttempt();
            }
            var service = classBook.Course.StudyTests;
            Open(classAttempt.Completed ? "Výsledok triedneho testu" : "Triedny test", ""); FeaturePanel = "classroom-test";
            SetStudyBack(ShowClassroomShelf);
            var card = CompactCard(body, StudyPaper);
            CompactLabel(card, classBook.Cover.Name, 17, StudyMuted);
            if (liveClass != null)
            {
                ShowLiveClassStatus();
                if (liveClass.closed && !classAttempt.Completed)
                {
                    CompactButton(body, "Späť k učebnici", ShowClassroomShelf, Cream, 17);
                    ApplyViewportLayout(true);
                    return;
                }
            }
            if (classAttempt.Completed)
            {
                var result = service.Results(classAttempt);
                CompactLabel(card, result.CorrectCount + " / " + result.TotalCount + " správne · " + result.Percent + " %", 25, StudyInk);
                if (liveClass == null)
                    CompactButton(body, "Výsledok pre učiteľa", () => ExportStudyResult(classAttempt, service, ShowClassroomTest), Lime, 17);
                else CompactButton(body, "Späť k učebnici", ShowClassroomShelf, Lime, 17);
                foreach (var review in result.WrongAnswers)
                {
                    var correction = CompactCard(body, StudyPaper);
                    CompactLabel(correction, review.Prompt, 19, StudyInk);
                    CompactLabel(correction, "Tvoja odpoveď · " + review.SelectedAnswer, 16, StudyMuted);
                    CompactLabel(correction, "Správne · " + review.CorrectAnswer, 17, StudyTeal);
                    CompactLabel(correction, review.Explanation, 17, StudyInk);
                }
                if (liveClass == null)
                    CompactButton(body, "Nový pokus", () => { classAttempt = null; ShowClassroomTest(); }, Lavender, 17);
                else CompactButton(body, "Uložiť si kópiu výsledku", () => ExportStudyResult(classAttempt, service, ShowClassroomTest), Cream, 16);
            }
            else
            {
                var question = service.CurrentQuestion(classAttempt);
                CompactLabel(card, "Otázka " + (classAttempt.NextIndex + 1) + " / " + classAttempt.Answers.Length, 16, StudyMuted);
                CompactLabel(card, StudyNotation(question.Prompt), 22, StudyInk);
                for (int i = 0; i < question.Options.Length; i++)
                {
                    int index = i;
                    CompactButton(body, StudyNotation(question.Options[i]), () =>
                    {
                        if (liveClass != null && liveClass.closed) { ShowClassroomShelf(); return; }
                        var answer = service.Submit(classAttempt, question.Id, index);
                        if (!answer.Accepted) return;
                        SaveClassroomAttempt();
                        QueueLiveProgress();
                        game.Audio?.TestAnswer(answer.Correct, classAttempt.Completed);
                        Open(answer.Correct ? "Správna odpoveď" : "Pozri si postup", ""); FeaturePanel = "classroom-feedback";
                        SetStudyBack(ShowClassroomShelf);
                        if (liveClass != null) ShowLiveClassStatus();
                        CompactLabel(body, StudyNotation(question.Options[answer.CorrectOption]), 22, Ink);
                        CompactLabel(body, StudyNotation(answer.Explanation), 18, Ink);
                        CompactButton(body, classAttempt.Completed ? "Ukázať výsledok" : "Ďalšia otázka", ShowClassroomTest, Lime, 18);
                        ApplyViewportLayout(true);
                    }, Cream, 18);
                }
            }
            ApplyViewportLayout(true);
        }
    }
}
