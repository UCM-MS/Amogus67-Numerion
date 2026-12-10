using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class AcademyAudio
    {
        private AudioSource windBed, fountainBed, gardenBed, waterfallBed;
        private const float IslandFadeRadius = AcademyMapGeometry.SectionRadius + 7;
        private readonly AudioSource[] islandVoices = new AudioSource[2];
        private readonly int[] islandSlots = { -1, -1 };
        private readonly float[] islandLevels = new float[2];
        private AudioClip[] islandClips;
        private float soundscapeGain=.6f, duck=1;
        private float raceAmbience = 1, wildernessBlend;
        private int currentCascade;
        private float cascadeRefresh;
        public AudioSource WindBed=>windBed;
        public AudioSource FountainBed=>fountainBed;
        public AudioSource GardenBed=>gardenBed;
        public AudioSource WaterfallBed=>waterfallBed;
        private void InitializeSoundscape(GameOptions options)
        {
            windBed=EnvironmentSource("Air through the canopy","Audio/meadow-wind",Vector3.zero,false,1,80);
            fountainBed=EnvironmentSource("Courtyard water","Audio/fountain-stream",new Vector3(0,.8f,-3.5f),true,2.5f,25);
            gardenBed=EnvironmentSource("Rest-grove bird calls","Audio/garden-birds",AcademyWorld.PetRestGardenPosition+Vector3.up*3,true,3,29);
            currentCascade = 0;
            cascadeRefresh = 0;
            waterfallBed = EnvironmentSource("Island waterfall", "Audio/island-cascade",
                CascadeEmitter(0), true, 4, 26);
            islandClips = new AudioClip[RegionBeds.Length];
            for (int i = 0; i < islandClips.Length; i++)
                islandClips[i] = Resources.Load<AudioClip>("Audio/" + RegionBeds[i].Resource);
            for (int i = 0; i < islandVoices.Length; i++)
            {
                islandVoices[i] = EnvironmentSource("Regional bed " + (i + 1), null,
                    Vector3.zero, true, 8, IslandFadeRadius);
                islandVoices[i].spatialBlend = .55f;
            }
            InitializeAmbientDetails();
            InitializeBattleSounds();
            ApplySoundscape(options);
            foreach(var source in new[]{windBed,fountainBed,gardenBed,waterfallBed})if(source&&source.clip&&Application.isPlaying)source.Play();
        }
        private AudioSource EnvironmentSource(string title,string resource,Vector3 at,bool spatial,float near,float far)
        {
            var holder=new GameObject("Numerion ambience / "+title);holder.transform.SetParent(transform,false);
            holder.transform.position=at;var source=holder.AddComponent<AudioSource>();
            if (resource != null) source.clip = Resources.Load<AudioClip>(resource);
            source.loop=true;source.playOnAwake=false;
            source.spatialBlend=spatial?1:0;source.dopplerLevel=0;source.minDistance=near;source.maxDistance=far;
            source.rolloffMode=AudioRolloffMode.Linear;source.priority=180;source.reverbZoneMix=0;return source;
        }
        private void ApplySoundscape(GameOptions options)
        {
            soundscapeGain=Mathf.Clamp01(options?.AmbienceVolume??.6f);MixSoundscape();
            MixActivityAudio();
            ApplyBattleSounds(options);
        }
        private void TickSoundscape(Vector3 playerPosition, bool movingAllowed, float dt, bool racing, bool inWilderness)
        {
            if(!float.IsFinite(dt)||dt<=0)return;
            if (!inWilderness) SelectWaterfall(playerPosition, dt);
            float step = Mathf.Min(dt, .1f);
            BlendIslandAmbience(playerPosition, step, inWilderness);
            duck = Mathf.MoveTowards(duck, movingAllowed || racing ? 1 : .58f, step * 1.5f);
            raceAmbience = Mathf.MoveTowards(raceAmbience, racing ? 0 : 1, step * (racing ? 2.8f : 1.8f));
            wildernessBlend = Mathf.MoveTowards(wildernessBlend, inWilderness ? 1 : 0, step * 1.6f);
            TickAmbientDetails(playerPosition, movingAllowed && !racing, step, inWilderness);
            MixSoundscape();
        }

        private void BlendIslandAmbience(Vector3 position, float step, bool inWilderness)
        {
            if (islandClips == null || !float.IsFinite(position.sqrMagnitude)) return;
            int nearest = -1;
            float nearestSquared = float.PositiveInfinity;
            for (int i = 0; i < islandClips.Length; i++)
            {
                var bed = RegionBeds[i];
                if (bed.Wilderness != inWilderness || !islandClips[i]) continue;
                float distance = (bed.Center - position).sqrMagnitude;
                if (distance >= nearestSquared || distance >= bed.Radius * bed.Radius) continue;
                nearest = i;
                nearestSquared = distance;
            }

            int incoming = System.Array.IndexOf(islandSlots, nearest);
            if (nearest >= 0 && incoming < 0)
            {
                // A rapid third teleport waits for the quieter voice to fade before it is reused.
                int quiet = islandLevels[0] <= islandLevels[1] ? 0 : 1;
                if (islandLevels[quiet] == 0)
                {
                    var source = islandVoices[quiet];
                    source.transform.position = RegionBeds[nearest].Center + Vector3.up;
                    source.maxDistance = RegionBeds[nearest].Radius;
                    source.clip = islandClips[nearest];
                    source.volume = 0;
                    if (Application.isPlaying) source.Play();
                    islandSlots[quiet] = nearest;
                    incoming = quiet;
                }
            }

            float localLevel = nearest < 0 ? 0 : Mathf.SmoothStep(0, 1,
                Mathf.InverseLerp(RegionBeds[nearest].Radius, 8, Mathf.Sqrt(nearestSquared)));
            for (int i = 0; i < islandVoices.Length; i++)
            {
                float target = nearest >= 0 && i == incoming ? localLevel : 0;
                islandLevels[i] = Mathf.MoveTowards(islandLevels[i], target, step * 1.6f);
                if (islandSlots[i] < 0 || target > 0 || islandLevels[i] > 0) continue;
                islandVoices[i].Stop();
                islandVoices[i].clip = null;
                islandSlots[i] = -1;
            }
        }
        private static Vector3 CascadeEmitter(int index) => AcademyWorld.CascadeCrest(AcademyWorld.SectionPositions[index]) - Vector3.up * 2;

        private void SelectWaterfall(Vector3 playerPosition, float dt)
        {
            cascadeRefresh -= dt;
            if (!waterfallBed || cascadeRefresh > 0 || !float.IsFinite(playerPosition.sqrMagnitude)) return;
            cascadeRefresh = .25f;
            int closest = currentCascade;
            float nearest = (CascadeEmitter(closest) - playerPosition).sqrMagnitude;
            for (int i = 0; i < AcademyWorld.SectionPositions.Length; i++)
            {
                float distance = (CascadeEmitter(i) - playerPosition).sqrMagnitude;
                if (distance + 4 >= nearest) continue;
                closest = i;
                nearest = distance;
            }
            if (closest == currentCascade) return;
            currentCascade = closest;
            waterfallBed.transform.position = CascadeEmitter(closest);
        }
        private void MixSoundscape()
        {
            float islandPresence = Mathf.Max(islandLevels[0], islandLevels[1]);
            float gain = soundscapeGain * duck * raceAmbience * (1 - .68f * arenaAmbienceBlend);
            float campusGain = gain * (1 - wildernessBlend);
            if(windBed) SetScoreVolume(windBed, gain * Mathf.Lerp(Mathf.Lerp(.43f, .28f, islandPresence), .14f, wildernessBlend));
            if(fountainBed) SetScoreVolume(fountainBed, campusGain * .68f);
            if(gardenBed) SetScoreVolume(gardenBed, campusGain * .55f);
            if(waterfallBed) SetScoreVolume(waterfallBed, campusGain * .7f);
            if(detailVoice) SetScoreVolume(detailVoice, detailActive >= 0 ? gain * AmbientDetails[detailActive].Gain : 0);
            for (int i = 0; i < islandVoices.Length; i++)
            {
                int active = islandSlots[i];
                if (islandVoices[i])
                    SetScoreVolume(islandVoices[i], active < 0 ? 0 : gain * islandLevels[i] * RegionBeds[active].Gain);
            }
        }
        private void ReleaseSoundscape()
        {
            ReleaseBattleSounds();
            foreach(var source in new[]{windBed,fountainBed,gardenBed,waterfallBed,islandVoices[0],islandVoices[1],detailVoice})if(source)
            {source.Stop();if(Application.isPlaying)Destroy(source.gameObject);else DestroyImmediate(source.gameObject);}
            windBed=fountainBed=gardenBed=waterfallBed=null;
            islandClips = null;
            detailVoice = null;
            detailClips = null;
        }
    }
}
