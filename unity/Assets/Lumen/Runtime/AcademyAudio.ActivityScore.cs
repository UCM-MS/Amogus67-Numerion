using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class AcademyAudio
    {
        private AudioSource studyScore, pulseScore;
        private float studyWeight, pulseWeight;

        private void TickActivityScore(bool studying, bool inArena, float step)
        {
            bool musicEnabled = musicGain > 0 && AudioListener.volume > 0;
            FadeActivityScore(ref studyScore, ref studyWeight, "Audio/numerion-study-theme",
                musicEnabled && studying && !inArena, step);
            FadeActivityScore(ref pulseScore, ref pulseWeight, "Audio/numerion-pulse-theme",
                musicEnabled && inArena, step);
        }

        private void FadeActivityScore(ref AudioSource source, ref float weight, string resource, bool active, float step)
        {
            if (!source)
            {
                if (!active) return;
                source = CreateScoreSource(resource);
                source.volume = 0;
            }
            if (!source.clip) return;
            bool wasAudible = weight > 0;
            if (active && !wasAudible && Application.isPlaying) source.Play();
            weight = Mathf.MoveTowards(weight, active ? 1 : 0, step * .75f);
            if (wasAudible && weight == 0 && Application.isPlaying) source.Stop();
        }

        private float MixActivityScore(float available)
        {
            // Both activities share the exploration bus. A quick panel change never doubles its gain.
            float study = Mathf.SmoothStep(0, 1, studyWeight);
            float pulse = Mathf.SmoothStep(0, 1, pulseWeight);
            float total = study + pulse;
            float gain = available / Mathf.Max(1, total);
            if (studyScore) SetScoreVolume(studyScore, gain * study);
            if (pulseScore) SetScoreVolume(pulseScore, gain * pulse * .81f);
            return available * Mathf.Clamp01(1 - total);
        }
    }
}
