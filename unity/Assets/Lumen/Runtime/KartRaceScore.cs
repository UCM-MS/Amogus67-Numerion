using UnityEngine;

namespace Lumen.Runtime
{
    /// <summary>Synchronized music layers for each circuit.</summary>
    public sealed class KartRaceScore : MonoBehaviour
    {
        private const float MusicHeadroom = .48f;
        private const double StartLeadSeconds = .09;
        // Every row is one performance. Start all of its voices on the same DSP sample.
        private static readonly string[,] Arrangements =
        {
            { "grid", "grid-drive", null, "grid-sprint" },
            { "horizon", "horizon-drive", null, "horizon-sprint" },
            { "ridge", "ridge-drive", null, "ridge-sprint" },
            { "canyon", "drive", "action", "canyon-sprint" }
        };
        private static readonly int[] BeatsPerLoop = { 64, 32, 48, 32 };
        private readonly AudioSource[] stems = new AudioSource[4];
        private readonly AudioClip[,] clips = new AudioClip[4, 4];
        private bool active, scheduled, paused;
        private double startAt;
        private float drive, action, finale;
        private float beatSeconds, leadIn;
        private int requestedBeat = -1;
        private bool finalLapLive;

        public void Begin(int trackIndex = 0)
        {
            End();
            if (!stems[0]) CreateStems();
            trackIndex = Mathf.Clamp(trackIndex, 0, Arrangements.GetLength(0) - 1);
            active = true;
            for (int i = 0; i < stems.Length; i++)
            {
                string name = Arrangements[trackIndex, i];
                if (name != null && !clips[trackIndex, i])
                    clips[trackIndex, i] = Resources.Load<AudioClip>("Audio/numerion-race-" + name);
                stems[i].clip = clips[trackIndex, i];
                active &= name == null || stems[i].clip != null;
            }
            if (!active) return;
            // The original canyon composition has a sampler lead-in before its first downbeat.
            leadIn = trackIndex == 3 ? 1024f / 24000f : 0f;
            beatSeconds = (stems[0].clip.length - leadIn) / BeatsPerLoop[trackIndex];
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
            AdvanceFinalLap(finalLap, scheduled ? stems[0].time : 0);
            finale = Follow(finale, finalLapLive ? 1f : 0f, seconds, 15f);
            if (!stems[2].clip)
            {
                stems[0].volume = gain * (1 - .06f * finale);
                stems[1].volume = gain * Mathf.Clamp01(.15f + .63f * drive + .30f * action + .22f * finale);
            }
            else
            {
                stems[0].volume = gain * (1 - .14f * finale);
                stems[1].volume = gain * drive;
                stems[2].volume = gain * action;
            }
            stems[3].volume = gain * finale;

            if (!scheduled)
            {
                startAt = AudioSettings.dspTime + StartLeadSeconds;
                foreach (var stem in stems)
                    if (stem.clip) stem.PlayScheduled(startAt);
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
            requestedBeat = -1;
            finalLapLive = false;
            foreach (var stem in stems)
            {
                if (!stem) continue;
                stem.Stop();
                stem.volume = 0;
            }
        }

        private void CreateStems()
        {
            for (int i = 0; i < stems.Length; i++)
            {
                var stem = gameObject.AddComponent<AudioSource>();
                stem.playOnAwake = false;
                stem.loop = true;
                stem.volume = 0;
                stem.spatialBlend = 0;
                stem.priority = 88;
                stems[i] = stem;
            }
        }

        private void AdvanceFinalLap(bool confirmed, float playbackSeconds)
        {
            if (!confirmed || finalLapLive || beatSeconds <= 0) return;
            float beat = Mathf.Max(0f, playbackSeconds - leadIn) / beatSeconds;
            int now = Mathf.FloorToInt(beat);
            if (requestedBeat < 0)
            {
                requestedBeat = now;
                finalLapLive = (beat - now) * beatSeconds < .026f;
            }
            else if (now != requestedBeat) finalLapLive = true;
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
