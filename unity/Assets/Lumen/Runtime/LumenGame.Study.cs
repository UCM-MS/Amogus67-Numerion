using System;
using System.Collections.Generic;
using Lumen.Content;
using Lumen.Core;

namespace Lumen.Runtime
{
    public sealed partial class LumenGame
    {
        public IReadOnlyList<Section> SchoolSections => UnityCurriculum.School.Catalog.Sections;
        public ContentCatalog StudyCatalogFor(Subject topic) => CurriculumLabels.IsSchoolTopic(topic)
            ? UnityCurriculum.School.Catalog : Catalog;
        public StudyTestService StudyTestsFor(Subject topic) => UnityCurriculum.ForTopic(topic).StudyTests;
        public StudyTestService StudyTests => StudyTestsFor(Save?.ActiveStudyTest?.Subject ?? Subject.Mathematics);
        public StudyAnswerResult LastStudyAnswer { get; private set; }
        public string StudyRewardMessage { get; private set; } = "";

        internal LessonBookPage[] LessonPages(Lesson lesson)
        {
            var chapters = LessonsFor(lesson.Grade, lesson.Subject);
            var questions = StudyCatalogFor(lesson.Subject).Questions;
            for (int i = 0; i < chapters.Count; i++)
                if (chapters[i].Id == lesson.Id) return LessonBook.Create(lesson, questions, i);
            return LessonBook.Create(lesson, questions);
        }

        public void SetStudyGrade(int grade)
        {
            if (!ChangeStudyGrade(grade)) return;
            ProfileStore.Save(Save);
            Notify(CurriculumLabels.Grade(Profile.Grade));
        }

        private bool ChangeStudyGrade(int grade)
        {
            grade = CurriculumLabels.NormalizeGrade(grade);
            if (Profile.Grade == grade) return false;
            Profile.Grade = grade;
            Profile.Progress.ActiveQuestionId = "";
            Profile.Progress.ActiveQuestionIsPractice = false;
            CurrentQuestion = null;
            OnlineQuestion = false;
            onlineQuestionDeadline = 0;
            return true;
        }

        public void BeginStudyTest(Subject topic, bool replaceCurrent = false)
        {
            if (!replaceCurrent && Save.ActiveStudyTest != null && !Save.ActiveStudyTest.Completed)
            {
                Hud.ShowStudyReplacePrompt(topic); return;
            }
            int seed = unchecked((int)DateTime.UtcNow.Ticks);
            Save.ActiveStudyTest = StudyTestsFor(topic).CreateTest(Profile, topic, seed, UnityCurriculum.StudyTestQuestionCount);
            Audio?.OpenTest();
            LastStudyAnswer = null; StudyRewardMessage = "";
            ProfileStore.Save(Save); Hud.ShowStudyTest();
        }

        public void SubmitStudyAnswer(int option)
        {
            var test = Save.ActiveStudyTest;
            if (test == null) { Hud.ShowStudy(); return; }
            if (test.Grade != Profile.Grade)
            { Notify("Tento test patrí do " + test.Grade + ". ročníka. Najprv sa vráť na jeho ročník."); Hud.ShowStudyTest(); return; }
            var question = StudyTests.CurrentQuestion(test);
            if (question == null) { Hud.ShowStudyResults(); return; }
            LastStudyAnswer = StudyTests.Submit(test, question.Id, option);
            if (LastStudyAnswer.Accepted) Audio?.TestAnswer(LastStudyAnswer.Correct, test.Completed);
            if (LastStudyAnswer.Accepted && LastStudyAnswer.Correct && CurriculumLabels.IsMathTopic(question.Subject))
                GrantArtifact("question:" + question.Id, question.Subject);
            if (test.Completed) RecordStudyCompletion();
            ProfileStore.Save(Save); Hud.ShowStudyFeedback(question, LastStudyAnswer);
        }

        public void RecordStudyCompletion()
        {
            var test = Save.ActiveStudyTest;
            if (test == null || !test.Completed) return;
            // The core service commits the durable first-pass claim, while the shared runtime
            // applies all balances AND the equipped companion's progression through one receipt.
            var reward = StudyTests.ClaimReward(Profile, test, false);
            if (reward.Claimed)
            {
                ApplyProgressReward("study:" + test.Id, reward.XP, reward.Coins, reward.PetXP);
                StudyRewardMessage = "+" + reward.XP + " XP · +" + reward.Coins + " mincí · +" + reward.PetXP + " XP spoločníka";
                Notify("Tematický test zvládnutý! " + StudyRewardMessage);
            }
            else if (test.RewardClaimed)
                StudyRewardMessage = "Odmena za prvé zvládnutie tejto témy je uložená v tvojom profile.";
            else StudyRewardMessage = reward.Error;
            ProfileStore.Save(Save);
        }
    }
}
