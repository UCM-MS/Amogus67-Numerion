#if UNITY_EDITOR && ODIN_INSPECTOR
using System;
using System.Collections.Generic;
using System.Linq;
using Lumen.Content;
using Lumen.Core;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEngine;

namespace Lumen.Editor
{
    /// <summary>Optional authoring dashboard. Odin is required only in the Unity Editor.</summary>
    public sealed class OdinAcademyDashboard : OdinEditorWindow
    {
        private const string AuthoringPath = "Assets/Lumen/Resources/Content/curriculum.json";
        private ContentCatalog catalog;
        private List<QuestionRow> visibleQuestions;
        private string validationReport = "Katalóg ešte nebol overený v tomto okne.";

        [MenuItem("LUMEN/Academy Dashboard", false, 1)]
        private static void OpenDashboard()
        {
            var window = GetWindow<OdinAcademyDashboard>("LUMEN Academy");
            window.minSize = new Vector2(1040, 660);
            window.Show();
        }

        private ContentCatalog Catalog => catalog ??= UnityCurriculum.LoadResources().Catalog;
        private bool EditorBusy => EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode;

        [ShowInInspector, PropertyOrder(-100), Title("LUMEN · Academy Dashboard", "Autorský prehľad obsahu a nástroje projektu")]
        [InfoBox("Toto je nástroj autora v Unity Editore. Zobrazuje aj správne odpovede; do hráčskeho rozhrania sa nepridáva.")]
        [DisplayAsString, LabelText("Katalóg")]
        private string Summary => Catalog.Questions.Count + " otázok  ·  " + Catalog.Sections.Count +
            " sekcií  ·  7.–9. ročník  ·  4 stupne náročnosti";

        [ShowInInspector, PropertyOrder(-99), DisplayAsString, LabelText("Pokrytie vekov")]
        private string AgeSummary => string.Join("  |  ", Enum.GetValues(typeof(AgeBand)).Cast<AgeBand>()
            .Select(age => CurriculumLabels.Age(age) + ": " + Catalog.Questions.Count(q => q.AgeBand == age)));

        [ShowInInspector, PropertyOrder(-90), HorizontalGroup("Filters/Age"), LabelText("Všetky veky")]
        [OnValueChanged(nameof(RefreshView))]
        public bool AllAges = true;

        [ShowInInspector, PropertyOrder(-89), HorizontalGroup("Filters/Age"), LabelText("Veková kategória")]
        [DisableIf(nameof(AllAges)), OnValueChanged(nameof(RefreshView))]
        public AgeBand Age = AgeBand.Ages10To12;

        [ShowInInspector, PropertyOrder(-88), HorizontalGroup("Filters/Subject"), LabelText("Všetky sekcie")]
        [OnValueChanged(nameof(RefreshView))]
        public bool AllSubjects = true;

        [ShowInInspector, PropertyOrder(-87), HorizontalGroup("Filters/Subject"), LabelText("Sekcia")]
        [DisableIf(nameof(AllSubjects)), OnValueChanged(nameof(RefreshView))]
        public Subject SubjectFilter = Subject.Mathematics;

        [ShowInInspector, PropertyOrder(-86), DisplayAsString, LabelText("Zobrazené otázky")]
        private string FilterSummary => Questions.Count + " / " + Catalog.Questions.Count;

        [Button("Overiť celý katalóg", ButtonSizes.Large), PropertyOrder(-70)]
        [HorizontalGroup("ContentActions"), GUIColor(.82f, .94f, .42f)]
        public void ValidateCatalog()
        {
            try
            {
                catalog = UnityCurriculum.LoadResources().Catalog;
                validationReport = Catalog.Questions.Count + " overených otázok a učebnice pre všetkých 18 kombinácií ročníka a témy.";
                RefreshView();
                Debug.Log("LUMEN_ODIN_CATALOG_VALID: " + validationReport);
            }
            catch (InvalidOperationException error)
            {
                validationReport = error.Message;
                Debug.LogError("LUMEN_ODIN_CATALOG_INVALID: " + validationReport);
            }
            Repaint();
        }

        [Button("Otvoriť curriculum.json", ButtonSizes.Large), PropertyOrder(-69)]
        [HorizontalGroup("ContentActions"), DisableIf(nameof(EditorBusy))]
        public void OpenCurriculum() => AssetDatabase.OpenAsset(AssetDatabase.LoadAssetAtPath<TextAsset>(AuthoringPath));

        [ShowInInspector, PropertyOrder(-60), ReadOnly, MultiLineProperty(3), LabelText("Výsledok kontroly")]
        private string ValidationReport => validationReport;

        [Button("Prepare Academy", ButtonSizes.Medium), PropertyOrder(-50)]
        [HorizontalGroup("ProjectActions"), DisableIf(nameof(EditorBusy))]
        public void PrepareAcademy() => LumenProjectBuilder.Prepare();

        [Button("Validate Academy", ButtonSizes.Medium), PropertyOrder(-49)]
        [HorizontalGroup("ProjectActions"), DisableIf(nameof(EditorBusy))]
        public void ValidateAcademy() => LumenProjectBuilder.Validate();

        [Button("Build Windows Player", ButtonSizes.Medium), PropertyOrder(-48)]
        [HorizontalGroup("ProjectActions"), DisableIf(nameof(EditorBusy))]
        public void BuildWindowsPlayer() => LumenProjectBuilder.BuildWindows();

        [ShowInInspector, PropertyOrder(0), LabelText("Otázky · autorský pohľad")]
        [TableList(IsReadOnly = true, AlwaysExpanded = true, ShowPaging = true,
            NumberOfItemsPerPage = 12, DrawScrollView = true, MaxScrollViewHeight = 720,
            DefaultMinColumnWidth = 90, ShowIndexLabels = true)]
        public List<QuestionRow> Questions
        {
            get
            {
                if (visibleQuestions == null) RefreshView();
                return visibleQuestions;
            }
        }

        private void RefreshView()
        {
            visibleQuestions = Catalog.Questions.Where(q => (AllAges || q.AgeBand == Age) &&
                (AllSubjects || q.Subject == SubjectFilter))
                .OrderBy(q => q.AgeBand).ThenBy(q => q.Subject).ThenBy(q => q.Difficulty)
                .Select(q => new QuestionRow(q)).ToList();
            Repaint();
        }

        [Serializable]
        public sealed class QuestionRow
        {
            [ReadOnly, TableColumnWidth(100), LabelText("ID")]
            public string Id;
            [ReadOnly, TableColumnWidth(90), LabelText("Vek")]
            public string Age;
            [ReadOnly, TableColumnWidth(145), LabelText("Sekcia")]
            public string Subject;
            [ReadOnly, TableColumnWidth(65), LabelText("Úroveň")]
            public int Difficulty;
            [ReadOnly, MultiLineProperty(3), TableColumnWidth(270), LabelText("Zadanie")]
            public string Prompt;
            [ReadOnly, MultiLineProperty(4), TableColumnWidth(260), LabelText("Možnosti")]
            public string Options;
            [ReadOnly, MultiLineProperty(2), TableColumnWidth(180), LabelText("Správna odpoveď")]
            public string CorrectAnswer;
            [ReadOnly, MultiLineProperty(4), TableColumnWidth(310), LabelText("Vysvetlenie")]
            public string Explanation;

            public QuestionRow(Question question)
            {
                Id = question.Id; Age = CurriculumLabels.Age(question.AgeBand);
                Subject = CurriculumLabels.SubjectName(question.Subject); Difficulty = question.Difficulty;
                Prompt = question.Prompt;
                Options = string.Join("\n", question.Options.Select((option, index) => ((char)('A' + index)) + ") " + option));
                CorrectAnswer = question.CorrectOption >= 0 && question.CorrectOption < question.Options.Length
                    ? ((char)('A' + question.CorrectOption)) + ") " + question.Options[question.CorrectOption] : "NEPLATNÁ";
                Explanation = question.Explanation;
            }
        }

    }
}
#endif
