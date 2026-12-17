#if UNITY_EDITOR
using System;
using System.Linq;
using Lumen.Runtime;
using UnityEngine;

namespace Lumen.Editor
{
    public static class ActivityScoreValidation
    {
        public static void Run()
        {
            var holder = new GameObject("Activity score fixture");
            float originalMaster = AudioListener.volume;
            try
            {
                var audio = holder.AddComponent<AcademyAudio>();
                var options = new GameOptions { MasterVolume = 1, MusicVolume = .65f };
                audio.Initialize(options);
                void Settle(bool studying = false, bool battling = false, bool racing = false)
                {
                    for (int i = 0; i < 28; i++) audio.TickWorld(Vector3.zero, false, .1f, studying, battling, racing);
                }
                AudioSource Find(string name) => holder.GetComponents<AudioSource>().Single(s => s.clip && s.clip.name == name);
                Settle(studying: true);
                var study = Find("numerion-study-theme");
                if (!study.loop || study.clip.channels != 2 || study.clip.length < 20 || study.volume <= 0)
                    throw new InvalidOperationException("Missing library score");
                audio.SetArenaAmbience(1);
                Settle();
                var arena = Find("numerion-pulse-theme");
                if (study.volume != 0 || !arena.loop || arena.clip.channels != 2 || arena.volume <= 0)
                    throw new InvalidOperationException("Arena and study cues did not exchange the exploration bus");
                options.MusicVolume = 0;
                audio.Apply(options);
                if (arena.volume != 0) throw new InvalidOperationException("Music slider did not mute the arena track");
                options.MusicVolume = .65f;
                audio.Apply(options);
                audio.SetArenaAmbience(-1);
                Settle(studying: true, battling: true);
                if (study.volume != 0 || arena.volume != 0 || Find("numerion-battle-theme").volume <= 0)
                    throw new InvalidOperationException("Duel question should retain its battle score");
                Settle(studying: true, racing: true);
                if (study.volume != 0 || arena.volume != 0)
                    throw new InvalidOperationException("Kart score must have priority");
                Debug.Log("NUMERION_ACTIVITY_SCORES_PASSED: library, arena, music slider, duel and racing precedence");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(holder);
                AudioListener.volume = originalMaster;
            }
        }
    }
}
#endif
