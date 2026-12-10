using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class AcademyAudio
    {
        private static readonly string[] ArenaAmbienceNames =
        {
            "arena-ambience-campus", "arena-ambience-tide", "arena-ambience-crystal"
        };
        private readonly AudioClip[] arenaAmbienceClips = new AudioClip[ArenaAmbienceNames.Length];
        private AudioClip arenaCount, arenaStart, arenaReload, arenaWin, arenaDraw, arenaLoss, arenaShieldBreak;
        private AudioClip wildCoopStep, wildCoopFinish;
        private AudioSource arenaAmbienceVoice, activityCueVoice;
        private int desiredArenaAmbience = -1, loadedArenaAmbience = -1;
        private float arenaAmbienceBlend, activityCueGain, nextWildCoopCue;
        private int activityCueImportance;

        public void SetArenaAmbience(int map)
        {
            desiredArenaAmbience = map >= 0 && map < ArenaAmbienceNames.Length ? map : -1;
        }

        public void ArenaCountdown(int count)
        {
            if (count < 1 || count > 3) return;
            PlayActivityCue(ref arenaCount, "arena-countdown", .36f, 1, 1 + (3 - count) * .085f);
        }

        public void ArenaRoundStart() => PlayActivityCue(ref arenaStart, "arena-round-start", .45f, 3);

        public void ArenaReload() => PlayActivityCue(ref arenaReload, "arena-reload", .39f, 1);

        public void ArenaShieldBreak(bool incoming) =>
            PlayActivityCue(ref arenaShieldBreak, "arena-shield-break", incoming ? .30f : .40f, 2, incoming ? .77f : 1.10f);

        public void ArenaRoundResult(int result)
        {
            if (result > 0) PlayActivityCue(ref arenaWin, "arena-round-win", .44f, 4);
            else if (result < 0) PlayActivityCue(ref arenaLoss, "arena-round-loss", .40f, 4);
            else PlayActivityCue(ref arenaDraw, "arena-round-draw", .41f, 4);
        }

        public void WildCoopProgress()
        {
            if (Time.unscaledTime < nextWildCoopCue) return;
            nextWildCoopCue = Time.unscaledTime + .36f;
            PlayActivityCue(ref wildCoopStep, "wild-coop-progress", .40f, 2);
        }

        public void WildCoopComplete() => PlayActivityCue(ref wildCoopFinish, "wild-coop-complete", .48f, 4);

        private void PlayActivityCue(ref AudioClip clip, string name, float gain, int importance, float pitch = 1)
        {
            if (!Application.isPlaying || !Application.isFocused || !effects
                || effects.volume <= 0 || AudioListener.volume <= 0) return;
            if (activityCueVoice && activityCueVoice.isPlaying && activityCueImportance > importance) return;
            if (!clip) clip = Resources.Load<AudioClip>("Audio/" + name);
            if (!clip) return;

            if (!activityCueVoice)
            {
                activityCueVoice = gameObject.AddComponent<AudioSource>();
                activityCueVoice.playOnAwake = false;
                activityCueVoice.priority = 64;
            }
            activityCueVoice.Stop();
            activityCueGain = gain;
            activityCueImportance = importance;
            activityCueVoice.pitch = pitch;
            activityCueVoice.clip = clip;
            activityCueVoice.volume = effects.volume * gain;
            activityCueVoice.Play();
        }

        private void TickActivityAudio(float dt, bool actionAllowed)
        {
            if (!Application.isPlaying || !float.IsFinite(dt) || dt <= 0) return;
            bool audible = Application.isFocused && soundscapeGain > 0 && AudioListener.volume > 0;
            bool matching = audible && desiredArenaAmbience >= 0 && desiredArenaAmbience == loadedArenaAmbience
                && arenaAmbienceVoice && arenaAmbienceVoice.clip;
            if (matching && !arenaAmbienceVoice.isPlaying) arenaAmbienceVoice.Play();
            float target = matching ? actionAllowed ? 1 : .30f : 0;
            arenaAmbienceBlend = Mathf.MoveTowards(arenaAmbienceBlend, target, Mathf.Min(.1f, dt) * (target > 0 ? 2.4f : 4));
            if (arenaAmbienceBlend == 0)
            {
                if (arenaAmbienceVoice && arenaAmbienceVoice.isPlaying) arenaAmbienceVoice.Stop();
                if (loadedArenaAmbience != desiredArenaAmbience)
                {
                    loadedArenaAmbience = desiredArenaAmbience;
                    if (audible && loadedArenaAmbience >= 0) StartArenaAmbience(loadedArenaAmbience);
                    else if (arenaAmbienceVoice) arenaAmbienceVoice.clip = null;
                }
                else if (audible && loadedArenaAmbience >= 0 && (!arenaAmbienceVoice || !arenaAmbienceVoice.clip))
                    StartArenaAmbience(loadedArenaAmbience);
            }
            MixActivityAudio();
        }

        private void StartArenaAmbience(int map)
        {
            var clip = arenaAmbienceClips[map];
            if (!clip) clip = arenaAmbienceClips[map] = Resources.Load<AudioClip>("Audio/" + ArenaAmbienceNames[map]);
            if (!clip) return;
            if (!arenaAmbienceVoice)
                arenaAmbienceVoice = EnvironmentSource("Arena map", null, Vector3.zero, false, 1, 1);
            arenaAmbienceVoice.clip = clip;
            arenaAmbienceVoice.volume = 0;
            arenaAmbienceVoice.Play();
        }

        private void MixActivityAudio()
        {
            if (arenaAmbienceVoice) SetScoreVolume(arenaAmbienceVoice, soundscapeGain * arenaAmbienceBlend * .58f);
            if (!activityCueVoice || !effects) return;
            activityCueVoice.volume = effects.volume * activityCueGain;
            if ((!Application.isFocused || effects.volume <= 0 || AudioListener.volume <= 0) && activityCueVoice.isPlaying)
                activityCueVoice.Stop();
        }

        private void ReleaseActivityAudio()
        {
            if (activityCueVoice) activityCueVoice.Stop();
            if (arenaAmbienceVoice) arenaAmbienceVoice.Stop();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (focused) return;
            ReleaseActivityAudio();
            StopRoomSocialAudio();
            StopEmotePreview();
            arenaAmbienceBlend = 0;
        }
    }
}
