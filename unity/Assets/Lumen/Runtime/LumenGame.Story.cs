using System;
using System.Collections.Generic;
using System.Linq;
using Lumen.Core;

namespace Lumen.Runtime
{
    internal readonly struct StoryAnswerReview
    {
        internal readonly int Round;
        internal readonly string QuestionId, Prompt, SelectedAnswer, CorrectAnswer, Explanation;
        internal readonly bool Correct;

        internal StoryAnswerReview(int round, Question question, int selected, AnswerResult result)
        {
            Round = round;
            QuestionId = question.Id;
            Prompt = question.Prompt;
            SelectedAnswer = question.Options[selected];
            CorrectAnswer = question.Options[result.CorrectOption];
            Explanation = result.Explanation;
            Correct = result.Correct;
        }
    }

    public sealed partial class LumenGame
    {
        internal const string StoryBattlePanel = "STORY-BATTLE";
        internal PetBattleState StoryBattleState { get; private set; }
        internal AcademyStoryChapter ActiveStoryChapter { get; private set; }
        internal Question StoryBattleQuestion { get; private set; }
        internal PetBattleActionKind StoryBattleMove { get; private set; }
        internal Subject StoryBattleTopic { get; private set; }
        internal string StoryBattleExplanation { get; private set; } = "";
        internal bool StoryBattleCleared { get; private set; }
        internal bool StoryBattleFirstClear { get; private set; }
        internal IReadOnlyList<StoryAnswerReview> StoryAnswers => storyAnswers;
        internal bool StoryTracked { get; private set; }
        internal string StoryObjective => AcademyStoryRules.NextChapter(Save.Purchases) is AcademyStoryChapter chapter
            ? "Príbeh Akadémie · " + chapter.Title : "";
        internal int ActiveStoryChapterIndex { get; private set; } = -1;
        internal int ActiveStoryEncounterScore => ActiveStoryChapter == AcademyStoryRules.FirstGuardian
            && StoryBattleState?.Teams[1].Fighter?.SpeciesId == "astra" ? AcademyAudio.AstraScoreIndex : ActiveStoryChapterIndex;
        private int storyBattleGrade;
        private int storyBattleSequence;
        private int storyBattleSlot;
        private readonly List<StoryAnswerReview> storyAnswers = new List<StoryAnswerReview>();

        internal void TrackAcademyStory(bool tracking)
        {
            StoryTracked = tracking && AcademyStoryRules.NextChapter(Save.Purchases) != null;
        }

        internal bool CanBeginAcademyStoryBattle(AcademyStoryChapter chapter)
        {
            if (chapter == null || !AcademyStoryRules.IsUnlocked(chapter, Save.Purchases)) return false;
            if (Online?.Battle?.status == "active")
            {
                Notify("Najprv dokonči duel s druhým hráčom.");
                return false;
            }

            return true;
        }

        internal void BeginAcademyStoryBattle(AcademyStoryChapter chapter)
        {
            if (!CanBeginAcademyStoryBattle(chapter)) return;
            int grade = Profile.Grade;
            var topic = AcademyStoryRules.ChooseTopic(chapter, Profile, Catalog);
            if (topic == null)
            {
                Notify("Pre tento ročník nie sú dostupné matematické úlohy.");
                return;
            }

            var party = new CompanionCollection
            {
                Owned = BattleParty().Select(id => Save.Companions.Owned.First(pet => pet.SpeciesId == id)).ToList(),
                EquippedId = Save.Companions.EquippedId
            };
            storyBattleSequence = storyBattleSequence == int.MaxValue ? 1 : storyBattleSequence + 1;
            var state = AcademyStoryRules.CreateBattle(chapter, party, grade, topic.Value,
                Guid.NewGuid().ToString("N"), storyBattleSequence);
            if (!PetBattleRules.IsValidState(state))
            {
                Notify("Súboj sa nepodarilo pripraviť. Skús ho otvoriť znova.");
                return;
            }

            for (int slot = 0; slot < state.Teams[0].Pets.Length; slot++)
            {
                var fighter = state.Teams[0].Pets[slot];
                if (!party.Owned.Any(pet => pet.SpeciesId == fighter.SpeciesId)) continue;
                var bonus = ArtifactRules.Bonus(Save.Artifacts, fighter.SpeciesId);
                PetBattleRules.SetLoadoutBonus(state, 0, slot, bonus.HP, bonus.Attack);
            }

            EndAcademyStoryBattle();
            StoryBattleState = state;
            ActiveStoryChapter = chapter;
            ActiveStoryChapterIndex = AcademyStoryRules.Chapters.TakeWhile(entry => entry.Id != chapter.Id).Count();
            storyBattleGrade = grade;
            StoryBattleTopic = topic.Value;
            UpdateAcademyStoryScore();
            Hud.ShowAcademyStoryBattle();
        }

        internal void ChooseAcademyStoryMove(PetBattleActionKind kind, int slot)
        {
            var state = StoryBattleState;
            if (!CanActInAcademyStory() || StoryBattleQuestion != null || !PetBattleRules.CanUse(state, 0, kind, slot)) return;

            StoryBattleMove = kind;
            storyBattleSlot = slot;
            StoryBattleExplanation = "";
            if (!PetBattleRules.RequiresAnswer(kind))
            {
                ResolveAcademyStoryTurn(false, -1, slot);
                return;
            }

            StoryBattleQuestion = Learning.BeginQuestion(Profile, StoryBattleTopic, DateTime.UtcNow, true);
            if (StoryBattleQuestion == null)
            {
                Notify("Toto učivo momentálne nemá dostupné úlohy. Kapitolu môžeš skúsiť otvoriť znova.");
                return;
            }

            UpdateAcademyStoryScore();
            Hud.ShowAcademyStoryBattle();
        }

        internal void SubmitAcademyStoryAnswer(int selected)
        {
            var question = StoryBattleQuestion;
            if (!CanActInAcademyStory() || question == null || selected < 0 || selected >= question.Options.Length) return;

            var result = Learning.SubmitAnswer(Profile, question.Id, selected, DateTime.UtcNow);
            if (!result.Accepted)
            {
                Notify(result.Error);
                return;
            }

            CurrentSubject = question.Subject;
            storyAnswers.Add(new StoryAnswerReview(StoryBattleState.Round, question, selected, result));
            StoryBattleExplanation = (result.Correct ? "Správne. " : "Správny výsledok je " + question.Options[result.CorrectOption] + ". ")
                + result.Explanation;
            StoryBattleQuestion = null;
            RewardCompanionAnswer(result);
            ProfileStore.Save(Save);
            ResolveAcademyStoryTurn(result.Correct, (int)question.Subject, storyBattleSlot);
        }

        internal void CancelAcademyStoryQuestion()
        {
            StoryBattleQuestion = null;
            UpdateAcademyStoryScore();
            Hud.ShowAcademyStoryBattle();
        }

        internal void EndAcademyStoryBattle()
        {
            StoryBattleState = null;
            StoryBattleQuestion = null;
            ActiveStoryChapter = null;
            ActiveStoryChapterIndex = -1;
            StoryBattleExplanation = "";
            StoryBattleCleared = false;
            StoryBattleFirstClear = false;
            storyAnswers.Clear();
            Audio?.SetChronicleScore(-1, 1f, false);
        }

        private bool CanActInAcademyStory()
        {
            if (Hud.FeaturePanel != StoryBattlePanel || StoryBattleState == null || StoryBattleState.Complete
                || Hud.IsBattlePlaybackBusy(StoryBattleState.Id)) return false;
            if (Profile.Grade == storyBattleGrade) return true;
            Hud.ShowAcademyStory();
            Notify("Ročník sa zmenil. Pri novom pokuse dostaneš úlohy pre nový ročník.");
            return false;
        }

        private void ResolveAcademyStoryTurn(bool correct, int topic, int slot = 0)
        {
            var state = StoryBattleState;
            var playerMove = new PetBattleCommand
            {
                Kind = StoryBattleMove,
                TargetSlot = slot,
                Correct = correct,
                Topic = topic,
                ActionId = PetBattleRules.ActionId(state, 0)
            };
            var round = AcademyStoryRules.ResolveTurn(state, playerMove);
            if (!round.RoundResolved)
            {
                Notify(string.IsNullOrEmpty(round.Error) ? "Ťah sa nepodarilo vyhodnotiť." : round.Error);
                UpdateAcademyStoryScore();
                Hud.ShowAcademyStoryBattle();
                return;
            }

            if (AcademyStoryRules.CanClear(state, Save.Purchases))
            {
                var chapter = ActiveStoryChapter;
                StoryBattleCleared = true;
                StoryBattleFirstClear = !AcademyStoryRules.IsComplete(chapter, Save.Purchases);
                if (StoryBattleFirstClear) ApplyProgressReward(chapter.Receipt, chapter.XP, chapter.Coins, chapter.PetXP);
                if (StoryTracked && AcademyStoryRules.NextChapter(Save.Purchases) == null)
                {
                    TrackAcademyStory(false);
                    Hud.RemoveAcademyStoryRoute();
                }
            }

            UpdateAcademyStoryScore();
            Hud.ShowAcademyStoryBattle();
        }

        private void UpdateAcademyStoryScore()
        {
            if (StoryBattleState == null)
            {
                Audio?.SetChronicleScore(-1, 1f, false);
                return;
            }

            var pets = StoryBattleState.Teams[1].Pets;
            float enemyHealth = pets.Sum(pet => pet.HP) / (float)pets.Sum(pet => pet.MaxHP);
            var cue = AcademyStoryRules.RoundCue(StoryBattleState);
            Audio?.SetChronicleScore(ActiveStoryEncounterScore, enemyHealth, StoryBattleQuestion != null, intensity: cue.Threat ? 1f : 0f);
        }
    }
}
