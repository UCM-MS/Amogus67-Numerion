using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class AcademyAudio
    {
        private const float ExplorationFadeSeconds = 2f;
        private AudioSource arrivalScore, wildernessScore;
        private float arrivalWeight, wildernessWeight, phraseAge;
        private bool arrivalPhrase;
        private bool campusPlaying, arrivalPlaying, wildernessPlaying;

        private void InitializeExplorationScore()
        {
            arrivalScore = CreateScoreSource("Audio/numerion-academy-arrival");
            arrivalPhrase = arrivalScore.clip;
            arrivalWeight = arrivalPhrase ? 1f : 0f;
        }

        private void TickExplorationScore(Vector3 position, bool inWilderness, bool foreground, float dt)
        {
            TickRegionalScore(position, inWilderness, foreground, dt);
            if (inWilderness && !wildernessScore)
                wildernessScore = CreateScoreSource("Audio/numerion-wild-field");

            bool playWild = inWilderness && wildernessScore && wildernessScore.clip;
            wildernessWeight = Mathf.MoveTowards(wildernessWeight, playWild ? 1f : 0f, dt / ExplorationFadeSeconds);
            if (!playWild && regionalDestination < 0 && foreground && musicGain > 0f && AudioListener.volume > 0f && arrivalScore.clip && music.clip)
            {
                phraseAge += dt;
                var phrase = arrivalPhrase ? arrivalScore : music;
                // Start the next piece under the last bar instead of interrupting a phrase halfway through.
                if (phraseAge >= phrase.clip.length - ExplorationFadeSeconds)
                {
                    arrivalPhrase = !arrivalPhrase;
                    phraseAge = 0f;
                    if (Application.isPlaying) (arrivalPhrase ? arrivalScore : music).Stop();
                }
            }
            arrivalWeight = Mathf.MoveTowards(arrivalWeight, arrivalPhrase ? 1f : 0f, dt / ExplorationFadeSeconds);
        }

        private void MixExplorationScore(float gain)
        {
            gain = MixRegionalScore(gain);
            float wild = Mathf.SmoothStep(0f, 1f, wildernessWeight);
            float arrival = Mathf.SmoothStep(0f, 1f, arrivalWeight);
            float campusGain = gain * (1f - wild);
            MixExplorationVoice(music, campusGain * (1f - arrival), ref campusPlaying);
            MixExplorationVoice(arrivalScore, campusGain * arrival, ref arrivalPlaying);
            MixExplorationVoice(wildernessScore, gain * wild, ref wildernessPlaying);
        }

        private static void MixExplorationVoice(AudioSource voice, float gain, ref bool playing)
        {
            if (!voice || !voice.clip) return;
            SetScoreVolume(voice, gain);
            bool audible = gain > 0f && AudioListener.volume > 0f;
            if (playing == audible) return;
            playing = audible;
            if (!Application.isPlaying) return;
            if (audible)
            {
                voice.UnPause();
                if (!voice.isPlaying) voice.Play();
            }
            else voice.Pause();
        }
    }
}
