using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class AcademyAudio
    {
        private AudioClip click, correct, incorrect, crystal, portal, companionGreeting, companionPlay, hatch;
        private AudioClip pageForward, pageBack;
        private AudioClip chestLatch, chestTick, chestResolve;
        private AudioClip arenaEcho, arenaPrism, arenaVector, arenaQuasar;
        private float nextCrystalCue, nextRemoteArenaPulse;
        private double foregroundCueUntil;
        private AudioSource bookNarrator;
        private float foregroundMusicGain = 1f, nextPageCue;

        private void InitializeGameplayCues()
        {
            InitializeInteractionSounds();
            click = Resources.Load<AudioClip>("Audio/gameplay-tap");
            correct = Resources.Load<AudioClip>("Audio/gameplay-insight");
            incorrect = Resources.Load<AudioClip>("Audio/gameplay-reflection");
            crystal = Resources.Load<AudioClip>("Audio/gameplay-crystal");
            portal = Resources.Load<AudioClip>("Audio/gameplay-portal");
            companionGreeting = Resources.Load<AudioClip>("Audio/gameplay-companion");
            companionPlay = Resources.Load<AudioClip>("Audio/gameplay-companion-play");
            hatch = Resources.Load<AudioClip>("Audio/gameplay-hatch");
            pageForward = Resources.Load<AudioClip>("Audio/book-page-forward");
            pageBack = Resources.Load<AudioClip>("Audio/book-page-back");
            arenaEcho = Resources.Load<AudioClip>("Audio/battle-switch");
            arenaPrism = Resources.Load<AudioClip>("Audio/battle-break");
            chestLatch = Resources.Load<AudioClip>("Audio/shop-latch");
            chestTick = Resources.Load<AudioClip>("Audio/shop-ratchet");
            chestResolve = Resources.Load<AudioClip>("Audio/shop-reveal");
        }

        public void Click() => PlayGameplayCue(click, .16f);
        public void Answer(bool success)
        {
            var clip = success ? Alternate(correct, rightTake, ref nextRightTake) : Alternate(incorrect, retryTake, ref nextRetryTake);
            PlayGameplayCue(clip, success ? .42f : .33f, .24f);
        }
        public void Portal() => PlayGameplayCue(portal, .32f, .52f);
        public void Hatch() => PlayGameplayCue(hatch, .44f, .68f);
        public void TurnBookPage(int direction)
        {
            if (Time.unscaledTime < nextPageCue) return;
            nextPageCue = Time.unscaledTime + .12f;
            var clip = direction > 0 ? Alternate(pageForward, forwardTake, ref nextForwardTake) : Alternate(pageBack, backTake, ref nextBackTake);
            PlayGameplayCue(clip, .32f);
        }
        public void ArtifactOpening() => PlayGameplayCue(chestLatch, .42f);
        internal void ArtifactWheelTick() => PlayGameplayCue(chestTick, .27f);
        public void ArtifactRevealed() => PlayGameplayCue(chestResolve, .48f);
        public void ArenaPulse(bool local, int emitter = 0)
        {
            if (!local)
            {
                if (Time.unscaledTime < nextRemoteArenaPulse) return;
                nextRemoteArenaPulse = Time.unscaledTime + .054f;
            }
            if (emitter == 3 && !arenaVector) arenaVector = Resources.Load<AudioClip>("Audio/arena-pulse-vector");
            if (emitter == 4 && !arenaQuasar) arenaQuasar = Resources.Load<AudioClip>("Audio/arena-pulse-quasar");
            AudioClip clip = emitter switch
            {
                1 when arenaEcho => arenaEcho,
                2 when arenaPrism => arenaPrism,
                3 when arenaVector => arenaVector,
                4 when arenaQuasar => arenaQuasar,
                _ => battlePulse
            };
            float colorGain = emitter switch { 1 => .76f, 2 => .92f, 3 => .77f, 4 => 1.12f, _ => 1 };
            PlayGameplayCue(clip, (local ? .28f : .12f) * colorGain);
        }
        public void ArenaTag(bool incoming) => PlayGameplayCue(incoming ? battleBlock : battleImpact, incoming ? .23f : .19f);

        public void CrystalPickup()
        {
            // A row of crystals can be collected in one frame. Play one clear cue for the group.
            if (Time.unscaledTime < nextCrystalCue) return;
            nextCrystalCue = Time.unscaledTime + .09f;
            PlayGameplayCue(crystal, .34f);
        }

        public void CompanionResponse(CompanionAction action)
        {
            var clip = action switch
            {
                CompanionAction.Play => companionPlay,
                CompanionAction.Pet => companionGreeting,
                CompanionAction.Follow => followCall,
                CompanionAction.Wait => stayCall,
                CompanionAction.Recall => recallCall,
                _ => null
            };
            PlayGameplayCue(clip, action == CompanionAction.Play ? .32f : .29f);
        }

        private void PlayGameplayCue(AudioClip clip, float gain, float focusSeconds = 0)
        {
            if (!Application.isPlaying || !effects || effects.volume <= 0 || AudioListener.volume <= 0 || !clip) return;
            effects.PlayOneShot(clip, gain);
            interactionSerial++;
            if (focusSeconds > 0)
                foregroundCueUntil = System.Math.Max(foregroundCueUntil, AudioSettings.dspTime + focusSeconds);
        }

        internal void ReadBookStep(AudioSource source, string resource)
        {
            if (!Application.isPlaying || !source || !effects || effects.volume <= 0 || AudioListener.volume <= 0) return;
            var clip = Resources.Load<AudioClip>(resource);
            if (!clip) return;
            if (bookNarrator) bookNarrator.Stop();
            bookNarrator = source;
            source.volume = effects.volume;
            source.clip = clip;
            source.Play();
            interactionSerial++;
        }

        private void TickForegroundDucking(float step)
        {
            bool reading = bookNarrator && bookNarrator.isPlaying;
            bool cueActive = effects && effects.volume > 0 && (reading || AudioSettings.dspTime < foregroundCueUntil);
            float target = cueActive ? Mathf.Lerp(1f, .69f, effects.volume) : 1f;
            foregroundMusicGain = Mathf.MoveTowards(foregroundMusicGain, target, step * (cueActive ? 9f : .78f));
        }
    }
}
