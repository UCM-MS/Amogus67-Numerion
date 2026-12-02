#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using Lumen.Runtime;
using Lumen.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Lumen.Editor
{
    /// <summary>Exercises the production mentor step, actual world collision and expressive avatar hierarchy.</summary>
    public static class NpcLifeValidation
    {
        private static int checks;
        [MenuItem("Numerion/Validate Living Mentors")]
        public static void Run()
        {
            checks=0;WorldLayout world=null;GameObject probe=null;AvatarVisual visual=null;
            bool frozen=WorldAnimation.Frozen;
            try
            {
                WorldAnimation.Frozen=false;
                world=AcademyWorld.Build(true);Physics.SyncTransforms();
                string[] ids={"npc-mira","npc-tobi","npc-ema"};
                for(int role=0;role<ids.Length;role++)
                {
                    var station=world.Stations.Single(s=>s.Id==ids[role]);
                    var collider=station.GetComponent<CapsuleCollider>();
                    Require(collider && collider.isTrigger && collider.radius>=.29f,"Mentor has a moving query capsule without blocking authoritative multiplayer movement.");
                    Vector3 home=station.transform.position;
                    for(int stop=0;stop<4;stop++)
                    {
                        Vector3 from=home+NpcMentorMotion.PatrolOffset(role,stop),to=home+NpcMentorMotion.PatrolOffset(role,stop+1);
                        Require(Vector3.Distance(from,home)<=NpcMentorMotion.MaximumPatrolRadius,"Authored stop remains in the commons interaction neighborhood.");
                        for(int sample=0;sample<=8;sample++)
                        {
                            Vector3 at=Vector3.Lerp(from,to,sample/8f);
                            var floorHits=Physics.RaycastAll(at+Vector3.up*2,Vector3.down,3,~0,QueryTriggerInteraction.Ignore)
                                .Where(h=>h.collider!=collider).OrderBy(h=>h.distance).ToArray();
                            Require(floorHits.Length>0,"NPC patrol has an actual floor.");
                            // Ignore the mentor's own body when checking the already-built world.
                            var overlaps=Physics.OverlapCapsule(at+Vector3.up*.40f,at+Vector3.up*1.52f,.28f,~0,QueryTriggerInteraction.Ignore);
                            Require(overlaps.All(c=>c==collider),"NPC patrol must not cross a pavilion, kiosk, bench or fountain.");
                            Require(floorHits[0].point.y<.2f,"Authored routes stay on the commons floor rather than climbing a prop.");
                        }
                    }
                    var motion=station.gameObject.AddComponent<NpcMentorMotion>();motion.Initialize(null,ids[role]);
                    float travelled=0;bool walked=false;
                    for(int tick=0;tick<1200;tick++)
                    {
                        Vector3 before=station.transform.position;motion.Advance(.05f,Vector3.zero,false);Physics.SyncTransforms();
                        float delta=Vector3.Distance(before,station.transform.position);travelled+=delta;walked|=motion.Walking;
                        Require(delta<=NpcMentorMotion.WalkSpeed*.05f+.0001f,"Mentor cannot teleport between patrol stops.");
                        if(delta>.0001f)Require(Vector3.Angle(station.transform.forward,station.transform.position-before)<=25.01f,"Mentor turns toward a new route before taking a forward step.");
                        Require(Vector3.Distance(home,station.transform.position)<=NpcMentorMotion.MaximumPatrolRadius+.001f,"Patrol remains inside the authored safe radius.");
                        Require(station.transform==motion.transform && collider.transform==motion.transform,"Prompt, body and NPC stay at one actual moving transform.");
                        if(tick%80==0)
                        {
                            Vector3 center=station.transform.TransformPoint(collider.center);
                            Require(Physics.OverlapSphere(center,.10f,~0,QueryTriggerInteraction.Collide).Contains(collider),"Explicit hit queries find the capsule at the mentor's current walking position.");
                            Require(!Physics.OverlapSphere(center,.10f,~0,QueryTriggerInteraction.Ignore).Contains(collider),"Authoritative walking queries ignore the friendly actor volume.");
                        }
                    }
                    Require(walked && travelled>3,"Each mentor actually walks and completes multiple safe segments.");
                    Vector3 near=station.transform.position+Vector3.right*2;
                    motion.Advance(.05f,near,true);Vector3 stopped=station.transform.position;
                    Require(motion.Engaged && !motion.Walking && motion.CurrentGesture==AvatarGesture.Wave,"Approaching a mentor stops walking and triggers a greeting.");
                    Require(motion.Greetings==1,"First approach triggers one greeting.");
                    for(int tick=0;tick<40;tick++)motion.Advance(.05f,near,true);
                    Require(Vector3.Distance(stopped,station.transform.position)<.0001f,"Mentor never walks away during a nearby interaction.");
                    Require(Vector3.Angle(station.transform.forward,Vector3.right)<1,"Mentor turns to face the nearby player.");
                    motion.Advance(.05f,near+Vector3.right*12,true);motion.Advance(.05f,near,true);
                    Require(motion.Greetings==1,"Quickly crossing the greeting boundary cannot spam waves.");
                    stopped=station.transform.position;
                    int greetings=motion.Greetings;Quaternion facing=station.transform.rotation;
                    WorldAnimation.Frozen=true;
                    for(int tick=0;tick<20;tick++)motion.Advance(.1f,home+Vector3.left,true);
                    Require(station.transform.position==stopped && station.transform.rotation==facing && motion.Greetings==greetings,"Photo/reduced-motion freeze preserves position, rotation and greeting state.");
                    WorldAnimation.Frozen=false;
                    NpcMentorMotion.SetTalking(ids[role],true);
                    for(int tick=0;tick<40;tick++)motion.Advance(.05f,Vector3.one*200,false);
                    Require(motion.Engaged && !motion.Walking && station.transform.position==stopped,"Dialogue latch pauses the actual moving mentor even without a bound actor.");
                    Require(motion.CurrentGesture==AvatarGesture.Explain,"Conversation has an explanatory gesture after the welcome.");
                    NpcMentorMotion.SetTalking(null,false);motion.Advance(.05f,Vector3.one*200,false);
                    Require(!motion.Engaged,"Closing/replacing a modal releases all conversation latches.");
                    Vector3 safe=station.transform.position;
                    foreach(float invalid in new[]{float.NaN,float.PositiveInfinity,-1,0})motion.Advance(invalid,near,true);
                    Require(station.transform.position==safe,"Invalid delta cannot poison the patrol state.");
                    Object.DestroyImmediate(motion);station.transform.position=home;
                }
                probe=new GameObject("Numerion isolated mentor obstruction probe");probe.transform.position=new Vector3(1000,0,1000);
                var body=probe.AddComponent<CapsuleCollider>();body.center=new Vector3(0,.94f,0);body.height=1.78f;body.radius=.30f;body.isTrigger=true;
                var obstacle=new GameObject("Mentor obstruction");obstacle.transform.SetParent(probe.transform,false);obstacle.transform.localPosition=new Vector3(.45f,1,.7f);
                var solid=obstacle.AddComponent<BoxCollider>();solid.size=new Vector3(.65f,2,.65f);
                obstacle.transform.SetParent(null,true);
                try
                {
                    var movement=probe.AddComponent<NpcMentorMotion>();movement.Initialize(null,"npc-mira");Physics.SyncTransforms();
                    for(int tick=0;tick<180;tick++)
                    {
                        movement.Advance(.05f,Vector3.zero,false);Physics.SyncTransforms();
                        bool penetration=Physics.ComputePenetration(body,body.transform.position,body.transform.rotation,solid,solid.transform.position,solid.transform.rotation,out _,out float depth);
                        Require(!penetration||depth<.0005f,"A mentor must stop or choose another segment when an actual solid blocks the route.");
                    }
                }
                finally { Object.DestroyImmediate(obstacle); }
                visual=AvatarFactory.Create("Mentor rig validation",new AvatarAppearance{Hair=2,Hat=1,Backpack=1});visual.transform.position=new Vector3(1100,0,1100);
                var head=visual.transform.Find("Customizable explorer/Expressive head pivot");
                Require(head && head.GetComponentsInChildren<MeshRenderer>().Length>=10,"Head rig carries face, eyes, brows, hair, ears and hat together.");
                var eye=head.Find("Eye");Vector3 eyeBefore=eye.position;head.localRotation=Quaternion.Euler(15,25,0);
                Require(Vector3.Distance(eyeBefore,eye.position)>.03f,"Looking/nodding moves the full face rather than leaving eyes behind.");
                visual.ConfigureMentor(1);visual.TickMentor(.05f,false,AvatarGesture.Read,2);
                var book=visual.GetComponentsInChildren<Transform>(true).SingleOrDefault(t=>t.name=="Tobi / open field textbook");
                Require(book && book.gameObject.activeSelf,"Tobi's role gesture has a visible actual 3D open book.");
                visual.TickMentor(.05f,true,AvatarGesture.None,3);Require(!book.gameObject.activeSelf,"Hands are free and role prop is hidden while walking.");
                visual.TickMentor(.05f,false,AvatarGesture.Wave,4);
                var right=visual.transform.Find("Customizable explorer/Right arm");
                Quaternion waveBeginning=right.localRotation;
                for(int frame=1;frame<=8;frame++)visual.TickMentor(.05f,false,AvatarGesture.Wave,4+frame*.05f);
                Require(Quaternion.Angle(waveBeginning,right.localRotation)>5,"Greeting blends through intermediate rig poses rather than snapping.");
                Require(Quaternion.Angle(right.localRotation,Quaternion.identity)>100,"Greeting actually raises the rigged arm.");
                Require(visual.transform.InverseTransformPoint(right.Find("Right forearm/Right hand").position).x>.5f,"Friendly wave lifts the articulated hand outside the face silhouette.");
                Quaternion frozenArm=right.localRotation;WorldAnimation.Frozen=true;visual.TickMentor(.05f,false,AvatarGesture.Read,9);
                Require(right.localRotation==frozenArm,"Freeze preserves actual expressive rig pose.");WorldAnimation.Frozen=false;
                visual.TickMentor(float.NaN,false,AvatarGesture.Read,9);Require(right.localRotation==frozenArm,"Invalid mentor animation delta cannot change the pose.");
                visual.TickMentor(.05f,false,AvatarGesture.Point,.1f,true);
                var mouth=visual.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Smile");
                Require(mouth.localScale.y>.025f,"Speaking uses a restrained facial animation rather than a permanently static face.");
                for(int frame=0;frame<8;frame++)visual.TickMentor(.05f,false,AvatarGesture.Encourage,.2f+frame*.05f);
                Require(Quaternion.Angle(visual.transform.Find("Customizable explorer/Left arm").localRotation,Quaternion.identity)>25,
                    "The encouragement gesture has its own two-arm pose.");
                var mesh=visual.transform.Find("Customizable explorer/Explorer jacket").GetComponent<MeshFilter>().sharedMesh;
                Require(mesh.triangles.Length==132 && mesh.bounds.size==Vector3.one,"All clothing reuses a bounded 44-triangle beveled mesh.");
                var vertices=mesh.vertices;var triangles=mesh.triangles;
                for(int index=0;index<triangles.Length;index+=3)
                {
                    Vector3 a=vertices[triangles[index]],b=vertices[triangles[index+1]],c=vertices[triangles[index+2]];
                    Require(Vector3.Dot(Vector3.Cross(b-a,c-a),(a+b+c)/3)>0,"Every crafted clothing triangle is nondegenerate and faces outward.");
                }
                ValidatePortraitIsolation();
                Debug.Log("NUMERION_NPC_LIFE_PASSED: "+checks+" checks; three real commons patrols, floor/obstruction probes, moving interaction/body alignment, proximity greetings/cooldown/facing, conversation/freeze/invalid-delta behavior, expressive head/arm rig, bounded shared clothing geometry and all-three-role portrait layer/camera/light/release isolation. GPU appearance remains separately tested.");
            }
            finally
            {
                WorldAnimation.Frozen=frozen;NpcMentorMotion.SetTalking(null,false);NpcMentorMotion.BindAll(null);
                if(visual)Object.DestroyImmediate(visual.gameObject);if(probe)Object.DestroyImmediate(probe);if(world?.Root)Object.DestroyImmediate(world.Root);
            }
        }

        private static void ValidatePortraitIsolation()
        {
            GameObject lightOwner=null,fixture=null;
            try
            {
                lightOwner=new GameObject("Numerion portrait-isolation validation light",typeof(Light));
                var light=lightOwner.GetComponent<Light>();int original=unchecked((int)0x87654321);light.cullingMask=original;
                string[] props={"Mira / explorer compass","Tobi / open field textbook","Ema / arena tactics folio"};
                var stageField=typeof(LumenCharacterPreview).GetField("stage",BindingFlags.Instance|BindingFlags.NonPublic);
                var cameraField=typeof(LumenCharacterPreview).GetField("previewCamera",BindingFlags.Instance|BindingFlags.NonPublic);
                Require(stageField!=null&&cameraField!=null,"Production portrait exposes owned stage and camera for logical isolation probes.");
                for(int role=0;role<3;role++)
                {
                    fixture=new GameObject("Numerion actual mentor portrait fixture",typeof(RectTransform),typeof(RawImage),typeof(LumenCharacterPreview));
                    ((RectTransform)fixture.transform).sizeDelta=new Vector2(160,180);
                    var preview=fixture.GetComponent<LumenCharacterPreview>();
                    preview.Initialize(new AvatarAppearance{Pet=0,Hair=role,Hat=role==0?2:0,Backpack=0});
                    preview.ConfigureDialogue(role);
                    var stage=(GameObject)stageField.GetValue(preview);var camera=(Camera)cameraField.GetValue(preview);
                    Require(stage&&camera,"Actual mentor portrait owns a live stage and camera.");
                    var prop=stage.GetComponentsInChildren<Transform>(true).SingleOrDefault(t=>t.name==props[role]);
                    Require(prop&&prop.GetComponentsInChildren<Renderer>(true).Length>0,"Each mentor has actual role-prop geometry in its portrait stage.");
                    Require(prop.GetComponentsInChildren<Renderer>(true).All(r=>r.gameObject.layer==31),"Props added after portrait initialization inherit the reserved preview layer.");
                    Require(stage.GetComponentsInChildren<Renderer>(true).All(r=>r.gameObject.layer==31),"All portrait geometry remains isolated from the world layer.");
                    Require(camera.cullingMask==(1<<31),"Portrait camera renders only its reserved layer.");
                    Require((light.cullingMask&(1<<31))==0,"Existing scene lights exclude the active portrait layer.");
                    Require(stage.GetComponentsInChildren<Light>().All(l=>l.cullingMask==(1<<31)),"Portrait key/fill lights cannot illuminate the game world.");
                    Require(!fixture.GetComponent<RawImage>().raycastTarget,"Dialogue portrait leaves pointer dragging to its parent scroll view.");
                    preview.Release();
                    Require(!stage&&!camera&&!preview.HasRenderingTarget&&fixture.GetComponent<RawImage>().texture==null,"Release destroys the owned portrait stage/camera and clears its rendering target.");
                    Require(light.cullingMask==original,"Closing a portrait restores the exact original scene-light mask.");
                    preview.Release();Require(light.cullingMask==original,"Repeated portrait release preserves the restored scene lights.");
                    Object.DestroyImmediate(fixture);fixture=null;
                }
            }
            finally
            {
                if(fixture)Object.DestroyImmediate(fixture);
                if(lightOwner)Object.DestroyImmediate(lightOwner);
            }
        }
        private static void Require(bool condition,string message)
        { checks++;if(!condition)throw new InvalidOperationException("Numerion NPC validation: "+message); }
    }
}
#endif
