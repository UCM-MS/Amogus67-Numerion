#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using Lumen.Content;
using Lumen.Core;
using UnityEditor;
using UnityEngine;

namespace Lumen.Editor
{
    public sealed class LessonAuthoringWindow : EditorWindow
    {
        private static readonly string[] Grades = { "7. ročník", "8. ročník", "9. ročník" };

        [SerializeField] private int grade = 7;
        [SerializeField] private Subject subject;
        [SerializeField] private bool school;
        [SerializeField] private string originalJson;
        [SerializeField] private string originalId;
        [SerializeField] private Lesson draft;
        [SerializeField] private bool dirty;

        private UnityCurriculum curriculum;
        private Vector2 listScroll, formScroll;
        private GUIStyle multiline, chapterButton;
        private string message;
        private MessageType messageType;

        [MenuItem("Numerion/Editor učebníc")]
        private static void Open() => GetWindow<LessonAuthoringWindow>("Editor učebníc");

        private void OnEnable()
        {
            minSize = new Vector2(540, 430);
            saveChangesMessage = "Kapitola má neuložené zmeny. Chceš ich uložiť pred zatvorením?";
            hasUnsavedChanges = dirty;
            if (!dirty) { ReloadFromDisk(); return; }
            try { curriculum = LessonAuthoringFile.ReadCurriculum(originalJson, school); }
            catch (Exception error) { ReportError("Rozpracovanú kapitolu sa nepodarilo obnoviť zo súboru.", error); }
        }

        private void OnGUI()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.inspectorDefaultMargins))
            {
                EditorGUILayout.Space(5);
                EditorGUILayout.LabelField("Učebnice Numerionu", EditorStyles.boldLabel);
                EditorGUILayout.LabelField("7.–9. ročník ZŠ", EditorStyles.miniLabel);
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Načítať zo súboru", GUILayout.ExpandWidth(false)) && CanLeaveDraft())
                        ReloadFromDisk();
                    using (new EditorGUI.DisabledScope(curriculum == null))
                        if (GUILayout.Button("Pridať kapitolu", GUILayout.ExpandWidth(false)) && CanLeaveDraft())
                            NewChapter();
                }

                if (!string.IsNullOrEmpty(message)) EditorGUILayout.HelpBox(message, messageType);
                if (curriculum == null)
                {
                    if (draft != null) DrawForm();
                    return;
                }

                DrawFilters();
                using (new EditorGUILayout.HorizontalScope())
                {
                    DrawList();
                    DrawForm();
                }
            }
        }

        private void DrawFilters()
        {
            var sections = curriculum.Catalog.Sections;
            int topic = sections.FindIndex(section => section.Subject == subject);
            using (new EditorGUILayout.HorizontalScope())
            {
                bool selectedPack = CurriculumAuthoringDocument.PackPopup(school);
                if (selectedPack != school && CanLeaveDraft())
                {
                    ReloadFromDisk(selectedPack);
                    return;
                }
                int selectedGrade = EditorGUILayout.Popup(grade - 7, Grades, GUILayout.Width(110)) + 7;
                int selectedTopic = EditorGUILayout.Popup(Mathf.Max(0, topic), sections.Select(section => section.Name).ToArray());
                if ((selectedGrade == grade && selectedTopic == topic) || !CanLeaveDraft()) return;
                grade = selectedGrade;
                subject = sections[selectedTopic].Subject;
                listScroll = Vector2.zero;
                SetDraft(VisibleLessons().FirstOrDefault());
            }
        }

        private void DrawList()
        {
            var lessons = VisibleLessons();
            chapterButton ??= new GUIStyle(EditorStyles.miniButton) {
                wordWrap = true, alignment = TextAnchor.MiddleLeft, fixedHeight = 0
            };
            float width = Mathf.Clamp(position.width * .30f, 145, 248);
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox, GUILayout.Width(width)))
            {
                EditorGUILayout.LabelField($"Kapitoly ({lessons.Count})", EditorStyles.boldLabel);
                listScroll = EditorGUILayout.BeginScrollView(listScroll);
                foreach (var lesson in lessons)
                {
                    bool selected = lesson.Id == originalId;
                    var label = new GUIContent(lesson.Title, lesson.Id);
                    if (GUILayout.Toggle(selected, label, chapterButton, GUILayout.MinHeight(32)) && !selected && CanLeaveDraft())
                        SetDraft(FindLesson(lesson.Id));
                }
                EditorGUILayout.EndScrollView();
            }
        }

        private void DrawForm()
        {
            using (new EditorGUILayout.VerticalScope(GUILayout.ExpandWidth(true)))
            {
                if (draft == null)
                {
                    EditorGUILayout.HelpBox("Vyber kapitolu v zozname alebo pridaj novú do zvoleného ročníka a témy.", MessageType.Info);
                    return;
                }

                formScroll = EditorGUILayout.BeginScrollView(formScroll);
                var topic = curriculum?.Catalog.Sections.FirstOrDefault(section => section.Subject == draft.Subject);
                EditorGUILayout.LabelField(string.IsNullOrEmpty(originalId) ? "Nová kapitola" : "Úprava kapitoly", EditorStyles.boldLabel);
                EditorGUILayout.LabelField($"{CurriculumLabels.Grade(draft.Grade)} · {topic?.Name ?? CurriculumLabels.SubjectName(draft.Subject)}",
                    EditorStyles.wordWrappedMiniLabel);
                EditorGUILayout.LabelField(draft.Id, EditorStyles.miniLabel);
                EditorGUILayout.LabelField("Prázdny riadok vo výklade alebo medzi príkladmi začne novú stranu.",
                    EditorStyles.wordWrappedMiniLabel);

                multiline ??= new GUIStyle(EditorStyles.textArea) { wordWrap = true };
                EditorGUI.BeginChangeCheck();
                draft.Title = EditorGUILayout.TextField("Názov", draft.Title ?? "");
                draft.Explanation = Multiline("Vysvetlenie učiva", draft.Explanation, 96);
                draft.WorkedExample = Multiline("Vyriešený príklad", draft.WorkedExample, 108);
                draft.Takeaway = Multiline("Čo si zapamätať", draft.Takeaway, 58);
                draft.SourceUrl = EditorGUILayout.TextField(new GUIContent("URL zdroja", "Odkaz na učebný zdroj, ktorý si pri príprave kapitoly použil."), draft.SourceUrl ?? "");
                if (EditorGUI.EndChangeCheck()) MarkDirty(true);
                EditorGUILayout.EndScrollView();

                string problem = DraftProblem();
                if (dirty && problem != null) EditorGUILayout.HelpBox(problem, MessageType.Warning);
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.FlexibleSpace();
                    using (new EditorGUI.DisabledScope(!dirty))
                        if (GUILayout.Button("Zahodiť zmeny")) DiscardChanges();
                    using (new EditorGUI.DisabledScope(!dirty || problem != null))
                    {
                        if (GUILayout.Button("Overiť")) CheckDraft();
                        if (GUILayout.Button("Uložiť kapitolu")) TrySaveDraft();
                    }
                }
            }
        }

        private string Multiline(string label, string value, float height)
        {
            EditorGUILayout.LabelField(label, EditorStyles.boldLabel);
            return EditorGUILayout.TextArea(value ?? "", multiline, GUILayout.MinHeight(height));
        }

        private string DraftProblem()
        {
            if (string.IsNullOrWhiteSpace(draft.Title)) return "Doplň názov kapitoly.";
            if (string.IsNullOrWhiteSpace(draft.Explanation)) return "Doplň vysvetlenie učiva.";
            if (string.IsNullOrWhiteSpace(draft.WorkedExample)) return "Doplň vyriešený príklad.";
            if (string.IsNullOrWhiteSpace(draft.Takeaway)) return "Doplň, čo si má žiak zapamätať.";
            if (!Uri.TryCreate(draft.SourceUrl, UriKind.Absolute, out var url)
                || (url.Scheme != Uri.UriSchemeHttps && url.Scheme != Uri.UriSchemeHttp) || string.IsNullOrEmpty(url.Host))
                return "Vlož platný odkaz na zdroj, ktorý začína https:// alebo http://.";
            return null;
        }

        private IReadOnlyList<Lesson> VisibleLessons() => curriculum?.LessonsFor(grade, subject) ?? Array.Empty<Lesson>();
        private Lesson FindLesson(string id) => VisibleLessons().FirstOrDefault(lesson => lesson.Id == id);

        private void NewChapter()
        {
            originalId = null;
            draft = LessonAuthoringFile.CreateDraft(curriculum, grade, subject);
            formScroll = Vector2.zero;
            GUI.FocusControl(null);
            MarkDirty(true);
        }

        private void ReloadFromDisk(bool? schoolPack = null)
        {
            try
            {
                bool requestedPack = schoolPack ?? school;
                string json = LessonAuthoringFile.ReadLessons(requestedPack);
                var updated = LessonAuthoringFile.ReadCurriculum(json, requestedPack);
                if (requestedPack != school) listScroll = Vector2.zero;
                school = requestedPack;
                originalJson = json;
                curriculum = updated;
                grade = CurriculumLabels.NormalizeGrade(grade);
                if (!curriculum.Catalog.Sections.Any(section => section.Subject == subject))
                    subject = curriculum.Catalog.Sections[0].Subject;
                SetDraft(FindLesson(originalId) ?? VisibleLessons().FirstOrDefault());
                ShowMessage("Kapitoly sú načítané zo súboru.", MessageType.Info);
            }
            catch (Exception error) { ReportError("Súbor učebníc sa nepodarilo načítať.", error); }
        }

        private void SetDraft(Lesson lesson)
        {
            originalId = lesson?.Id;
            draft = lesson == null ? null : JsonUtility.FromJson<Lesson>(JsonUtility.ToJson(lesson));
            formScroll = Vector2.zero;
            if (Event.current != null) GUI.FocusControl(null);
            MarkDirty(false);
        }

        private void MarkDirty(bool value)
        {
            dirty = value;
            hasUnsavedChanges = value;
            message = null;
        }

        private bool CanLeaveDraft()
        {
            if (!dirty) return true;
            int action = EditorUtility.DisplayDialogComplex("Neuložená kapitola", "Čo chceš urobiť s rozpracovanou kapitolou?",
                "Uložiť", "Pokračovať v úprave", "Zahodiť zmeny");
            return action == 2 || (action == 0 && TrySaveDraft());
        }

        private bool TrySaveDraft()
        {
            try { SaveChanges(); return true; }
            catch (Exception) { return false; } // SaveChanges reports the error and retains the draft.
        }

        private string UpdatedJson()
        {
            if (draft == null) throw new InvalidOperationException("Najprv vyber kapitolu.");
            string problem = DraftProblem();
            if (problem != null) throw new InvalidOperationException(problem);
            return LessonAuthoringFile.Update(originalJson, originalId, draft);
        }

        private void CheckDraft()
        {
            try
            {
                LessonAuthoringFile.ReadCurriculum(UpdatedJson(), school);
                ShowMessage("Kapitola prešla kontrolou. Zmeny zatiaľ zostávajú v editore.", MessageType.Info);
            }
            catch (Exception error) { ReportError("Kapitola neprešla kontrolou.", error); }
        }

        public override void SaveChanges()
        {
            if (!dirty) return;
            try
            {
                string id = draft?.Id;
                string updatedJson = UpdatedJson();
                var updated = LessonAuthoringFile.ReadCurriculum(updatedJson, school);
                LessonAuthoringFile.Save(originalJson, updatedJson, school);
                originalJson = updatedJson;
                curriculum = updated;
                SetDraft(FindLesson(id));
                base.SaveChanges();
                ShowMessage("Kapitola je uložená.", MessageType.Info);
            }
            catch (Exception error)
            {
                ReportError("Kapitolu sa nepodarilo uložiť. Rozpracované zmeny zostávajú v editore.", error);
                throw;
            }
        }

        public override void DiscardChanges()
        {
            SetDraft(FindLesson(originalId) ?? VisibleLessons().FirstOrDefault());
            base.DiscardChanges();
        }

        private void ReportError(string text, Exception error) => ShowMessage(text + "\n" + error.Message, MessageType.Error);

        private void ShowMessage(string text, MessageType type)
        {
            message = text;
            messageType = type;
            Repaint();
        }
    }
}
#endif
