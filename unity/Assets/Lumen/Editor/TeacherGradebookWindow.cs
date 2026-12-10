#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Lumen.Core;
using UnityEditor;
using UnityEngine;

namespace Lumen.Editor
{
    public sealed class TeacherGradebookWindow : EditorWindow
    {
        private static readonly string[] Marks = { "Nehodnotený", "1 · výborný", "2 · chválitebný", "3 · dobrý", "4 · dostatočný", "5 · nedostatočný" };
        [SerializeField] private string pupilCode = "";
        [SerializeField] private List<GradedStudyResult> entries = new List<GradedStudyResult>();
        [SerializeField] private int selection = -1;

        private Vector2 listScroll, detailScroll;
        private string notice;
        private MessageType noticeType;
        private ContentCatalog detailCatalog;
        private string detailTestId;

        [MenuItem("Numerion/Hodnotenie žiakov")]
        private static void Open() => GetWindow<TeacherGradebookWindow>("Hodnotenie žiakov");

        private void OnEnable()
        {
            minSize = new Vector2(670, 420);
            saveChangesMessage = "Pred zatvorením môžeš vyexportovať výsledky a známky do CSV.";
        }

        private void OnGUI()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.inspectorDefaultMargins))
            {
                EditorGUILayout.LabelField("Hodnotenie žiakov", EditorStyles.boldLabel);
                EditorGUILayout.HelpBox("Hráč odovzdáva lokálnu, upraviteľnú kópiu výsledku. Použi dohodnutý kód žiaka a známku vyber po kontrole odpovedí.",
                    MessageType.Info);
                pupilCode = EditorGUILayout.TextField(new GUIContent("Kód žiaka", "Dohodnutý kód bez mena, napríklad 8B-07."), pupilCode);
                using (new EditorGUILayout.HorizontalScope())
                {
                    using (new EditorGUI.DisabledScope(!TeacherGradebook.IsPupilCode(pupilCode.Trim())))
                    {
                        if (GUILayout.Button("Otvoriť súbor výsledku", GUILayout.ExpandWidth(false))) ImportFile();
                        if (GUILayout.Button("Vložiť výsledok zo schránky", GUILayout.ExpandWidth(false)))
                            Import(() => EditorGUIUtility.systemCopyBuffer);
                    }
                    GUILayout.FlexibleSpace();
                    using (new EditorGUI.DisabledScope(entries.Count == 0))
                        if (GUILayout.Button("Exportovať známky do CSV", GUILayout.ExpandWidth(false))) WriteCsv();
                }
                if (!string.IsNullOrEmpty(notice)) EditorGUILayout.HelpBox(notice, noticeType);
                if (entries.Count == 0)
                {
                    EditorGUILayout.LabelField("Vyplň kód žiaka a vlož výsledok dokončeného testu.", EditorStyles.wordWrappedLabel);
                    return;
                }
                using (new EditorGUILayout.HorizontalScope())
                {
                    DrawEntries();
                    DrawDetail();
                }
            }
        }

        private void DrawEntries()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox, GUILayout.Width(192)))
            {
                EditorGUILayout.LabelField($"Výsledky ({entries.Count})", EditorStyles.boldLabel);
                listScroll = EditorGUILayout.BeginScrollView(listScroll);
                for (int i = 0; i < entries.Count; i++)
                {
                    var entry = entries[i];
                    string mark = entry.Mark == 0 ? "" : " · známka " + entry.Mark;
                    if (GUILayout.Toggle(selection == i, new GUIContent($"{entry.PupilCode} · {entry.Percent} %{mark}", entry.TopicName),
                        EditorStyles.miniButton) && selection != i)
                    {
                        selection = i;
                        detailScroll = Vector2.zero;
                    }
                }
                EditorGUILayout.EndScrollView();
            }
        }

        private void DrawDetail()
        {
            if (selection < 0 || selection >= entries.Count) return;
            var entry = entries[selection];
            using (new EditorGUILayout.VerticalScope(GUILayout.ExpandWidth(true)))
            {
                int mark = EditorGUILayout.Popup("Známka učiteľa", entry.Mark, Marks);
                if (mark != entry.Mark) { entry.Mark = mark; hasUnsavedChanges = true; }

                detailScroll = EditorGUILayout.BeginScrollView(detailScroll);
                EditorGUILayout.LabelField($"{entry.PupilCode} · {entry.Test.Grade}. ročník · {entry.TopicName}", EditorStyles.boldLabel);
                EditorGUILayout.LabelField($"{entry.CorrectCount}/{entry.Test.Answers.Length} správne · {entry.Percent} % · {entry.AssignmentStatus}",
                    EditorStyles.wordWrappedLabel);
                EditorGUILayout.LabelField("Body sa vypočítali podľa kľúča pri importe. Zobrazené otázky používajú učivo projektu.",
                    EditorStyles.wordWrappedMiniLabel);
                EnsureDetailCatalog(entry);
                if (detailCatalog != null)
                    for (int i = 0; i < entry.Test.QuestionIds.Length; i++) DrawAnswer(entry.Test, i);
                EditorGUILayout.EndScrollView();
            }
        }

        private void DrawAnswer(StudyTest test, int index)
        {
            string id = test.QuestionIds[index];
            var question = detailCatalog.Find(id);
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField($"{index + 1}. {id}", EditorStyles.miniBoldLabel);
                if (question == null)
                {
                    EditorGUILayout.LabelField("Otázka v aktuálnom učive chýba.", EditorStyles.wordWrappedLabel);
                    return;
                }
                int answer = test.Answers[index];
                EditorGUILayout.LabelField(question.Prompt, EditorStyles.wordWrappedLabel);
                EditorGUILayout.LabelField("Žiak vybral " + (char)('A' + answer) + " · " + question.Options[answer], EditorStyles.wordWrappedLabel);
                EditorGUILayout.LabelField("Správna odpoveď " + (char)('A' + question.CorrectOption) + " · " + question.Options[question.CorrectOption],
                    EditorStyles.wordWrappedLabel);
            }
        }

        private void EnsureDetailCatalog(GradedStudyResult entry)
        {
            if (detailTestId == entry.Test.Id) return;
            detailTestId = entry.Test.Id;
            try { detailCatalog = StudyTestAuthoringFile.ReadCatalog(QuestionAuthoringFile.IsSchool(entry.Test.Subject)); }
            catch (Exception error)
            {
                detailCatalog = null;
                SetNotice("Otázky sa nepodarilo načítať. " + error.Message, MessageType.Warning);
            }
        }

        private void ImportFile()
        {
            string path = EditorUtility.OpenFilePanel("Výsledok žiaka", "", "json");
            if (path.Length == 0) return;
            Import(() =>
            {
                if (new FileInfo(path).Length > TeacherGradebook.MaximumSubmissionSize)
                    throw new InvalidDataException("Súbor s výsledkom je príliš veľký.");
                return File.ReadAllText(path, new UTF8Encoding(false, true));
            });
        }

        private void Import(Func<string> read)
        {
            try
            {
                var test = TeacherGradebook.ReadSubmission(read());
                if (entries.Any(entry => entry.Test.Id == test.Id))
                    throw new InvalidDataException("Tento pokus už je v zozname.");
                var catalog = StudyTestAuthoringFile.ReadCatalog(QuestionAuthoringFile.IsSchool(test.Subject));
                string assignment = StudyTestAuthoringFile.Read(test.Grade, test.Subject);
                var expected = assignment == null ? null : StudyTestAuthoringFile.Decode(test.Grade, test.Subject, assignment, catalog);
                var entry = TeacherGradebook.Review(pupilCode.Trim(), test, catalog, expected);
                entries.Add(entry);
                selection = entries.Count - 1;
                detailCatalog = catalog;
                detailTestId = test.Id;
                detailScroll = Vector2.zero;
                hasUnsavedChanges = true;
                SetNotice("Výsledok je pripravený na kontrolu.", MessageType.Info);
            }
            catch (Exception error) { SetNotice(error.Message, MessageType.Error); }
        }

        private bool WriteCsv()
        {
            string destination = EditorUtility.SaveFilePanel("Export hodnotenia", Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "Numerion-hodnotenie-" + DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), "csv");
            if (destination.Length == 0) return false;
            string temporary = Path.Combine(Path.GetDirectoryName(destination), ".numerion-" + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                File.WriteAllText(temporary, TeacherGradebook.ToCsv(entries), new UTF8Encoding(true));
                if (File.Exists(destination)) File.Replace(temporary, destination, null);
                else File.Move(temporary, destination);
                hasUnsavedChanges = false;
                SetNotice("CSV obsahuje známky aj počty správnych odpovedí.", MessageType.Info);
                return true;
            }
            catch (Exception error)
            {
                string message = "CSV sa nepodarilo uložiť. " + error.Message;
                try { File.Delete(temporary); }
                catch (Exception cleanup) when (cleanup is IOException || cleanup is UnauthorizedAccessException)
                {
                    message += " Nepodarilo sa odstrániť pracovný súbor " + temporary;
                }
                SetNotice(message, MessageType.Error);
                return false;
            }
        }

        public override void SaveChanges()
        {
            if (WriteCsv()) base.SaveChanges();
        }

        private void SetNotice(string value, MessageType type)
        {
            notice = value;
            noticeType = type;
            Repaint();
        }
    }

    [Serializable]
    internal sealed class GradedStudyResult
    {
        public string PupilCode, TopicName, AssignmentStatus;
        public StudyTest Test;
        public int CorrectCount, Percent, Mark;
    }

    internal static class TeacherGradebook
    {
        internal const int MaximumSubmissionSize = 65536;
        private static readonly Regex PupilCode = new Regex(@"\A[A-Za-z0-9][A-Za-z0-9._-]{0,23}\z", RegexOptions.CultureInvariant);

        internal static bool IsPupilCode(string code) => code != null && PupilCode.IsMatch(code);

        internal static StudyTest ReadSubmission(string json)
        {
            if (string.IsNullOrWhiteSpace(json) || json.Length > MaximumSubmissionSize)
                throw new InvalidDataException("Vlož platný a dokončený výsledok z Numerionu.");
            var test = JsonUtility.FromJson<StudyTest>(json.TrimStart('\uFEFF'));
            if (test == null || !Guid.TryParseExact(test.Id, "N", out var id) || test.Grade < 7 || test.Grade > 9
                || test.QuestionIds == null || test.Answers == null || test.QuestionIds.Length == 0 || test.QuestionIds.Length > 24
                || test.QuestionIds.Length != test.Answers.Length || test.Answers.Any(answer => answer < 0 || answer > 3))
                throw new InvalidDataException("Vlož súbor dokončeného testu s odpoveďami A–D.");
            test.Id = id.ToString("N");
            test.RewardClaimed = false;
            return test;
        }

        internal static GradedStudyResult Review(string code, StudyTest test, ContentCatalog catalog, StudyTest expected)
        {
            if (!IsPupilCode(code)) throw new InvalidDataException("Kód žiaka má mať 1–24 písmen, číslic, podčiarkovníkov, pomlčiek alebo bodiek.");
            var score = new StudyTestService(catalog).Results(test);
            if (!score.Completed) throw new InvalidDataException("Otázky výsledku nezodpovedajú učivu načítanému v projekte.");

            string assignmentStatus = "Automatická zostava";
            if (expected?.QuestionIds.Length > 0)
                assignmentStatus = test.QuestionIds.SequenceEqual(expected.QuestionIds) ? "Zhodná zostava testu" : "Odlišná zostava testu";

            return new GradedStudyResult
            {
                PupilCode = code,
                Test = test,
                TopicName = catalog.Sections.First(section => section.Subject == test.Subject).Name,
                CorrectCount = score.CorrectCount,
                Percent = score.Percent,
                AssignmentStatus = assignmentStatus
            };
        }

        internal static string ToCsv(IEnumerable<GradedStudyResult> entries)
        {
            var csv = new StringBuilder();
            csv.AppendLine("Kód žiaka,Ročník,Predmet alebo téma,ID pokusu,Správne,Spolu,Percentá,Zostava testu,Známka učiteľa");
            foreach (var entry in entries)
            {
                csv.Append(Quote(entry.PupilCode)).Append(',').Append(entry.Test.Grade).Append(',').Append(Quote(entry.TopicName))
                    .Append(',').Append(Quote(entry.Test.Id)).Append(',').Append(entry.CorrectCount).Append(',').Append(entry.Test.Answers.Length)
                    .Append(',').Append(entry.Percent).Append(',').Append(Quote(entry.AssignmentStatus)).Append(',');
                if (entry.Mark != 0) csv.Append(entry.Mark);
                csv.AppendLine();
            }
            return csv.ToString();
        }

        private static string Quote(string value)
        {
            string text = value ?? "";
            string leading = text.TrimStart();
            if (leading.Length > 0 && (leading[0] == '=' || leading[0] == '+' || leading[0] == '-' || leading[0] == '@'))
                text = "'" + text;
            return "\"" + text.Replace("\"", "\"\"") + "\"";
        }
    }
}
#endif
