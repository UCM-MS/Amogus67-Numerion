#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using Lumen.World;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Lumen.Editor
{
    /// <summary>Real ten-species world brains, floor/wall probes and presentation rigs; no GPU claim.</summary>
    public static class CompanionLifeValidation
    {
        private static int checks;
        [MenuItem("Numerion/Validate Living Companions")]
        public static void Run()
        {
            checks=0;WorldLayout world=null;GameObject fixture=null;AvatarVisual avatar=null;
            bool frozen=WorldAnimation.Frozen;
            try
            {
                WorldAnimation.Frozen=false;world=AcademyWorld.Build(true);Physics.SyncTransforms();
                fixture=new GameObject("Numerion isolated companion regression");
                var floor=new GameObject("Actual companion test floor",typeof(BoxCollider));floor.transform.SetParent(fixture.transform,false);
                floor.transform.position=new Vector3(1000,-.25f,1100);floor.GetComponent<BoxCollider>().size=new Vector3(12,.5f,12);
                var wall=new GameObject("Actual companion test wall",typeof(BoxCollider));wall.transform.SetParent(fixture.transform,false);
                wall.transform.position=new Vector3(1001.7f,.7f,1099.35f);wall.GetComponent<BoxCollider>().size=new Vector3(.4f,1.4f,4);
                wall.SetActive(false);Physics.SyncTransforms();
                for(int style=1;style<=CompanionModels.MaximumVisualId;style++)
                {
                    avatar=AvatarFactory.Create("Companion validation "+style,new AvatarAppearance{Pet=style,Backpack=0});
                    avatar.transform.SetParent(fixture.transform,false);avatar.transform.position=world.SpawnPosition;
                    Require(avatar.CompanionBehaviour==null&&avatar.GetComponentsInChildren<CompanionLife>(true).Length==0,
                        "Species "+style+": presentation/portrait avatars do not create an autonomous world brain.");
                    var motion=avatar.GetComponentInChildren<CompanionModelMotion>();
                    Require(motion&&motion.Style==style&&!motion.ExternalDriver,"A new pet has the correct presentation-only species rig.");
                    Require(motion.GetComponentsInChildren<Collider>(true).Length==0,"Cosmetic pets do not create multiplayer movement blockers.");
                    var renderers=motion.GetComponentsInChildren<MeshRenderer>(true);
                    Require(renderers.Length>=15&&renderers.Length<=85&&renderers.All(r=>r.sharedMaterial&&r.GetComponent<MeshFilter>().sharedMesh),
                        "Species silhouettes use bounded original mesh/material detail.");
                    Require(motion.AnimatedPartCount>=3,"Every species has a meaningful articulated/blinking presentation rig.");
                    avatar.ConfigureCompanionWorld();var life=avatar.CompanionBehaviour;
                    Require(life&&life.Owner==avatar.transform&&life.HasSafePosition&&motion.ExternalDriver,"Only explicit world binding creates a safe autonomous companion.");
                    var states=new HashSet<CompanionActivity>();
                    for(int tick=0;tick<700;tick++)
                    {
                        life.Advance(.05f);states.Add(life.Activity);
                        Require(Finite(life.transform.position)&&Finite(motion.VisualRig.localPosition)&&Finite(motion.VisualRig.localScale),"All idle positions and species deformations stay finite.");
                        Require(Flat(life.transform.position,avatar.transform.position)<=CompanionLife.IdleRadius+.05f,"Idle discovery remains within the owner's small safe neighborhood.");
                        if(tick%25==0)Require(Physics.Raycast(life.transform.position+Vector3.up,Vector3.down,out _,3,~0,QueryTriggerInteraction.Ignore),"An exploring companion remains above an actual academy floor.");
                    }
                    Require(states.Count>=4&&states.Contains(CompanionActivity.Resting)&&states.Contains(CompanionActivity.Sitting)&&states.Contains(CompanionActivity.Stretching),
                        "An idle owner gets varied exploration/look/play/sit/rest/stretch behaviour rather than a fixed follow animation.");
                    Require(!life.Interact((CompanionAction)999),"An unknown action fails without changing the companion.");
                    Require(life.Interact(CompanionAction.Pet),"A nearby world companion accepts a reward-free pet interaction.");life.Advance(.05f);
                    Require(life.Activity==CompanionActivity.Affection&&motion.Pose==CompanionPose.Affection,"Petting drives the actual affection pose.");
                    for(int tick=0;tick<60;tick++)life.Advance(.05f);
                    Require(life.Interact(CompanionAction.Play),"Play becomes available after the short interaction cooldown.");life.Advance(.05f);
                    Require(life.Activity==CompanionActivity.Playing&&motion.Pose==CompanionPose.Play,"Play has a distinct actual pose.");
                    for(int tick=0;tick<65;tick++)life.Advance(.05f);
                    Require(life.Interact(CompanionAction.Wait),"The owner can ask a nearby pet to wait.");life.Advance(.05f);
                    var waiting=life.transform.position;
                    for(int tick=0;tick<35;tick++)life.Advance(.05f);
                    Require(!life.Following&&Flat(waiting,life.transform.position)<.001f,"Waiting preserves the chosen safe location.");
                    Require(life.Interact(CompanionAction.Follow),"The follow action releases waiting.");
                    for(int tick=0;tick<100;tick++)
                    {
                        avatar.transform.position+=Vector3.forward*.12f;Physics.SyncTransforms();life.Advance(.05f);
                        Require(life.HasSafePosition&&Flat(life.transform.position,avatar.transform.position)<CompanionLife.MaximumOwnerDistance,
                            "Following crosses an actual commons/bridge route without falling behind indefinitely.");
                    }
                    for(int tick=0;tick<70;tick++)life.Advance(.05f);
                    Require(life.Activity!=CompanionActivity.Following,"When its owner stops the pet settles instead of looping a walking gait forever.");
                    Require(life.Interact(CompanionAction.Recall),"Recall requests a local reunion without awarding learning progress.");
                    bool greeted=false;
                    for(int tick=0;tick<70;tick++){life.Advance(.05f);greeted|=life.Activity==CompanionActivity.Greeting&&motion.Pose==CompanionPose.Greet;}
                    Require(greeted,"A returning companion recognises its stationary owner with an actual greeting pose.");
                    Require(float.IsFinite(life.TravelSpeed)&&life.TravelSpeed>=0&&life.TravelSpeed<=8.8f,"Eased travel stays bounded through follow, braking and reunion.");
                    avatar.transform.position+=Vector3.up*.35f;life.Advance(.05f);
                    Require(life.Activity==CompanionActivity.Jumping&&motion.Pose==CompanionPose.Jump,"The companion reacts to an actual owner jump.");
                    avatar.transform.position-=Vector3.up*.35f;
                    var position=life.transform.position;var rotation=life.transform.rotation;var rigPosition=motion.VisualRig.localPosition;
                    WorldAnimation.Frozen=true;life.Advance(.1f);motion.ApplyPose(.1f,CompanionPose.Strike);
                    Require(life.transform.position==position&&life.transform.rotation==rotation&&motion.VisualRig.localPosition==rigPosition,
                        "Photo/reduced-motion freeze preserves the actual world and model pose.");
                    Require(!life.Interact(CompanionAction.Play),"A frozen world does not start an invisible play interaction.");WorldAnimation.Frozen=false;
                    foreach(float invalid in new[]{float.NaN,float.PositiveInfinity,-1,0})life.Advance(invalid);
                    motion.ApplyPose(float.NaN,CompanionPose.Strike);
                    Require(life.transform.position==position&&motion.VisualRig.localPosition==rigPosition,"Invalid deltas cannot corrupt companion state or meshes.");
                    avatar.transform.position=AcademyWorld.ExpeditionAnchors[0];Physics.SyncTransforms();
                    for(int tick=0;tick<5;tick++)life.Advance(.05f);
                    Require(life.HasSafePosition&&Flat(life.transform.position,avatar.transform.position)<CompanionLife.IdleRadius,
                        "Portal-scale owner teleports recover the pet onto a real safe destination floor.");
                    avatar.transform.position=new Vector3(1300,.15f,1300);Physics.SyncTransforms();
                    for(int tick=0;tick<5;tick++)life.Advance(.05f);
                    Require(!life.HasSafePosition&&!motion.VisualRig.gameObject.activeSelf,"Missing floor hides the cosmetic model instead of walking or hovering across empty sky.");
                    avatar.transform.position=new Vector3(1000,.05f,1100);Physics.SyncTransforms();
                    for(int tick=0;tick<5;tick++)life.Advance(.05f);
                    Require(life.HasSafePosition&&motion.VisualRig.gameObject.activeSelf,"A pet safely reappears after its owner returns to valid ground.");
                    Require(life.Interact(CompanionAction.Play),"A companion on the isolated real floor can begin a physical play interaction.");
                    var playStart=life.transform.position;float playTravel=0;bool playGait=false;
                    for(int tick=0;tick<60;tick++)
                    {
                        life.Advance(.05f);Physics.SyncTransforms();playTravel=Mathf.Max(playTravel,Flat(playStart,life.transform.position));
                        playGait|=motion.Pose==CompanionPose.Play&&motion.LocomotionBlend>.1f;
                        Require(life.HasSafePosition&&Flat(life.transform.position,avatar.transform.position)<=CompanionLife.IdleRadius+.002f,
                            "Every actual playful arc remains above a probed floor and inside the small owner neighborhood.");
                    }
                    if(style==1||style==10)Require(playTravel>.06f&&playGait,"Energetic fox/rabbit play makes actual safe travel with coordinated feet, beyond bobbing in one place.");
                    if(style==2||style==6||style==7)Require(playTravel<.001f,"Robot/armour/shell species retain a planted personality during play instead of sliding around an ungrounded loop.");
                    wall.SetActive(true);Physics.SyncTransforms();
                    var probe=life.gameObject.AddComponent<CapsuleCollider>();probe.isTrigger=true;probe.radius=.25f;probe.height=1.18f;
                    probe.center=Vector3.up*(.64f-CompanionLife.RootHeight(style));
                    avatar.transform.position+=Vector3.right*2.5f;Physics.SyncTransforms();
                    for(int tick=0;tick<160;tick++)
                    {
                        life.Advance(.05f);Physics.SyncTransforms();
                        bool intersects=Physics.ComputePenetration(probe,probe.transform.position,probe.transform.rotation,wall.GetComponent<BoxCollider>(),wall.transform.position,wall.transform.rotation,out _,out float depth);
                        Require(!intersects||depth<.001f,"Actual sweep/overlap probes prevent a companion from crossing a solid wall.");
                    }
                    Object.DestroyImmediate(probe);wall.SetActive(false);
                    avatar.transform.position=new Vector3(1005.5f,.05f,1100);Physics.SyncTransforms();
                    for(int tick=0;tick<220;tick++)
                    {
                        life.Advance(.05f);
                        Require(!life.HasSafePosition||life.transform.position.x<=1006-CompanionLife.Footprint+.002f,
                            "The complete grounded footprint stays back from an actual island/floor edge.");
                    }
                    ValidateBattleRig(motion,style);
                    if(style>10)ValidateFrontierEquipment(fixture.transform,style);
                    avatar.ConfigureCompanionWorld(false);
                    Require(avatar.CompanionBehaviour==null&&!motion.ExternalDriver&&motion.VisualRig.gameObject.activeSelf,
                        "Returning to presentation-only mode releases the brain and restores a visible static rig.");
                    Object.DestroyImmediate(avatar.gameObject);avatar=null;
                }
                Debug.Log("NUMERION_COMPANION_LIFE_PASSED: "+checks+" checks; all "+CompanionModels.MaximumVisualId+" species, varied idle states, reward-free pet/play/wait/follow, actual bridge/floor/edge/wall probes, owner jump/portal recovery, missing-floor hiding, finite/freeze guards, fitted frontier equipment and shared battle presentation poses.");
            }
            finally
            { WorldAnimation.Frozen=frozen;if(avatar)Object.DestroyImmediate(avatar.gameObject);if(fixture)Object.DestroyImmediate(fixture);if(world?.Root)Object.DestroyImmediate(world.Root); }
        }

        private static void ValidateFrontierEquipment(Transform parent,int style)
        {
            for(int gear=1;gear<=2;gear++)
            {
                var pet=CompanionModels.Build(parent,style,new Color(.36f,.71f,.70f),gear);
                try
                {
                    var motion=pet.GetComponent<CompanionModelMotion>();
                    string attachment=gear==1?"Companion expedition scarf":"Companion earned crown";
                    var fitted=pet.GetComponentsInChildren<Transform>().SingleOrDefault(item=>item.name==attachment);
                    Require(motion.Style==style&&fitted&&fitted.GetComponentsInChildren<MeshRenderer>().Length>=3,
                        "Frontier species "+style+" keeps its distinct rig and fitted gear "+gear+".");
                }
                finally { Object.DestroyImmediate(pet.gameObject); }
            }
        }

        private static void ValidateBattleRig(CompanionModelMotion motion,int style)
        {
            var rootPosition=motion.transform.position;motion.ResetPose();
            for(int frame=0;frame<5;frame++)motion.ApplyPose(.05f,CompanionPose.Strike);
            Require(motion.VisualRig.localPosition.z>.04f,"Species "+style+": strike is an actual bounded forward model pose.");
            motion.ResetPose();for(int frame=0;frame<4;frame++)motion.ApplyPose(.05f,CompanionPose.Hit);
            Require(motion.VisualRig.localPosition.z<-.025f,"Hit reaction differs from the attack pose.");
            motion.ResetPose();for(int frame=0;frame<10;frame++)motion.ApplyPose(.05f,CompanionPose.Guard);
            Require(motion.VisualRig.localPosition.y<-.04f&&(motion.RigidBody?motion.VisualRig.localScale.y>.999f:motion.VisualRig.localScale.y<.97f),
                "Guard crouches through real joints while rigid robots/shells keep their authored proportions.");
            motion.ResetPose();for(int frame=0;frame<10;frame++)motion.ApplyPose(.05f,CompanionPose.Defeat);
            Require(Quaternion.Angle(motion.VisualRig.localRotation,Quaternion.identity)>50,"Defeat has its own persistent presentation pose.");
            Require(motion.transform.position==rootPosition,"Battle presentation never moves the actor's authoritative/root transform.");
            motion.ResetPose();Require(motion.VisualRig.localPosition==Vector3.zero&&motion.VisualRig.localScale==Vector3.one,"Pooled actors can restore their exact construction pose.");
        }
        private static bool Finite(Vector3 v)=>float.IsFinite(v.x)&&float.IsFinite(v.y)&&float.IsFinite(v.z);
        private static float Flat(Vector3 a,Vector3 b){a.y=b.y=0;return Vector3.Distance(a,b);}
        private static void Require(bool condition,string message)
        { checks++;if(!condition)throw new InvalidOperationException("Numerion companion life validation: "+message); }
    }
}
#endif
