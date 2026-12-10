using UnityEngine;

namespace Lumen.Runtime
{
    /// <summary>Four aligned parts of the original Cloud Circuit score.</summary>
    public sealed class KartRaceScore : MonoBehaviour
    {
        private const float MusicHeadroom = .48f;
        private const double StartLeadSeconds = .09;
        private static readonly string[] StemNames = { "theme", "drive", "action", "final" };
        private readonly AudioSource[] stems = new AudioSource[StemNames.Length];
        private AudioClip defaultTheme, canyonTheme;
        private bool available, active, scheduled, paused;
        private double startAt;
        private float drive, action, finale;

        public void Begin(int trackIndex = 0)
        {
            End();
            if (!stems[0]) CreateStems();
            if (trackIndex == 3 && !canyonTheme)
                canyonTheme = Resources.Load<AudioClip>("Audio/numerion-race-canyon");
            stems[0].clip = trackIndex == 3 && canyonTheme ? canyonTheme : defaultTheme;
            active = available;
        }

        public void Tick(float dt, bool running, float throttle, bool drifting, bool boosting, bool finalLap, float musicVolume)
        {
            if (!active) return;
            if (!running)
            {
                Pause();
                return;
            }

            float gain = Unit(musicVolume) * MusicHeadroom;
            if (!scheduled && gain <= 0) return;

            float seconds = float.IsFinite(dt) ? Mathf.Clamp(dt, 0, .10f) : 0;
            drive = Follow(drive, .16f + .79f * Unit(throttle), seconds, 5f);
            float actionTarget = boosting ? 1 : drifting ? .68f : 0;
            action = Follow(action, actionTarget, seconds, actionTarget > action ? 9f : 3.5f);
            finale = Follow(finale, finalLap ? .88f : 0, seconds, 3.8f);
            stems[0].volume = gain * (1 - .14f * finale);
            stems[1].volume = gain * drive;
            stems[2].volume = gain * action;
            stems[3].volume = gain * finale;

            if (!scheduled)
            {
                startAt = AudioSettings.dspTime + StartLeadSeconds;
                foreach (var stem in stems) stem.PlayScheduled(startAt);
                scheduled = true;
            }
            else if (paused)
            {
                foreach (var stem in stems) stem.UnPause();
                paused = false;
            }
        }

        public void End()
        {
            active = scheduled = paused = false;
            drive = action = finale = 0;
            foreach (var stem in stems)
            {
                if (!stem) continue;
                stem.Stop();
                stem.volume = 0;
            }
        }

        private void CreateStems()
        {
            available = true;
            for (int i = 0; i < stems.Length; i++)
            {
                string name = StemNames[i];
                var stem = gameObject.AddComponent<AudioSource>();
                stem.playOnAwake = false;
                stem.loop = true;
                stem.volume = 0;
                stem.spatialBlend = 0;
                stem.priority = 88;
                stem.clip = Resources.Load<AudioClip>("Audio/numerion-race-" + name);
                available &= stem.clip != null;
                stems[i] = stem;
            }
            defaultTheme = stems[0].clip;
        }

        private void Pause()
        {
            if (!scheduled || paused) return;
            if (AudioSettings.dspTime < startAt)
            {
                // Pause cannot hold a clip that has only been scheduled.
                foreach (var stem in stems) stem.Stop();
                scheduled = false;
                return;
            }
            foreach (var stem in stems) stem.Pause();
            paused = true;
        }

        private void OnDisable() => End();

        private static float Unit(float value) => float.IsFinite(value) ? Mathf.Clamp01(value) : 0;
        private static float Follow(float current, float goal, float dt, float rate) =>
            Mathf.Lerp(current, goal, 1 - Mathf.Exp(-dt * rate));
    }
}
