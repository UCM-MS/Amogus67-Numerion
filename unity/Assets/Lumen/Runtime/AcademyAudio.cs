using System;
using UnityEngine;

namespace Lumen.Runtime
{
    /// <summary>Music, gameplay feedback and spatial ambience for the local player.</summary>
    public sealed partial class AcademyAudio : MonoBehaviour
    {
        private AudioSource music, battleMusic, effects;
        private const float MusicHeadroom = .72f;
        private const float StudyMusicLevel = .43f;
        private const float BattleMusicHeadroom = .82f;
        private float musicGain, musicLevel = 1, battleBlend;
        private bool battleTrackStarted;
        internal enum TravelSurface { Stone, Meadow, Causeway, Platform }
        private const int StepVariants = 3;
        private readonly AudioClip[,] travelSteps = new AudioClip[4, StepVariants];
        private readonly AudioClip[] travelLandings = new AudioClip[4];
        private AudioClip travelJump;
        private readonly RaycastHit[] groundHits = new RaycastHit[8];
        private AcademyFootstepCadence footsteps;
        private int stepVariant;
        public void Initialize(GameOptions options)
        {
            music = CreateScoreSource("Audio/numerion-academy-theme");
            battleMusic = CreateScoreSource("Audio/numerion-battle-theme");
            InitializeChronicleScore();
            effects = gameObject.AddComponent<AudioSource>();
            effects.playOnAwake = false;
            effects.spatialBlend = 0;
            InitializeGameplayCues();
            for (int surface = 0; surface < travelLandings.Length; surface++)
            {
                var kind = (TravelSurface)surface;
                for (int variant = 0; variant < StepVariants; variant++)
                    travelSteps[surface, variant] = Footstep(kind, variant, false);
                travelLandings[surface] = Footstep(kind, 1, true);
            }
            travelJump = Takeoff();
            InitializeSocialAudio();
            InitializeSoundscape(options);
            Apply(options);
            if (Application.isPlaying && music.clip) music.Play();
        }

        private AudioSource CreateScoreSource(string resource)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0;
            source.priority = 96;
            source.clip = Resources.Load<AudioClip>(resource);
            return source;
        }

        public void Apply(GameOptions options)
        {
            AudioListener.volume = options.MasterVolume;
            musicGain = options.MusicVolume * MusicHeadroom;
            MixScore();
            if (effects) effects.volume = options.EffectsVolume;
            ApplySoundscape(options);
        }
        /// <summary>One local player's real ground travel; shared room peers do not generate extra footsteps.</summary>
        public void TickWorld(Vector3 position, bool canMove, float dt, bool studying = false, bool battling = false, bool racing = false,
            bool inWilderness = false)
        {
            TickScore(studying, battling, racing, dt);
            TickActivityAudio(dt, canMove);
            TickSoundscape(position, canMove, dt, racing, inWilderness);
            bool audible = effects && effects.volume > 0 && AudioListener.volume > 0;
            if (!footsteps.Advance(position, canMove && audible && !racing, dt, Time.fixedDeltaTime)) return;
            if (!TryTravelSurface(position, out var surface)) return;
            int variant = stepVariant;
            stepVariant = (stepVariant + 1) % StepVariants;
            PlayGameplayCue(travelSteps[(int)surface, variant], surface == TravelSurface.Meadow ? .30f : .34f);
        }

        public void TravelJump() => PlayGameplayCue(travelJump, .20f);
        public void PreviewTravelSound() => PlayGameplayCue(travelSteps[(int)TravelSurface.Causeway, 0], .34f);

        public void TravelLand(Vector3 position, float speed)
        {
            if (!float.IsFinite(speed) || speed < 3.5f || !effects || effects.volume <= 0 || AudioListener.volume <= 0) return;
            if (TryTravelSurface(position, out var surface))
                PlayGameplayCue(travelLandings[(int)surface], Mathf.Lerp(.29f, .55f, Mathf.InverseLerp(3.5f, 10, speed)));
        }

        private bool TryTravelSurface(Vector3 position, out TravelSurface surface)
        {
            surface = TravelSurface.Stone;
            // The ray begins inside the actor's capsule. Unity normally omits that initial
            // overlap; explicit controller filtering also keeps nearby players out of the floor query.
            int count = Physics.RaycastNonAlloc(position + Vector3.up * .24f, Vector3.down, groundHits,
                .38f, ~0, QueryTriggerInteraction.Ignore);
            if (count == groundHits.Length) return false;
            Collider floor = null; float nearest = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                var hit = groundHits[i];
                if (!hit.collider || hit.collider is CharacterController || hit.normal.y < .6f) continue;
                float gap = position.y - hit.point.y;
                if (gap < -.10f || gap > .13f || hit.distance > nearest + .008f) continue;
                var hitSurface = SurfaceFor(hit.collider.name);
                // The bridge and the meadow overlap at a level seam. In the tie, the
                // visible deck is the ground the player perceives.
                if (floor && hit.distance >= nearest - .008f
                    && (surface == TravelSurface.Causeway || hitSurface != TravelSurface.Causeway)) continue;
                floor = hit.collider; nearest = hit.distance; surface = hitSurface;
            }
            return floor;
        }

        internal static TravelSurface SurfaceFor(string colliderName)
        {
            if (colliderName.StartsWith("Meadow", StringComparison.Ordinal)) return TravelSurface.Meadow;
            if (colliderName.StartsWith("Walkable stone causeway", StringComparison.Ordinal)
                || colliderName.StartsWith("Course approach", StringComparison.Ordinal)) return TravelSurface.Causeway;
            if (colliderName.StartsWith("Parkour checkpoint", StringComparison.Ordinal)) return TravelSurface.Platform;
            return TravelSurface.Stone;
        }

        private void TickScore(bool studying, bool battling, bool racing, float dt)
        {
            if (!float.IsFinite(dt) || dt <= 0) return;
            float step = Mathf.Min(dt, .1f);
            bool chronicle = !racing && ChronicleScoreActive;
            TickChronicleScore(chronicle, step);
            studying |= chronicle && chronicleQuestion;
            battling = battling && !chronicle && battleMusic && battleMusic.clip;
            if (battling && !battleTrackStarted)
            {
                battleTrackStarted = true;
                if (Application.isPlaying) battleMusic.Play();
            }
            battleBlend = Mathf.MoveTowards(battleBlend, battling ? 1 : 0, step * (battling ? 1.2f : .85f));
            float focusLevel = battling || chronicle ? .65f : StudyMusicLevel;
            float targetLevel = racing ? 0 : studying ? focusLevel : 1;
            musicLevel = Mathf.MoveTowards(musicLevel, targetLevel, step * (racing ? 4f : studying ? 1.45f : .65f));
            TickGestureDucking(step);
            MixScore();
            if (battleBlend <= 0 && battleTrackStarted)
            {
                battleTrackStarted = false;
                if (Application.isPlaying) battleMusic.Stop();
            }
        }

        private void MixScore()
        {
            float blend = Mathf.SmoothStep(0, 1, battleBlend);
            float chronicle = Mathf.SmoothStep(0, 1, chronicleBlend);
            float baseVolume = musicGain * musicLevel * gestureMusicGain;
            if (music) SetScoreVolume(music, baseVolume * (1 - blend) * (1 - chronicle));
            if (battleMusic) SetScoreVolume(battleMusic, baseVolume * blend * (1 - chronicle) * BattleMusicHeadroom);
            MixChronicleScore(baseVolume * chronicle);
        }

        private static void SetScoreVolume(AudioSource source, float volume)
        {
            if (!Mathf.Approximately(source.volume, volume)) source.volume = volume;
        }

        private static AudioClip Footstep(TravelSurface surface, int variant, bool landing)
        {
            bool grass = surface == TravelSurface.Meadow;
            bool resonant = surface is TravelSurface.Causeway or TravelSurface.Platform;
            uint noise = (uint)(1731 + variant * 7919 + (int)surface * 103 + (landing ? 313 : 0));
            double low = 0;
            double duration = landing ? .23 : grass || resonant ? .17 : .12;
            double bodyHz = (grass ? 91 : surface == TravelSurface.Platform ? 196 : 112) + 7 * variant;
            return Make("Numerion / " + surface + (landing ? " landing" : " step " + variant), (float)duration, (t, length) => {
                noise = unchecked(noise * 1664525u + 1013904223u);
                double white = (noise >> 8) / 8388607.5 - 1;
                low = low * .66 + white * .34;
                double grit = (white - low) * (grass ? .28 : .17) + low * .19;
                double body = Math.Sin(2 * Math.PI * bodyHz * t) * Math.Exp(-t * (landing ? 22 : 44));
                double heel = Math.Exp(-t * (grass ? 25 : 53));
                double toe = t < .032 ? 0 : Math.Sin(Math.PI * Math.Min(1, (t - .032) / .035)) * .28;
                double ring = resonant ? Math.Sin(2 * Math.PI * bodyHz * 2.67 * t) * Math.Exp(-t * 37) * .075 : 0;
                double fade = Math.Min(1, t / .004) * Math.Min(1, (length - t) / .016);
                return (float)(fade * (grit * (heel + toe) + body * (landing ? .22 : .14) + ring));
            });
        }

        private static AudioClip Takeoff()
        {
            uint seed = 572371;
            double low = 0;
            return Make("Numerion / takeoff", .17f, (t, length) =>
            {
                seed = unchecked(seed * 1664525u + 1013904223u);
                double white = (seed >> 8) / 8388607.5 - 1;
                low = low * .76 + white * .24;
                double phase = 2 * Math.PI * (118 * t + 470 * t * t);
                double envelope = Math.Sin(Math.PI * t / length) * Math.Exp(-t * 8);
                return (float)(envelope * (low * .28 + Math.Sin(phase) * .09));
            });
        }
        private static AudioClip Make(string name, float seconds, Func<double,double,float> sample)
        {
            const int rate = 22050; var data = new float[(int)(seconds * rate)];
            for (int i = 0; i < data.Length; i++) data[i] = sample(i / (double)rate, seconds);
            var clip = AudioClip.Create(name, data.Length, 1, rate, false); clip.SetData(data, 0); return clip;
        }
        private void OnDestroy()
        {
            if (Application.isPlaying)
            {
                if (music) music.Stop();
                if (battleMusic) battleMusic.Stop();
                StopChronicleScore();
            }
            ReleaseActivityAudio();
            ReleaseSocialAudio();
            ReleaseSoundscape();
            ReleasePrologueSounds();
            foreach (AudioClip clip in travelSteps) ReleaseTravelClip(clip);
            foreach (var clip in travelLandings) ReleaseTravelClip(clip);
            ReleaseTravelClip(travelJump);
        }

        private static void ReleaseTravelClip(AudioClip clip)
        {
            if (!clip) return;
            if (Application.isPlaying) Destroy(clip); else DestroyImmediate(clip);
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
