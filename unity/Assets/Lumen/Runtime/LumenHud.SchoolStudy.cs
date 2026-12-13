using System;
using System.Linq;
using Lumen.Core;
using Lumen.World;
using UnityEngine;
using UnityEngine.UI;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        private static readonly Color StudyPaper = new Color(.985f, .966f, .915f);
        private static readonly Color StudyInk = new Color(.10f, .19f, .21f);
        private static readonly Color StudyMuted = new Color(.29f, .36f, .36f);
        private static readonly Color StudyTeal = new Color(.15f, .44f, .39f);
        private static readonly Color StudyAmber = new Color(.56f, .36f, .15f);

        public void ShowSchoolStudy()
        {
            Open("Knižnica akadémie", ""); FeaturePanel = "school-study";
            int grade = game.Profile.Grade;
            SetModalScrollContext("grade/" + grade);
            CompactLabel(body, CurriculumLabels.Grade(grade), 17, Muted);
            AddStudyGradePicker(grade, ShowSchoolStudy);
            CompactButton(body, "Hľadať kapitolu", () => ShowLibrarySearch(""), Cream, 17);
            CompactButton(body, "Učivo od učiteľa", ShowClassroomShelf, Cream, 17);

            var test = game.Save.ActiveStudyTest;
            if (test != null && !test.Completed)
            {
                CompactButton(body, "Pokračovať · " + game.TopicName(test.Subject), () =>
                {
                    game.SetStudyGrade(test.Grade);
                    ShowStudyTest();
                }, Lime, 18);
            }
            var book = MostRecentBook(grade);
            if (book != null)
                CompactButton(body, "Čítať ďalej · " + book.Title, () => ShowLesson(book), test is { Completed: false } ? Lavender : Lime, 17);

            var subjects = game.SchoolSections;
            var row = CSSRow(body);
            AddSubjectEntrance(row, Subject.Mathematics, "Matematika", ShowStudy);
            for (int i = 0; i < subjects.Count; i++)
            {
                if (i % 2 == 1) row = CSSRow(body);
                var subject = subjects[i];
                AddSubjectEntrance(row, subject.Subject, subject.Name, () => ShowStudyTopic(subject.Subject));
            }
            if (test is { Completed: true })
                CompactButton(body, "Posledný výsledok · " + game.TopicName(test.Subject), ShowStudyResults, Cream, 17);
            ApplyViewportLayout(true);
        }

        private void AddSubjectEntrance(RectTransform parent, Subject topic, string title, Action open)
        {
            var button = StudyAtlasEntry(parent, topic, title, AcademyWorld.SchoolDistrictNames[StudySubjectIndex(topic)], open);
            button.name = "School subject " + title;
        }

        private Button StudyAtlasEntry(RectTransform parent, Subject topic, string title, string subtitle, Action open)
        {
            parent.GetComponent<LumenAdaptiveRow>().MinimumHorizontalWidth = 448;
            Color accent = StudySubjectAccent(topic);
            var button = ButtonNode(parent, title, open, Color.Lerp(StudyPaper, accent, .09f), StudyInk, 26);
            button.GetComponent<LayoutElement>().preferredHeight = subtitle == null ? 63 : 82;
            var caption = ButtonText(button);
            caption.font = ChooseFont(title, strongFont);
            caption.fontSize = subtitle == null ? 17 : 19;
            caption.rectTransform.offsetMin = new Vector2(54, subtitle == null ? 5 : 37);
            caption.rectTransform.offsetMax = new Vector2(-18, -6);
            if (subtitle != null)
            {
                var note = CompactLabel(button.transform, subtitle, 13, StudyMuted);
                Stretch(note.rectTransform, Vector2.zero, Vector2.right);
                note.rectTransform.offsetMin = new Vector2(54, 5);
                note.rectTransform.offsetMax = new Vector2(-18, 36);
                note.alignment = TextAnchor.MiddleLeft;
                note.raycastTarget = false;
            }

            var badge = AddStudySeal(button.transform, topic, accent);
            Anchor(badge, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(7, 0), new Vector2(38, 38));
            var arrow = ImageNode("Open chapter", button.transform, StudyMuted);
            arrow.raycastTarget = false;
            Anchor(arrow.rectTransform, new Vector2(1, .5f), new Vector2(.5f, .5f), new Vector2(-14, 0), new Vector2(4, 4));
            arrow.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            return button;
        }

        private RectTransform AddStudySeal(Transform parent, Subject topic, Color accent)
        {
            var plate = ImageNode("Subject seal", parent, new Color(.11f, .22f, .24f));
            plate.raycastTarget = false;
            var edge = plate.gameObject.AddComponent<Outline>();
            edge.effectDistance = new Vector2(1, -1);
            edge.effectColor = Color.Lerp(accent, StudyPaper, .30f);
            var artwork = new GameObject("Subject monogram", typeof(RectTransform), typeof(LumenStudySeal)).GetComponent<LumenStudySeal>();
            artwork.transform.SetParent(plate.transform, false);
            Stretch(artwork.rectTransform, Vector2.zero, Vector2.one);
            artwork.raycastTarget = false;
            artwork.SetSubject(topic, Color.Lerp(accent, StudyPaper, .36f));
            return plate.rectTransform;
        }

        private static int StudySubjectIndex(Subject topic) => Mathf.Clamp(
            CurriculumLabels.IsSchoolTopic(topic) ? (int)topic - (int)Subject.Chemistry + 1 : (int)topic, 0, 5);

        private static Color StudySubjectAccent(Subject topic) => AcademyWorld.SectionAccent(StudySubjectIndex(topic));

        private void AddStudyGradePicker(int grade, Action repaint)
        {
            var grades = CSSRow(body, MinimumTargetSize, true);
            for (int value = 7; value <= 9; value++)
            {
                int selectedGrade = value;
                var option = CompactButton(grades, selectedGrade + ".", () =>
                {
                    game.SetStudyGrade(selectedGrade);
                    repaint();
                }, grade == selectedGrade ? Selected : Lavender, 17);
                option.name = "Study grade " + selectedGrade;
                option.GetComponent<LumenButtonFocus>()?.MarkActive(grade == selectedGrade);
                ButtonText(option).alignment = TextAnchor.MiddleCenter;
            }
        }

        private Action StudyLibraryFor(Subject topic) => CurriculumLabels.MathTopics.Contains(topic) ? (Action)ShowStudy : ShowSchoolStudy;

        private void AddSchoolStationRoute(Subject topic)
        {
            bool mathematics = CurriculumLabels.MathTopics.Contains(topic);
            var station = game.World?.Stations.FirstOrDefault(candidate => candidate && candidate.Mode == "study-subject"
                && (mathematics ? candidate.Subject == "math"
                    : CurriculumLabels.TrySchoolTopic(candidate.Subject, out var location) && location == topic));
            if (!station) return;
            CompactButton(body, "Ukázať pavilón na mape", () =>
            {
                mapDestination = AcademyNavigation.ClampToFloor(station.transform.position);
                mapDestinationName = station.Prompt;
                ShowMap();
            }, Cream, 17);
        }
    }

    /// <summary>Draws the pavilion icon directly in the canvas, independent of browser fonts.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class LumenStudySeal : MaskableGraphic
    {
        private Subject subject;

        internal void SetSubject(Subject value, Color tint)
        {
            subject = value;
            color = tint;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            switch (subject)
            {
                case Subject.Chemistry:
                    Trace(mesh, -.21f, .65f, .21f, .65f);
                    Trace(mesh, -.14f, .65f, -.14f, .25f, -.55f, -.47f, -.43f, -.59f, .43f, -.59f, .55f, -.47f, .14f, .25f, .14f, .65f);
                    Trace(mesh, -.38f, -.19f, -.09f, -.14f, .18f, -.24f, .38f, -.19f);
                    break;
                case Subject.Physics:
                    Trace(mesh, -.65f, -.10f, -.37f, -.10f, -.19f, .47f, .07f, -.55f, .28f, .29f, .42f, -.10f, .66f, -.10f);
                    break;
                case Subject.Biology:
                    Trace(mesh, -.54f, -.56f, -.26f, -.24f, .33f, .40f);
                    Trace(mesh, -.28f, -.29f, -.36f, .01f, -.15f, .31f, .14f, .45f, .57f, .55f, .49f, .10f, .25f, -.22f, -.05f, -.33f, -.28f, -.29f);
                    break;
                case Subject.Geography:
                case Subject.History:
                    Trace(mesh, -.68f, -.48f, -.29f, .22f, -.08f, -.03f, .25f, .54f, .68f, -.48f, -.68f, -.48f);
                    Trace(mesh, .06f, .21f, .24f, .06f, .37f, .20f);
                    break;
                case Subject.SchoolHistory:
                    Trace(mesh, -.54f, .54f, .54f, .54f);
                    Trace(mesh, -.54f, -.54f, .54f, -.54f);
                    Trace(mesh, -.38f, .54f, -.32f, .26f, .28f, -.28f, .38f, -.54f);
                    Trace(mesh, .38f, .54f, .32f, .26f, -.28f, -.28f, -.38f, -.54f);
                    break;
                case Subject.Science:
                    Trace(mesh, -.56f, -.53f, .53f, .53f);
                    Trace(mesh, -.56f, .25f, -.53f, .49f, -.33f, .58f, -.16f, .45f, -.22f, .23f, -.42f, .13f, -.56f, .25f);
                    Trace(mesh, .13f, -.30f, .19f, -.10f, .40f, -.10f, .54f, -.29f, .49f, -.50f, .29f, -.58f, .13f, -.45f, .13f, -.30f);
                    break;
                case Subject.Nature:
                    Trace(mesh, -.59f, -.32f, -.37f, .49f, .06f, .49f, .32f, -.32f);
                    Trace(mesh, -.49f, -.02f, .19f, -.02f);
                    Trace(mesh, .39f, .08f, .62f, .08f);
                    Trace(mesh, .39f, -.16f, .62f, -.16f);
                    break;
                case Subject.Languages:
                    Trace(mesh, -.56f, -.49f, .55f, -.49f);
                    Trace(mesh, -.44f, -.48f, -.44f, -.14f);
                    Trace(mesh, -.15f, -.48f, -.15f, .42f);
                    Trace(mesh, .15f, -.48f, .15f, .02f);
                    Trace(mesh, .45f, -.48f, .45f, .55f);
                    break;
                case Subject.Technology:
                    Trace(mesh, -.60f, .44f, .60f, .44f, .60f, -.44f, -.60f, -.44f, -.60f, .44f);
                    Trace(mesh, -.35f, .44f, -.35f, .21f);
                    Trace(mesh, -.05f, .44f, -.05f, .12f);
                    Trace(mesh, .25f, .44f, .25f, .21f);
                    break;
                default:
                    Trace(mesh, -.46f, -.52f, -.46f, .48f, .56f, -.52f, -.46f, -.52f);
                    Trace(mesh, -.46f, -.26f, -.20f, -.26f, -.20f, -.52f);
                    break;
            }
        }

        private void Trace(VertexHelper mesh, params float[] points)
        {
            Rect rect = rectTransform.rect;
            float size = Mathf.Min(rect.width, rect.height) * .5f;
            if (size <= 0) return;
            for (int i = 0; i + 3 < points.Length; i += 2)
            {
                Vector2 from = rect.center + new Vector2(points[i], points[i + 1]) * size;
                Vector2 to = rect.center + new Vector2(points[i + 2], points[i + 3]) * size;
                Vector2 direction = to - from;
                Vector2 edge = new Vector2(-direction.y, direction.x).normalized * Mathf.Max(.8f, size * .054f);
                int first = mesh.currentVertCount;
                mesh.AddVert(from - edge, color, Vector2.zero);
                mesh.AddVert(from + edge, color, Vector2.zero);
                mesh.AddVert(to + edge, color, Vector2.zero);
                mesh.AddVert(to - edge, color, Vector2.zero);
                mesh.AddTriangle(first, first + 1, first + 2);
                mesh.AddTriangle(first, first + 2, first + 3);
            }
        }
    }
}
