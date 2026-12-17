using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class AcademyAudio
    {
        private sealed class RegionScoreVoice
        {
            public int Region = -1;
            public float Weight;
            public bool Playing;
            public bool HoldsResource;
            public AudioSource Source;
            public ResourceRequest Pending;
        }

        private readonly RegionScoreVoice[] regionalVoices = { new(), new() };
        private static int[] regionClipUsers;
        private int regionalDestination = -1;
        private bool regionLocated, regionWasWilderness;
        private Vector3 regionLastPosition;

        private void TickRegionalScore(Vector3 position, bool wilderness, bool foreground, float dt)
        {
            if (!float.IsFinite(position.sqrMagnitude)) return;
            if (!regionLocated || regionWasWilderness != wilderness || (position - regionLastPosition).sqrMagnitude > .36f)
            {
                regionalDestination = FindMusicRegion(position, wilderness, regionalDestination);
                regionWasWilderness = wilderness;
                regionLastPosition = position;
                regionLocated = true;
            }

            RegionScoreVoice selected = null;
            RegionScoreVoice available = null;
            foreach (var voice in regionalVoices)
            {
                if (voice.Pending != null && voice.Pending.isDone)
                {
                    voice.Source.clip = voice.Pending.asset as AudioClip;
                    voice.Pending = null;
                }
                if (voice.Region == regionalDestination && regionalDestination >= 0) selected = voice;
                if (voice.Weight == 0 && voice.Pending == null) available = voice;
            }
            if (regionalDestination >= 0 && selected == null && available != null && foreground &&
                musicGain > 0 && AudioListener.volume > 0)
            {
                selected = available;
                if (!selected.Source) selected.Source = CreateScoreSource(null);
                ReleaseRegionClip(selected);
                selected.Region = regionalDestination;
                selected.Playing = false;
                selected.Source.volume = 0f;
                string path = RegionBeds[regionalDestination].ScorePath;
                if (Application.isPlaying)
                {
                    regionClipUsers ??= new int[RegionBeds.Length];
                    regionClipUsers[regionalDestination]++;
                    selected.HoldsResource = true;
                    selected.Pending = Resources.LoadAsync<AudioClip>(path);
                }
                else selected.Source.clip = Resources.Load<AudioClip>(path);
            }
            foreach (var voice in regionalVoices)
            {
                // Rapid portal hops wait for a quiet voice before replacing any playing clip.
                bool ready = voice == selected && voice.Source && voice.Source.clip;
                voice.Weight = Mathf.MoveTowards(voice.Weight, ready ? 1f : 0f, dt / ExplorationFadeSeconds);
            }
        }

        private static void ReleaseRegionClip(RegionScoreVoice voice)
        {
            int previous = voice.Region;
            if (previous < 0) return;
            var clip = voice.Source ? voice.Source.clip : null;
            if (voice.Source)
            {
                if (Application.isPlaying) voice.Source.Stop();
                voice.Source.clip = null;
            }
            if (voice.HoldsResource && --regionClipUsers[previous] == 0 && Application.isPlaying)
            {
                if (clip) Resources.UnloadAsset(clip);
                else if (voice.Pending != null)
                {
                    // A scene may close while a browser audio asset is decoding. Recheck ownership
                    // when the request finishes in case the next scene already uses the same island.
                    var pending = voice.Pending;
                    pending.completed += _ => {
                        if (regionClipUsers[previous] == 0 && pending.asset) Resources.UnloadAsset(pending.asset);
                    };
                }
            }
            voice.Pending = null;
            voice.HoldsResource = false;
            voice.Region = -1;
        }

        private static int FindMusicRegion(Vector3 position, bool wilderness, int previous)
        {
            int result = -1;
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < RegionBeds.Length; i++)
            {
                var region = RegionBeds[i];
                if (region.ScorePath == null || region.Wilderness != wilderness) continue;
                float dx = position.x - region.Center.x;
                float dz = position.z - region.Center.z;
                float d = dx * dx + dz * dz;
                // Start the phrase on the last stretch of the causeway. A buffer keeps
                // a player walking back and forth on the threshold from pumping the music.
                float radius = region.Radius - (previous == i ? 1.5f : 3f);
                if (d <= radius * radius && d < nearest) { result = i; nearest = d; }
            }
            return result;
        }

        private float MixRegionalScore(float gain)
        {
            float sum = 0f;
            foreach (var voice in regionalVoices) sum += Mathf.SmoothStep(0, 1, voice.Weight);
            float budget = gain / Mathf.Max(1f, sum);
            foreach (var voice in regionalVoices)
                MixExplorationVoice(voice.Source, budget * Mathf.SmoothStep(0, 1, voice.Weight), ref voice.Playing);
            return gain * Mathf.Clamp01(1f - sum);
        }
    }
}
