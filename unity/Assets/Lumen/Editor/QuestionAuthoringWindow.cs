#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using Lumen.Core;
using UnityEditor;
using UnityEngine;

namespace Lumen.Editor
{
    public sealed class QuestionAuthoringWindow : EditorWindow
    {
        private static readonly string[] Grades = { "7. ročník", "8. ročník", "9. ročník" };
        private static readonly string[] OptionLetters = { "A", "B", "C", "D" };
        private static readonly string[] CorrectChoices = { "Vyber možnosť", "A", "B", "C", "D" };

        [SerializeField] private int grade = 7;
        [SerializeField] private Subject subject;
        [SerializeField] private bool school;
        [SerializeField] private string originalJson;
        [SerializeField] private string originalId;
        [SerializeField] private Question draft;
        [SerializeField] private bool dirty;

        private ContentCatalog catalog;
        private Vector2 listScroll, formScroll;
        private string message;
        private string search = "";
        private MessageType messageType;
        private GUIStyle multiline;

        [MenuItem("Numerion/Editor otázok")]
        private static void Open() => GetWindow<QuestionAuthoringWindow>("Editor otázok");

        private void OnEnable()
        {
            minSize = new Vector2(500, 400);
            saveChangesMessage = "Otázka má neuložené zmeny. Chceš ich uložiť pred zatvorením?";
            hasUnsavedChanges = dirty;
            if (!dirty)
            {
                ReloadFromDisk();
                return;
            }

            try { catalog = QuestionAuthoringFile.ReadCatalog(originalJson, school); }
            catch (Exception error) { ReportError("Rozpracovanú otázku sa nepodarilo obnoviť.", error); }
        }

        private void OnGUI()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.inspectorDefaultMargins))
            {
                EditorGUILayout.Space(5);
                EditorGUILayout.LabelField("Otázky Numerionu", EditorStyles.boldLabel);
                EditorGUILayout.LabelField(QuestionAuthoringFile.AssetPath(school), EditorStyles.miniLabel);
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Načítať zo súboru", GUILayout.ExpandWidth(false)) && CanLeaveDraft())
                        ReloadFromDisk();
                    using (new EditorGUI.DisabledScope(catalog == null))
                        if (GUILayout.Button("Pridať otázku", GUILayout.ExpandWidth(false)) && CanLeaveDraft())
                            NewQuestion();
                }

                if (!string.IsNullOrEmpty(message)) EditorGUILayout.HelpBox(message, messageType);
                if (catalog == null) return;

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
            int sectionIndex = catalog.Sections.FindIndex(section => section.Subject == subject);
            using (new EditorGUILayout.HorizontalScope())
            {
                bool selectedPack = CurriculumAuthoringDocument.PackPopup(school);
                if (selectedPack != school && CanLeaveDraft())
                {
                    ReloadFromDisk(schoolPack: selectedPack);
                    return;
                }
                int selectedGrade = EditorGUILayout.Popup(grade - 7, Grades, GUILayout.Width(110)) + 7;
                int selectedSection = EditorGUILayout.Popup(Mathf.Max(0, sectionIndex), catalog.Sections.Select(section => section.Name).ToArray());
                if ((selectedGrade == grade && selectedSection == sectionIndex) || !CanLeaveDraft()) return;
                grade = selectedGrade;
                subject = catalog.Sections[selectedSection].Subject;
                listScroll = Vector2.zero;
                SetDraft(VisibleQuestions().FirstOrDefault());
            }
        }

        private void DrawList()
        {
            float width = Mathf.Clamp(position.width * .29f, 132, 228);
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox, GUILayout.Width(width)))
            {
                string nextSearch = EditorGUILayout.TextField(search, EditorStyles.toolbarSearchField);
                if (nextSearch != search) { search = nextSearch; listScroll = Vector2.zero; }
                var questions = VisibleQuestions().Where(question => search.Length == 0
                    || question.Id.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0
                    || question.Prompt.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0).ToArray();
                EditorGUILayout.LabelField($"Otázky ({questions.Length})", EditorStyles.boldLabel);
                listScroll = EditorGUILayout.BeginScrollView(listScroll);
                foreach (var question in questions)
                {
                    bool selected = question.Id == originalId;
                    var label = new GUIContent(question.Id, question.Prompt);
                    if (GUILayout.Toggle(selected, label, EditorStyles.miniButton) && !selected && CanLeaveDraft())
                        SetDraft(catalog.Find(question.Id));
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
                    EditorGUILayout.HelpBox("Vyber otázku v zozname alebo pridaj novú do zvoleného ročníka a témy.", MessageType.Info);
                    return;
                }

                formScroll = EditorGUILayout.BeginScrollView(formScroll);
                string topic = catalog.Sections.First(section => section.Subject == draft.Subject).Name;
                EditorGUILayout.LabelField(string.IsNullOrEmpty(originalId) ? "Nová otázka" : "Úprava otázky", EditorStyles.boldLabel);
                EditorGUILayout.LabelField($"{CurriculumLabels.Grade(draft.Grade)} · {topic}", EditorStyles.wordWrappedMiniLabel);

                DrawQuestionFields();
                EditorGUILayout.EndScrollView();

                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.FlexibleSpace();
                    using (new EditorGUI.DisabledScope(!dirty))
                    {
                        if (GUILayout.Button("Zahodiť zmeny")) DiscardChanges();
                        if (GUILayout.Button("Uložiť otázku")) TrySaveDraft();
                    }
                }
            }
        }

        private void DrawQuestionFields()
        {
            var original = catalog.Find(originalId);
            float previousLabelWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = 106;
            try
            {
                EditorGUI.BeginChangeCheck();
                using (new EditorGUI.DisabledScope(original != null))
                    draft.Id = EditorGUILayout.TextField(new GUIContent("ID otázky", "Trvalý identifikátor výsledkov hráčov."), draft.Id);

                multiline ??= new GUIStyle(EditorStyles.textArea) { wordWrap = true };
                EditorGUILayout.LabelField("Zadanie", EditorStyles.boldLabel);
                draft.Prompt = EditorGUILayout.TextArea(draft.Prompt, multiline, GUILayout.MinHeight(52));
                for (int i = 0; i < OptionLetters.Length; i++)
                    draft.Options[i] = EditorGUILayout.TextField("Možnosť " + OptionLetters[i], draft.Options[i]);
                draft.CorrectOption = EditorGUILayout.Popup("Správna odpoveď", draft.CorrectOption + 1, CorrectChoices) - 1;
                draft.Difficulty = EditorGUILayout.IntSlider("Náročnosť", draft.Difficulty, 1, 4);
                EditorGUILayout.LabelField("Vysvetlenie riešenia", EditorStyles.boldLabel);
                draft.Explanation = EditorGUILayout.TextArea(draft.Explanation, multiline, GUILayout.MinHeight(68));
                draft.SourceUrl = EditorGUILayout.TextField(new GUIContent("URL zdroja", "Odkaz na podklad tejto otázky."), draft.SourceUrl);
                if (EditorGUI.EndChangeCheck()) MarkDirty(true);
            }
            finally { EditorGUIUtility.labelWidth = previousLabelWidth; }

            if (original != null && (original.CorrectOption != draft.CorrectOption || !original.Options.SequenceEqual(draft.Options)))
                EditorGUILayout.HelpBox("Rozpracované testy ukladajú odpovede podľa poradia A–D. Po zmene možností alebo správnej odpovede môžu staré výbery označovať inú odpoveď.", MessageType.Warning);
        }

        private IEnumerable<Question> VisibleQuestions() =>
            catalog.Questions.Where(question => question.Grade == grade && question.Subject == subject);

        private void NewQuestion()
        {
            var section = catalog.Sections.First(item => item.Subject == subject);
            int ordinal = 1;
            string id;
            string prefix = school ? "school" : "math";
            do { id = $"{prefix}-g{grade}-s{(int)subject}-{ordinal++:00}"; }
            while (catalog.Find(id) != null);

            originalId = null;
            draft = new Question
            {
                Id = id, Grade = grade, Subject = subject, SectionId = section.Id,
                AgeBand = AgeBand.Ages13To15, Difficulty = 1, CorrectOption = -1,
                Options = new[] { "", "", "", "" }
            };
            formScroll = Vector2.zero;
            GUI.FocusControl(null);
            MarkDirty(true);
        }

        private void ReloadFromDisk(string savedId = null, bool? schoolPack = null)
        {
            try
            {
                bool requestedPack = schoolPack ?? school;
                string json = QuestionAuthoringFile.ReadQuestions(requestedPack);
                var updated = QuestionAuthoringFile.ReadCatalog(json, requestedPack);
                if (requestedPack != school) listScroll = Vector2.zero;
                school = requestedPack;
                originalJson = json;
                catalog = updated;
                grade = CurriculumLabels.NormalizeGrade(grade);
                if (!catalog.Sections.Any(section => section.Subject == subject)) subject = catalog.Sections[0].Subject;
                var selected = catalog.Find(originalId);
                SetDraft(selected != null && selected.Subject == subject && selected.Grade == grade ? selected : VisibleQuestions().FirstOrDefault());
                message = savedId == null ? $"Načítaných {catalog.Questions.Count} otázok." : $"Otázka {savedId} je uložená.";
                messageType = MessageType.Info;
            }
            catch (Exception error)
            {
                ReportError(savedId == null ? "Súbor sa nepodarilo načítať." : $"Otázka {savedId} je uložená. Súbor sa nepodarilo znova načítať.", error);
            }
        }

        private void SetDraft(Question question)
        {
            originalId = question?.Id;
            // Clone all editable fields so the catalog snapshot and options never mutate during editing.
            draft = question == null ? null : JsonUtility.FromJson<Question>(JsonUtility.ToJson(question));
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
            int action = EditorUtility.DisplayDialogComplex("Neuložená otázka", "Čo chceš urobiť s rozpracovanou otázkou?",
                "Uložiť", "Pokračovať v úprave", "Zahodiť zmeny");
            return action == 2 || (action == 0 && TrySaveDraft());
        }

        private bool TrySaveDraft()
        {
            try { SaveChanges(); return true; }
            catch (Exception) { return false; } // SaveChanges publishes the error and keeps the draft.
        }

        public override void SaveChanges()
        {
            if (!dirty) return;
            try
            {
                if (!string.IsNullOrEmpty(originalId) && draft.Id != originalId)
                    throw new InvalidOperationException("ID existujúcej otázky je trvalé.");
                if (draft.CorrectOption < 0)
                    throw new InvalidOperationException("Vyber jednu správnu odpoveď A–D.");
                string savedId = draft.Id;
                string updatedJson = QuestionAuthoringFile.Update(originalJson, originalId, draft);
                var updatedCatalog = QuestionAuthoringFile.ReadCatalog(updatedJson, school);
                var savedQuestion = updatedCatalog.Find(savedId);
                QuestionAuthoringFile.Save(originalJson, updatedJson, school);
                originalJson = updatedJson;
                catalog = updatedCatalog;
                SetDraft(savedQuestion);
                base.SaveChanges();
                ReloadFromDisk(savedId);
            }
            catch (Exception error)
            {
                ReportError("Otázku sa nepodarilo uložiť. Rozpracované zmeny sú stále v editore.", error);
                throw;
            }
        }

        public override void DiscardChanges()
        {
            SetDraft(catalog?.Find(originalId) ?? (catalog != null ? VisibleQuestions().FirstOrDefault() : null));
            base.DiscardChanges();
        }

        private void ReportError(string text, Exception error)
        {
            message = text + "\n" + error.Message;
            messageType = MessageType.Error;
            Repaint();
        }
    }
}
#endif
