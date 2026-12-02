#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Lumen.Core;
using Lumen.Runtime;
using Lumen.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace Lumen.Editor
{
    /// <summary>Production resident routes/dialogues and imported PCM/sample/mixer probes; no audible-quality claim.</summary>
    public static class ResidentAudioValidation
    {
        private const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        private static int checks,screens;
        [MenuItem("Numerion/Validate Residents and Soundscape")]
        public static void Run()
        {
            checks=screens=0;WorldLayout world=null;bool frozen=WorldAnimation.Frozen;float listener=AudioListener.volume;
            try
            {
                WorldAnimation.Frozen=false;world=AcademyWorld.Build(true);Physics.SyncTransforms();
                ValidateResidents(world);ValidateDialogues(world);ValidateSamples();ValidateAudioMixer();ValidateOptions();
                Debug.Log("NUMERION_RESIDENT_AUDIO_PASSED: "+checks+" checks; three new named residents, six unique NPC and "+world.Stations.Count+" station definitions including "+OfflineFieldExpeditionRules.Missions.Sum(m=>m.Points.Count)+" field observation nodes, real headless trigger volumes and floor/obstruction-safe patrols, map destinations, "+screens
                    +" production mobile dialogue layouts at85/100/120%, real isolated role portraits,44px reachable actions and unchanged save JSON; three imported original eighteen-second soundscape clips and four short battle cues with finite/nonclipping/non-DC/seam samples, stereo wind, bounded spatial sources and four fixed battle voices, ambience/master buses, dialogue ducking, exact cleanup and options JSON/normalization. No audible-quality or physical-device claim.");
            }
            finally { WorldAnimation.Frozen=frozen;AudioListener.volume=listener;NpcMentorMotion.SetTalking(null,false);NpcMentorMotion.BindAll(null);if(world?.Root)Object.DestroyImmediate(world.Root); }
        }

        private static void ValidateResidents(WorldLayout world)
        {
            // Field activities extend the existing38-station campus; they never replace its residents.
            Require(CampusResidents.All.Length==3&&world.Stations.Count==38+OfflineFieldExpeditionRules.Missions.Sum(m=>m.Points.Count),"Every field observation extends the existing38-station campus without replacing residents.");
            Require(world.Stations.Select(s=>s.Id).Distinct().Count()==world.Stations.Count,"All actual interaction station IDs remain unique.");
            var npcs=world.Stations.Where(s=>s.Mode=="npc").ToArray();
            Require(npcs.Length==6&&npcs.Select(s=>s.Id).Distinct().Count()==6,"All six original/new NPC identities remain distinct.");
            Require(world.Root.GetComponentsInChildren<Renderer>(true).Length==0,"The headless world creates no visual or portrait renderers.");
            var map=AcademyMapPlaces.ForCategory(world,2);
            foreach(var resident in CampusResidents.All)
            {
                var station=npcs.Single(s=>s.Id==resident.Id);var capsule=station.GetComponent<CapsuleCollider>();
                Require(capsule&&capsule.isTrigger&&capsule.radius>=.29f&&capsule.height>=1.7f,"A new resident has a query-only interaction capsule, not an authoritative movement blocker.");
                Require(station.Prompt.Contains(resident.Name)&&station.Subject=="math"&&Vector3.Distance(station.transform.position,resident.Home)<.001f,
                    "The actual named resident begins at its authored home and mathematics interaction.");
                Require(CampusResidents.Find(resident.Id)==resident&&CampusResidents.Name(resident.Id)==resident.Name&&CampusResidents.RoleIndex(resident.Id)==resident.GestureRole,
                    "Dialogue/speech and the motion role resolve the same actual resident identity.");
                Require(resident.Lines.Length>=3&&resident.Lines.All(l=>!string.IsNullOrWhiteSpace(l)&&!l.Contains("<")),"Authored resident speech supplies readable plain-text local tips.");
                Require(CampusResidents.Speech(resident.Id,-1)==resident.Lines.Last()&&CampusResidents.Speech(resident.Id,resident.Lines.Length)==resident.Lines[0],
                    "Resident ambient lines wrap safely without borrowing another speaker's text.");
                var place=map.Single(p=>p.Id==resident.Id);
                Require(place.Title.Contains(resident.Name)&&place.Description==resident.Welcome&&Vector3.Distance(place.Position,resident.Home)<.001f,
                    "Every new map entry points to its actual named station and resident context.");
                Vector3 home=station.transform.position;
                for(int stop=0;stop<4;stop++)
                    for(int sample=0;sample<=8;sample++)
                    {
                        Vector3 at=home+Vector3.Lerp(NpcMentorMotion.PatrolOffset(resident.GestureRole,stop),NpcMentorMotion.PatrolOffset(resident.GestureRole,stop+1),sample/8f);
                        Require((at-home).magnitude<=NpcMentorMotion.MaximumPatrolRadius+.001f,"A resident's complete authored route stays within its safe neighborhood.");
                        var hits=Physics.RaycastAll(at+Vector3.up*2,Vector3.down,3,~0,QueryTriggerInteraction.Ignore);
                        Require(hits.Any(h=>h.normal.y>.6f&&h.point.y<.2f),"Each new route sample has a real academy floor.");
                        Require(Physics.OverlapCapsule(at+Vector3.up*.40f,at+Vector3.up*1.52f,.28f,~0,QueryTriggerInteraction.Ignore).Length==0,
                            "New resident routes must clear actual pavilions, garden props, benches and fountain collision.");
                    }
                var motion=station.gameObject.AddComponent<NpcMentorMotion>();motion.Initialize(null,resident.Id);float travelled=0;
                try
                {
                    for(int tick=0;tick<1200;tick++)
                    {
                        Vector3 before=station.transform.position;motion.Advance(.05f,Vector3.zero,false);Physics.SyncTransforms();
                        float delta=Vector3.Distance(before,station.transform.position);travelled+=delta;
                        Require(delta<=NpcMentorMotion.WalkSpeed*.05f+.0001f&&Vector3.Distance(home,station.transform.position)<=NpcMentorMotion.MaximumPatrolRadius+.001f,
                            "The actual new resident moves at a bounded walk inside its authored route.");
                        if(delta>.0001f)Require(Vector3.Angle(station.transform.forward,station.transform.position-before)<=25.01f,"New residents face a route before stepping.");
                    }
                    Require(travelled>3,"Each of the three new residents actually walks through multiple safe segments.");
                    var stopped=station.transform.position;NpcMentorMotion.SetTalking(resident.Id,true);motion.Advance(.1f,Vector3.zero,false);
                    Require(motion.IsTalking&&motion.Engaged&&!motion.Walking&&station.transform.position==stopped,"The exact new resident pauses when its dialogue opens.");
                }
                finally { NpcMentorMotion.SetTalking(null,false);Object.DestroyImmediate(motion);station.transform.position=home; }
            }
        }

        private static void ValidateDialogues(WorldLayout world)
        {
            GameObject fixture=null;LumenGame game=null;var errors=new List<string>();
            Application.LogCallback capture=(message,stack,type)=>{if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors.Add(message);};
            Application.logMessageReceived+=capture;
            try
            {
                fixture=new GameObject("Actual resident dialogue layout fixture",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
                var canvas=fixture.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;
                var hud=fixture.AddComponent<LumenHud>();Set(hud,"canvas",canvas);
                var owner=new GameObject("Inactive resident game fixture");owner.SetActive(false);owner.transform.SetParent(fixture.transform,false);
                game=owner.AddComponent<LumenGame>();Set(game,"world",world);Set(hud,"game",game);
                var actor=new GameObject("Resident synthetic local actor");actor.transform.SetParent(owner.transform,false);Set(game,"offline",actor);
                var hudRoot=new GameObject("Resident HUD root",typeof(RectTransform));hudRoot.transform.SetParent(fixture.transform,false);Set(hud,"hudRoot",hudRoot.GetComponent<RectTransform>());
                var font=Resources.Load<Font>("Fonts/BarlowSemiCondensed-Regular")??Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                Set(hud,"font",font);Set(hud,"strongFont",Resources.Load<Font>("Fonts/BarlowSemiCondensed-SemiBold")??font);Set(hud,"headingFont",font);
                var save=new GameSave{HasCreatedProfile=true};save.Profile.Grade=8;ProfileRules.Normalize(save.Profile);
                typeof(LumenGame).GetProperty("Save").SetValue(game,save);string unchanged=JsonUtility.ToJson(save);
                foreach(Vector2 window in new[]{new Vector2(320,568),new Vector2(844,390)})
                    foreach(float scale in new[]{.85f,1,1.2f})
                        foreach(var resident in CampusResidents.All)
                        {
                            screens++;Set(hud,"layoutPreviewSize",new Vector2(window.x,window.y-48));Set(hud,"interfaceScale",scale);
                            fixture.GetComponent<RectTransform>().sizeDelta=new Vector2(window.x,window.y-48)/scale;
                            hud.ShowNpc(resident.Id);var panel=(RectTransform)Get(hud,"modalPanel");var body=(RectTransform)Get(hud,"body");
                            for(int pass=0;pass<4;pass++){Canvas.ForceUpdateCanvases();LayoutRebuilder.ForceRebuildLayoutImmediate(panel);LayoutRebuilder.ForceRebuildLayoutImmediate(body);}
                            var scroll=body.GetComponentInParent<LumenScrollRect>();scroll.Rebuild(CanvasUpdate.PostLayout);
                            string context=resident.Name+" "+window+"@"+scale;
                            Require(scroll&&scroll.vertical&&!scroll.horizontal&&scroll.content==body&&scroll.viewport.rect.height*scale>=44,context+": production dialogue retains an independent useful vertical scroll.");
                            var labels=body.GetComponentsInChildren<Text>();
                            Require(((Text)Get(hud,"modalHeading")).text==resident.Name&&labels.Any(t=>t.text==resident.Name)&&labels.Any(t=>t.text==resident.Role)&&labels.Any(t=>t.text==resident.Welcome),
                                context+": actual dialogue and portrait header use the correct new speaker and role context.");
                            foreach(var label in labels)Require(label.preferredHeight<=label.rectTransform.rect.height+1,context+": measured text fits: "+label.text);
                            foreach(var button in body.GetComponentsInChildren<Button>())
                            {
                                var rect=(RectTransform)button.transform;var caption=button.GetComponentInChildren<Text>();
                                Require(rect.rect.width*scale>=43.5f&&rect.rect.height*scale>=43.5f&&caption.preferredHeight<=caption.rectTransform.rect.height+1,context+": readable44px action: "+caption.text);
                                Bounds inContent=RectTransformUtility.CalculateRelativeRectTransformBounds(body,rect);
                                Require(inContent.min.x>=body.rect.xMin-1&&inContent.max.x<=body.rect.xMax+1,context+": action remains in horizontal content bounds.");
                                float hidden=Mathf.Max(0,body.rect.height-scroll.viewport.rect.height);
                                float desired=Mathf.Clamp(body.rect.yMax-inContent.center.y-scroll.viewport.rect.height*.5f,0,hidden);
                                scroll.verticalNormalizedPosition=hidden>.001f?1-desired/hidden:1;Canvas.ForceUpdateCanvases();
                                Bounds visible=RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport,rect);
                                Require(visible.min.y>=scroll.viewport.rect.yMin-1&&visible.max.y<=scroll.viewport.rect.yMax+1,context+": the actual scroll can reveal the full action.");
                            }
                            var preview=(LumenCharacterPreview)Get(hud,"dialoguePreview");var stage=(GameObject)Get(preview,"stage");var camera=(Camera)Get(preview,"previewCamera");
                            Require(stage&&camera&&camera.cullingMask==(1<<31)&&stage.GetComponentsInChildren<Renderer>(true).All(r=>r.gameObject.layer==31)
                                &&stage.GetComponentsInChildren<CompanionLife>(true).Length==0,context+": live role portrait remains isolated and contains no autonomous pet brain.");
                            Invoke(hud,"CleanupNpcPresentation");Require(!stage&&!camera,context+": replacing the dialogue releases its actual portrait stage and camera.");
                            Require(JsonUtility.ToJson(save)==unchanged,context+": inspecting a resident never writes coins, XP, rewards or profile state.");
                            var modal=(GameObject)Get(hud,"modal");Object.DestroyImmediate(modal);Set(hud,"modal",null);
                        }
                Require(errors.Count==0,"No actual resident UI exceptions or layout errors: "+string.Join(" | ",errors));
            }
            finally
            {
                if(game)typeof(LumenGame).GetProperty("Save").SetValue(game,null);
                if(fixture)Object.DestroyImmediate(fixture);Application.logMessageReceived-=capture;
            }
        }

        private static void ValidateSamples()
        {
            string[] names={"meadow-wind","fountain-stream","garden-birds","battle-whoosh","battle-impact","battle-guard","battle-heal"};
            for(int index=0;index<names.Length;index++)
            {
                var clip=Resources.Load<AudioClip>("Audio/"+names[index]);Require(clip,"The actual baked soundscape resource imports: "+names[index]);
                Require(clip.channels==(index==0?2:1)&&clip.frequency==44100&&(index<3?Mathf.Abs(clip.length-18)<.01f:clip.length>.15f&&clip.length<1),
                    "Actual sound channel/duration/rate matches its authored bounded loop or short battle cue.");
                clip.LoadAudioData();var samples=new float[clip.samples*clip.channels];Require(clip.GetData(samples,0),"The actual imported clip exposes its PCM data for regression checks.");
                double square=0;var sum=new double[clip.channels];float peak=0;double stereoDifference=0;bool finite=true;
                for(int i=0;i<samples.Length;i++)
                {
                    float v=samples[i];finite&=float.IsFinite(v);square+=v*v;sum[i%clip.channels]+=v;peak=Mathf.Max(peak,Mathf.Abs(v));
                    if(index==0&&(i&1)==1)stereoDifference+=Math.Abs(v-samples[i-1]);
                }
                Require(finite&&peak<.76f&&peak>.025f&&Math.Sqrt(square/samples.Length)>.005,"Actual sound has finite useful signal/headroom, with no clipping or empty file.");
                for(int channel=0;channel<clip.channels;channel++)
                {
                    Require(Math.Abs(sum[channel]/clip.samples)<.002,names[index]+" channel "+channel+": the imported clip contains no material DC offset.");
                    float first=samples[channel],last=samples[samples.Length-clip.channels+channel];
                    Require(Mathf.Abs(first-last)<.001f&&Mathf.Abs(first)<.001f,
                        names[index]+" channel "+channel+": the imported first/last seam must return to the same quiet sample level; first="
                        +first.ToString("R")+", last="+last.ToString("R")+", difference="+Mathf.Abs(first-last).ToString("R")+".");
                }
                if(index==0)Require(stereoDifference/clip.samples>.003,"The actual two-channel wind bed has distinct stereo information.");
            }
        }

        private static void ValidateAudioMixer()
        {
            GameObject fixture=null;float listener=AudioListener.volume;
            try
            {
                fixture=new GameObject("Actual academy soundscape mixer fixture");var audio=fixture.AddComponent<AcademyAudio>();
                var options=new GameOptions{AmbienceVolume=.8f,MasterVolume=.73f,MusicVolume=.21f,EffectsVolume=.34f};audio.Initialize(options);
                var beds=new[]{audio.WindBed,audio.FountainBed,audio.GardenBed};
                Require(beds.All(s=>s&&s.clip&&s.loop&&!s.playOnAwake&&s.dopplerLevel==0&&s.priority>=128)
                    &&fixture.GetComponentsInChildren<AudioSource>(true).Length==9,"Three bounded reusable soundscape beds coexist with one music/effects pair and four fixed battle voices.");
                var voices=(AudioSource[])Get(audio,"battleVoices");
                Require(voices.Length==4&&voices.All(s=>s&&!s.loop&&!s.playOnAwake&&s.spatialBlend==0),"Battle sounds use four reusable nonlooping local voices.");
                for(int tick=0;tick<40;tick++)audio.PlayBattleCue(BattleVisualCue.Strike|BattleVisualCue.Hit|BattleVisualCue.Heal,tick%2);
                audio.StopBattleSounds();Require(fixture.GetComponentsInChildren<AudioSource>(true).Length==9,"Headless battle cue/stop calls never allocate additional sound sources.");
                Require(audio.WindBed.spatialBlend==0&&audio.WindBed.clip.channels==2,"Wind uses the actual nonspatial stereo bed.");
                Require(audio.FountainBed.spatialBlend==1&&audio.GardenBed.spatialBlend==1&&audio.FountainBed.rolloffMode==AudioRolloffMode.Linear
                    &&audio.GardenBed.rolloffMode==AudioRolloffMode.Linear,"Water and birds use bounded linear spatial attenuation.");
                Require(Vector3.Distance(audio.FountainBed.transform.position,new Vector3(0,.8f,-3.5f))<.001f
                    &&Vector3.Distance(audio.GardenBed.transform.position,AcademyWorld.PetRestGardenPosition+Vector3.up*3)<.001f
                    &&audio.FountainBed.maxDistance<=25&&audio.GardenBed.maxDistance<=29&&beds.All(s=>s.maxDistance>s.minDistance),
                    "Actual spatial beds stay at their authored fountain/grove and bounded listening ranges.");
                float[] full=beds.Select(s=>s.volume).ToArray();Require(full.All(v=>v>0&&v<=1)&&Mathf.Abs(AudioListener.volume-.73f)<.001f,"Actual source gain stays valid beneath the independent master bus.");
                for(int tick=0;tick<20;tick++)audio.TickWorld(Vector3.zero,false,.1f);
                Require(beds.Select((s,i)=>s.volume<full[i]*.65f&&s.volume>full[i]*.5f).All(v=>v),"A conversation/menu smoothly ducks every real environment bed.");
                for(int tick=0;tick<20;tick++)audio.TickWorld(Vector3.zero,true,.1f);
                Require(beds.Select((s,i)=>Mathf.Abs(s.volume-full[i])<.001f).All(v=>v),"Returning to the world restores the same ambience mix.");
                options.AmbienceVolume=.2f;audio.Apply(options);Require(beds.Select((s,i)=>Mathf.Abs(s.volume-full[i]*.25f)<.001f).All(v=>v),"The actual ambience slider scales all three beds independently.");
                options.AmbienceVolume=0;audio.Apply(options);Require(beds.All(s=>s.volume==0),"The ambience bus can mute the environment completely.");
                options.AmbienceVolume=.6f;options.MasterVolume=0;audio.Apply(options);Require(AudioListener.volume==0&&beds.All(s=>s.volume>0),"The master bus mutes effective output without destroying the stored environment gain.");
                float[] held=beds.Select(s=>s.volume).ToArray();audio.TickWorld(Vector3.zero,false,float.NaN);
                Require(beds.Select((s,i)=>s.volume==held[i]).All(v=>v),"Invalid mixer time cannot corrupt or unexpectedly duck source gains.");
                Object.DestroyImmediate(fixture);fixture=null;Require(beds.All(s=>!s),"Destroying the actual audio owner releases every owned spatial bed.");
            }
            finally { if(fixture)Object.DestroyImmediate(fixture);AudioListener.volume=listener; }
        }

        private static void ValidateOptions()
        {
            var legacy=SaveNormalization.NormalizeSaveJson("{\"Options\":{\"MasterVolume\":0.43,\"MusicVolume\":0.17,\"EffectsVolume\":0.24}}");
            Require(legacy!=null&&Mathf.Abs(legacy.Options.AmbienceVolume-.6f)<.0001f&&!legacy.Options.TouchLeftHanded&&!legacy.Options.TouchSprintToggle
                &&Mathf.Abs(legacy.Options.MasterVolume-.43f)<.0001f&&Mathf.Abs(legacy.Options.MusicVolume-.17f)<.0001f,
                "A real0.14 options object missing the new fields loads ambience at.6 and default mobile preferences while preserving its existing audio choices.");
            var muted=SaveNormalization.NormalizeSaveJson("{\"Options\":{\"MasterVolume\":0.43,\"AmbienceVolume\":0,\"TouchLeftHanded\":true,\"TouchSprintToggle\":true}}");
            Require(muted.Options.AmbienceVolume==0&&muted.Options.TouchLeftHanded&&muted.Options.TouchSprintToggle,
                "An explicit new ambience mute and mobile preferences remain intentional values during save loading.");
            var options=new GameOptions{AmbienceVolume=.27f,TouchLeftHanded=true,TouchSprintToggle=true};
            var loaded=JsonUtility.FromJson<GameOptions>(JsonUtility.ToJson(options));loaded.Normalize();
            Require(Mathf.Abs(loaded.AmbienceVolume-.27f)<.0001f&&loaded.TouchLeftHanded&&loaded.TouchSprintToggle,"New audio and mobile preferences survive the actual options JSON roundtrip.");
            loaded.AmbienceVolume=float.NaN;loaded.Normalize();Require(loaded.AmbienceVolume==.6f,"An invalid ambience value normalizes to its documented default.");
            loaded.AmbienceVolume=-2;loaded.Normalize();Require(loaded.AmbienceVolume==0,"A negative ambience value clamps to mute.");
            loaded.AmbienceVolume=3;loaded.Normalize();Require(loaded.AmbienceVolume==1,"An excessive ambience value clamps to full gain.");
        }
        private static object Get(object target,string field)=>target.GetType().GetField(field,Private).GetValue(target);
        private static void Set(object target,string field,object value)=>target.GetType().GetField(field,Private).SetValue(target,value);
        private static void Invoke(object target,string method)=>target.GetType().GetMethod(method,Private).Invoke(target,null);
        private static void Require(bool condition,string message)
        { checks++;if(!condition)throw new InvalidOperationException("Numerion resident/audio validation: "+message); }
    }
}
#endif
