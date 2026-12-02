using System;
using UnityEngine;

namespace Lumen.Runtime
{
    /// <summary>Original synthesized ambient score and soft interface cues; no downloaded audio.</summary>
    public sealed partial class AcademyAudio : MonoBehaviour
    {
        private AudioSource music, effects;
        private static readonly double[] Notes = { 440, 554.365, 659.255, 880, 659.255, 554.365, 493.883, 659.255 };
        private AudioClip ambience, click, correct, incorrect;
        private AudioClip stoneLeft, stoneRight, grassLeft, grassRight;
        private AudioClip[] gestureSounds;
        private readonly RaycastHit[] groundHits = new RaycastHit[8];
        private AcademyFootstepCadence footsteps;
        private bool rightFoot;
        public void Initialize(GameOptions options)
        {
            music = gameObject.AddComponent<AudioSource>(); music.loop = true; music.spatialBlend = 0;
            effects = gameObject.AddComponent<AudioSource>(); effects.spatialBlend = 0;
            ambience = Make("LUMEN / discovery ambience", 12, (t, duration) => {
                double envelope = Math.Pow(Math.Sin(Math.PI * t / duration), 2);
                double pad = Math.Sin(2 * Math.PI * 146.832 * t) + .6 * Math.Sin(2 * Math.PI * 220 * t) + .45 * Math.Sin(2 * Math.PI * 293.665 * t);
                int beat = (int)(t * 2) % 8; 
                double pulse = (t * 2) % 1; double bell = Math.Sin(2 * Math.PI * Notes[beat] * t) * Math.Exp(-pulse * 7) * .16;
                return (float)(envelope * (.025 * pad + bell * .13));
            });
            click = Tone("LUMEN / tap", .075f, 660, 880);
            correct = Tone("LUMEN / insight", .6f, 523.25f, 783.99f);
            incorrect = Tone("LUMEN / reflection", .28f, 261.63f, 220);
            stoneLeft = Footstep("Numerion / stone left", false, 0);
            stoneRight = Footstep("Numerion / stone right", false, 1);
            grassLeft = Footstep("Numerion / meadow left", true, 0);
            grassRight = Footstep("Numerion / meadow right", true, 1);
            gestureSounds = new AudioClip[LumenEmotes.Ids.Length];
            for (int i = 0; i < gestureSounds.Length; i++) gestureSounds[i] = Resources.Load<AudioClip>("Audio/emote-" + LumenEmotes.Ids[i]);
            InitializeSoundscape(options);
            music.clip = ambience; Apply(options); music.Play();
        }
        public void Apply(GameOptions options) { AudioListener.volume = options.MasterVolume; if (music) music.volume = options.MusicVolume; if (effects) effects.volume = options.EffectsVolume; ApplySoundscape(options); }
        public void Click() { if (effects && click) effects.PlayOneShot(click, .25f); }
        public void Answer(bool success) { if (effects) effects.PlayOneShot(success ? correct : incorrect, .4f); }
        public void PlayEmote(string id)
        {
            if (!effects || effects.volume <= 0 || AudioListener.volume <= 0 || gestureSounds == null) return;
            int index = Array.IndexOf(LumenEmotes.Ids, id);
            if (index >= 0 && gestureSounds[index]) effects.PlayOneShot(gestureSounds[index], .40f);
        }

        /// <summary>One local player's real ground travel; shared room peers do not generate extra footsteps.</summary>
        public void TickWorld(Vector3 position, bool canMove, float dt)
        {
            TickSoundscape(canMove,dt);
            bool audible = effects && effects.volume > 0 && AudioListener.volume > 0;
            if (!footsteps.Advance(position, canMove && audible, dt, Time.fixedDeltaTime)) return;
            // The ray begins inside the actor's capsule. Unity normally omits that initial
            // overlap; explicit controller filtering also keeps nearby players out of the floor query.
            int count = Physics.RaycastNonAlloc(position + Vector3.up * .24f, Vector3.down, groundHits,
                .38f, ~0, QueryTriggerInteraction.Ignore);
            if (count == groundHits.Length) return; // A crowded query fails quietly.
            Collider floor = null; float nearest = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                var hit = groundHits[i];
                if (!hit.collider || hit.collider is CharacterController || hit.normal.y < .6f) continue;
                float gap = position.y - hit.point.y;
                if (gap < -.10f || gap > .13f || hit.distance >= nearest) continue;
                floor = hit.collider; nearest = hit.distance;
            }
            if (!floor) return;
            bool grass = floor.name.IndexOf("Meadow", StringComparison.OrdinalIgnoreCase) >= 0;
            AudioClip clip = grass ? (rightFoot ? grassRight : grassLeft) : (rightFoot ? stoneRight : stoneLeft);
            rightFoot = !rightFoot;
            if (clip) effects.PlayOneShot(clip, grass ? .14f : .17f);
        }

        private static AudioClip Footstep(string name, bool grass, int variant)
        {
            // Fixed seed and short filtered noise create an original soft brush/thud,
            // rather than the pitched interface bell. Synthesis happens only at initialization.
            uint noise = (uint)(1731 + variant * 7919 + (grass ? 103 : 0));
            double filtered = 0;
            return Make(name, grass ? .14f : .105f, (t, length) => {
                noise = unchecked(noise * 1664525u + 1013904223u);
                double white = (noise >> 8) / 8388607.5 - 1;
                filtered = filtered * (grass ? .64 : .37) + white * (grass ? .36 : .63);
                double attack = 1 - Math.Exp(-t * 700);
                double decay = Math.Exp(-t * (grass ? 34 : 49));
                double body = Math.Sin(2 * Math.PI * (variant == 0 ? 112 : 124) * t) * Math.Exp(-t * 68);
                double fade = Math.Max(0, 1 - t / length);
                return (float)(attack * fade * (filtered * decay * (grass ? .24 : .19) + body * .11));
            });
        }
        private static AudioClip Tone(string name, float seconds, float first, float second) => Make(name, seconds, (t, length) => {
            double phase = t / length; double f = phase < .45 ? first : second;
            return (float)(Math.Sin(2 * Math.PI * f * t) * Math.Sin(Math.PI * phase) * Math.Exp(-phase * 2) * .2);
        });
        private static AudioClip Make(string name, float seconds, Func<double,double,float> sample)
        {
            const int rate = 22050; var data = new float[(int)(seconds * rate)];
            for (int i = 0; i < data.Length; i++) data[i] = sample(i / (double)rate, seconds);
            var clip = AudioClip.Create(name, data.Length, 1, rate, false); clip.SetData(data, 0); return clip;
        }
        private void OnDestroy()
        {
            ReleaseSoundscape();
            foreach (var clip in new[] { ambience, click, correct, incorrect, stoneLeft, stoneRight, grassLeft, grassRight })
                if (clip) { if (Application.isPlaying) Destroy(clip); else DestroyImmediate(clip); }
        }
    }

    /// <summary>Distance-led cadence. A candidate is consumed even without a floor, so airtime cannot queue a burst.</summary>
    internal struct AcademyFootstepCadence
    {
        private Vector3 previous;
        private bool positioned;
        private float distance, elapsed, quiet;

        public bool Advance(Vector3 position, bool canMove, float dt, float simulationStep = 1f / 60)
        {
            bool finite = float.IsFinite(position.x) && float.IsFinite(position.y) && float.IsFinite(position.z);
            if (!finite) { positioned = false; distance = elapsed = quiet = 0; return false; }
            if (!positioned || !canMove || !float.IsFinite(dt) || dt <= 0 || dt > .25f)
            { previous = position; positioned = true; distance = elapsed = quiet = 0; return false; }
            Vector3 delta = position - previous; previous = position;
            float horizontal = new Vector2(delta.x, delta.z).magnitude;
            elapsed = Mathf.Min(1, elapsed + dt);
            // Unlocked rendering may sample the same fixed movement several times. Use
            // at least one simulation step when rejecting jumps or implausible speeds.
            float window = Mathf.Max(dt, float.IsFinite(simulationStep) ? Mathf.Clamp(simulationStep, .01f, .05f) : 1f / 60);
            if (horizontal >= 2 || horizontal / window > 11 || Mathf.Abs(delta.y) / window > 1.2f)
            { distance = quiet = 0; return false; }
            if (horizontal < .0001f)
            {
                quiet += dt;
                if (quiet > .18f) distance = 0;
                return false;
            }
            quiet = 0; distance += horizontal;
            if (distance < 1.75f || elapsed < .24f) return false;
            // At most one candidate per frame. Sprinting changes cadence through real travel.
            distance = Mathf.Min(distance - 1.75f, .25f); elapsed = 0; return true;
        }
    }
}
