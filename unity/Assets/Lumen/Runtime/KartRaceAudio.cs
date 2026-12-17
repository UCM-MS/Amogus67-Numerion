using System;
using System.Collections.Generic;
using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    internal enum KartRaceCue
    {
        Countdown, Go, Gate, Lap, Turbo, Reset, Finish, Shift, Position, ItemPickup, ItemUse,
        Shield, TrapDrop, ShieldBlock, TrapHit, Pulse, Bump, Magnet, Grip, PulseHit, MagnetStolen,
        Spring, DoubleShield, RampLaunch, RampBoost, RampLand, TrackObstacle, DriftReady, DriftRelease, FinalLap, LicenceUp
    }

    /// <summary>Local kart mix. Sources and original PCM clips are created once, on the first drive.</summary>
    public sealed class KartRaceAudio : MonoBehaviour
    {
        private const int Rate = 22050;
        private const float Tau = 2 * Mathf.PI;
        private static readonly float[] ShiftAt = { 4.4f, 8.1f, 11.8f };
        private readonly AudioClip[] cues = new AudioClip[(int)KartRaceCue.LicenceUp + 1];
        private readonly AudioClip[,] engineLoops = new AudioClip[KartCatalog.Count, 2];
        private readonly AudioClip[] previews = new AudioClip[KartCatalog.Count];
        private readonly List<AudioClip> generatedClips = new();
        private AudioClip roadLoop, windLoop;
        private AudioSource lowEngine, highEngine, tires, air, cue, preview, nearbyCue;
        private float rpm, engineGain, tireGain, airGain, shiftUntil;
        private float nearbyCueGain, nearbyCueUntil;
        private int gear, engineIndex;

        internal void ConfigureEngine(int index)
        {
            BuildVoices();
            engineIndex = KartCatalog.Get(index).Index;
            Stop(lowEngine); Stop(highEngine);
            if (!engineLoops[engineIndex, 0])
            {
                int selected = engineIndex;
                string label = KartCatalog.Get(selected).Name;
                engineLoops[selected, 0] = MakeClip(label + " / motor", 2, (t, p) => EngineWave(selected, false, t, p));
                engineLoops[selected, 1] = MakeClip(label + " / otáčky", 2, (t, p) => EngineWave(selected, true, t, p));
            }
            lowEngine.clip = engineLoops[engineIndex, 0];
            highEngine.clip = engineLoops[engineIndex, 1];
            ResetDrive();
        }

        internal void Preview(int index, float effects)
        {
            if (!Application.isPlaying || !Application.isFocused || effects <= 0 || AudioListener.volume <= 0) return;
            BuildVoices();
            index = KartCatalog.Get(index).Index;
            if (!previews[index])
            {
                int selected = index;
                previews[index] = MakeClip(KartCatalog.Get(index).Name + " / štart", .9f, (t, p) =>
                {
                    float phaseTime = t * (.78f + .62f * p);
                    float ramp = Mathf.Sin(Mathf.PI * p);
                    return ramp * (.64f * EngineWave(selected, false, phaseTime, p) + .32f * EngineWave(selected, true, phaseTime, p));
                });
            }
            StopPreview();
            preview.clip = previews[index];
            preview.volume = effects * .54f;
            preview.Play();
        }

        internal void StopPreview() => Stop(preview);

        internal void Tick(float dt, bool audible, float speed, float throttle, bool boost, bool drift, bool offRoad,
            float effects, float ambience)
        {
            if (!Application.isPlaying || !audible || AudioListener.volume <= 0 || (effects <= 0 && ambience <= 0))
            {
                Silence();
                return;
            }
            BuildVoices();
            dt = Mathf.Clamp(dt, 0, .08f);
            speed = Mathf.Abs(speed);
            int previousGear = gear;
            bool electric = engineIndex == 3;
            if (!electric && gear < ShiftAt.Length && speed > ShiftAt[gear] + .22f) gear++;
            else if (!electric && gear > 0 && speed < ShiftAt[gear - 1] - .35f) gear--;
            shiftUntil = Mathf.Max(0, shiftUntil - dt);
            if (gear != previousGear)
            {
                shiftUntil = .12f;
                Play(KartRaceCue.Shift, effects);
            }

            float lower = gear == 0 ? 0 : ShiftAt[gear - 1] * .82f;
            float upper = !electric && gear < ShiftAt.Length ? ShiftAt[gear] : 17.5f;
            float driven = Mathf.InverseLerp(lower, upper, speed);
            float targetRpm = Mathf.Clamp01(Mathf.Max(driven * .84f + .12f, throttle * (speed < 1 ? .64f : .31f))
                + (boost ? .18f : 0) - shiftUntil * 1.45f);
            rpm = Follow(rpm, targetRpm, dt, 13);
            engineGain = Follow(engineGain, .15f + throttle * .19f + (boost ? .07f : 0), dt, 11);
            tireGain = Follow(tireGain, Mathf.InverseLerp(.7f, 12f, speed) * (drift ? .47f : offRoad ? .30f : .15f), dt, 18);
            airGain = Follow(airGain, .055f + Mathf.InverseLerp(0, 17f, speed) * .23f + (boost ? .10f : 0), dt, 5);

            MixLoop(lowEngine, effects * engineGain * Mathf.Lerp(1, .51f, rpm), Mathf.Lerp(.73f, 1.58f, rpm));
            MixLoop(highEngine, effects * engineGain * Mathf.Lerp(.16f, .91f, rpm), Mathf.Lerp(.76f, 1.54f, rpm));
            MixLoop(tires, effects * tireGain, drift ? 1.44f : offRoad ? .72f : Mathf.Lerp(.70f, 1.12f, driven));
            MixLoop(air, ambience * airGain, 1 + (boost ? .10f : 0));
            cue.volume = effects * .57f;
            nearbyCue.volume = effects * nearbyCueGain;
            if (effects <= 0)
            {
                Stop(cue);
                Stop(nearbyCue);
            }
        }

        internal void Play(KartRaceCue kind, float effects)
        {
            if (!Application.isPlaying || !isActiveAndEnabled || !Application.isFocused || effects <= 0 || AudioListener.volume <= 0) return;
            BuildVoices();
            if (kind is KartRaceCue.TrapHit or KartRaceCue.PulseHit or KartRaceCue.ShieldBlock
                or KartRaceCue.MagnetStolen or KartRaceCue.TrackObstacle or KartRaceCue.RampLand)
            {
                Stop(nearbyCue);
                nearbyCueUntil = Time.unscaledTime + .20f;
            }
            cue.volume = effects * .57f;
            cue.PlayOneShot(cues[(int)kind]);
        }

        internal void PlayNearby(KartRaceCue kind, float effects, float distanceSquared)
        {
            const float range = 16;
            if (!Application.isPlaying || !isActiveAndEnabled || !Application.isFocused || effects <= 0 || AudioListener.volume <= 0
                || !float.IsFinite(distanceSquared) || distanceSquared < 0 || distanceSquared >= range * range
                || Time.unscaledTime < nearbyCueUntil) return;

            BuildVoices();
            float proximity = 1 - Mathf.Sqrt(distanceSquared) / range;
            float gain = .32f * proximity * proximity;
            if (gain < .012f || (nearbyCue.isPlaying && gain <= nearbyCueGain)) return;

            Stop(nearbyCue);
            nearbyCueGain = gain;
            nearbyCueUntil = Time.unscaledTime + .12f;
            nearbyCue.clip = cues[(int)kind];
            nearbyCue.volume = effects * gain;
            nearbyCue.Play();
        }

        internal void ResetDrive()
        {
            rpm = engineGain = tireGain = airGain = shiftUntil = 0;
            gear = 0;
        }

        internal void Silence()
        {
            if (!lowEngine) return;
            Stop(lowEngine); Stop(highEngine); Stop(tires); Stop(air); Stop(cue); Stop(nearbyCue); StopPreview();
            nearbyCueGain = nearbyCueUntil = 0;
        }

        private void OnDisable() => Silence();
        private void OnApplicationFocus(bool focused) { if (!focused) Silence(); }

        private void OnDestroy()
        {
            foreach (var clip in generatedClips)
            {
                if (Application.isPlaying) Destroy(clip); else DestroyImmediate(clip);
            }
        }

        private void BuildVoices()
        {
            if (lowEngine) return;
            lowEngine = Voice("Kart / exhaust", true, 82, null);
            highEngine = Voice("Kart / intake", true, 88, null);
            preview = Voice("Kart / engine preview", false, 72, null);
            roadLoop = MakeClip("Cloud Circuit asphalt", 2, (t, p) =>
                Noise(p, 649, 452) * .12f + Noise(p, 2411, 97) * .17f + Noise(p, 9841, 145) * .10f
                + Mathf.Sin(Tau * t * 119) * (.024f + .022f * Noise(p, 7, 32)));
            windLoop = MakeClip("Cloud Circuit wind", 3, (t, p) =>
                (Noise(p, 57, 888) * .28f + Noise(p, 517, 136) * .15f + Noise(p, 1831, 5) * .07f)
                * (.76f + .24f * Mathf.Sin(Tau * p)));
            tires = Voice("Kart / tires", true, 100, roadLoop);
            air = Voice("Kart / wake", true, 158, windLoop);
            cue = Voice("Kart / race cues", false, 72, null);
            nearbyCue = Voice("Kart / nearby item", false, 124, null);

            cues[(int)KartRaceCue.Countdown] = Resources.Load<AudioClip>("Audio/circuit-grid-latch");
            cues[(int)KartRaceCue.Go] = Resources.Load<AudioClip>("Audio/circuit-grid-launch");
            cues[(int)KartRaceCue.Gate] = Tone("Gate", .12f, 629, 185, .32f);
            cues[(int)KartRaceCue.Lap] = Tone("Lap", .31f, 535, 670, .39f);
            cues[(int)KartRaceCue.Reset] = Tone("Recovery", .28f, 385, -290, .31f);
            cues[(int)KartRaceCue.Finish] = Resources.Load<AudioClip>("Audio/circuit-photo-finish");
            cues[(int)KartRaceCue.LicenceUp] = Resources.Load<AudioClip>("Audio/circuit-licence-up");
            cues[(int)KartRaceCue.DriftReady] = Resources.Load<AudioClip>("Audio/circuit-drift-ready");
            cues[(int)KartRaceCue.DriftRelease] = Resources.Load<AudioClip>("Audio/circuit-drift-release");
            cues[(int)KartRaceCue.FinalLap] = Resources.Load<AudioClip>("Audio/circuit-final-lap");
            cues[(int)KartRaceCue.Shift] = MakeClip("Copperwing gear click", .10f, (t, p) =>
                (Noise(p, 223, 120) * .34f + Mathf.Sin(Tau * t * 147) * .12f) * Envelope(p, 7f));
            cues[(int)KartRaceCue.Position] = MakeClip("Cloud Circuit / passing wake", .33f, (t, p) =>
                (Noise(p, 521, 427) * .17f + Mathf.Sin(Tau * t * (143 - 71 * p)) * .14f)
                * Mathf.Sin(Mathf.PI * p));
            cues[(int)KartRaceCue.Bump] = Tone("Kart contact", .11f, 122, -82, .34f);
            cues[(int)KartRaceCue.ItemUse] = Tone("Pet activates item", .24f, 431, 290, .32f);
            cues[(int)KartRaceCue.ItemPickup] = Resources.Load<AudioClip>("Audio/circuit-item-box");
            cues[(int)KartRaceCue.Turbo] = Resources.Load<AudioClip>("Audio/circuit-item-turbo");
            cues[(int)KartRaceCue.Shield] = Resources.Load<AudioClip>("Audio/circuit-item-shield");
            cues[(int)KartRaceCue.DoubleShield] = Resources.Load<AudioClip>("Audio/circuit-item-double-shield");
            cues[(int)KartRaceCue.ShieldBlock] = Resources.Load<AudioClip>("Audio/circuit-item-deflect");
            cues[(int)KartRaceCue.TrapDrop] = Resources.Load<AudioClip>("Audio/circuit-item-trap");
            cues[(int)KartRaceCue.TrapHit] = Resources.Load<AudioClip>("Audio/circuit-item-snare");
            cues[(int)KartRaceCue.Pulse] = Resources.Load<AudioClip>("Audio/circuit-item-pulse");
            cues[(int)KartRaceCue.PulseHit] = Resources.Load<AudioClip>("Audio/circuit-item-pulse-hit");
            cues[(int)KartRaceCue.Magnet] = Resources.Load<AudioClip>("Audio/circuit-item-magnet");
            cues[(int)KartRaceCue.MagnetStolen] = Resources.Load<AudioClip>("Audio/circuit-item-stolen");
            cues[(int)KartRaceCue.Grip] = Resources.Load<AudioClip>("Audio/circuit-item-grip");
            cues[(int)KartRaceCue.Spring] = Resources.Load<AudioClip>("Audio/circuit-item-spring");
            cues[(int)KartRaceCue.RampLaunch] = Resources.Load<AudioClip>("Audio/circuit-item-ramp");
            cues[(int)KartRaceCue.RampBoost] = Resources.Load<AudioClip>("Audio/circuit-item-ramp-boost");
            cues[(int)KartRaceCue.RampLand] = Resources.Load<AudioClip>("Audio/circuit-item-land");
            cues[(int)KartRaceCue.TrackObstacle] = Resources.Load<AudioClip>("Audio/circuit-item-obstacle");
        }

        private static float EngineWave(int index, bool high, float time, float progress)
        {
            float clock = Tau * time;
            if (index == 1)
            {
                float pulse = clock * (high ? 168 : 84);
                float intake = Mathf.Sin(pulse) * .37f + Mathf.Sin(pulse * 3 + .6f) * .15f + Mathf.Sin(pulse * 5) * .08f;
                return (.73f + .19f * Mathf.Sin(clock * 7)) * intake + Noise(progress, 1221, 131) * .062f;
            }
            if (index == 2)
            {
                float pulse = clock * (high ? 69 : 34.5f);
                float rumble = Mathf.Sin(pulse) * .46f + Mathf.Sin(pulse * 2 + .2f) * .24f + Mathf.Sin(pulse * 4) * .075f;
                return (.78f + .17f * Mathf.Cos(clock * 3.5f)) * rumble + Noise(progress, 313, 177) * .13f;
            }
            if (index == 3)
            {
                float whine = clock * (high ? 300 : 150);
                float modulation = Mathf.Sin(clock * 18) * .25f;
                return .32f * Mathf.Sin(whine + modulation) + .12f * Mathf.Sin(whine * 2 + modulation)
                    + .054f * Mathf.Sin(clock * (high ? 312 : 75));
            }
            float cycle = clock * (high ? 94 : 47);
            float reed = Mathf.Sin(cycle) * (high ? .37f : .54f) + Mathf.Sin(2 * cycle + .35f) * (high ? .16f : .25f)
                + Mathf.Sin(3 * cycle + .55f) * (high ? .07f : .11f) + Mathf.Sin(4 * cycle) * .04f;
            return (.68f + .15f * Mathf.Sin(clock * (high ? 5.5f : 2.5f))) * reed
                + Noise(progress, high ? 1577 : 367, 32) * .065f;
        }

        private AudioSource Voice(string label, bool loop, int priority, AudioClip clip)
        {
            var holder = new GameObject(label);
            holder.transform.SetParent(transform, false);
            var source = holder.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            source.loop = loop;
            source.priority = priority;
            source.volume = 0;
            source.clip = clip;
            return source;
        }

        private static void MixLoop(AudioSource source, float gain, float pitch)
        {
            if (gain <= .001f || !source.clip) { Stop(source); return; }
            source.volume = gain;
            source.pitch = pitch;
            if (!source.isPlaying) source.Play();
        }

        private static void Stop(AudioSource source)
        {
            if (source && source.isPlaying) source.Stop();
        }

        private static float Follow(float previous, float target, float dt, float rate) =>
            Mathf.Lerp(previous, target, 1 - Mathf.Exp(-dt * rate));

        private AudioClip Tone(string name, float duration, float start, float sweep, float gain) =>
            MakeClip("Cloud Circuit / " + name, duration, (t, p) =>
            {
                float angle = Tau * t * (start + .5f * sweep * p);
                return gain * Envelope(p, 4f) * (Mathf.Sin(angle) + .19f * Mathf.Sin(2 * angle));
            });

        private static float Envelope(float progress, float decay) =>
            Mathf.Min(1, progress * 65) * Mathf.Exp(-progress * decay) * Mathf.Clamp01((1 - progress) * 12);

        private AudioClip MakeClip(string name, float seconds, Func<float, float, float> sample)
        {
            var data = new float[Mathf.RoundToInt(Rate * seconds)];
            for (int i = 0; i < data.Length; i++) data[i] = sample(i / (float)Rate, i / (float)data.Length);
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            generatedClips.Add(clip);
            return clip;
        }

        private static float Noise(float progress, int cells, uint seed)
        {
            float cursor = progress * cells;
            int cell = (int)cursor;
            float frac = cursor - cell;
            float weight = frac * frac * (3 - 2 * frac);
            return Mathf.LerpUnclamped(Hash(cell, seed), Hash((cell + 1) % cells, seed), weight);
        }

        private static float Hash(int cell, uint seed)
        {
            uint n = unchecked((uint)cell * 0x9e3779b9u + seed * 0x85ebca6bu);
            n = unchecked((n ^ (n >> 16)) * 0x7feb352du);
            n = unchecked((n ^ (n >> 15)) * 0x846ca68bu);
            return ((n ^ (n >> 16)) & 0xffffu) / 32767.5f - 1;
        }
    }
}
