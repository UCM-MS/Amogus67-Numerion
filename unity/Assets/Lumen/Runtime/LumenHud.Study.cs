using System;
using System.Collections.Generic;
using System.Linq;
using Lumen.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        private string expandedStudyReviewId;

        public void ShowStudy()
        {
            Open("Učivo", ""); FeaturePanel = "study";
            int grade = game.Profile.Grade;
            SetModalScrollContext("grade/" + grade);
            SetStudyBack(ShowSchoolStudy);
            var active = game.Save.ActiveStudyTest;
            if (active != null && !active.Completed)
                CompactButton(body, "Pokračovať v teste · " + active.Grade + ". r. · " + active.NextIndex + "/" + active.QuestionIds.Length,
                    () => { game.SetStudyGrade(active.Grade); ShowStudyTest(); }, Lime);

            CompactLabel(body, "Matematika · " + CurriculumLabels.Grade(grade), 16, Ink).name = "Selected study grade";
            AddStudyGradePicker(grade, ShowStudy);
            var sections = game.Catalog.Sections;
            var bookmarked = MostRecentBook(grade);
            if (bookmarked != null && CurriculumLabels.MathTopics.Contains(bookmarked.Subject))
            {
                var resume = CompactButton(body, "Čítať ďalej · " + bookmarked.Title, () => ShowLesson(bookmarked),
                    active != null && !active.Completed ? Selected : Lime, 17);
                resume.name = "Resume reading";
            }
            RectTransform topicRow = null;
            for (int i = 0; i < sections.Count; i++)
            {
                if (i % 2 == 0) topicRow = CSSRow(body);
                var section = sections[i];
                StudyAtlasEntry(topicRow, section.Subject, section.Name, null, () => ShowStudyTopic(section.Subject));
            }
            if (active != null && active.Completed)
                CompactButton(body, "Posledný výsledok · " + active.Grade + ". ročník",
                    () => { game.SetStudyGrade(active.Grade); ShowStudyResults(); }, Cream);
            ApplyViewportLayout(true);
        }

        internal void ShowStudyTopic(Subject topic)
        {
            var section = game.StudyCatalogFor(topic).Sections.FirstOrDefault(s => s.Subject == topic);
            if (section == null) { StudyLibraryFor(topic)(); return; }
            int grade = game.Profile.Grade;
            var lessons = game.LessonsFor(grade, topic);
            bool passed = game.Profile.Progress.ClaimedQuestIds.Contains("study.pass.g" + grade + ".s" + (int)topic);
            Open(section.Name, ""); FeaturePanel = "study-topic";
            SetModalScrollContext("topic/" + (int)topic + "/grade/" + grade);
            SetStudyBack(StudyLibraryFor(topic));
            Color accent = StudySubjectAccent(topic);
            var chapterIntro = CompactCard(body, StudyPaper);
            var row = CSSRow(chapterIntro, MinimumTargetSize, true);
            SetWidth(AddStudySeal(row, topic, accent), 46);
            CompactLabel(row, CurriculumLabels.Grade(grade) + (passed ? " · Test zvládnutý" : " · Test od 70 %"), 16, StudyInk);
            AddStudyRule(chapterIntro, accent);
            for (int i = 0; i < lessons.Count; i++)
            {
                var chapter = lessons[i];
                AddStudyChapter(chapter, i + 1, accent, grade);
            }
            var practice = CSSRow(body, MinimumTargetSize);
            practice.GetComponent<LumenAdaptiveRow>().MinimumHorizontalWidth = 260;
            CompactButton(practice, "Test", () =>
            { game.SetStudyGrade(grade); game.BeginStudyTest(topic); }, Lime, 18);
            if (CurriculumLabels.MathTopics.Contains(topic))
                CompactButton(practice, "Precvičovať", () =>
                { game.SetStudyGrade(grade); game.BeginQuiz(topic); }, Lavender, 18);
            AddSchoolStationRoute(topic);
            ApplyViewportLayout(true);
        }

        private void AddStudyChapter(Lesson chapter, int number, Color accent, int grade)
        {
            var button = CompactButton(body, chapter.Title, () =>
            {
                game.SetStudyGrade(grade);
                ShowLesson(chapter);
            }, Color.Lerp(StudyPaper, accent, number == 1 ? .16f : .07f), 18);
            button.GetComponent<LayoutElement>().preferredHeight = Mathf.Max(MinimumTargetSize, 52);
            ButtonText(button).rectTransform.offsetMin = new Vector2(59, 5);
            var numberPlate = ImageNode("Chapter number", button.transform, Color.Lerp(StudyPaper, accent, .26f));
            numberPlate.raycastTarget = false;
            Anchor(numberPlate.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f),
                new Vector2(6, 0), new Vector2(42, 36));
            var index = Label(numberPlate.transform, number.ToString("00"), 22, StudyInk);
            index.alignment = TextAnchor.MiddleCenter;
            Stretch(index.rectTransform, Vector2.zero, Vector2.one);
            index.raycastTarget = false;
        }

        private void AddStudyRule(Transform parent, Color accent)
        {
            var line = ImageNode("Subject ribbon", parent, Color.Lerp(accent, StudyInk, .16f));
            line.raycastTarget = false;
            SetHeight(line.rectTransform, 2);
        }

        public void ShowLesson(Lesson lesson)
            => ShowLessonWithReturn(lesson, null);

        private void ShowLessonWithReturn(Lesson lesson, Action back, bool firstJourney = false)
        {
            if (lesson == null) { ShowStudy(); return; }
            game.RecordExpeditionTextbook(lesson);
            Open("Učebnica", ""); FeaturePanel = "lesson";
            SetModalScrollContext(null);
            SetStudyBack(back ?? (() =>
            {
                game.SetStudyGrade(lesson.Grade);
                ShowStudyTopic(lesson.Subject);
            }));
            BuildTextbook(lesson, firstJourney);
            ApplyViewportLayout(true);
        }

        private void SetStudyBack(Action back)
        {
            modalClose.onClick.RemoveAllListeners();
            modalClose.onClick.AddListener(() =>
            {
                game.Audio?.Click();
                back();
            });
        }

        private RectTransform BuildBookStudyActions(BookView view, Transform parent)
        {
            var lesson = view.Lesson;
            var actions = CSSRow(parent, MinimumTargetSize);
            actions.name = "Chapter study actions";
            if (view.ClassroomKey != null)
            {
                CompactButton(actions, "Test od učiteľa", ShowClassroomTest, Lime, 17);
                return actions;
            }
            if (CurriculumLabels.MathTopics.Contains(lesson.Subject))
            {
                CompactButton(actions, "Precvičiť tému", () =>
                {
                    game.SetStudyGrade(lesson.Grade);
                    game.BeginQuiz(lesson.Subject);
                }, Lime, 17);
            }
            else
            {
                int exercise = Array.FindIndex(view.Pages, page => page.Options.Length > 0);
                if (exercise >= 0)
                    CompactButton(actions, "Prejsť na cvičenia", () => GoToBookPage(view, exercise), Lime, 17);
            }
            var current = game.Save.ActiveStudyTest;
            bool canResume = current != null && !current.Completed && current.Grade == lesson.Grade && current.Subject == lesson.Subject;
            CompactButton(actions, canResume ? "Pokračovať v teste" : "Tematický test", () =>
            {
                game.SetStudyGrade(lesson.Grade);
                if (canResume) ShowStudyTest();
                else game.BeginStudyTest(lesson.Subject);
            }, Lavender, 17);
            return actions;
        }

        public void ShowStudyReplacePrompt(Subject requested)
        {
            var existing = game.Save.ActiveStudyTest;
            if (existing == null || existing.Completed) { game.BeginStudyTest(requested, true); return; }
            Open("Pokračovať alebo začať nový test?", "UČENIE / ROZPRACOVANÝ TEST"); FeaturePanel = "study";
            Label(body, "Máš rozpracovaný test: " + game.TopicName(existing.Subject) + " · " + CurriculumLabels.Grade(existing.Grade)
                + " · " + existing.NextIndex + "/" + existing.QuestionIds.Length + " odpovedí.", 28, Ink);
            Label(body, "Pri novom teste sa rozpracované odpovede nahradia. Tvoj získaný postup, peti a odmeny zostanú uložené.", 25, Muted);
            ButtonNode(body, "Pokračovať v rozpracovanom teste", () => { game.SetStudyGrade(existing.Grade); ShowStudyTest(); }, Lime);
            ButtonNode(body, "Začať nový · " + game.TopicName(requested), () => game.BeginStudyTest(requested, true), Lavender);
            ButtonNode(body, "Späť do knižnice", StudyLibraryFor(requested), Cream);
        }

        public void ShowStudyTest()
        {
            var test = game.Save.ActiveStudyTest;
            if (test == null) { ShowStudy(); return; }
            if (test.Completed) { ShowStudyResults(); return; }
            Open("Tematický test", game.TopicName(test.Subject)); FeaturePanel = "study-test";
            SetModalScrollContext("attempt/" + test.Id + "/question/" + test.NextIndex);
            var library = StudyLibraryFor(test.Subject);
            if (game.Profile.Grade != test.Grade)
            {
                Label(body, "Rozpracovaný test patrí do " + CurriculumLabels.Grade(test.Grade) + ". Pokračovať môžeš po návrate na tento ročník.", 28, Ink);
                ButtonNode(body, "Pokračovať · " + CurriculumLabels.Grade(test.Grade), () => { game.SetStudyGrade(test.Grade); ShowStudyTest(); }, Lime);
                ButtonNode(body, "Späť do knižnice", library, Lavender); return;
            }
            var question = game.StudyTests.CurrentQuestion(test);
            if (question == null)
            {
                Label(body, "Rozpracovaný test sa nedá načítať. V knižnici môžeš začať nový; tvoj doterajší postup zostáva uložený.", 27, Ink);
                ButtonNode(body, "Nový test tejto témy", () => game.BeginStudyTest(test.Subject, true), Lime);
                ButtonNode(body, "Späť do knižnice", library, Lavender); return;
            }
            BuildStudyQuestionContent(body, question, test, game.SubmitStudyAnswer,
                game.Save.Options.PetHelp && CurriculumLabels.MathTopics.Contains(test.Subject) ? (Action)ShowPetHelper : null, library);
            ApplyViewportLayout(true);
        }

        private void BuildStudyQuestionContent(Transform parent, Question question, StudyTest test, Action<int> answer, Action help, Action pause)
        {
            Color accent = StudySubjectAccent(test.Subject);
            var testHeading = CompactCard(parent, StudyPaper);
            var testInfo = CSSRow(testHeading, MinimumTargetSize, true);
            SetWidth(AddStudySeal(testInfo, test.Subject, accent), 46);
            var title = TextColumn(testInfo);
            CompactLabel(title, game.TopicName(test.Subject), 20, StudyInk);
            CompactLabel(title, CurriculumLabels.Grade(test.Grade) + " · otázka " + (test.NextIndex + 1) + "/" + test.QuestionIds.Length, 14, StudyMuted);
            AddStudyProgress(testHeading, test.NextIndex, test.QuestionIds.Length, accent, true);

            var questionPanel = BuildQuestionBlock(parent, question, answer);
            questionPanel.GetComponent<Image>().color = StudyPaper;
            var prompt = questionPanel.Find("Question prompt");
            if (prompt && prompt.TryGetComponent(out Text promptText))
            {
                promptText.font = ChooseFont(promptText.text, strongFont);
                promptText.fontSize = 23;
                promptText.color = StudyInk;
                promptText.GetComponent<LayoutElement>().minHeight = 38;
            }
            var footer = CSSRow(parent, MinimumTargetSize);
            if (help != null) CompactButton(footer, "Pomoc", help, Mint);
            CompactButton(footer, "Odložiť test", pause, Cream);
        }

        private void AddStudyProgress(Transform parent, int completed, int total, Color accent, bool markCurrent = false)
        {
            if (total <= 0) return;
            var segments = CSSRow(parent, 5, true);
            segments.name = "Assessment progress";
            segments.GetComponent<LumenAdaptiveRow>().spacing = 4;
            Color filled = Color.Lerp(accent, StudyInk, .19f);
            for (int i = 0; i < total; i++)
            {
                Color color = i < completed ? filled
                    : markCurrent && i == completed ? Color.Lerp(filled, StudyPaper, .40f) : Color.Lerp(StudyPaper, StudyInk, .14f);
                var segment = ImageNode("Assessment item " + (i + 1), segments, color);
                segment.raycastTarget = false;
                var layout = segment.gameObject.AddComponent<LayoutElement>();
                layout.minHeight = 5;
                layout.flexibleWidth = 1;
            }
        }

        public void ShowStudyFeedback(Question question, StudyAnswerResult answer)
        {
            Open(answer.Accepted ? answer.Correct ? "Správna odpoveď" : "Vysvetlenie riešenia" : "Odpoveď sa neuložila", game.TopicName(question.Subject));
            FeaturePanel = "study-feedback";
            SetModalScrollContext("answer/" + game.Save.ActiveStudyTest?.Id + "/" + question.Id);
            if (!answer.Accepted)
            {
                CompactLabel(body, answer.Error, 21, Ink);
                CompactButton(body, "Vrátiť sa k otázke", ShowStudyTest, Lime, 19);
                ApplyViewportLayout(true);
                return;
            }
            Color responseTint = answer.Correct ? StudyTeal : StudyAmber;
            CompactLabel(body, StudyNotation(question.Prompt), 19, Muted);
            var solved = CompactCard(body, StudyPaper);
            AddStudyRule(solved, responseTint);
            CompactLabel(solved, "Správna odpoveď", 15, responseTint);
            CompactLabel(solved, StudyNotation(question.Options[answer.CorrectOption]), 24, StudyInk);
            Rule(solved, Color.Lerp(StudyPaper, StudyInk, .15f));
            CompactLabel(solved, StudyNotation(answer.Explanation), 20, StudyInk);

            var actions = CSSRow(body, MinimumTargetSize);
            CompactButton(actions, answer.Completed ? "Zobraziť výsledok" : "Ďalšia otázka",
                answer.Completed ? (Action)ShowStudyResults : ShowStudyTest, Lime, 18);
            var lesson = FindBookForReview(question.Grade, question.Subject, question.Prompt);
            if (lesson != null) CompactButton(actions, "Postup v učebnici", () =>
                ShowLessonWithReturn(lesson, () => ShowStudyFeedback(question, answer)), Lavender, 17);
            ApplyViewportLayout(true);
        }

        public void ShowStudyResults()
        {
            var test = game.Save.ActiveStudyTest;
            if (test == null) { ShowStudy(); return; }
            var results = game.StudyTests.Results(test);
            if (!results.Completed)
            {
                if (!test.Completed) { ShowStudyTest(); return; }
                Open("Test sa nedá vyhodnotiť", game.TopicName(test.Subject)); FeaturePanel = "study";
                Label(body, "Uložený test neobsahuje platnú postupnosť odpovedí. Tvoj ostatný postup zostáva uložený; môžeš začať nový test.", 27, Ink);
                ButtonNode(body, "Nový test tejto témy", () => game.BeginStudyTest(test.Subject, true), Lime);
                ButtonNode(body, "Späť do knižnice", StudyLibraryFor(test.Subject), Lavender); return;
            }
            game.RecordStudyCompletion();
            Open(results.Passed ? "Test zvládnutý" : "Výsledok testu", game.TopicName(test.Subject)); FeaturePanel = "study-results";
            SetModalScrollContext("result/" + test.Id);
            Color resultTint = results.Passed ? StudyTeal : StudyAmber;
            var score = CompactCard(body, StudyPaper);
            AddStudyRule(score, resultTint);
            var scoreRow = CSSRow(score, 62, true);
            var percentage = CompactLabel(scoreRow, results.Percent + " %", 38, resultTint);
            SetWidth(percentage.rectTransform, 96);
            var summary = TextColumn(scoreRow);
            CompactLabel(summary, results.CorrectCount + " z " + results.TotalCount + " správne · " + CurriculumLabels.Grade(test.Grade), 18, StudyInk);
            CompactLabel(summary, "Hranica zvládnutia je 70 %.", 15, StudyMuted);
            AddStudyProgress(score, results.CorrectCount, results.TotalCount, resultTint);
            if (!string.IsNullOrWhiteSpace(game.StudyRewardMessage)) CompactLabel(score, game.StudyRewardMessage, 17, StudyTeal);

            var actions = CSSRow(body, MinimumTargetSize);
            CompactButton(actions, "Výsledok pre učiteľa", () => ExportStudyResult(test), Lime, 17);
            CompactButton(actions, "Zopakovať test", () => { game.SetStudyGrade(test.Grade); game.BeginStudyTest(test.Subject, true); }, Lavender, 17);
            if (results.WrongAnswers.Length > 0)
            {
                var breakdown = new GameObject("Answer review", typeof(RectTransform)).GetComponent<RectTransform>();
                breakdown.SetParent(body, false);
                Stack(breakdown, 0, 6);
                breakdown.gameObject.SetActive(expandedStudyReviewId == test.Id);
                string openReview = "Pozrieť vysvetlenia · " + results.WrongAnswers.Length;
                Button toggle = null;
                toggle = CompactButton(body, breakdown.gameObject.activeSelf ? "Skryť vysvetlenia" : openReview, () =>
                {
                    bool expanded = !breakdown.gameObject.activeSelf;
                    expandedStudyReviewId = expanded ? test.Id : null;
                    breakdown.gameObject.SetActive(expanded);
                    Put(ButtonText(toggle), expanded ? "Skryť vysvetlenia" : openReview);
                    LayoutRebuilder.MarkLayoutForRebuild(body);
                }, Lavender, 18);
                toggle.transform.SetSiblingIndex(breakdown.GetSiblingIndex());
                foreach (var review in results.WrongAnswers)
                {
                    var card = CompactCard(breakdown, StudyPaper);
                    CompactLabel(card, StudyNotation(review.Prompt), 20, StudyInk);
                    CompactLabel(card, "Tvoja voľba · " + StudyNotation(review.SelectedAnswer), 16, StudyMuted);
                    CompactLabel(card, "Správna odpoveď · " + StudyNotation(review.CorrectAnswer), 18, StudyTeal);
                    CompactLabel(card, StudyNotation(review.Explanation), 18, StudyInk);
                    var missed = game.StudyCatalogFor(test.Subject).Find(review.QuestionId);
                    if (missed != null)
                        CompactButton(card, "Precvičiť túto chybu", () =>
                            ShowStudyCorrection(missed, test.QuestionIds, ShowStudyResults), Mint, 17);
                }
            }
            var lesson = FindBookForReview(test.Grade, test.Subject, results.WrongAnswers.FirstOrDefault()?.Prompt);
            if (lesson != null) CompactButton(body, "Otvoriť učebnicu", () => ShowLessonWithReturn(lesson, ShowStudyResults), Lavender, 17);
            CompactButton(body, "Vybrať ďalšiu tému", StudyLibraryFor(test.Subject), Cream, 17);
            CompactButton(body, "Späť do sveta", CloseModal, Cream, 17);
            ApplyViewportLayout(true);
        }

        private void ShowStudyCorrection(Question missed, IEnumerable<string> answeredIds, Action back)
        {
            var book = FindBookForReview(missed.Grade, missed.Subject, missed.Prompt);
            var chapterExercises = book == null ? Array.Empty<LessonBookPage>() : game.LessonPages(book);
            var excluded = new HashSet<string>(answeredIds, StringComparer.Ordinal) { missed.Id };
            var catalog = game.StudyCatalogFor(missed.Subject);
            var pairedPrompts = chapterExercises.Any(page => page.Options.Length > 0 && page.Text == missed.Prompt)
                ? new HashSet<string>(chapterExercises.Where(page => page.Options.Length > 0).Select(page => page.Text), StringComparer.Ordinal)
                : new HashSet<string>(StringComparer.Ordinal);
            var followUp = catalog.Questions
                .Where(q => q.Grade == missed.Grade && q.Subject == missed.Subject && q.Prompt != missed.Prompt && !excluded.Contains(q.Id))
                .OrderByDescending(q => pairedPrompts.Contains(q.Prompt))
                .ThenBy(q => Math.Abs(q.Difficulty - missed.Difficulty))
                .ThenBy(q => q.Id, StringComparer.Ordinal).FirstOrDefault();
            ShowStep(missed, -1);

            void ShowStep(Question question, int chosen)
            {
                bool transfer = question != missed;
                Open("Precvičenie chyby", "");
                FeaturePanel = "study-correction";
                SetModalScrollContext("correction/" + missed.Id + "/" + question.Id);
                SetStudyBack(back);
                CompactLabel(body, game.TopicName(missed.Subject) + " · " + CurriculumLabels.Grade(missed.Grade), 16, Muted);
                CompactLabel(body, transfer ? "Nová úloha z rovnakej témy" : "Vyrieš pôvodnú úlohu ešte raz", 21, Ink);
                if (chosen < 0)
                {
                    BuildQuestionBlock(body, question, i => ShowStep(question, i));
                }
                else
                {
                    bool correct = chosen == question.CorrectOption;
                    var explanation = CompactCard(body, StudyPaper);
                    AddStudyRule(explanation, correct ? StudyTeal : StudyAmber);
                    CompactLabel(explanation, StudyNotation(question.Prompt), 18, StudyInk);
                    CompactLabel(explanation, (correct ? "Správne · " : "Tvoja odpoveď · ") + StudyNotation(question.Options[chosen]), 17, StudyInk);
                    if (!correct)
                        CompactLabel(explanation, "Správna odpoveď · " + StudyNotation(question.Options[question.CorrectOption]), 17, StudyTeal);
                    CompactLabel(explanation, StudyNotation(question.Explanation), 17, StudyMuted);
                    if (!correct)
                    {
                        CompactButton(body, "Skúsiť úlohu znova", () => ShowStep(question, -1), Lime, 17);
                        if (book != null)
                            CompactButton(body, "Pozrieť postup v učebnici", () =>
                                ShowLessonWithReturn(book, () => ShowStep(question, -1)), Lavender, 17);
                    }
                    else if (!transfer && followUp != null)
                        CompactButton(body, "Skúsiť novú úlohu", () => ShowStep(followUp, -1), Lime, 17);
                    else
                        CompactButton(body, "Späť na rozbor", back, Lime, 17);
                }
                ApplyViewportLayout(true);
            }
        }

        private Lesson FindBookForReview(int grade, Subject topic, string prompt)
        {
            var chapters = game.LessonsFor(grade, topic);
            if (!string.IsNullOrEmpty(prompt))
                foreach (var chapter in chapters)
                    if (game.LessonPages(chapter).Any(page => page.Options.Length > 0 && page.Text == prompt))
                        return chapter;

            var recent = MostRecentBook(grade);
            return recent != null && recent.Subject == topic ? recent : chapters.FirstOrDefault();
        }
    }
}
