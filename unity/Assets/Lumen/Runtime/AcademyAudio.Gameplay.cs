using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class AcademyAudio
    {
        private AudioClip click, correct, incorrect, crystal, portal, companionGreeting, companionPlay, hatch;
        private AudioClip arenaEcho, arenaPrism, arenaVector, arenaQuasar;
        private float nextCrystalCue, nextRemoteArenaPulse;

        private void InitializeGameplayCues()
        {
            click = Resources.Load<AudioClip>("Audio/gameplay-tap");
            correct = Resources.Load<AudioClip>("Audio/gameplay-insight");
            incorrect = Resources.Load<AudioClip>("Audio/gameplay-reflection");
            crystal = Resources.Load<AudioClip>("Audio/gameplay-crystal");
            portal = Resources.Load<AudioClip>("Audio/gameplay-portal");
            companionGreeting = Resources.Load<AudioClip>("Audio/gameplay-companion");
            companionPlay = Resources.Load<AudioClip>("Audio/gameplay-companion-play");
            hatch = Resources.Load<AudioClip>("Audio/gameplay-hatch");
            arenaEcho = Resources.Load<AudioClip>("Audio/battle-switch");
            arenaPrism = Resources.Load<AudioClip>("Audio/battle-break");
        }

        public void Click() => PlayGameplayCue(click, .16f);
        public void Answer(bool success) => PlayGameplayCue(success ? correct : incorrect, success ? .42f : .33f);
        public void Portal() => PlayGameplayCue(portal, .32f);
        public void Hatch() => PlayGameplayCue(hatch, .44f);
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
            if (action == CompanionAction.Play) PlayGameplayCue(companionPlay, .32f);
            else if (action == CompanionAction.Pet || action == CompanionAction.Recall) PlayGameplayCue(companionGreeting, .29f);
        }

        private void PlayGameplayCue(AudioClip clip, float gain)
        {
            if (!Application.isPlaying || !effects || effects.volume <= 0 || AudioListener.volume <= 0 || !clip) return;
            effects.PlayOneShot(clip, gain);
        }
    }
}
