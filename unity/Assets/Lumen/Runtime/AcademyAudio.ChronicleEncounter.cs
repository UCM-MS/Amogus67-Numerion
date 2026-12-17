using System;
using UnityEngine;

namespace Lumen.Runtime
{
    internal enum ChronicleEncounterCue
    {
        Reveal,
        Windup,
        Strike,
        Break,
        Resolve
    }

    public sealed partial class AcademyAudio
    {
        private static readonly string[] EncounterCues = { "reveal", "windup", "strike", "break", "resolve" };
        private readonly AudioClip[,] chronicleEncounterClips = new AudioClip[BossThemes.Length, EncounterCues.Length];

        /// <summary>Called once when a cinematic shot or confirmed combat beat starts.</summary>
        internal void PresentChronicleCue(int chapterIndex, ChronicleEncounterCue cue)
        {
            int stage = (int)cue;
            if ((uint)chapterIndex >= (uint)BossThemes.Length || (uint)stage >= (uint)EncounterCues.Length
                || !Application.isPlaying || !effects || effects.volume <= 0 || AudioListener.volume <= 0)
                return;

            var clip = chronicleEncounterClips[chapterIndex, stage];
            if (!clip)
            {
                clip = Resources.Load<AudioClip>("Audio/boss-" + BossThemes[chapterIndex] + "-" + EncounterCues[stage]);
                chronicleEncounterClips[chapterIndex, stage] = clip;
            }
            float gain = cue switch
            {
                ChronicleEncounterCue.Windup => .32f,
                ChronicleEncounterCue.Strike => .49f,
                ChronicleEncounterCue.Break => .44f,
                _ => .47f
            };
            PlayGameplayCue(clip, gain);
        }

        private void ReleaseChronicleEncounterCues()
        {
            // Imported clips belong to Resources and can be shared by another local player.
            Array.Clear(chronicleEncounterClips, 0, chronicleEncounterClips.Length);
        }
    }
}
