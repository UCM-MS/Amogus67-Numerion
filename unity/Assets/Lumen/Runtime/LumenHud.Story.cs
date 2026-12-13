using System;
using System.Linq;
using Lumen.Core;
using UnityEngine;
using UnityEngine.UI;
using Lumen.World;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        private bool hasAcademyStoryRoute;
        private bool storyFromFirstJourney;

        internal void ShowAcademyStory() => ShowAcademyStoryJournal(null);

        internal void ShowGuidedAcademyChronicle()
        {
            var receipts = game.Save.Purchases;
            var next = AcademyStoryRules.NextChapter(receipts);
            if (next == null || AcademyStoryRules.IsComplete(AcademyStoryRules.FirstGuardian, receipts))
            {
                ShowAcademyStory();
                return;
            }

            storyFromFirstJourney = true;
            ShowAcademyStoryChapter(next);
        }

        private void ShowAcademyStoryJournal(bool? secondAct)
        {
            storyFromFirstJourney = false;
            game.EndAcademyStoryBattle();
            Open("Príbeh Akadémie", "");
            FeaturePanel = "STORY";

            var receipts = game.Save.Purchases;
            var next = AcademyStoryRules.NextChapter(receipts);
            bool showingSecondAct = secondAct ?? (next == null || InSecondStoryAct(next));
            SetModalScrollContext(showingSecondAct ? "academy-story/echoes" : "academy-story/threshold");
            int completed = AcademyStoryRules.Chapters.Count(chapter => AcademyStoryRules.IsComplete(chapter, receipts));
            var summary = CompactCard(body, Cream);
            CompactLabel(summary, "Kronika Prasknutej brány", 23, Ink);
            CompactLabel(summary, completed + "/" + AcademyStoryRules.Chapters.Count + " kapitol", 16, Muted);
            if (next != null)
            {
                if (completed > 0) CompactLabel(summary, next.Title, 18, Ink);
                CompactButton(summary, completed == 0 ? "Začať príbeh" : "Pokračovať v príbehu",
                    () => ShowAcademyStoryChapter(next), Lime, 18);
                CompactButton(summary, game.StoryTracked ? "Prestať sledovať" : "Sledovať príbeh",
                    () => ToggleAcademyStoryRoute(showingSecondAct), Lavender, 16);
            }
            else
            {
                CompactLabel(summary, "Brána je v bezpečí a posledná ozvena utíchla.", 17, Ink);
                CompactButton(summary, "Pozrieť záver", OpenAcademyStoryEpilogue, Lime, 17);
            }

            var acts = CSSRow(body, MinimumTargetSize, true);
            StoryActTab(acts, "I · Prasknutá brána", false, showingSecondAct);
            StoryActTab(acts, "II · Ozveny za bránou", true, showingSecondAct);
            for (int i = 0; i < AcademyStoryRules.Chapters.Count; i++)
            {
                var chapter = AcademyStoryRules.Chapters[i];
                if (InSecondStoryAct(chapter) != showingSecondAct) continue;
                bool done = AcademyStoryRules.IsComplete(chapter, receipts);
                bool unlocked = AcademyStoryRules.IsUnlocked(chapter, receipts);
                string title = (i + 1) + ". " + chapter.Title;
                if (unlocked)
                    CompactButton(body, title + (done ? " · Zopakovať" : ""), () => ShowAcademyStoryChapter(chapter),
                        chapter == next ? Mint : Lavender, 17);
                else
                    CompactLabel(body, title + " · Odomkne sa po predchádzajúcej kapitole", 16, Muted);
            }
            ApplyViewportLayout(true);
        }

        private static bool InSecondStoryAct(AcademyStoryChapter chapter) => chapter.Mechanic != AcademyStoryMechanic.None;

        private void StoryActTab(Transform parent, string caption, bool secondAct, bool showingSecondAct)
        {
            bool active = secondAct == showingSecondAct;
            var tab = CompactButton(parent, caption, () => ShowAcademyStoryJournal(secondAct), active ? Selected : Lavender, 16);
            tab.GetComponent<LumenButtonFocus>()?.MarkActive(active);
        }

        private void ToggleAcademyStoryRoute(bool showingSecondAct)
        {
            bool tracking = !game.StoryTracked;
            game.TrackAcademyStory(tracking);
            if (game.StoryTracked)
            {
                SelectMapDestination(AcademyWorld.ChroniclePosition);
                hasAcademyStoryRoute = true;
                CloseModal();
            }
            else
            {
                RemoveAcademyStoryRoute();
                ShowAcademyStoryJournal(showingSecondAct);
            }
        }

        internal void RemoveAcademyStoryRoute()
        {
            if (hasAcademyStoryRoute && mapDestinationName == AcademyWorld.ChronicleStationName)
                ClearMapDestination();
            hasAcademyStoryRoute = false;
        }

        private void ShowAcademyStoryChapter(AcademyStoryChapter chapter)
        {
            if (!AcademyStoryRules.IsUnlocked(chapter, game.Save.Purchases)) { ShowAcademyStory(); return; }
            game.EndAcademyStoryBattle();
            Open(chapter.Title, "");
            FeaturePanel = "STORY-CHAPTER";
            SetModalScrollContext(chapter.Id);
            SetStudyBack(() => ShowAcademyStoryJournal(InSecondStoryAct(chapter)));

            var dialogue = CompactCard(body, Cream);
            CompactLabel(dialogue, chapter.Speaker, 20, Brass);
            CompactLabel(dialogue, chapter.Intro, 19, Ink);

            if (storyFromFirstJourney)
            {
                string goal = chapter == AcademyStoryRules.FirstGuardian
                    ? "Prvý boss · Poraz Strážcu aj Astru."
                    : "Príprava na Strážcu · Vyskúšaj si matematické ťahy v súboji.";
                CompactLabel(body, goal, 18, Ink);
                CompactLabel(body, "Vyhraj duel a správne vyrieš aspoň " + chapter.MinimumCorrect + " úlohy.", 16, Muted);
            }

            var topic = AcademyStoryRules.ChooseTopic(chapter, game.Profile, game.Catalog);
            if (topic != null)
            {
                CompactLabel(body, chapter.Opponent + " · " + game.TopicName(topic.Value)
                    + " · " + CurriculumLabels.Grade(game.Profile.Grade), 16, Muted);
                if (InSecondStoryAct(chapter))
                {
                    CompactLabel(body, chapter.MechanicTitle, 18, Ink);
                    CompactLabel(body, chapter.MechanicHint, 16, Muted);
                }
                else if (!chapter.Boss)
                    CompactLabel(body, "Správna odpoveď aktivuje zvolený ťah.", 17, Ink);
                CompactButton(body, "Začať súboj", () => StartAcademyStoryEncounter(chapter), Lime, 18);
                if (chapter == AcademyStoryRules.FirstGuardian) AddGuardianFieldTrial(chapter);

                var party = game.BattleParty();
                string lead = party.FirstOrDefault() ?? "ember";
                var support = party.Length <= 1 ? AcademyStoryRules.LoanedSupportSpecies(chapter, lead) : null;
                if (party.Length == 0 || support != null)
                {
                    var loan = party.Length == 0 ? CompanionRules.Find(lead)?.Name : "";
                    var helper = CompanionRules.Find(support)?.Name;
                    if (!string.IsNullOrEmpty(helper)) loan = string.IsNullOrEmpty(loan) ? helper : loan + " a " + helper;
                    CompactLabel(body, storyFromFirstJourney
                        ? "Pomoc na tento súboj · " + loan
                        : "Pomoc Akadémie - " + loan, 16, Muted);
                }
                CompactButton(body, "Otvoriť učivo", () => ShowAcademyStoryStudy(chapter, topic.Value), Lavender, 16);
            }
            else
                CompactLabel(body, "Pre zvolený ročník nie sú dostupné matematické úlohy.", 17, Ink);

            ApplyViewportLayout(true);
        }

        private void AddGuardianFieldTrial(AcademyStoryChapter chapter)
        {
            var (key, topic, action, scene, response) = game.Profile.Grade switch
            {
                7 => ("g7-s0-strazcova-nadrz", Subject.Mathematics, "Preskúmať vodnú komoru",
                    "Mira podrží ventil. Na stupnici musíš označiť, kam po vypustení klesne voda.",
                    "Iskra preskočí na suchý schod. Voda zastala presne pri tvojej značke."),
                8 => ("g8-s2-vahy-v-brane", Subject.Nature, "Vyvážiť zámok brány",
                    "Dve misky držia zámok v rovnováhe. Zisti hmotnosť schránky, kým Mira pridrží západku.",
                    "Protizávažie zapadlo. Mira pustí západku a obe misky zostanú v rovnakej výške."),
                _ => ("g9-s3-lano-nad-roklinou", Subject.History, "Zamerať lanovku",
                    "Na druhej strane rokliny vidíš vstup k Strážcovi. Mira potrebuje priamu vzdialenosť medzi kotvami.",
                    "Lano dočiahlo k protiľahlej kotve. Iskra prekĺzne na druhú stranu a počká pri bráne.")
            };
            var question = game.StudyCatalogFor(topic).Find("math-" + key + "-1");
            var book = game.LessonsFor(game.Profile.Grade, topic).FirstOrDefault(item => item.Id == "lesson-" + key);
            if (question == null || book == null || question.Grade != game.Profile.Grade || question.Subject != topic) return;
            CompactButton(body, action, () => ShowTrial(-1), Mint, 17);

            void ShowTrial(int chosen)
            {
                Open(action, "");
                FeaturePanel = "STORY-FIELD-TRIAL";
                SetModalScrollContext("story-trial/" + key);
                SetStudyBack(() => ShowAcademyStoryChapter(chapter));
                if (chosen < 0)
                {
                    CompactLabel(body, scene, 20, Ink);
                    BuildQuestionBlock(body, question, ShowTrial);
                    CompactButton(body, "Postup v učebnici", () => ShowLessonWithReturn(book, () => ShowTrial(-1)), Lavender, 17);
                }
                else
                {
                    bool correct = chosen == question.CorrectOption;
                    var result = CompactCard(body, StudyPaper);
                    AddStudyRule(result, correct ? StudyTeal : StudyAmber);
                    CompactLabel(result, correct ? response : "Mira ti ukáže, ako výsledok skontrolovať.", 20, StudyInk);
                    CompactLabel(result, StudyNotation(question.Explanation), 17, StudyMuted);
                    CompactButton(body, correct ? "Stretnúť Strážcu" : "Skúsiť znova",
                        correct ? (Action)(() => StartAcademyStoryEncounter(chapter)) : () => ShowTrial(-1), Lime, 18);
                }
                ApplyViewportLayout(true);
            }
        }

        private void StartAcademyStoryEncounter(AcademyStoryChapter chapter)
        {
            if (!game.CanBeginAcademyStoryBattle(chapter)) return;
            if (!ShowChronicleCinematic(chapter, () => game.BeginAcademyStoryBattle(chapter),
                    () => ShowAcademyStoryChapter(chapter)))
                game.BeginAcademyStoryBattle(chapter);
        }

        private void OpenAcademyStoryEpilogue()
        {
            if (!ShowChronicleEpilogue(ShowAcademyStory)) ShowAcademyStory();
        }

        private void ShowAcademyStoryStudy(AcademyStoryChapter chapter, Subject topic)
        {
            game.EndAcademyStoryBattle();
            ShowStudyTopic(topic);
            SetStudyBack(() => ShowAcademyStoryChapter(chapter));
        }

        private string announcedStoryBattle;
        private int announcedStoryRound;

        internal void ShowAcademyStoryBattle()
        {
            var state = game.StoryBattleState;
            var chapter = game.ActiveStoryChapter;
            if (!PetBattleRules.IsValidState(state) || chapter == null) { ShowAcademyStory(); return; }

            rebuildingBattleFrame = true;
            try { Open(chapter.Title + " · " + chapter.Opponent, ""); }
            finally { rebuildingBattleFrame = false; }
            FeaturePanel = LumenGame.StoryBattlePanel;
            windowKind = WindowKind.Battle;
            SetStudyBack(() => ShowAcademyStoryChapter(chapter));

            bool answering = game.StoryBattleQuestion != null;
            SetModalScrollContext(answering || state.Complete ? null : state.Id + "/actions");
            string phase = state.Complete ? "SÚBOJ UKONČENÝ" : answering ? "VYRIEŠ ÚLOHU" : "VYBER ŤAH";
            BuildBattleFrame(body, state, 0, phase);
            bool playing = IsBattlePlaybackBusy(state.Id);

            if (state.Complete && !playing)
                ShowAcademyStoryBattleOutcome(chapter, state);
            else if (answering)
            {
                var move = PetBattleRules.MoveLabel(game.StoryBattleMove, state.Teams[0].Fighter.SpeciesId);
                BuildBattleQuestionContent(body, game.StoryBattleQuestion, move, SubmitStoryAnswerFromUI);
                CompactButton(body, "Zmeniť ťah", game.CancelAcademyStoryQuestion, Lavender, 16);
            }
            else if (!state.Complete)
            {
                string objective = "Správne odpovede " + Mathf.Min(state.CorrectAnswers[0], chapter.MinimumCorrect)
                    + "/" + chapter.MinimumCorrect;
                if (state.Teams[1].Pets.Length > 1)
                    objective = "Fáza " + (state.Teams[1].Active + 1) + "/" + state.Teams[1].Pets.Length + " · " + objective;
                var cue = AcademyStoryRules.RoundCue(state);
                bool callout = !playing && cue.Steps > 0;
                if (callout && cue.Threat && (announcedStoryBattle != state.Id || announcedStoryRound != state.Round))
                {
                    // Match the first visible warning; reopening the same question must not repeat it.
                    announcedStoryBattle = state.Id;
                    announcedStoryRound = state.Round;
                    game.Audio?.PresentChronicleCue(game.ActiveStoryEncounterScore, ChronicleEncounterCue.Windup);
                }
                if (callout) objective += " · " + cue.Title;
                CompactLabel(body, objective, 16, Brass);
                if (callout) CompactLabel(body, cue.Hint, 15, cue.Threat ? Ink : Muted);
                BuildBattleActions(body, state, 0, game.ChooseAcademyStoryMove);
            }

            if (!answering && !string.IsNullOrEmpty(game.StoryBattleExplanation))
                CompactLabel(body, game.StoryBattleExplanation, 16, Muted);
            ApplyViewportLayout(true);
            RefreshBattleViewport();
        }

        private void ShowAcademyStoryBattleOutcome(AcademyStoryChapter chapter, PetBattleState state)
        {
            game.Audio?.SetChronicleScore(-1, 1f, false);
            var result = CompactCard(body, Cream);
            if (game.StoryBattleCleared)
            {
                CompactLabel(result, "Kapitola splnená", 24, Ink);
                CompactLabel(result, chapter.Victory, 18, Ink);
                if (game.StoryBattleFirstClear)
                    CompactLabel(result, "+" + chapter.XP + " XP · +" + chapter.Coins + " mincí", 16, Brass);

                AddAcademyStoryNextAction(result, chapter, game.StoryBattleFirstClear);
            }
            else
            {
                string reason = state.Winner == 0
                    ? "Vyhral si duel. Na dokončenie kapitoly potrebuješ aspoň " + chapter.MinimumCorrect + " správne odpovede v jednom súboji."
                    : "Skús iný ťah alebo si najprv precvič učivo.";
                CompactLabel(result, "Kapitola nesplnená", 24, Ink);
                CompactLabel(result, reason, 18, Ink);
                CompactLabel(result, chapter.Hint, 16, Muted);
                CompactButton(result, "Skúsiť znova", () => game.BeginAcademyStoryBattle(chapter), Lime, 18);
                CompactButton(result, "Otvoriť učivo", () => ShowAcademyStoryStudy(chapter, game.StoryBattleTopic), Lavender, 16);
            }
            if (game.StoryAnswers.Count > 0)
            {
                int correct = game.StoryAnswers.Count(answer => answer.Correct);
                CompactButton(result, $"Rozbor odpovedí · {correct}/{game.StoryAnswers.Count}",
                    () => OpenAcademyStoryReview(chapter), Lavender, 16);
            }
        }

        private void AddAcademyStoryNextAction(Transform parent, AcademyStoryChapter chapter, bool firstClear)
        {
            var next = AcademyStoryRules.NextChapter(game.Save.Purchases);
            if (storyFromFirstJourney && firstClear)
            {
                if (chapter == AcademyStoryRules.FirstGuardian)
                {
                    CompactLabel(parent, "Prvá výprava je splnená.", 18, Ink);
                    CompactButton(parent, "Späť do akadémie", CloseModal, Lime, 18);
                    return;
                }
                if (next != null)
                {
                    CompactLabel(parent, "Ďalej · " + next.Title, 18, Ink);
                    CompactButton(parent, "Pokračovať k ďalšej výzve", () => ShowAcademyStoryChapter(next), Lime, 18);
                    return;
                }
            }
            if (next != null && firstClear)
                CompactButton(parent, "Ďalšia kapitola", () => ShowAcademyStoryChapter(next), Lime, 18);
            else if (next == null && chapter == AcademyStoryRules.Chapters.Last())
                CompactButton(parent, "Pozrieť záver", OpenAcademyStoryEpilogue, Lime, 18);
            else
                CompactButton(parent, "Do kroniky", () => ShowAcademyStoryJournal(InSecondStoryAct(chapter)), Lime, 18);
        }

        private void OpenAcademyStoryReview(AcademyStoryChapter chapter)
        {
            // Opening a new panel releases the finished battle. Keep only its learning feedback for this review.
            var answers = game.StoryAnswers.ToArray();
            if (answers.Length == 0) return;
            var topic = game.StoryBattleTopic;
            int grade = game.Profile.Grade;
            bool cleared = game.StoryBattleCleared;
            bool firstClear = game.StoryBattleFirstClear;
            int correct = answers.Count(answer => answer.Correct);
            int firstMistake = Array.FindIndex(answers, answer => !answer.Correct);
            ShowPage(Mathf.Max(0, firstMistake));

            void ShowPage(int index)
            {
                var answer = answers[index];
                Open("Rozbor súboja", "");
                FeaturePanel = "STORY-REVIEW";
                SetModalScrollContext(null);
                SetStudyBack(() => ShowAcademyStoryJournal(InSecondStoryAct(chapter)));
                CompactLabel(body, chapter.Title, 20, Ink);
                CompactLabel(body, game.TopicName(topic) + " · " + CurriculumLabels.Grade(grade), 16, Muted);
                CompactLabel(body, $"{correct}/{answers.Length} správne · Odpoveď {index + 1}/{answers.Length}", 16, Brass);

                var card = CompactCard(body, StudyPaper);
                var tint = answer.Correct ? StudyTeal : StudyAmber;
                AddStudyRule(card, tint);
                CompactLabel(card, $"Kolo {answer.Round} · " + (answer.Correct ? "Správne" : "Nesprávne"), 16, tint);
                CompactLabel(card, StudyNotation(answer.Prompt), 21, StudyInk);
                if (!answer.Correct)
                    CompactLabel(card, "Tvoja odpoveď · " + StudyNotation(answer.SelectedAnswer), 16, StudyMuted);
                CompactLabel(card, "Správna odpoveď · " + StudyNotation(answer.CorrectAnswer), 18, StudyTeal);
                if (!string.IsNullOrWhiteSpace(answer.Explanation))
                    CompactLabel(card, StudyNotation(answer.Explanation), 17, StudyInk);

                if (answers.Length > 1)
                {
                    var pageControls = CSSRow(body, MinimumTargetSize);
                    CompactButton(pageControls, "Predošlá", () => ShowPage(index - 1), Lavender, 16).interactable = index > 0;
                    CompactButton(pageControls, "Nasledujúca", () => ShowPage(index + 1), Lavender, 16).interactable = index < answers.Length - 1;
                }
                var lesson = FindBookForReview(grade, topic, answer.Prompt);
                var missed = !answer.Correct ? game.StudyCatalogFor(topic).Find(answer.QuestionId) : null;
                if (missed != null)
                    CompactButton(body, "Precvičiť túto chybu", () =>
                        ShowStudyCorrection(missed, answers.Select(item => item.QuestionId), () => ShowPage(index)), Mint, 17);
                if (lesson != null)
                    CompactButton(body, "Učebnica k téme", () => ShowLessonWithReturn(lesson, () => ShowPage(index)), Lavender, 16);
                if (cleared) AddAcademyStoryNextAction(body, chapter, firstClear);
                else CompactButton(body, "Skúsiť znova", () => game.BeginAcademyStoryBattle(chapter), Lime, 18);
                ApplyViewportLayout(true);
            }
        }

        private void SubmitStoryAnswerFromUI(int option)
        {
            game.SubmitAcademyStoryAnswer(option);
            if (FeaturePanel != LumenGame.StoryBattlePanel || game.StoryBattleQuestion == null || !body) return;
            foreach (var button in body.GetComponentsInChildren<Button>())
                if (button.name.StartsWith("Answer ", StringComparison.Ordinal)) button.interactable = true;
        }
    }
}
