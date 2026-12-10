using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    /// <summary>Short, localized sounds from the track itself. The kart's slipstream is mixed separately.</summary>
    public sealed class RaceAmbience : MonoBehaviour
    {
        private const float RepeatDelay = 4.75f;
        private const float ExitMargin = 2f;
        private const float ListenerReach = 8f;

        private readonly struct Landmark
        {
            public readonly string ClipName;
            public readonly Vector3 Position;
            public readonly float Radius;
            public readonly float Gain;

            public Landmark(string clipName, Vector3 position, float radius, float gain)
            {
                ClipName = clipName;
                Position = position;
                Radius = radius;
                Gain = gain;
            }
        }

        private const int LandmarkCount = 4;
        private readonly Landmark[] landmarks = new Landmark[LandmarkCount];

        private sealed class Voice
        {
            public AudioSource Source;
            public int LandmarkIndex = -1;
            public float TimeLeft;
        }

        private readonly Voice[] voices = { new Voice(), new Voice() };
        private readonly AudioClip[] clips = new AudioClip[LandmarkCount];
        private readonly bool[] inside = new bool[LandmarkCount];
        private readonly float[] cooldown = new float[LandmarkCount];
        private bool ready;
        private int phraseCount;

        public void Configure(RaceTrack track)
        {
            var gates = track.Gates;
            if (track.Index == 3)
            {
                landmarks[0] = new Landmark("canyon-pennant",
                    gates[0].Position + gates[0].Right * 3.4f + Vector3.up * 3f, 7.6f, .32f);
                landmarks[1] = new Landmark("canyon-crosswind",
                    gates[1].Position + gates[1].Right * 4.2f + Vector3.up * 2.8f, 10.5f, .42f);
                landmarks[2] = new Landmark("canyon-rotor",
                    gates[2].Position - gates[2].Right * 8f + Vector3.up * 4.4f, 13f, .48f);
                landmarks[3] = new Landmark("canyon-lee",
                    gates[3].Position + gates[3].Right * 4.5f + Vector3.up * 1.1f, 8.5f, .25f);
                return;
            }
            landmarks[0] = new Landmark("arch-gust", gates[0].Position + Vector3.up * 2.6f, 6.5f, .28f);
            landmarks[1] = new Landmark(track.Index == 1 ? "tide-bell" : "flag-cloth",
                gates[1].Position + gates[1].Right * 3.6f + Vector3.up * 2.7f, 7.5f, .33f);
            landmarks[2] = new Landmark(track.Index == 2 ? "crystal-ringing" : "ridge-birds",
                gates[2].Position + gates[2].Right * 3.4f + Vector3.up * 4f, 10f, .27f);
            landmarks[3] = new Landmark("cliff-cascade", gates[3].Position + gates[3].Right * 4.8f - Vector3.up * 1.4f, 10f, .29f);
        }

        public void Tick(Vector3 position, float dt, bool audible, float ambienceVolume)
        {
            if (!Application.isPlaying || !audible || !isActiveAndEnabled || AudioListener.volume <= 0
                || !float.IsFinite(ambienceVolume) || ambienceVolume <= 0)
            {
                StopVoices();
                return;
            }
            if (!float.IsFinite(position.sqrMagnitude) || !float.IsFinite(dt) || dt <= 0) return;

            EnsureVoices();
            float step = Mathf.Min(.1f, dt);
            float volume = Mathf.Clamp01(ambienceVolume);
            foreach (var voice in voices) UpdateVoice(voice, position, step, volume);

            for (int i = 0; i < landmarks.Length; i++)
            {
                cooldown[i] = Mathf.Max(0, cooldown[i] - step);
                var landmark = landmarks[i];
                float distance = PlanarDistance(position, landmark.Position);
                if (inside[i])
                {
                    if (distance > landmark.Radius + ExitMargin) inside[i] = false;
                    continue;
                }
                if (distance > landmark.Radius) continue;
                inside[i] = true;
                if (cooldown[i] <= 0 && StartPhrase(i)) cooldown[i] = RepeatDelay;
            }
        }

        public void Silence()
        {
            StopVoices();
            for (int i = 0; i < inside.Length; i++)
            {
                inside[i] = false;
                cooldown[i] = 0;
            }
        }

        private void OnDisable() => Silence();

        private void EnsureVoices()
        {
            if (ready) return;
            for (int i = 0; i < clips.Length; i++)
                clips[i] = Resources.Load<AudioClip>("Audio/race-ambience-" + landmarks[i].ClipName);
            for (int i = 0; i < voices.Length; i++)
            {
                var holder = new GameObject("Cloud Circuit / landmark voice " + (i + 1));
                holder.transform.SetParent(transform, false);
                var source = holder.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = false;
                source.spatialBlend = .86f;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.minDistance = 4.5f;
                source.dopplerLevel = 0;
                source.priority = 154;
                source.volume = 0;
                voices[i].Source = source;
            }
            ready = true;
        }

        private bool StartPhrase(int landmarkIndex)
        {
            var clip = clips[landmarkIndex];
            if (!clip) return false;
            foreach (var voice in voices)
            {
                if (voice.LandmarkIndex >= 0) continue;
                var landmark = landmarks[landmarkIndex];
                var source = voice.Source;
                source.transform.position = landmark.Position;
                source.maxDistance = landmark.Radius + ListenerReach;
                source.clip = clip;
                source.pitch = .97f + .03f * phraseCount;
                phraseCount = (phraseCount + 1) % 3;
                source.volume = 0;
                voice.LandmarkIndex = landmarkIndex;
                voice.TimeLeft = clip.length / source.pitch;
                source.Play();
                return true;
            }
            return false;
        }

        private void UpdateVoice(Voice voice, Vector3 position, float step, float volume)
        {
            if (voice.LandmarkIndex < 0) return;
            var landmark = landmarks[voice.LandmarkIndex];
            float distance = PlanarDistance(position, landmark.Position);
            voice.TimeLeft -= step;
            float reach = landmark.Radius + 4;
            if (voice.TimeLeft <= 0 || distance > reach)
            {
                StopVoice(voice);
                return;
            }
            float falloff = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(landmark.Radius * .55f, reach, distance));
            float target = volume * landmark.Gain * falloff;
            voice.Source.volume = Mathf.Lerp(voice.Source.volume, target, 1 - Mathf.Exp(-step * 16));
        }

        private void StopVoices()
        {
            foreach (var voice in voices) StopVoice(voice);
        }

        private static void StopVoice(Voice voice)
        {
            if (voice.LandmarkIndex < 0) return;
            voice.Source.Stop();
            voice.Source.volume = 0;
            voice.LandmarkIndex = -1;
            voice.TimeLeft = 0;
        }

        private static float PlanarDistance(Vector3 a, Vector3 b)
        {
            float x = a.x - b.x, z = a.z - b.z;
            return Mathf.Sqrt(x * x + z * z);
        }
    }
}
