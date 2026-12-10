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
    public sealed class StudyTestAuthoringWindow : EditorWindow
    {
        private const int Required = UnityCurriculum.StudyTestQuestionCount;
        private static readonly string[] Grades = { "7. ročník", "8. ročník", "9. ročník" };

        [SerializeField] private int grade = 7;
        [SerializeField] private Subject subject;
        [SerializeField] private bool dirty;
        [SerializeField] private bool automatic = true;
        [SerializeField] private bool loaded;
        [SerializeField] private bool hadFile;
        [SerializeField] private string originalJson;
        [SerializeField] private string damaged;
        [SerializeField] private string[] savedOrder = Array.Empty<string>();
        [SerializeField] private List<string> order = new List<string>();

        private ContentCatalog catalog;
        private Vector2 bankScroll, orderScroll;
        private string notice;
        private MessageType noticeType;

        [MenuItem("Numerion/Editor testov")]
        private static void Open() => GetWindow<StudyTestAuthoringWindow>("Editor testov");

        private void OnEnable()
        {
            minSize = new Vector2(560, 410);
            saveChangesMessage = "Tematický test má neuložené zmeny. Chceš ich uložiť pred zatvorením?";
            hasUnsavedChanges = dirty;
            if (!dirty) Load(grade, subject);
            else
            {
                try { catalog = StudyTestAuthoringFile.ReadCatalog(QuestionAuthoringFile.IsSchool(subject)); }
                catch (Exception error) { ReportError("Učivo sa nepodarilo načítať. Rozpracovaný test zostal v editore.", error); }
            }
        }

        private void OnGUI()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.inspectorDefaultMargins))
            {
                EditorGUILayout.Space(5);
                EditorGUILayout.LabelField("Tematické testy Numerionu", EditorStyles.boldLabel);
                EditorGUILayout.LabelField("Vyber ročník a tému. Pre každú dvojicu sa ukladá jeden test.", EditorStyles.wordWrappedMiniLabel);
                DrawFilters();
                if (!string.IsNullOrEmpty(notice)) EditorGUILayout.HelpBox(notice, noticeType);
                if (!string.IsNullOrEmpty(damaged))
                    EditorGUILayout.HelpBox("Uložený test má chybu. Uložením automatického výberu alebo novej zostavy ho môžeš opraviť.\n" + damaged, MessageType.Warning);

                if (catalog == null || !loaded) return;
                bool nextAutomatic = EditorGUILayout.ToggleLeft("Vyberať otázky automaticky", automatic);
                if (nextAutomatic != automatic) { automatic = nextAutomatic; MarkDirty(true); }

                if (automatic)
                {
                    EditorGUILayout.HelpBox("Hra zostaví test zo šiestich otázok zo zvolenej témy a ročníka.", MessageType.Info);
                    GUILayout.FlexibleSpace();
                }
                else DrawManualSelection();

                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.FlexibleSpace();
                    using (new EditorGUI.DisabledScope(!dirty))
                        if (GUILayout.Button("Zahodiť zmeny")) DiscardChanges();
                    using (new EditorGUI.DisabledScope((!dirty && string.IsNullOrEmpty(damaged)) || (!automatic && order.Count != Required)))
                        if (GUILayout.Button("Uložiť test")) TrySave();
                }
            }
        }

        private void DrawFilters()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Načítať zo súboru", GUILayout.ExpandWidth(false)) && CanLeaveDraft()) Load(grade, subject);
                if (catalog == null) return;

                bool school = QuestionAuthoringFile.IsSchool(subject);
                bool selectedPack = CurriculumAuthoringDocument.PackPopup(school);
                if (selectedPack != school && CanLeaveDraft())
                {
                    Load(grade, selectedPack ? Subject.Chemistry : Subject.Mathematics);
                    return;
                }
                int currentTopic = catalog.Sections.FindIndex(section => section.Subject == subject);
                int nextGrade = EditorGUILayout.Popup(grade - 7, Grades, GUILayout.Width(105)) + 7;
                int nextTopic = EditorGUILayout.Popup(Mathf.Max(0, currentTopic), catalog.Sections.Select(section => section.Name).ToArray());
                if ((nextGrade != grade || nextTopic != currentTopic) && CanLeaveDraft())
                    Load(nextGrade, catalog.Sections[nextTopic].Subject);
            }
        }

        private void DrawManualSelection()
        {
            Action edit;
            using (new EditorGUILayout.HorizontalScope())
            {
                edit = DrawQuestionBank();
                using (new EditorGUILayout.VerticalScope(GUILayout.ExpandWidth(true)))
                {
                    EditorGUILayout.LabelField($"Poradie testu · {order.Count}/{Required}", EditorStyles.boldLabel);
                    orderScroll = EditorGUILayout.BeginScrollView(orderScroll);
                    if (order.Count == 0)
                        EditorGUILayout.HelpBox("Pridaj otázky z ponuky vľavo. Poradie môžeš upraviť šípkami.", MessageType.Info);
                    for (int i = 0; i < order.Count; i++)
                    {
                        Action rowEdit = DrawSelectedQuestion(i);
                        edit ??= rowEdit;
                    }
                    EditorGUILayout.EndScrollView();
                }
            }
            edit?.Invoke();
        }

        private Action DrawQuestionBank()
        {
            string toAdd = null;
            using (new EditorGUILayout.VerticalScope(GUILayout.Width(Mathf.Max(135, (position.width - 44) * .5f))))
            {
                EditorGUILayout.LabelField("Dostupné otázky", EditorStyles.boldLabel);
                bankScroll = EditorGUILayout.BeginScrollView(bankScroll);
                foreach (var question in catalog.Questions.Where(q => q.Grade == grade && q.Subject == subject && !order.Contains(q.Id)))
                {
                    using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                    {
                        EditorGUILayout.LabelField(question.Id, EditorStyles.miniBoldLabel);
                        EditorGUILayout.LabelField(question.Prompt, EditorStyles.wordWrappedLabel);
                        using (new EditorGUI.DisabledScope(order.Count >= Required))
                            if (GUILayout.Button("Pridať do testu", GUILayout.ExpandWidth(false)))
                                toAdd = question.Id;
                    }
                }
                EditorGUILayout.EndScrollView();
            }
            return toAdd == null ? null : () => { order.Add(toAdd); MarkDirty(true); };
        }

        private Action DrawSelectedQuestion(int index)
        {
            string id = order[index];
            Action edit = null;
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField($"{index + 1}.  {id}", EditorStyles.miniBoldLabel);
                EditorGUILayout.LabelField(catalog.Find(id)?.Prompt ?? "Otázka už v učive chýba.", EditorStyles.wordWrappedLabel);
                using (new EditorGUILayout.HorizontalScope())
                {
                    using (new EditorGUI.DisabledScope(index == 0))
                        if (GUILayout.Button(new GUIContent("↑", "Presunúť otázku vyššie"), GUILayout.Width(29))) edit = () => Move(index, index - 1);
                    using (new EditorGUI.DisabledScope(index == order.Count - 1))
                        if (GUILayout.Button(new GUIContent("↓", "Presunúť otázku nižšie"), GUILayout.Width(29))) edit = () => Move(index, index + 1);
                    if (GUILayout.Button(new GUIContent("−", "Odobrať otázku zo zostavy"), GUILayout.Width(29)))
                        edit = () => { order.RemoveAt(index); MarkDirty(true); };
                }
            }
            return edit;
        }

        private void Move(int from, int to)
        {
            string question = order[from];
            order[from] = order[to];
            order[to] = question;
            MarkDirty(true);
        }

        private void Load(int selectedGrade, Subject selectedTopic, bool afterSave = false)
        {
            try
            {
                var nextCatalog = StudyTestAuthoringFile.ReadCatalog(QuestionAuthoringFile.IsSchool(selectedTopic));
                string json = StudyTestAuthoringFile.Read(selectedGrade, selectedTopic);
                StudyTest test = null;
                string warning = null;
                if (json != null)
                {
                    try { test = StudyTestAuthoringFile.Decode(selectedGrade, selectedTopic, json, nextCatalog); }
                    catch (Exception error) { warning = error.Message; }
                }

                catalog = nextCatalog;
                grade = selectedGrade;
                subject = selectedTopic;
                originalJson = json;
                hadFile = json != null;
                loaded = true;
                savedOrder = test?.QuestionIds ?? Array.Empty<string>();
                damaged = warning;
                RestoreDraft();
                bankScroll = orderScroll = Vector2.zero;
                if (warning == null)
                    notice = afterSave ? "Nastavenie testu je uložené." : automatic ? "Načítaný automatický výber." : "Načítaný vlastný test.";
                noticeType = MessageType.Info;
            }
            catch (Exception error)
            {
                ReportError(afterSave ? "Test je uložený. Súbor sa nepodarilo znova načítať." : "Súbor sa nepodarilo načítať.", error);
            }
        }

        private void RestoreDraft()
        {
            order = new List<string>(savedOrder);
            automatic = order.Count == 0;
            MarkDirty(false);
        }

        private void MarkDirty(bool value)
        {
            dirty = value;
            hasUnsavedChanges = value;
            notice = null;
        }

        private bool CanLeaveDraft()
        {
            if (!dirty) return true;
            int action = EditorUtility.DisplayDialogComplex("Neuložený test", "Čo chceš urobiť s rozpracovaným testom?",
                "Uložiť", "Pokračovať v úprave", "Zahodiť zmeny");
            return action == 2 || (action == 0 && TrySave());
        }

        private bool TrySave()
        {
            try { SaveChanges(); return true; }
            catch (Exception) { return false; } // SaveChanges reports the error and keeps the draft.
        }

        public override void SaveChanges()
        {
            if (!dirty && string.IsNullOrEmpty(damaged)) return;
            try
            {
                if (!automatic && order.Count != Required)
                    throw new InvalidOperationException($"Vyber presne {Required} otázok alebo zapni automatický výber.");
                string[] ids = automatic ? Array.Empty<string>() : order.ToArray();
                originalJson = StudyTestAuthoringFile.Save(grade, subject, hadFile ? originalJson : null, ids);
                hadFile = true;
                savedOrder = ids;
                damaged = null;
                RestoreDraft();
                base.SaveChanges();
                Load(grade, subject, true);
            }
            catch (Exception error)
            {
                ReportError("Test sa nepodarilo uložiť. Rozpracované zmeny sú stále v editore.", error);
                throw;
            }
        }

        public override void DiscardChanges()
        {
            RestoreDraft();
            base.DiscardChanges();
        }

        private void ReportError(string title, Exception error)
        {
            notice = title + "\n" + error.Message;
            noticeType = MessageType.Error;
            Repaint();
        }
    }
}
#endif
