using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class AcademyAudio
    {
        private const string ChronicleBed = "Audio/numerion-chronicle-meridian";
        private const string ChronicleDrive = "Audio/numerion-chronicle-fracture";
        // Story chapter order, followed by the opening encounter (a separate arrangement of the guardian).
        internal const int PrologueScoreIndex = 6;
        internal const int AstraScoreIndex = 7;
        private static readonly string[] BossThemes = { "fountain", "cupola", "threshold", "tidal", "mirror", "signal", "prologue", "astra" };
        private static readonly string[] ChronicleCues = { "echo", "reveal", "arrival" };
        private readonly AudioClip[] cinematicCues = new AudioClip[ChronicleCues.Length];
        private AudioSource chronicleMeridian, chronicleFracture;
        private int scoredChronicleChapter = -1, playingChronicleChapter = -1;
        private float chronicleBossHealth = 1, chronicleBlend, chronicleTension, chronicleDanger;
        private bool chronicleQuestion, chronicleTrackStarted, restartChronicle;

        private bool ChronicleScoreActive => scoredChronicleChapter >= 0
            && chronicleMeridian && chronicleMeridian.clip;

        private void InitializeChronicleScore()
        {
            chronicleMeridian = CreateScoreSource(ChronicleBed);
            chronicleFracture = CreateScoreSource(ChronicleDrive);
            chronicleMeridian.volume = 0;
            chronicleFracture.volume = 0;
        }

        public void SetChronicleScore(int chapter, float bossHealthFraction, bool waitingForAnswer, float intensity = 0)
        {
            // Reopening a fight during its exit fade starts a new performance, even for the same boss.
            if (scoredChronicleChapter < 0 && chapter == playingChronicleChapter && chapter >= 0 && chronicleTrackStarted)
                restartChronicle = true;
            scoredChronicleChapter = (uint)chapter < (uint)BossThemes.Length ? chapter : -1;
            chronicleBossHealth = float.IsFinite(bossHealthFraction) ? Mathf.Clamp01(bossHealthFraction) : 1;
            chronicleQuestion = chapter >= 0 && waitingForAnswer;
            chronicleDanger = float.IsFinite(intensity) ? Mathf.Clamp01(intensity) : 0;
        }

        public void PlayChronicleCinematicCue(int cue)
        {
            if (cue < 0 || cue >= cinematicCues.Length) return;
            if (!cinematicCues[cue])
                cinematicCues[cue] = Resources.Load<AudioClip>("Audio/numerion-saga-cue-" + ChronicleCues[cue]);
            PlayGameplayCue(cinematicCues[cue], cue == 1 ? .50f : .41f);
        }

        private void TickChronicleScore(bool active, float step)
        {
            if (active && chronicleTrackStarted && (restartChronicle || scoredChronicleChapter != playingChronicleChapter))
            {
                chronicleBlend = Mathf.MoveTowards(chronicleBlend, 0, step * 4.5f);
                if (chronicleBlend > 0) return;
                StopChronicleScore();
            }

            if (active && !chronicleTrackStarted)
            {
                SelectChronicleTheme(scoredChronicleChapter);
                chronicleTrackStarted = true;
                playingChronicleChapter = scoredChronicleChapter;
                if (Application.isPlaying)
                {
                    // Both stems have the same sample count. A common scheduling time keeps drums on the melody's beat.
                    double start = AudioSettings.dspTime + .06;
                    chronicleMeridian.PlayScheduled(start);
                    if (chronicleFracture && chronicleFracture.clip) chronicleFracture.PlayScheduled(start);
                }
            }

            chronicleBlend = Mathf.MoveTowards(chronicleBlend, active ? 1 : 0, step * (active ? 1.23f : .91f));
            if (active)
            {
                float chapterIntensity = Mathf.Clamp(scoredChronicleChapter, 0, 5) * .034f;
                float tension = chronicleQuestion ? .11f
                    : Mathf.Clamp01(.34f + chapterIntensity + chronicleDanger * .23f + (1 - chronicleBossHealth) * .39f);
                chronicleTension = Mathf.MoveTowards(chronicleTension, tension, step * (chronicleQuestion ? 2.8f : .80f));
            }
            else if (chronicleBlend == 0 && chronicleTrackStarted)
            {
                StopChronicleScore();
            }
        }

        private void SelectChronicleTheme(int chapter)
        {
            AudioClip bed = null, drive = null;
            if (chapter > 0 && chapter < BossThemes.Length)
            {
                string path = "Audio/numerion-saga-" + BossThemes[chapter];
                bed = Resources.Load<AudioClip>(path);
                drive = Resources.Load<AudioClip>(path + "-drive");
            }

            if (!bed || !drive || bed.samples != drive.samples || bed.frequency != drive.frequency)
            {
                bed = Resources.Load<AudioClip>(ChronicleBed);
                drive = Resources.Load<AudioClip>(ChronicleDrive);
            }
            chronicleMeridian.clip = bed;
            chronicleFracture.clip = drive;
        }

        private void MixChronicleScore(float volume)
        {
            if (chronicleMeridian) SetScoreVolume(chronicleMeridian, volume * .87f);
            if (chronicleFracture) SetScoreVolume(chronicleFracture, volume * chronicleTension * .73f);
        }

        private void StopChronicleScore()
        {
            chronicleTrackStarted = false;
            restartChronicle = false;
            playingChronicleChapter = -1;
            chronicleTension = 0;
            if (!Application.isPlaying) return;
            if (chronicleMeridian) chronicleMeridian.Stop();
            if (chronicleFracture) chronicleFracture.Stop();
        }
    }
}
