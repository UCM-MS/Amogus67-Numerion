using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class AcademyAudio
    {
        private AudioSource windBed, fountainBed, gardenBed;
        private AudioSource[] battleVoices;
        private double[] voiceUntil;
        private float[] voiceGains;
        private AudioClip battleWhoosh,battleImpact,battleGuard,battleHeal;
        private float soundscapeGain=.6f, duck=1;
        public AudioSource WindBed=>windBed;
        public AudioSource FountainBed=>fountainBed;
        public AudioSource GardenBed=>gardenBed;
        private void InitializeSoundscape(GameOptions options)
        {
            windBed=EnvironmentSource("Air through the canopy","Audio/meadow-wind",Vector3.zero,false,1,80);
            fountainBed=EnvironmentSource("Courtyard water","Audio/fountain-stream",new Vector3(0,.8f,-3.5f),true,2.5f,25);
            gardenBed=EnvironmentSource("Rest-grove bird calls","Audio/garden-birds",AcademyWorld.PetRestGardenPosition+Vector3.up*3,true,3,29);
            battleWhoosh=Resources.Load<AudioClip>("Audio/battle-whoosh");battleImpact=Resources.Load<AudioClip>("Audio/battle-impact");
            battleGuard=Resources.Load<AudioClip>("Audio/battle-guard");battleHeal=Resources.Load<AudioClip>("Audio/battle-heal");
            battleVoices=new AudioSource[4];voiceUntil=new double[4];voiceGains=new float[4];
            for(int i=0;i<4;i++)
            {
                var voice=new GameObject("Numerion battle sound / pooled "+i);voice.transform.SetParent(transform,false);
                battleVoices[i]=voice.AddComponent<AudioSource>();battleVoices[i].playOnAwake=false;battleVoices[i].spatialBlend=0;battleVoices[i].priority=70;
            }
            ApplySoundscape(options);
            foreach(var source in new[]{windBed,fountainBed,gardenBed})if(source&&source.clip&&Application.isPlaying)source.Play();
        }
        private AudioSource EnvironmentSource(string title,string resource,Vector3 at,bool spatial,float near,float far)
        {
            var holder=new GameObject("Numerion ambience / "+title);holder.transform.SetParent(transform,false);
            holder.transform.position=at;var source=holder.AddComponent<AudioSource>();
            source.clip=Resources.Load<AudioClip>(resource);source.loop=true;source.playOnAwake=false;
            source.spatialBlend=spatial?1:0;source.dopplerLevel=0;source.minDistance=near;source.maxDistance=far;
            source.rolloffMode=AudioRolloffMode.Linear;source.priority=180;source.reverbZoneMix=0;return source;
        }
        private void ApplySoundscape(GameOptions options)
        {
            soundscapeGain=Mathf.Clamp01(options?.AmbienceVolume??.6f);MixSoundscape();
            if(battleVoices!=null)
                for(int i=0;i<battleVoices.Length;i++)if(battleVoices[i])
                {
                    battleVoices[i].volume=(options?.EffectsVolume??.7f)*voiceGains[i];
                    if((options?.EffectsVolume??.7f)<=0||(options?.MasterVolume??.8f)<=0){battleVoices[i].Stop();voiceUntil[i]=0;}
                }
        }
        private void TickSoundscape(bool movingAllowed,float dt)
        {
            if(!float.IsFinite(dt)||dt<=0)return;
            duck=Mathf.MoveTowards(duck,movingAllowed?1:.58f,Mathf.Min(dt,.1f)*1.5f);MixSoundscape();
        }
        private void MixSoundscape()
        {
            if(windBed)windBed.volume=soundscapeGain*duck*.48f;
            if(fountainBed)fountainBed.volume=soundscapeGain*duck*.75f;
            if(gardenBed)gardenBed.volume=soundscapeGain*duck*.48f;
        }
        public void PlayBattleCue(BattleVisualCue cue,int side)
        {
            if(!effects||effects.volume<=0||AudioListener.volume<=0)return;
            if((cue&BattleVisualCue.Strike)!=0)ScheduleBattle(battleWhoosh,0,.18f,side);
            // The presentation owner dispatches strike/hit at release/contact, including non-3D mobile views.
            // Do not add a second DSP delay: it would drift during a frozen presentation or modal rebuild.
            if((cue&BattleVisualCue.Hit)!=0)ScheduleBattle(battleImpact,0,.25f,side);
            else if((cue&BattleVisualCue.ShieldBlock)!=0)ScheduleBattle(battleGuard,0,.40f,side);
            if((cue&(BattleVisualCue.Heal|BattleVisualCue.Focus))!=0)ScheduleBattle(battleHeal,0,.6f,side);
            else if((cue&BattleVisualCue.Guard)!=0)ScheduleBattle(battleGuard,0,.65f,side);
        }
        private void ScheduleBattle(AudioClip clip,float delay,float gain,int screenSide)
        {
            if(!Application.isPlaying||!clip||battleVoices==null)return;
            double now=AudioSettings.dspTime;
            for(int i=0;i<battleVoices.Length;i++)if(battleVoices[i]&&voiceUntil[i]<=now)
            {
                var voice=battleVoices[i];voiceGains[i]=gain;voice.volume=effects.volume*gain;voice.panStereo=screenSide==0?-.22f:.22f;
                voice.clip=clip;voiceUntil[i]=now+delay+clip.length+.05;voice.PlayDelayed(delay);return;
            }
        }
        public void StopBattleSounds()
        {
            if(battleVoices==null)return;
            for(int i=0;i<battleVoices.Length;i++){if(battleVoices[i])battleVoices[i].Stop();voiceUntil[i]=0;}
        }
        private void ReleaseSoundscape()
        {
            StopBattleSounds();
            if(battleVoices!=null)foreach(var voice in battleVoices)if(voice)
            {if(Application.isPlaying)Destroy(voice.gameObject);else DestroyImmediate(voice.gameObject);}
            battleVoices=null;voiceUntil=null;voiceGains=null;
            foreach(var source in new[]{windBed,fountainBed,gardenBed})if(source)
            {source.Stop();if(Application.isPlaying)Destroy(source.gameObject);else DestroyImmediate(source.gameObject);}
            windBed=fountainBed=gardenBed=null;
        }
    }
}
