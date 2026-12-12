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
                ValidateResidents(world);ValidateResidentCompanions(world);ValidateDialogues(world);ValidateSamples();ValidateAudioMixer();ValidateOptions();
                ValidateScore();
                Debug.Log("NUMERION_RESIDENT_AUDIO_PASSED: "+checks+" checks; "+world.Stations.Count(s=>s.Mode=="npc")+" unique NPCs and "+world.Stations.Count+" station definitions including "+OfflineFieldExpeditionRules.Missions.Sum(m=>m.Points.Count)+" field observation nodes, real headless trigger volumes and floor/obstruction-safe patrols, map destinations, "+screens
                    +" production dialogue layouts at85/100/120%, isolated portraits, 44px actions and unchanged save JSON; one local quest per field mission with physical turn-in guards; resident pets with bounded geometry, autonomy, culling and motion freeze; fixed and regional soundscapes, spatial details, cinematic cues, five paired boss scores, mixer, ducking, cleanup and options JSON.");
            }
            finally { WorldAnimation.Frozen=frozen;AudioListener.volume=listener;NpcMentorMotion.SetTalking(null,false);NpcMentorMotion.BindAll(null);if(world?.Root)Object.DestroyImmediate(world.Root); }
        }

        private static void ValidateResidents(WorldLayout world)
        {
            int activityStations = 3 + OfflineTrainerRules.Trainers.Count;
            int schoolStations = AcademyWorld.SchoolSubjectSlugs.Length + 1;
            int galleryStations = 1;
            const int chronicleStations = 1;
            Require(world.Stations.Count==35+CampusResidents.All.Length+OfflineFieldExpeditionRules.Missions.Sum(m=>m.Points.Count)+activityStations+schoolStations+galleryStations+chronicleStations,
                "World stations include each authored resident, field observation, study station, the school directory and the Chronicle.");
            Require(world.Stations.Select(s=>s.Id).Distinct().Count()==world.Stations.Count,"All actual interaction station IDs remain unique.");
            var chronicle=world.Stations.SingleOrDefault(s=>s.Id==AcademyWorld.ChronicleStationId);
            Require(chronicle&&chronicle.Mode==AcademyWorld.ChronicleStationId&&chronicle.Subject=="math"
                &&chronicle.Prompt==AcademyWorld.ChronicleStationName
                &&Vector3.Distance(chronicle.transform.position,AcademyWorld.ChroniclePosition)<.001f,
                "The Chronicle registers its mathematics story interaction at the authored lectern.");
            var npcs=world.Stations.Where(s=>s.Mode=="npc").ToArray();
            Require(npcs.Length==3+CampusResidents.All.Length,"The three academy mentors and every authored resident are present.");
            Require(CampusResidents.All.Where(r=>r.FieldMission>=0).Select(r=>r.FieldMission).OrderBy(i=>i)
                .SequenceEqual(OfflineFieldExpeditionRules.Missions.Select(m=>m.Island)), "Each field mission has one local quest giver.");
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
                var mission = OfflineFieldExpeditionRules.Find(resident.FieldMission);
                if (mission != null)
                {
                    int area = mission.AcademySection < 0 ? 7 + mission.Island : 1 + mission.AcademySection;
                    string title = mission.AcademySection < 0 ? AcademyWorld.ExpeditionNames[mission.Island] : AcademyWorld.SubjectNames[mission.AcademySection];
                    Require(AcademyNavigation.Area(station.transform.position) == area && place.Title.Contains(title),
                        "The quest giver lives in the field mission's named map region.");
                }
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
                    Require(travelled>3,"Every authored resident actually walks through multiple safe segments.");
                    var stopped=station.transform.position;NpcMentorMotion.SetTalking(resident.Id,true);motion.Advance(.1f,Vector3.zero,false);
                    Require(motion.IsTalking&&motion.Engaged&&!motion.Walking&&station.transform.position==stopped,"The exact new resident pauses when its dialogue opens.");
                }
                finally { NpcMentorMotion.SetTalking(null,false);Object.DestroyImmediate(motion);station.transform.position=home; }
            }
        }

        private static void ValidateResidentCompanions(WorldLayout world)
        {
            var species = new HashSet<int>();
            float totalTravel = 0;
            foreach (var station in world.Stations.Where(s => s.Mode == "npc"))
            {
                var mentor = station.gameObject.AddComponent<NpcMentorMotion>();
                mentor.Initialize(null, station.Id);
                var resident = station.gameObject.AddComponent<ResidentCompanion>();
                resident.Initialize(mentor);
                var pet = station.GetComponentInChildren<CompanionLife>(true);
                try
                {
                    Require(pet && !pet.gameObject.activeSelf, station.Id + " pet starts culled.");
                    resident.UpdateVisibility(station.transform.position);
                    Require(pet.gameObject.activeSelf && pet.HasSafePosition && pet.Owner == station.transform,
                        station.Id + " pet appears on real campus ground beside its own mentor.");
                    species.Add(pet.Style);
                    var parts = pet.GetComponentsInChildren<MeshFilter>();
                    Require(parts.Any(p => p.sharedMesh.name.StartsWith("Resident companion ")) &&
                        parts.Sum(p => (int)p.sharedMesh.GetIndexCount(0) / 3) < 10000 && !pet.GetComponentInChildren<Collider>(true),
                        station.Id + " shares compact meshes and adds no gameplay collision.");
                    Vector3 start = pet.transform.position;
                    for (int step = 0; step < 120; step++) pet.Advance(.05f);
                    totalTravel += Vector3.Distance(start, pet.transform.position);
                    Require(pet.HasSafePosition && Vector3.Distance(pet.transform.position, station.transform.position) < 3,
                        station.Id + " stays on the ground and near its mentor while exploring.");
                    Vector3 stopped = pet.transform.position;
                    Quaternion rotation = pet.transform.rotation;
                    CompanionPose pose = pet.Pose;
                    WorldAnimation.Frozen = true;
                    pet.Advance(.1f);
                    WorldAnimation.Frozen = false;
                    Require(pet.transform.position == stopped && pet.transform.rotation == rotation && pet.Pose == pose,
                        station.Id + " respects photo mode and reduced motion.");
                    resident.UpdateVisibility(station.transform.position + Vector3.forward * 80);
                    Require(!pet.gameObject.activeSelf, station.Id + " pet leaves the render and update set at a distance.");
                    resident.UpdateVisibility(station.transform.position);
                    Require(pet.gameObject.activeSelf && pet.HasSafePosition, station.Id + " returns to safe ground when approached again.");
                }
                finally
                {
                    if (pet) Object.DestroyImmediate(pet.gameObject);
                    Object.DestroyImmediate(resident);
                    Object.DestroyImmediate(mentor);
                }
            }
            Require(species.SetEquals(Enumerable.Range(1, 10)) && totalTravel > 1f,
                "The ten companion species are represented and explore even while their mentors stand still.");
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
                foreach(Vector2 window in new[]{new Vector2(320,568),new Vector2(844,390),new Vector2(1280,720)})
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
                            Require(((Text)Get(hud,"modalHeading")).text==resident.Name&&labels.All(t=>t.text!=resident.Name)&&labels.Any(t=>t.text==resident.Role)&&labels.Any(t=>t.text==resident.Welcome),
                                context+": actual dialogue and portrait header use the correct new speaker and role context.");
                            if (resident.FieldMission >= 0)
                                Require(labels.Any(t=>t.text==OfflineFieldExpeditionRules.Find(resident.FieldMission).Title)
                                    &&labels.Any(t=>t.text=="Prijať a nájsť bod A")&&body.GetComponentsInChildren<Button>().Length==1,
                                    context+": the quest giver displays one clear next action and its field assignment.");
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
                ValidateResidentTurnIn(world, game, save, actor.transform);
                Require(errors.Count==0,"No actual resident UI exceptions or layout errors: "+string.Join(" | ",errors));
            }
            finally
            {
                if(game)typeof(LumenGame).GetProperty("Save").SetValue(game,null);
                if(fixture)Object.DestroyImmediate(fixture);Application.logMessageReceived-=capture;
            }
        }

        private static void ValidateResidentTurnIn(WorldLayout world, LumenGame game, GameSave save, Transform actor)
        {
            int grade = save.Profile.Grade;
            var target = typeof(LumenGame).GetProperty("Target");
            var proof = typeof(LumenGame).GetMethod("CanTurnInResidentFieldQuest", Private);
            foreach (var mission in OfflineFieldExpeditionRules.Missions)
            {
                var resident = CampusResidents.GuideForMission(mission.Island);
                var station = world.Stations.Single(s => s.Id == resident.Id);
                actor.position = station.transform.position;
                target.SetValue(game, station);
                bool CanTurnIn() => (bool)proof.Invoke(game, new object[] { resident });
                Require(!CanTurnIn(), "Just talking to a quest giver never unlocks a reward.");
                save.Purchases.Add(OfflineFieldExpeditionRules.Key(grade, mission.Island, "observe0"));
                save.Purchases.Add(OfflineFieldExpeditionRules.Key(grade, mission.Island, "observe1"));
                save.Purchases.Add(OfflineFieldExpeditionRules.Key(grade, mission.Island, "solve"));
                Require(CanTurnIn(), "Both observations and the correct answer qualify for turn-in with the actual guide.");
                actor.position = station.transform.position + Vector3.up * 5;
                Require(!CanTurnIn(), "A distant player cannot turn in, even within the field region.");
                actor.position = station.transform.position;
                target.SetValue(game, world.Stations.Single(s => s.Id == "npc-mira"));
                Require(!CanTurnIn(), "A different resident cannot pay a field guide's reward.");
                target.SetValue(game, station);
                save.Purchases.Add(OfflineFieldExpeditionRules.RewardKey(grade, mission.Island));
                Require(!CanTurnIn(), "The same reward receipt prevents payment at both the guide and the observation.");
                save.Purchases.Clear();
            }
        }

        private static void ValidateSamples()
        {
            string[] names={"meadow-wind","fountain-stream","garden-birds","island-cascade","battle-whoosh","battle-impact","battle-guard","battle-heal"};
            float[] loopLengths={18,18,18,14};
            for(int index=0;index<names.Length;index++)
            {
                var clip=Resources.Load<AudioClip>("Audio/"+names[index]);Require(clip,"The actual baked soundscape resource imports: "+names[index]);
                Require(clip.channels==(index==0?2:1)&&clip.frequency==44100&&(index<loopLengths.Length
                    ? Mathf.Abs(clip.length-loopLengths[index])<.01f : clip.length>.15f&&clip.length<1),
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
                var beds=new[]{audio.WindBed,audio.FountainBed,audio.GardenBed,audio.WaterfallBed};
                int sourceCount=fixture.GetComponentsInChildren<AudioSource>(true).Length;
                Require(beds.All(s=>s&&s.clip&&s.loop&&!s.playOnAwake&&s.dopplerLevel==0&&s.priority>=128)
                    &&beds.Distinct().Count()==4&&sourceCount==16,
                    "Four ambience beds, two regional voices, one spatial detail voice, four music sources, effects and four reusable battle voices share the mixer.");
                var voices=(AudioSource[])Get(audio,"battleVoices");
                Require(voices.Length==4&&voices.All(s=>s&&!s.loop&&!s.playOnAwake&&s.spatialBlend==0),"Battle sounds use four reusable nonlooping local voices.");
                for(int tick=0;tick<40;tick++)audio.PlayBattleCue(BattleVisualCue.Strike|BattleVisualCue.Hit|BattleVisualCue.Heal,tick%2);
                audio.StopBattleSounds();Require(fixture.GetComponentsInChildren<AudioSource>(true).Length==sourceCount,"Headless battle cue/stop calls never allocate additional sound sources.");
                Require(audio.WindBed.spatialBlend==0&&audio.WindBed.clip.channels==2,"Wind uses the actual nonspatial stereo bed.");
                Require(audio.FountainBed.spatialBlend==1&&audio.GardenBed.spatialBlend==1&&audio.FountainBed.rolloffMode==AudioRolloffMode.Linear
                    &&audio.GardenBed.rolloffMode==AudioRolloffMode.Linear,"Water and birds use bounded linear spatial attenuation.");
                Require(Vector3.Distance(audio.FountainBed.transform.position,new Vector3(0,.8f,-3.5f))<.001f
                    &&Vector3.Distance(audio.GardenBed.transform.position,AcademyWorld.PetRestGardenPosition+Vector3.up*3)<.001f
                    &&audio.FountainBed.maxDistance<=25&&audio.GardenBed.maxDistance<=29&&beds.All(s=>s.maxDistance>s.minDistance),
                    "Actual spatial beds stay at their authored fountain/grove and bounded listening ranges.");
                var waterfall = audio.WaterfallBed;
                Require(waterfall.spatialBlend == 1 && waterfall.rolloffMode == AudioRolloffMode.Linear && waterfall.maxDistance <= 26,
                    "The actual cascade loop fades with distance.");
                foreach (var island in AcademyWorld.SectionPositions)
                {
                    for (int tick = 0; tick < 4; tick++) audio.TickWorld(island, true, .1f);
                    Require(audio.WaterfallBed == waterfall &&
                        Vector3.Distance(waterfall.transform.position, AcademyWorld.CascadeCrest(island) - Vector3.up * 2) < .001f,
                        "The same source follows each nearest physical cascade, including a portal hop.");
                }
                Require(fixture.GetComponentsInChildren<AudioSource>(true).Length == sourceCount,
                    "All six cascades share one emitter without allocating additional voices.");
                ValidateIslandAmbience(audio, options);
                ValidateAmbientDetails(audio, options);
                float[] full=beds.Select(s=>s.volume).ToArray();Require(full.All(v=>v>0&&v<=1)&&Mathf.Abs(AudioListener.volume-.73f)<.001f,"Actual source gain stays valid beneath the independent master bus.");
                for(int tick=0;tick<20;tick++)audio.TickWorld(Vector3.zero,false,.1f);
                Require(beds.Select((s,i)=>s.volume<full[i]*.65f&&s.volume>full[i]*.5f).All(v=>v),"A conversation/menu smoothly ducks every real environment bed.");
                for(int tick=0;tick<20;tick++)audio.TickWorld(Vector3.zero,true,.1f);
                Require(beds.Select((s,i)=>Mathf.Abs(s.volume-full[i])<.001f).All(v=>v),"Returning to the world restores the same ambience mix.");
                options.AmbienceVolume=.2f;audio.Apply(options);Require(beds.Select((s,i)=>Mathf.Abs(s.volume-full[i]*.25f)<.001f).All(v=>v),"The actual ambience slider scales all four beds independently.");
                options.AmbienceVolume=0;audio.Apply(options);Require(beds.All(s=>s.volume==0),"The ambience bus can mute the environment completely.");
                options.AmbienceVolume=.6f;options.MasterVolume=0;audio.Apply(options);Require(AudioListener.volume==0&&beds.All(s=>s.volume>0),"The master bus mutes effective output without destroying the stored environment gain.");
                float[] held=beds.Select(s=>s.volume).ToArray();audio.TickWorld(Vector3.zero,false,float.NaN);
                Require(beds.Select((s,i)=>s.volume==held[i]).All(v=>v),"Invalid mixer time cannot corrupt or unexpectedly duck source gains.");
                var islands = (AudioSource[])Get(audio, "islandVoices");
                var detail = (AudioSource)Get(audio, "detailVoice");
                Object.DestroyImmediate(fixture);fixture=null;Require(beds.All(s=>!s) && islands.All(s=>!s) && !detail,"Destroying the actual audio owner releases every owned spatial voice.");
            }
            finally { if(fixture)Object.DestroyImmediate(fixture);AudioListener.volume=listener; }
        }

        private static void ValidateIslandAmbience(AcademyAudio audio, GameOptions options)
        {
            var islands = (AudioSource[])Get(audio, "islandVoices");
            string[] names = { "island-fractions", "world-laboratory", "world-machines", "world-greenhouse", "world-cartography", "world-archive",
                "expedition-tide", "expedition-ruins", "expedition-observatory", "world-companions",
                "world-wild-grove", "world-wild-terraces", "world-wild-ridge", "world-wild-mist-forest", "world-wild-crystal-basin" };
            var positions = AcademyWorld.SectionPositions.Concat(AcademyWorld.ExpeditionCenters).Concat(new[] {
                AcademyWorld.CompanionIsleCenter, WildCenter("WildWorldCenter"), WildCenter("WildAnnexCenter"), WildCenter("WildNorthCenter"),
                WildCenter("WildForestCenter"), WildCenter("WildBasinCenter")
            }).ToArray();
            Require(islands.Length == 2 && islands.All(source => source && source.loop && source.spatialBlend > 0
                && source.rolloffMode == AudioRolloffMode.Linear && source.maxDistance < 25),
                "Campus, expeditions, companions and wilderness share two limited-range spatial voices.");

            for (int i = 0; i < names.Length; i++)
            {
                var center = positions[i];
                bool wilderness = i >= 10;
                for (int tick = 0; tick < 15; tick++) audio.TickWorld(center, true, .1f, inWilderness: wilderness);
                var active = islands.Where(source => source.clip).ToArray();
                Require(active.Length == 1 && active[0].clip.name == names[i]
                    && active[0].clip.channels == 1 && Mathf.Abs(active[0].clip.length - 12) < .01f
                    && Vector3.Distance(active[0].transform.position, center + Vector3.up) < .001f,
                    "The physical region for " + names[i] + " selects its own authored loop.");
            }

            Require(audio.WindBed.volume > 0 && audio.FountainBed.volume == 0
                && audio.GardenBed.volume == 0 && audio.WaterfallBed.volume == 0,
                "The wilderness keeps a little world air while fading out all three fixed campus emitters.");
            float fullVolume = islands.Max(source => source.volume);
            audio.TickWorld(AcademyWorld.SectionPositions[0], true, .1f);
            Require(islands.All(source => source.clip && source.volume > 0 && source.volume < fullVolume),
                "A direct portal jump blends the two loops instead of replacing an audible clip.");
            for (int tick = 0; tick < 15; tick++) audio.TickWorld(AcademyWorld.SectionPositions[2], true, .1f);
            Require(islands.Count(source => source.clip) == 1 && islands.Any(source => source.clip && source.clip.name == "world-machines"),
                "A second rapid jump reuses a quiet voice and reaches the latest island.");

            var approach = AcademyWorld.SectionPositions[2] - AcademyWorld.SectionPositions[2].normalized * 18;
            for (int tick = 0; tick < 12; tick++) audio.TickWorld(approach, true, .1f);
            float approachVolume = islands.Max(source => source.volume);
            Require(approachVolume > 0 && approachVolume < fullVolume * .5f, "The approach attenuates the island loop before the bridge ends.");
            options.AmbienceVolume *= .5f;
            audio.Apply(options);
            Require(Mathf.Abs(islands.Max(source => source.volume) - approachVolume * .5f) < .001f,
                "The ambience slider scales both island voices without changing their blend.");
            options.AmbienceVolume *= 2;
            audio.Apply(options);
            for (int tick = 0; tick < 15; tick++) audio.TickWorld(Vector3.zero, true, .1f);
            var harbor = islands.SingleOrDefault(source => source.clip && source.clip.name == "ambience-campus-harbor");
            Require(harbor && harbor.volume > 0 && harbor.clip.channels == 1 && Mathf.Abs(harbor.clip.length - 18) < .01f
                && Vector3.Distance(harbor.transform.position, Vector3.up) < .001f
                && islands.Where(source => source != harbor).All(source => !source.clip && source.volume == 0),
                "Returning to the hub releases the previous island clip and uses one available voice for the harbor.");

            for (int tick = 0; tick < 15; tick++) audio.TickWorld(positions[10], true, .1f);
            Require(islands.All(source => !source.clip || !source.clip.name.StartsWith("world-wild-", StringComparison.Ordinal)),
                "World coordinates alone never activate a wilderness loop outside the scene.");
            for (int tick = 0; tick < 15; tick++) audio.TickWorld(Vector3.zero, true, .1f);
        }

        private static Vector3 WildCenter(string field) =>
            (Vector3)typeof(AcademyWorld).GetField(field, BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);

        private static void ValidateAmbientDetails(AcademyAudio audio, GameOptions options)
        {
            var voice = (AudioSource)Get(audio, "detailVoice");
            Require(voice && !voice.loop && voice.spatialBlend == 1 && voice.maxDistance <= 18 && voice.dopplerLevel == 0,
                "Localized ambience reuses one limited-range mono source without Doppler or looping.");
            var cues = new[] {
                ("ambience-library-pages", new Vector3(-10, 1.2f, -2), false),
                ("ambience-grove-crickets", AcademyWorld.PetRestGardenPosition + Vector3.up * .5f, false),
                ("ambience-workshop-tools", new Vector3(3, 1.1f, -9), false),
                ("ambience-tide-bell", AcademyWorld.ExpeditionCenters[0] + new Vector3(0, 2, 4), false),
                ("ambience-ruin-hinge", AcademyWorld.ExpeditionCenters[1] + new Vector3(0, 1.25f, 4), false),
                ("ambience-star-chimes", AcademyWorld.ExpeditionCenters[2] + new Vector3(0, 2.2f, -4), false),
                ("world-directory-chime", AcademyWorld.SchoolDirectoryPosition + Vector3.up * 1.7f, false),
                ("world-laboratory-glass", AcademyWorld.SchoolStationPosition(1) + Vector3.up * 1.1f, false),
                ("world-machine-relay", AcademyWorld.SchoolStationPosition(2) + Vector3.up * 1.2f, false),
                ("world-greenhouse-wings", AcademyWorld.SchoolStationPosition(3) + Vector3.up * 2, false),
                ("world-atlas-compass", AcademyWorld.SchoolStationPosition(4) + Vector3.up * 1.4f, false),
                ("world-archive-latch", AcademyWorld.SchoolStationPosition(5) + Vector3.up * 1.25f, false),
                ("world-wild-water", WildCenter("WildWorldCenter") + new Vector3(2.8f, .8f, 1.2f), true),
                ("world-wild-stone", WildCenter("WildAnnexCenter") + new Vector3(-1.6f, 1, 1.8f), true),
                ("world-wild-crystal", WildCenter("WildNorthCenter") + new Vector3(4.5f, 1.2f, .1f), true),
                ("ambience-campus-glass", new Vector3(0, 1.75f, -9.25f), false),
                ("ambience-campus-market", AcademyWorld.EmoteShopEntrance + Vector3.up * 1.25f, false),
                ("ambience-campus-garden", LivingCampusArt.BedCenter(0, 0) + Vector3.up * .5f, false),
                ("ambience-campus-garden", LivingCampusArt.BedCenter(0, 5) + Vector3.up * .5f, false),
                ("ambience-expedition-sluice", AcademyWorld.ExpeditionCenters[0] + new Vector3(-.6f, 1.5f, 11.25f), false),
                ("ambience-expedition-masonry", AcademyWorld.ExpeditionCenters[1] + new Vector3(0, 1.4f, 11.1f), false),
                ("ambience-expedition-orrery", AcademyWorld.ExpeditionCenters[2] + new Vector3(3.2f, 1.85f, -10.8f), false),
                ("ambience-frontier-reeds", WildCenter("WildWorldCenter") + new Vector3(-7.9f, .85f, 2.15f), true),
                ("ambience-frontier-woodpecker", WildCenter("WildForestCenter") + new Vector3(-5, 1.8f, 4), true),
                ("ambience-frontier-crystal", WildCenter("WildBasinCenter") + new Vector3(5, 1.1f, 5), true),
                ("ambience-frontier-cliffs", WildCenter("WildNorthCenter") + new Vector3(9.27f, 1.4f, 5.58f), true)
            };
            for (int i = 0; i < cues.Length; i++)
            {
                var (name, position, wilderness) = cues[i];
                for (int tick = 0; tick < 21; tick++) audio.TickWorld(new Vector3(300, 0, 300), true, .1f);
                Require(!voice.clip, "A local cue expires or clears after a distant move.");
                for (int tick = 0; tick < 18; tick++) audio.TickWorld(position, false, .1f, inWilderness: wilderness);
                Require(!voice.clip, "A menu or conversation never starts a nearby cue.");
                for (int tick = 0; tick < 14; tick++) audio.TickWorld(position, true, .1f, inWilderness: wilderness);
                Require(voice.clip && voice.clip.name == name && voice.clip.channels == 1 && voice.volume > 0
                    && Vector3.Distance(voice.transform.position, position) < .001f,
                    "The real authored position selects its original short detail clip: " + name);
            }

            foreach (var suffix in new[] { "grove", "terraces", "ridge" })
            {
                var cue = Resources.Load<AudioClip>("Audio/world-discovery-" + suffix);
                Require(cue && cue.channels == 1 && cue.length > 1 && cue.length < 2,
                    "Each wilderness milestone has a short authored discovery cue: " + suffix);
            }

            float gain = options.AmbienceVolume;
            options.AmbienceVolume = 0;
            audio.Apply(options);
            Require(voice.volume == 0, "Ambience mute also controls the active detail voice.");
            options.AmbienceVolume = gain;
            audio.Apply(options);
            for (int tick = 0; tick < 10; tick++) audio.TickWorld(Vector3.zero, false, .1f, racing: true);
            Require(audio.WindBed.volume == 0 && audio.FountainBed.volume == 0 && voice.volume == 0,
                "The race sound mix has space after campus sounds fade out.");
            for (int tick = 0; tick < 15; tick++) audio.TickWorld(Vector3.zero, true, .1f);
            Require(audio.WindBed.volume > 0 && audio.FountainBed.volume > 0,
                "The usual campus ambience returns on leaving the track.");
        }

        private static void ValidateScore()
        {
            float previousVolume = AudioListener.volume;
            var owner = new GameObject("Academy score fixture");
            try
            {
                var options = new GameOptions { MusicVolume = .35f };
                var audio = owner.AddComponent<AcademyAudio>();
                audio.Initialize(options);
                var scores = owner.GetComponents<AudioSource>().Where(source => source.loop).ToArray();
                var score = scores.Single(source => source.clip && source.clip.name == "numerion-academy-theme");
                var battle = scores.Single(source => source.clip && source.clip.name == "numerion-battle-theme");
                var meridian = scores.Single(source => source.clip && source.clip.name == "numerion-chronicle-meridian");
                var fracture = scores.Single(source => source.clip && source.clip.name == "numerion-chronicle-fracture");
                Require(score.clip && score.clip.name == "numerion-academy-theme" && score.clip.channels == 2
                    && score.clip.length > 60 && score.clip.length < 90 && score.spatialBlend == 0,
                    "The music source loops the authored stereo score in both channels.");
                Require(battle.clip.channels == 2 && battle.clip.length > 20
                    && battle.spatialBlend == 0 && !battle.playOnAwake && battle.volume == 0,
                    "Battle has a separate authored stereo score that begins silent.");
                float worldVolume = score.volume;
                Require(worldVolume > 0 && worldVolume <= options.MusicVolume, "Exploration uses the saved music slider value with headroom.");
                audio.TickWorld(Vector3.zero, false, .1f, true);
                Require(score.volume < worldVolume && score.volume > worldVolume * .43f, "Entering a study panel eases the score down.");
                for (int i = 0; i < 20; i++) audio.TickWorld(Vector3.zero, false, .1f, true);
                Require(Mathf.Abs(score.volume - worldVolume * .43f) < .001f, "Study leaves room for gameplay cues.");
                for (int i = 0; i < 20; i++) audio.TickWorld(Vector3.zero, false, .1f);
                audio.TickWorld(Vector3.zero, false, .1f, battling: true);
                Require(score.volume > 0 && score.volume < worldVolume && battle.volume > 0
                    && score.volume + battle.volume <= worldVolume + .001f, "Battle begins with an overlapping fade and no volume spike.");
                for (int i = 0; i < 20; i++) audio.TickWorld(Vector3.zero, false, .1f, battling: true);
                Require(score.volume == 0 && battle.volume > 0, "Only the battle score stays audible after the crossfade.");
                float battleVolume = battle.volume;
                for (int i = 0; i < 12; i++) audio.TickWorld(Vector3.zero, false, .1f, studying: true, battling: true);
                Require(battle.volume > 0 && battle.volume < battleVolume && score.volume == 0,
                    "Solving a battle question keeps the battle score underneath the question.");
                options.MusicVolume = 0;
                audio.Apply(options);
                Require(score.volume == 0 && battle.volume == 0 && audio.WindBed.volume > 0,
                    "The music slider mutes both tracks independently of ambience.");
                options.MusicVolume = .2f;
                audio.Apply(options);
                audio.TickWorld(Vector3.zero, false, .1f);
                Require(score.volume > 0 && battle.volume > 0, "Finishing the fight fades back into the world score.");
                for (int i = 0; i < 20; i++) audio.TickWorld(Vector3.zero, false, .1f);
                Require(battle.volume == 0 && Mathf.Abs(score.volume - worldVolume * (.2f / .35f)) < .001f,
                    "The world score returns to the adjusted slider value after battle.");
                Require(meridian.clip.channels == 2 && fracture.clip.channels == 2 && meridian.clip.samples == fracture.clip.samples
                    && meridian.clip.frequency == fracture.clip.frequency && meridian.volume == 0 && fracture.volume == 0,
                    "Both chronicle stems are aligned and silent outside story combat.");
                audio.SetChronicleScore(2, .2f, false);
                for (int i = 0; i < 20; i++) audio.TickWorld(Vector3.zero, false, .1f, battling: true);
                float pulse = fracture.volume;
                Require(meridian.volume > 0 && pulse > 0 && score.volume == 0 && battle.volume == 0,
                    "Story replaces the normal duel theme with melody and combat percussion.");
                audio.SetChronicleScore(2, .2f, true);
                for (int i = 0; i < 20; i++) audio.TickWorld(Vector3.zero, false, .1f, battling: true);
                Require(meridian.volume > 0 && fracture.volume < pulse * .35f, "A math question leaves the melody and lowers percussion.");
                options.MusicVolume = 0;
                audio.Apply(options);
                Require(meridian.volume == 0 && fracture.volume == 0, "The music slider also mutes the story stems.");
                options.MusicVolume = .2f;
                audio.Apply(options);
                audio.SetChronicleScore(-1, 1, false);
                for (int i = 0; i < 20; i++) audio.TickWorld(Vector3.zero, false, .1f);
                Require(meridian.volume == 0 && fracture.volume == 0 && battle.volume == 0 && score.volume > 0,
                    "Leaving story combat fades directly back into the academy.");
                var themes = new[] { "cupola", "threshold", "tidal", "mirror", "signal" };
                for (int chapter = 1; chapter <= themes.Length; chapter++)
                {
                    audio.SetChronicleScore(chapter, .6f, false);
                    for (int i = 0; i < 20; i++) audio.TickWorld(Vector3.zero, false, .1f, battling: true);
                    string key = "numerion-saga-" + themes[chapter - 1];
                    Require(meridian.clip && fracture.clip && meridian.clip.name == key && fracture.clip.name == key + "-drive"
                        && meridian.clip.channels == 2 && fracture.clip.channels == 2
                        && meridian.clip.samples == fracture.clip.samples && meridian.clip.frequency == fracture.clip.frequency
                        && meridian.volume > 0 && fracture.volume > 0 && score.volume == 0 && battle.volume == 0,
                        "The boss switches to its own sample-aligned stereo score: " + key);
                }
                float calmTension = fracture.volume;
                audio.SetChronicleScore(5, .6f, false, 1);
                for (int i = 0; i < 20; i++) audio.TickWorld(Vector3.zero, false, .1f, battling: true);
                Require(fracture.volume > calmTension * 1.2f, "The active boss pattern brings the pressure stem forward.");
                foreach (string cue in new[] { "echo", "reveal", "arrival" })
                {
                    var asset = Resources.Load<AudioClip>("Audio/numerion-saga-cue-" + cue);
                    Require(asset && asset.channels == 2 && asset.length >= 1 && asset.length <= 1.3f,
                        "The authored cinematic handoff is present: " + cue);
                }
                ValidateBattleScoreContext(owner.transform);
                Debug.Log("NUMERION_SCORE_PASSED: academy, duel and layered chronicle scores, question ducking and independent music mute.");
            }
            finally
            {
                Object.DestroyImmediate(owner);
                AudioListener.volume = previousVolume;
            }
        }

        private static void ValidateBattleScoreContext(Transform parent)
        {
            var fixture = new GameObject("Battle score context fixture");
            fixture.SetActive(false);
            fixture.transform.SetParent(parent, false);
            var game = fixture.AddComponent<LumenGame>();
            var hud = fixture.AddComponent<LumenHud>();
            var save = new GameSave();
            var companions = new CompanionCollection
            {
                Owned = new List<CompanionProgress> { new CompanionProgress { SpeciesId = "ember", Nickname = "Iskra" } },
                EquippedId = "ember"
            };
            save.PracticeBattle = PetBattleRules.CreatePractice(companions, "score-context", 19);
            Require(save.PracticeBattle != null, "The score test uses a real practice battle.");
            var feature = typeof(LumenHud).GetProperty("FeaturePanel");
            var inBattle = typeof(LumenGame).GetMethod("HasActiveBattleScore", Private);
            typeof(LumenGame).GetProperty("Hud").SetValue(game, hud);
            typeof(LumenGame).GetProperty("Save").SetValue(game, save);
            try
            {
                bool ScoresPanel(string panel)
                {
                    feature.SetValue(hud, panel);
                    return (bool)inBattle.Invoke(game, null);
                }

                Require(!ScoresPanel("ARENA") && !ScoresPanel("") && ScoresPanel("BATTLE") && ScoresPanel("BATTLE-DETAILS"),
                    "A saved fight plays its theme only while playing or inspecting that fight.");
                Require(!ScoresPanel("PET-HELPER"), "The general pet helper keeps the world score.");
                Set(hud, "battleHelper", true);
                Require(ScoresPanel("PET-HELPER"), "A question's battle helper keeps the battle score.");
                PetBattleRules.Forfeit(save.PracticeBattle, 0, save.PracticeBattle.Round);
                Require(!ScoresPanel("BATTLE"), "A finished fight with no animation left returns to the world score.");
            }
            finally { typeof(LumenGame).GetProperty("Save").SetValue(game, null); }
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
