#if UNITY_EDITOR
using System;
using System.Reflection;
using Lumen.Runtime;
using Lumen.World;
using UnityEngine;

namespace Lumen.Editor
{
    internal static class KartAudioValidation
    {
        public static void Run()
        {
            const BindingFlags instance = BindingFlags.Instance | BindingFlags.NonPublic;
            var fixture = new GameObject("Kart engine audio validation");
            try
            {
                var engine = fixture.AddComponent<KartRaceAudio>();
                var type = typeof(KartRaceAudio);
                var configure = type.GetMethod("ConfigureEngine", instance);
                var clips = (AudioClip[,])type.GetField("engineLoops", instance).GetValue(engine);
                double[] fundamentals = { 47, 84, 34.5, 150 };
                for (int index = 0; index < KartCatalog.Count; index++)
                {
                    configure.Invoke(engine, new object[] { index });
                    var low = ReadLoop(clips[index, 0]);
                    ReadLoop(clips[index, 1]);
                    int frequency = clips[index, 0].frequency;
                    double primary = FrequencyEnergy(low, frequency, fundamentals[index]);
                    for (int other = 0; other < fundamentals.Length; other++)
                    {
                        if (other != index && primary < FrequencyEnergy(low, frequency, fundamentals[other]) * 4)
                            throw new InvalidOperationException("Kart engine lacks its own fundamental: " + KartCatalog.Get(index).Name);
                    }
                    if (((AudioSource)type.GetField("lowEngine", instance).GetValue(engine)).clip != clips[index, 0])
                        throw new InvalidOperationException("Kart selection did not swap the actual engine source.");
                }
                configure.Invoke(engine, new object[] { 0 });
                if (fixture.GetComponentsInChildren<AudioSource>().Length != 7)
                    throw new InvalidOperationException("Kart selection and nearby item audio must reuse seven audio voices.");
                var cues = (AudioClip[])type.GetField("cues", instance).GetValue(engine);
                foreach (var cue in cues) ValidateCue(cue);
                string[] authored = { "grid-latch", "grid-launch", "drift-ready", "drift-release", "final-lap", "photo-finish", "licence-up" };
                foreach (string name in authored)
                {
                    var clip = Resources.Load<AudioClip>("Audio/circuit-" + name);
                    if (!clip || clip.frequency != 44100 || Array.IndexOf(cues, clip) < 0)
                        throw new InvalidOperationException("Missing authored circuit cue: " + name);
                }
                string[] itemNames = { "box", "turbo", "shield", "double-shield", "deflect", "trap", "snare", "pulse", "pulse-hit",
                    "magnet", "stolen", "grip", "spring", "ramp", "ramp-boost", "land", "obstacle" };
                foreach (string name in itemNames)
                {
                    var clip = Resources.Load<AudioClip>("Audio/circuit-item-" + name);
                    if (!clip || clip.frequency != 44100 || Array.IndexOf(cues, clip) < 0)
                        throw new InvalidOperationException("Missing race Foley recording: " + name);
                }
                ValidateRaceScores(fixture);
                Debug.Log("NUMERION_KART_AUDIO_PASSED: four engines, 17 item recordings and four synchronized arrangements with beat-aligned last laps and replay reset.");
            }
            finally { UnityEngine.Object.DestroyImmediate(fixture); }
        }

        private static void ValidateCue(AudioClip clip)
        {
            if (!clip || clip.channels != 1 || clip.length < .08f || clip.length >
                (clip.name == "circuit-licence-up" ? 1.9f : clip.name == "circuit-photo-finish" ? 1.4f : clip.name == "circuit-final-lap" ? .8f : .65f))
                throw new InvalidOperationException("Kart cue missing or outside the short mono format.");
            var samples = new float[clip.samples];
            if (!clip.GetData(samples, 0)) throw new InvalidOperationException("Unable to read kart cue PCM.");
            float peak = 0;
            foreach (float sample in samples)
            {
                if (!float.IsFinite(sample)) throw new InvalidOperationException("Kart cue PCM is not finite: " + clip.name);
                peak = Math.Max(peak, Math.Abs(sample));
            }
            if (peak < .10f || peak > .65f || Math.Abs(samples[0]) > .002f || Math.Abs(samples[^1]) > .002f)
                throw new InvalidOperationException("Kart cue falls outside its peak or edge bounds: " + clip.name);
        }

        private static void ValidateRaceScores(GameObject fixture)
        {
            var score = fixture.AddComponent<KartRaceScore>();
            string[] arrangements = { "grid", "horizon", "ridge", "canyon" };
            const BindingFlags field = BindingFlags.Instance | BindingFlags.NonPublic;
            var runtime = typeof(KartRaceScore);
            var advance = runtime.GetMethod("AdvanceFinalLap", field);
            var latched = runtime.GetField("finalLapLive", field);
            for (int i = 0; i < arrangements.Length; i++)
            {
                score.Begin(i);
                var stems = fixture.GetComponents<AudioSource>();
                var bed = Resources.Load<AudioClip>("Audio/numerion-race-" + arrangements[i]);
                var sprint = Resources.Load<AudioClip>("Audio/numerion-race-" + arrangements[i] + "-sprint");
                if (!bed || !sprint || stems.Length != 4 || stems[0].clip != bed || !stems[1].clip || stems[3].clip != sprint || bed == sprint)
                    throw new InvalidOperationException("Incorrect lap music on " + arrangements[i]);
                foreach (var stem in stems)
                    if (stem.clip && (!stem.loop || Math.Abs(stem.clip.length - bed.length) > .001 || stem.clip.frequency != bed.frequency))
                        throw new InvalidOperationException("Track stems do not share a sample clock: " + arrangements[i]);
                if (bed.samples != sprint.samples || bed.samples != stems[1].clip.samples)
                    throw new InvalidOperationException("Stem lengths differ in PCM samples: " + arrangements[i]);

                float pulse = (float)runtime.GetField("beatSeconds", field).GetValue(score);
                float lead = (float)runtime.GetField("leadIn", field).GetValue(score);
                advance.Invoke(score, new object[]{false, lead + 2.15f*pulse});
                advance.Invoke(score, new object[]{true, lead + 2.43f*pulse});
                if ((bool)latched.GetValue(score)) throw new InvalidOperationException("Sprint started between beats.");
                advance.Invoke(score, new object[]{true, lead + 3.02f*pulse});
                if (!(bool)latched.GetValue(score)) throw new InvalidOperationException("Confirmed lap missed the next beat.");
                score.End();
                if ((bool)latched.GetValue(score)) throw new InvalidOperationException("Final lap carried over after the finish.");
                foreach (var stem in stems)
                    if (stem.isPlaying || stem.volume != 0) throw new InvalidOperationException("Score audible after leaving race.");
            }
        }

        private static float[] ReadLoop(AudioClip clip)
        {
            if (!clip || clip.channels != 1 || Math.Abs(clip.length - 2) > .01)
                throw new InvalidOperationException("A kart engine loop has incorrect duration or format.");
            var samples = new float[clip.samples];
            if (!clip.GetData(samples, 0)) throw new InvalidOperationException("Unable to read kart PCM.");
            foreach (float sample in samples)
                if (!float.IsFinite(sample) || Math.Abs(sample) >= .95f)
                    throw new InvalidOperationException("Kart engine clip exceeds its headroom: " + clip.name);
            if (Math.Abs(samples[0] - samples[samples.Length - 1]) > .075f)
                throw new InvalidOperationException("Kart engine loop has a discontinuity: " + clip.name);
            return samples;
        }

        private static double FrequencyEnergy(float[] samples, int rate, double frequency)
        {
            double sin = 0, cos = 0;
            double step = 2 * Math.PI * frequency / rate;
            for (int index = 0; index < samples.Length; index++)
            {
                sin += samples[index] * Math.Sin(index * step);
                cos += samples[index] * Math.Cos(index * step);
            }
            return sin * sin + cos * cos;
        }
    }
}
#endif
