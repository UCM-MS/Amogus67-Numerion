using System;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class AcademyAudio
    {
        private AudioClip folioOpen, forwardTake, backTake, pencilPair, pencilThird, eraser;
        private AudioClip testOpen, rightTake, retryTake, finishRight, finishReflect;
        private AudioClip capsuleThrow, capsuleCatch, capsuleMiss, stayCall, followCall, recallCall;
        private AudioClip cinderContact, orbitContact, pulseContact;
        private bool nextForwardTake, nextBackTake, nextRightTake, nextRetryTake;
        private uint interactionSerial;

        private void InitializeInteractionSounds()
        {
            folioOpen = Resources.Load<AudioClip>("Audio/folio-open");
            forwardTake = Resources.Load<AudioClip>("Audio/folio-turn-forward");
            backTake = Resources.Load<AudioClip>("Audio/folio-turn-back");
            pencilPair = Resources.Load<AudioClip>("Audio/lesson-pencil-pair");
            pencilThird = Resources.Load<AudioClip>("Audio/lesson-pencil-third");
            eraser = Resources.Load<AudioClip>("Audio/lesson-eraser");
            testOpen = Resources.Load<AudioClip>("Audio/lesson-test-open");
            rightTake = Resources.Load<AudioClip>("Audio/lesson-right-take");
            retryTake = Resources.Load<AudioClip>("Audio/lesson-retry-take");
            finishRight = Resources.Load<AudioClip>("Audio/lesson-finish-right");
            finishReflect = Resources.Load<AudioClip>("Audio/lesson-finish-reflect");
            capsuleThrow = Resources.Load<AudioClip>("Audio/field-capsule-throw");
            capsuleCatch = Resources.Load<AudioClip>("Audio/field-capsule-catch");
            capsuleMiss = Resources.Load<AudioClip>("Audio/field-capsule-miss");
            stayCall = Resources.Load<AudioClip>("Audio/companion-stay");
            followCall = Resources.Load<AudioClip>("Audio/companion-follow");
            recallCall = Resources.Load<AudioClip>("Audio/companion-recall");
            cinderContact = Resources.Load<AudioClip>("Audio/battle-impact-cinder");
            orbitContact = Resources.Load<AudioClip>("Audio/battle-impact-orbit");
            pulseContact = Resources.Load<AudioClip>("Audio/battle-impact-pulse");
        }

        // A book turn, answer or pet call supplies its own button feedback.
        internal void RunButtonAction(Action action)
        {
            uint previous = interactionSerial;
            action();
            if (this && previous == interactionSerial) Click();
        }

        private static AudioClip Alternate(AudioClip original, AudioClip take, ref bool nextTake)
        {
            var clip = nextTake && take ? take : original;
            nextTake = !nextTake;
            return clip ? clip : take;
        }

        internal void OpenBook() => PlayGameplayCue(folioOpen, .34f);
        internal void OpenTest() => PlayGameplayCue(testOpen, .32f);
        internal void IllustrateSixths(int step) =>
            PlayGameplayCue(step == 1 ? pencilPair : step == 2 ? pencilThird : eraser, .38f);

        internal void TestAnswer(bool success, bool finished)
        {
            if (finished) PlayGameplayCue(success ? finishRight : finishReflect, .41f, .50f);
            else Answer(success);
        }

        internal void ThrowCapsule() => PlayGameplayCue(capsuleThrow, .41f);
        internal void ResolveCapsule(bool caught) =>
            PlayGameplayCue(caught ? capsuleCatch : capsuleMiss, caught ? .50f : .38f, caught ? .72f : .23f);

        private AudioClip BattleContact(BattleAttackStyle style)
        {
            var clip = style switch
            {
                BattleAttackStyle.Cinders => cinderContact,
                BattleAttackStyle.Orbit => orbitContact,
                BattleAttackStyle.Pulse => pulseContact,
                _ => null
            };
            return clip ? clip : battleImpact;
        }
    }
}
