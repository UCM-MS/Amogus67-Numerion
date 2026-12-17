using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class AcademyAudio
    {
        private AudioSource[] battleVoices;
        private readonly double[] voiceUntil = new double[4];
        private readonly float[] voiceGains = new float[4];
        private readonly int[] voiceImportance = new int[4];
        private AudioClip battleWhoosh, battlePulse, battleOrbit, battleImpact, battleGuard, battleBlock, battleBreak;
        private AudioClip battleHeal, battleFocus, battleSwitch, battleDefeat, battleFinish;
        private uint battleCueSequence;

        private void InitializeBattleSounds()
        {
            battleWhoosh = Resources.Load<AudioClip>("Audio/battle-whoosh");
            battlePulse = Resources.Load<AudioClip>("Audio/battle-pulse");
            battleOrbit = Resources.Load<AudioClip>("Audio/battle-orbit");
            battleImpact = Resources.Load<AudioClip>("Audio/battle-impact");
            battleGuard = Resources.Load<AudioClip>("Audio/battle-guard");
            battleBlock = Resources.Load<AudioClip>("Audio/battle-block");
            battleBreak = Resources.Load<AudioClip>("Audio/battle-break");
            battleHeal = Resources.Load<AudioClip>("Audio/battle-heal");
            battleFocus = Resources.Load<AudioClip>("Audio/battle-focus");
            battleSwitch = Resources.Load<AudioClip>("Audio/battle-switch");
            battleDefeat = Resources.Load<AudioClip>("Audio/battle-defeat");
            battleFinish = Resources.Load<AudioClip>("Audio/battle-finish");
            battleVoices = new AudioSource[voiceUntil.Length];
            for (int i = 0; i < battleVoices.Length; i++)
            {
                var holder = new GameObject("Numerion battle sound / pooled " + i);
                holder.transform.SetParent(transform, false);
                var voice = holder.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                voice.spatialBlend = 0;
                voice.priority = 70;
                battleVoices[i] = voice;
            }
        }

        private void ApplyBattleSounds(GameOptions options)
        {
            if (battleVoices == null) return;
            float gain = options?.EffectsVolume ?? .7f;
            if (gain <= 0 || (options?.MasterVolume ?? .8f) <= 0)
            {
                StopBattleSounds();
                return;
            }
            for (int i = 0; i < battleVoices.Length; i++)
                if (battleVoices[i]) battleVoices[i].volume = gain * voiceGains[i];
        }

        public void PlayBattleCue(BattleVisualCue cue, int screenSide, BattleAttackStyle style = BattleAttackStyle.Cinders,
            int hpDelta = 0, BattleAttackStyle? incomingStyle = null)
        {
            if (!Application.isPlaying || !effects || effects.volume <= 0 || AudioListener.volume <= 0 || battleVoices == null) return;

            // In reduced motion several phases can arrive together. Reserve space for
            // the result and contact before the shorter movement and support sounds.
            if ((cue & BattleVisualCue.Finish) != 0) PlayBattleVoice(battleFinish, .30f, 4, 0);
            if ((cue & BattleVisualCue.Defeat) != 0) PlayBattleVoice(battleDefeat, .28f, 3, screenSide, true);
            if ((cue & BattleVisualCue.ShieldBreak) != 0) PlayBattleVoice(battleBreak, .38f, 3, screenSide, true);
            else if ((cue & BattleVisualCue.ShieldBlock) != 0) PlayBattleVoice(battleBlock, .37f, 3, screenSide, true);
            else if ((cue & BattleVisualCue.Hit) != 0)
            {
                float force = Mathf.InverseLerp(6, 36, Mathf.Abs((float)hpDelta));
                var contact = incomingStyle.HasValue ? BattleContact(incomingStyle.Value) : battleImpact;
                PlayBattleVoice(contact, Mathf.Lerp(.25f, .42f, force), 3, screenSide, true, Mathf.Lerp(1.05f, .87f, force));
            }

            if ((cue & BattleVisualCue.Switch) != 0) PlayBattleVoice(battleSwitch, .28f, 2, screenSide, true);
            if ((cue & BattleVisualCue.Heal) != 0) PlayBattleVoice(battleHeal, .43f, 2, screenSide);
            else if ((cue & BattleVisualCue.Focus) != 0) PlayBattleVoice(battleFocus, .28f, 2, screenSide);
            else if ((cue & BattleVisualCue.Guard) != 0) PlayBattleVoice(battleGuard, .38f, 2, screenSide);
            if ((cue & BattleVisualCue.Strike) != 0)
            {
                AudioClip launch = style == BattleAttackStyle.Pulse ? battlePulse : style == BattleAttackStyle.Orbit ? battleOrbit : battleWhoosh;
                PlayBattleVoice(launch ? launch : battleWhoosh, .26f, 1, screenSide, true);
            }
        }

        private void PlayBattleVoice(AudioClip clip, float gain, int importance, int screenSide, bool varyPitch = false, float pitch = 1)
        {
            if (!clip) return;
            // Presentation already dispatches at release/contact. An independent audio
            // delay would drift if the presentation freezes or the battle panel is rebuilt.
            double now = AudioSettings.dspTime;
            int slot = -1;
            for (int i = 0; i < battleVoices.Length; i++)
            {
                if (!battleVoices[i]) continue;
                if (voiceUntil[i] <= now) { slot = i; break; }
                if (voiceImportance[i] >= importance) continue;
                if (slot < 0 || voiceImportance[i] < voiceImportance[slot]
                    || voiceImportance[i] == voiceImportance[slot] && voiceUntil[i] < voiceUntil[slot]) slot = i;
            }
            if (slot < 0) return;

            var voice = battleVoices[slot];
            voice.Stop();
            if (varyPitch)
            {
                // Small deterministic variation keeps repeated transients natural
                // without consuming Unity's shared random state.
                uint step = unchecked(++battleCueSequence * 7u) % 11u;
                pitch *= .96f + step * .008f;
            }
            voice.pitch = pitch;
            voice.panStereo = importance == 4 ? 0 : screenSide == 0 ? -.24f : .24f;
            voice.clip = clip;
            voice.volume = effects.volume * gain;
            voiceGains[slot] = gain;
            voiceImportance[slot] = importance;
            voiceUntil[slot] = now + clip.length / pitch + .035;
            voice.Play();
            interactionSerial++;
        }

        public void StopBattleSounds()
        {
            if (battleVoices == null) return;
            for (int i = 0; i < battleVoices.Length; i++)
            {
                if (battleVoices[i]) battleVoices[i].Stop();
                voiceUntil[i] = 0;
                voiceGains[i] = 0;
                voiceImportance[i] = 0;
            }
        }

        private void ReleaseBattleSounds()
        {
            StopBattleSounds();
            if (battleVoices == null) return;
            foreach (var voice in battleVoices)
                if (voice)
                {
                    if (Application.isPlaying) Destroy(voice.gameObject);
                    else DestroyImmediate(voice.gameObject);
                }
            battleVoices = null;
        }
    }
}
