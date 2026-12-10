using System;
using UnityEngine;

namespace Lumen.Runtime
{
    internal enum AcademyPrologueCue
    {
        Reveal,
        GuardianStrike,
        GateReady,
        Escape,
        Arrival
    }

    public sealed partial class AcademyAudio
    {
        private readonly AudioClip[] prologueSounds = new AudioClip[5];

        internal void PresentPrologueCue(AcademyPrologueCue cue)
        {
            int index = (int)cue;
            if ((uint)index >= prologueSounds.Length || !Application.isPlaying || !effects
                || effects.volume <= 0 || AudioListener.volume <= 0) return;

            if (!prologueSounds[index]) prologueSounds[index] = MakePrologueSound(cue);
            PlayGameplayCue(prologueSounds[index], cue == AcademyPrologueCue.GuardianStrike ? .36f : .53f);
        }

        private static AudioClip MakePrologueSound(AcademyPrologueCue cue)
        {
            float seconds = cue switch
            {
                AcademyPrologueCue.Reveal => 1.24f,
                AcademyPrologueCue.GuardianStrike => .57f,
                AcademyPrologueCue.GateReady => 1.1f,
                AcademyPrologueCue.Escape => .84f,
                _ => 1.42f
            };
            const double tonic = 146.832; // D3. The two gate motifs share the same root.
            uint seed = unchecked(28921u + (uint)cue * 8191u);
            double air = 0;
            return Make("Numerion / prologue / " + cue, seconds, (t, length) =>
            {
                seed = unchecked(seed * 1664525u + 1013904223u);
                double white = (seed >> 8) / 8388607.5 - 1;
                air = air * .89 + white * .11;
                double swell = Math.Sin(Math.PI * t / length);
                double sound = cue switch
                {
                    AcademyPrologueCue.Reveal =>
                        .16 * PrologueChirp(tonic * .5, 21, t) * swell
                        + .14 * PrologueBell(tonic * 2, t - .18, 3.5)
                        + .12 * PrologueBell(tonic * 2.997, t - .49, 4.4)
                        + .16 * air * swell,
                    AcademyPrologueCue.GuardianStrike =>
                        .34 * PrologueChirp(109, -78, t) * Math.Exp(-t * 9)
                        + .34 * (white - air) * Math.Exp(-t * 52)
                        + .18 * PrologueBell(tonic * 2.713, t, 12),
                    AcademyPrologueCue.GateReady =>
                        .23 * PrologueBell(tonic * 2, t, 4)
                        + .21 * PrologueBell(tonic * 2.997, t - .14, 4.6)
                        + .19 * PrologueBell(tonic * 4, t - .28, 4.8)
                        + .08 * PrologueChirp(tonic, 2, t) * swell,
                    AcademyPrologueCue.Escape =>
                        (.34 * air + .15 * PrologueChirp(83, 275, t)) * swell * swell
                        + .15 * PrologueBell(tonic * 2.997, t - .25, 5.5)
                        + .11 * PrologueBell(tonic * 4, t - .47, 7),
                    _ =>
                        .18 * PrologueBell(tonic, t, 2.8)
                        + .16 * PrologueBell(tonic * 1.498, t - .18, 3.2)
                        + .15 * PrologueBell(tonic * 2, t - .36, 3.2)
                        + .10 * PrologueBell(tonic * 2.52, t - .51, 3.8)
                        + .09 * PrologueChirp(tonic * .5, 0, t) * swell
                };
                double fade = Math.Min(1, t / .007) * Math.Min(1, (length - t) / .06);
                return (float)(sound * fade);
            });
        }

        private static double PrologueChirp(double hz, double sweep, double t)
            => Math.Sin(2 * Math.PI * t * (hz + sweep * t / 2));

        private static double PrologueBell(double hz, double t, double decay)
        {
            if (t < 0) return 0;
            double phase = 2 * Math.PI * hz * t;
            double attack = Math.Min(1, t / .011);
            return attack * Math.Exp(-t * decay) * (Math.Sin(phase) + .28 * Math.Sin(phase * 2.01) * Math.Exp(-t * 7));
        }

        private void ReleasePrologueSounds()
        {
            foreach (AudioClip clip in prologueSounds) ReleaseTravelClip(clip);
        }
    }
}
