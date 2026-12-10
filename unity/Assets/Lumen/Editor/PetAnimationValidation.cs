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
    /// <summary>Actual constructed rigs and deterministic poses. Does not claim a rendered/GPU result.</summary>
    public static class PetAnimationValidation
    {
        private struct Frame
        {
            public Vector3 Position,Scale;
            public Quaternion Rotation;
            public Frame(Transform item){Position=item.localPosition;Scale=item.localScale;Rotation=item.localRotation;}
        }
        private static int checks;
        [MenuItem("Numerion/Validate Pet Animation")]
        public static void Run()
        {
            checks=0;bool frozen=WorldAnimation.Frozen;GameObject fixture=null;
            try
            {
                WorldAnimation.Frozen=false;fixture=new GameObject("Numerion isolated ten-species animation regression");
                fixture.transform.SetPositionAndRotation(new Vector3(17,3,-8),Quaternion.Euler(0,37,0));
                for(int style=1;style<=10;style++)
                {
                    Transform root=CompanionModels.Build(fixture.transform,style,new Color(.27f,.64f,.72f),2);
                    var motion=root.GetComponent<CompanionModelMotion>();motion.ExternalDriver=true;
                    Transform[] nodes=root.GetComponentsInChildren<Transform>(true);
                    var renderers=root.GetComponentsInChildren<MeshRenderer>(true);
                    Frame[] rest=Capture(nodes);var rootPosition=root.position;var rootRotation=root.rotation;var rootScale=root.localScale;
                    Require(root.GetComponentsInChildren<CompanionLife>(true).Length==0&&root.GetComponentsInChildren<Collider>(true).Length==0
                        &&root.GetComponentsInChildren<Light>(true).Length==0,"Species "+style+": standalone/profile/battle models remain presentation-only and light/collider free.");
                    Require(renderers.Length>=20&&renderers.Length<=85&&renderers.All(r=>r.sharedMaterial&&r.GetComponent<MeshFilter>()&&r.GetComponent<MeshFilter>().sharedMesh),
                        "Every detailed species retains a bounded shared mesh/material silhouette.");
                    Require(motion.AnimatedPartCount>=4,"Each species has secondary articulation as well as blinking.");
                    ValidateGear(motion,style);
                    ValidateCraft(root,motion,nodes,style);
                    ValidateBlink(motion,nodes);
                    ValidateGait(motion,nodes,rest,style);
                    ValidateInteractions(motion,nodes,rest,style);
                    ValidateAttention(motion,nodes,style);
                    ValidateBattleIntent(motion,nodes,style);
                    foreach(CompanionPose pose in Enum.GetValues(typeof(CompanionPose)))
                    {
                        for(int tick=0;tick<55;tick++)
                        {
                            motion.SetLocomotion(6.4f,tick<28?140:-140);motion.ApplyPose(.025f,pose);
                            ValidateFiniteBounded(nodes,root);
                        }
                        Require(root.position==rootPosition&&root.rotation==rootRotation&&root.localScale==rootScale,
                            "All world/care/battle poses preserve the actual actor root transform.");
                    }
                    var held=Capture(nodes);var heldPose=motion.Pose;WorldAnimation.Frozen=true;
                    motion.SetLocomotion(9,-300);motion.ApplyPose(.1f,CompanionPose.Play);
                    Require(Same(nodes,held)&&motion.Pose==heldPose,"Photo/reduced-motion freeze preserves every articulated part and current pose.");
                    WorldAnimation.Frozen=false;
                    foreach(float invalid in new[]{float.NaN,float.PositiveInfinity,-1,0})motion.ApplyPose(invalid,CompanionPose.Play);
                    motion.ApplyPose(.05f,CompanionPose.Play,float.NaN);motion.SetLocomotion(float.NaN,0);motion.SetLocomotion(0,float.PositiveInfinity);
                    Require(Same(nodes,held)&&motion.Pose==heldPose,"Invalid time/intensity inputs cannot corrupt the actual rig or switch its pose.");
                    motion.ResetPose();Require(Same(nodes,rest),"ResetPose restores every construction transform, including new ear/tail/wing joints and eye scales.");
                    Require(root.GetComponentsInChildren<Transform>(true).Length==nodes.Length&&root.GetComponentsInChildren<MeshRenderer>(true).Length==renderers.Length,
                        "Repeated animation creates no new nodes, meshes or renderers.");
                    Object.DestroyImmediate(root.gameObject);
                    Require(fixture.transform.childCount==0,"Destroying a presentation actor removes its entire bounded articulated hierarchy.");
                }
                Debug.Log("NUMERION_PET_ANIMATION_PASSED: "+checks+" checks; ten actual detailed rigs with fitted scarf/diadem clearance and attachment, shared iris/mouth/toe/wing meshes, grounded guard soles, visible species gait, speed/turn anticipation, smooth transitions, actual owner gaze, secondary articulation/blinks, every care/world/battle pose finite and bounded, immutable roots, reset/freeze/invalid-input guards and hierarchy cleanup. Headless transform validation; no GPU or synchronization claim.");
            }
            finally { WorldAnimation.Frozen=frozen;if(fixture)Object.DestroyImmediate(fixture); }
        }

        private static void ValidateGear(CompanionModelMotion motion, int style)
        {
            var anchor = motion.HeadRig ? motion.HeadRig : motion.VisualRig;
            var crown = anchor.Find("Companion earned crown");
            Require(crown && crown.parent == anchor, "Species " + style + ": equipped diadem follows its real head or soft body.");
            var crownBand = crown.Find("Hammered crown band").GetComponent<MeshFilter>();
            var eyes = motion.VisualRig.GetComponentsInChildren<MeshFilter>()
                .Where(part => part.name == "Companion eye" || part.name == "Owl pupil").ToArray();
            Require(crownBand.sharedMesh.vertexCount <= 240 && eyes.Length == 2,
                "The headpiece uses one bounded mesh and the two real eye parts remain present.");
            float crownBase = GearMeshHeightRange(motion.VisualRig, crownBand).min;
            float eyePeak = eyes.Max(eye => GearMeshHeightRange(motion.VisualRig, eye).max);
            Require(crownBase > eyePeak, "Species " + style + ": diadem starts above both eyes.");
            var crownPosition = crown.localPosition;
            var crownRotation = crown.localRotation;
            motion.SetAttention(new Vector3(2, 1, .4f));
            for (int tick = 0; tick < 25; tick++) motion.ApplyPose(.025f, CompanionPose.Curious);
            Require(crown.localPosition == crownPosition && crown.localRotation == crownRotation,
                "Looking around cannot lag the wearable behind its presentation anchor.");
            if (style == 7)
                Require(anchor.name == "Turtle head pivot" && anchor.localPosition.z > .46f,
                    "Geora's diadem travels with its extending head rather than remaining on the shell.");
            motion.ResetPose();

            var scarfPet = CompanionModels.Build(motion.transform.parent, style, new Color(.27f,.64f,.72f), 1);
            try
            {
                var scarfMotion = scarfPet.GetComponent<CompanionModelMotion>();
                var rig = scarfMotion.VisualRig;
                var collar = rig.Find("Companion expedition scarf");
                var scarf = collar ? collar.Find("Companion scarf pennant") : null;
                Require(collar && scarf && !rig.GetComponentsInChildren<Transform>().Any(part => part.name == "Companion earned crown"),
                    "Only the equipped garment is built, with its fold mounted under the real collar.");
                var parts = collar.GetComponentsInChildren<MeshFilter>();
                float neckline = parts.Max(part => GearMeshHeightRange(rig, part).max);
                float lowestEye = rig.GetComponentsInChildren<MeshFilter>()
                    .Where(part => part.name == "Companion eye" || part.name == "Owl pupil")
                    .Min(part => GearMeshHeightRange(rig, part).min);
                Require(parts.Length == 5 && neckline < lowestEye && parts.All(part => part.sharedMesh.vertexCount <= 320),
                    "The scarf uses five compact attachments and its cut stays below both eyes.");
                var initial = scarf.localRotation;
                float greatestFlutter = 0;
                for (int tick = 0; tick < 45; tick++)
                {
                    scarfMotion.SetLocomotion(6.3f, 130);
                    scarfMotion.ApplyPose(.025f, CompanionPose.Walk);
                    greatestFlutter = Mathf.Max(greatestFlutter, Quaternion.Angle(initial, scarf.localRotation));
                }
                Require(greatestFlutter > 1f, "The visible hem bends with locomotion.");
                scarfMotion.ResetPose();
                Require(scarf.localRotation == initial, "Reset also restores the fitted cloth.");
            }
            finally { Object.DestroyImmediate(scarfPet.gameObject); }
        }

        private static (float min, float max) GearMeshHeightRange(Transform reference, MeshFilter part)
        {
            var local = reference.worldToLocalMatrix * part.transform.localToWorldMatrix;
            float low = float.PositiveInfinity, high = float.NegativeInfinity;
            foreach (var vertex in part.sharedMesh.vertices)
            {
                float height = local.MultiplyPoint3x4(vertex).y;
                low = Mathf.Min(low, height);
                high = Mathf.Max(high, height);
            }
            return (low, high);
        }

        private static void ValidateCraft(Transform root,CompanionModelMotion motion,Transform[] nodes,int style)
        {
            var craft=root.GetComponentsInChildren<MeshFilter>(true).Where(item=>item.name.StartsWith("Companion crafted")).ToArray();
            int vertices=craft.Sum(item=>item.sharedMesh.vertexCount);
            Require(craft.Length>=4&&craft.Length<=12&&vertices<=4500,"Species "+style+": crafted lines remain merged into at most twelve bounded renderer attachments and 4500 added drawn vertices.");
            Require(craft.All(item=>item.GetComponent<MeshRenderer>().shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.Off),"Fine inlays add no shadow-casting draws or noisy facial self-shadows.");
            var iris=craft.Where(item=>item.name=="Companion crafted iris").ToArray();
            Require(iris.Length==2&&iris[0].sharedMesh==iris[1].sharedMesh&&iris.All(item=>item.transform.parent.name=="Companion eye"||item.transform.parent.name=="Owl pupil"),
                "Inset irises share geometry and inherit the actual eye blink instead of leaving floating open-eye decals.");
            Require(motion.MouthRig&&motion.MouthRig.GetComponentInChildren<MeshFilter>().sharedMesh.vertexCount>=120,"Each species owns an actual curved mouth with its own bounded expression pivot.");
            if(style==1||style==3||style==5||style==7||style==10)
                Require(root.GetComponentsInChildren<MeshFilter>().Any(item=>item.sharedMesh==AvatarCraftDetails.PawMesh)&&AvatarCraftDetails.PawMesh.vertexCount>=160,
                    "Animal feet share an actual three-toe/ankle silhouette while preserving their authored floor height.");
            if(style==6)Require(root.GetComponentsInChildren<MeshFilter>().Count(item=>item.sharedMesh==AvatarCraftDetails.ClovenHoofMesh)==4,"All four guardian hooves have a geometric cloven separation.");
            string joint=style==2?"Robot grip finger joint":style==5?"Dragon distal tail hinge":style==8?"Manta distal tail joint":style==9?"Beetle mandible hinge":style==10?"Rabbit tail pivot":null;
            if(joint!=null)Require(root.GetComponentsInChildren<Transform>().Any(item=>item.name==joint),"Species-specific distal gripper/tail/jaw anatomy is articulated, not a single rigid decorative mesh.");
            var shared=new HashSet<Mesh>(craft.Select(item=>item.sharedMesh));
            Transform twin=CompanionModels.Build(root.parent,style,new Color(.27f,.64f,.72f),2);
            try
            {
                var repeated=twin.GetComponentsInChildren<MeshFilter>(true).Where(item=>item.name.StartsWith("Companion crafted")).ToArray();
                Require(repeated.Length==craft.Length&&repeated.All(item=>shared.Contains(item.sharedMesh)),"Repeated world/profile/battle pets reuse every cached detail mesh.");
            }
            finally { Object.DestroyImmediate(twin.gameObject); }
            Require(craft.All(item=>item.sharedMesh),"Releasing another preview does not destroy shared species craftsmanship.");
            motion.ResetPose();var mouthRest=new Frame(motion.MouthRig);
            for(int tick=0;tick<35;tick++)motion.ApplyPose(.025f,CompanionPose.Play);
            Require(Vector3.Distance(motion.MouthRig.localScale,mouthRest.Scale)>.04f,"Play changes the actual mouth mesh through a smooth expression channel.");
            if(motion.ChestRig)
            {
                motion.ResetPose();float low=motion.ChestRig.localScale.y,high=low;
                for(int tick=0;tick<100;tick++){motion.ApplyPose(.025f,CompanionPose.Idle);low=Mathf.Min(low,motion.ChestRig.localScale.y);high=Mathf.Max(high,motion.ChestRig.localScale.y);}
                Require(high-low>.002f,"Organic idle breathing changes the actual chest independently of its planted feet.");
            }
            motion.ResetPose();
            var feet=nodes.Where(item=>item.parent==motion.VisualRig&&(item.name.Contains("paw")||item.name.Contains("hoof")||item.name.Contains("foot")||item.name.Contains("copper wheel")))
                .Select(item=>item.GetComponent<MeshRenderer>()).Where(item=>item).ToArray();
            float[] soles=feet.Select(item=>item.bounds.min.y).ToArray();
            for(int tick=0;tick<55;tick++)motion.ApplyPose(.025f,CompanionPose.Guard);
            for(int foot=0;foot<feet.Length;foot++)Require(Mathf.Abs(feet[foot].bounds.min.y-soles[foot])<.012f,"A guarded crouch keeps actual sole geometry at its resting floor height.");
            if(motion.RigidBody)
            {
                foreach(var pose in new[]{CompanionPose.Sit,CompanionPose.Rest,CompanionPose.Stretch})
                {
                    motion.ResetPose();for(int tick=0;tick<60;tick++)motion.ApplyPose(.025f,pose);
                    Require(Vector3.Distance(motion.VisualRig.localScale,Vector3.one)<.001f,"Rigid robot/armour/shell silhouettes articulate rather than visibly squashing like gel.");
                }
            }
            motion.ResetPose();
            Debug.Log("NUMERION_PET_CRAFT_BUDGET: species="+style+" renderers="+root.GetComponentsInChildren<MeshRenderer>(true).Length+" craftAttachments="+craft.Length+" craftDrawnVertices="+vertices);
        }

        private static void ValidateBlink(CompanionModelMotion motion,Transform[] nodes)
        {
            motion.ResetPose();int eye=Array.FindIndex(nodes,t=>t.name=="Companion eye"||t.name=="Owl pupil");
            Require(eye>=0,"Every species has an actual articulated eye.");float open=nodes[eye].localScale.y,min=open,max=open;
            for(int tick=0;tick<250;tick++){motion.ApplyPose(.025f,CompanionPose.Idle);min=Mathf.Min(min,nodes[eye].localScale.y);max=Mathf.Max(max,nodes[eye].localScale.y);}
            Require(min<open*.65f&&max>open*.95f,"Idle eyes visibly blink and reopen instead of remaining permanently squashed.");
        }

        private static void ValidateGait(CompanionModelMotion motion,Transform[] nodes,Frame[] rest,int style)
        {
            motion.ResetPose();motion.SetLocomotion(1.2f,0);
            for(int tick=0;tick<45;tick++)motion.ApplyPose(.025f,CompanionPose.Walk);
            Require(motion.LocomotionBlend>.99f&&Mathf.Abs(motion.PresentationSpeed-1.2f)<.02f,"A real walk blends in and follows its supplied ground speed.");
            Frame[] slow=Capture(nodes);motion.ResetPose();motion.SetLocomotion(6.8f,0);
            for(int tick=0;tick<45;tick++)motion.ApplyPose(.025f,CompanionPose.Walk);
            Require(motion.PresentationSpeed>6.7f&&Different(nodes,slow,.01f,3),"Running changes the actual gait, rather than replaying an identical idle bob.");
            bool limbMoved=false;
            for(int i=1;i<nodes.Length;i++)if(nodes[i].name.Contains("paw")||nodes[i].name.Contains("hoof")||nodes[i].name.Contains("foot")||nodes[i].name.Contains("copper wheel"))
                limbMoved|=Vector3.Distance(nodes[i].localPosition,rest[i].Position)>.02f||Quaternion.Angle(nodes[i].localRotation,rest[i].Rotation)>4;
            if(style!=4&&style!=8)Require(limbMoved,"Grounded/winged species articulate an actual foot, hoof, paw or rolling wheel during locomotion.");
            Frame[] straight=Capture(nodes);motion.ResetPose();motion.SetLocomotion(6.8f,160);
            for(int tick=0;tick<45;tick++)motion.ApplyPose(.025f,CompanionPose.Walk);
            Require(Different(nodes,straight,.01f,3),"Turning changes the actual model lean/head anticipation at the same forward speed.");
            for(int tick=0;tick<65;tick++)motion.ApplyPose(.025f,CompanionPose.Idle);
            Require(motion.LocomotionBlend==0&&motion.PresentationSpeed==0,"Stopping completely releases the locomotion blend and ground-speed channel.");
        }

        private static void ValidateInteractions(CompanionModelMotion motion,Transform[] nodes,Frame[] rest,int style)
        {
            motion.ResetPose();for(int tick=0;tick<24;tick++)motion.ApplyPose(.025f,CompanionPose.Affection);
            Frame[] pet=Capture(nodes);Require(Different(nodes,rest,.015f,4),"Species "+style+": petting has an actual receptive gesture.");
            motion.ResetPose();for(int tick=0;tick<24;tick++)motion.ApplyPose(.025f,CompanionPose.Play);
            Require(Different(nodes,pet,.025f,6),"Species "+style+": play performs a visible trick distinct from being petted.");
            Frame[] playing=Capture(nodes);motion.ApplyPose(.016f,CompanionPose.Rest);
            for(int i=1;i<nodes.Length;i++)
            {
                Require(Vector3.Distance(nodes[i].localPosition,playing[i].Position)<.12f
                    &&Quaternion.Angle(nodes[i].localRotation,playing[i].Rotation)<28
                    &&Vector3.Distance(nodes[i].localScale,playing[i].Scale)<.15f,
                    "Interaction-to-idle transitions blend individual joints without a one-frame pose snap.");
            }
            motion.ResetPose();var baseline=Capture(nodes);float largestJointChange=0;
            for(int tick=0;tick<110;tick++)
            {
                motion.ApplyPose(.025f,CompanionPose.Play);
                for(int i=1;i<nodes.Length;i++)if(nodes[i]!=motion.VisualRig)
                    largestJointChange=Mathf.Max(largestJointChange,Quaternion.Angle(nodes[i].localRotation,baseline[i].Rotation));
            }
            Require(largestJointChange>5,"Play moves real secondary/head/limb joints, beyond translating the whole pet up and down.");
            motion.ResetPose();for(int tick=0;tick<24;tick++)motion.ApplyPose(.025f,CompanionPose.Greet);
            Frame[] greeting=Capture(nodes);
            Require(Different(nodes,pet,.015f,4),"Species "+style+": reunion has its own welcoming gesture distinct from being petted.");
            motion.ResetPose();for(int tick=0;tick<36;tick++)motion.ApplyPose(.025f,CompanionPose.Stretch);
            Require(Different(nodes,greeting,.015f,4),"Stretching articulates a different species pose from its greeting.");
        }

        private static void ValidateAttention(CompanionModelMotion motion,Transform[] nodes,int style)
        {
            motion.ResetPose();motion.SetAttention(new Vector3(2,1,1));
            for(int tick=0;tick<40;tick++)motion.ApplyPose(.025f,CompanionPose.Sit);
            Frame[] right=Capture(nodes);
            Require(motion.AttentionYaw>50&&motion.AttentionYaw<=58&&motion.AttentionPitch>=-23&&motion.AttentionPitch<0,
                "Species "+style+": an actual owner direction produces bounded yaw and an upward gaze.");
            motion.ResetPose();motion.SetAttention(new Vector3(-2,1,1));
            for(int tick=0;tick<40;tick++)motion.ApplyPose(.025f,CompanionPose.Sit);
            Require(motion.AttentionYaw< -50&&motion.AttentionYaw>=-58&&Different(nodes,right,.005f,8),
                "Moving the owner to the other side changes actual head/soft-body transforms while sitting.");
            float yaw=motion.AttentionYaw,pitch=motion.AttentionPitch;
            motion.SetAttention(new Vector3(float.NaN,0,1));motion.SetAttention(new Vector3(0,float.PositiveInfinity,1));motion.SetAttention(Vector3.zero);
            Require(motion.AttentionYaw==yaw&&motion.AttentionPitch==pitch,"Invalid/zero attention directions do not corrupt an existing pose.");
            for(int tick=0;tick<70;tick++)motion.ApplyPose(.025f,CompanionPose.Strike);
            Require(Mathf.Abs(motion.AttentionYaw)<.02f&&Mathf.Abs(motion.AttentionPitch)<.02f,
                "Combat poses release the owner gaze instead of aiming a battle pet away from its opponent.");
            motion.ResetPose();Require(motion.AttentionYaw==0&&motion.AttentionPitch==0,"Pooled/profile actors reset the world attention channel completely.");
        }

        private static void ValidateBattleIntent(CompanionModelMotion motion,Transform[] nodes,int style)
        {
            motion.ResetPose();var rootPosition=motion.transform.position;var rootRotation=motion.transform.rotation;
            motion.SetBattleIntent(0,0,1);for(int tick=0;tick<10;tick++)motion.ApplyPose(.025f,CompanionPose.Guard);
            Frame[] prepared=Capture(nodes);
            motion.SetBattleIntent(1,0,0);for(int tick=0;tick<10;tick++)motion.ApplyPose(.025f,CompanionPose.Strike);
            Require(Different(nodes,prepared,.012f,4),"Species "+style+": the confirmed release changes actual body/secondary/face joints from its planted anticipation.");
            Require(motion.BattleSwing==1&&motion.BattleRecoil==0&&motion.BattleBrace==0,"Confirmed battle channels retain the caller's normalized phase independently of pose-change timers.");
            Frame[] release=Capture(nodes);motion.SetBattleIntent(1,0,0);motion.ApplyPose(.001f,CompanionPose.Strike);
            for(int node=1;node<nodes.Length;node++)Require(Vector3.Distance(nodes[node].localPosition,release[node].Position)<.035f
                &&Quaternion.Angle(nodes[node].localRotation,release[node].Rotation)<5,"A duplicate same-phase release blends, rather than restarting or snapping a joint.");
            motion.SetBattleIntent(0,1,0);for(int tick=0;tick<10;tick++)motion.ApplyPose(.025f,CompanionPose.Hit);
            Require(Different(nodes,release,.012f,4),"Species "+style+": confirmed directional recoil has a physical joint pose distinct from its attack.");
            ValidateFiniteBounded(nodes,motion.transform);
            if(motion.RigidBody)Require(Vector3.Distance(motion.VisualRig.localScale,Vector3.one)<.001f,"Actual confirmed robot/armour/shell attacks preserve rigid authored proportions.");
            Frame[] held=Capture(nodes);WorldAnimation.Frozen=true;motion.SetBattleIntent(0,0,0);motion.ApplyPose(.05f,CompanionPose.Idle);
            Require(Same(nodes,held)&&motion.BattleRecoil==1,"Freeze holds both the visible battle joints and the sampled confirmed intent channels.");WorldAnimation.Frozen=false;
            motion.SetBattleIntent(float.NaN,0,0);motion.SetBattleIntent(0,float.PositiveInfinity,0);
            Require(motion.BattleRecoil==1&&motion.BattleSwing==0,"Invalid cosmetic battle channels cannot corrupt an existing confirmed pose.");
            motion.SetBattleIntent(0,0,0);for(int tick=0;tick<80;tick++)motion.ApplyPose(.025f,CompanionPose.Idle);
            Require(Mathf.Abs(motion.VisualRig.localPosition.z)<.004f&&motion.BattleRecoil==0,"Recovery releases all forward/recoil intent instead of leaving a pet permanently braced.");
            Require(motion.transform.position==rootPosition&&motion.transform.rotation==rootRotation,"Species battle personality never moves the actual actor root or authoritative physics.");
            motion.ResetPose();Require(motion.BattleSwing==0&&motion.BattleRecoil==0&&motion.BattleBrace==0,"A pooled/portrait reset removes all battle-only intent.");
        }

        private static Frame[] Capture(Transform[] nodes)=>nodes.Select(t=>new Frame(t)).ToArray();
        private static bool Same(Transform[] nodes,Frame[] frames)
        {
            for(int i=0;i<nodes.Length;i++)if(nodes[i].localPosition!=frames[i].Position||nodes[i].localScale!=frames[i].Scale||nodes[i].localRotation!=frames[i].Rotation)return false;
            return true;
        }
        private static bool Different(Transform[] nodes,Frame[] frames,float distance,float angle)
        {
            for(int i=1;i<nodes.Length;i++)if(Vector3.Distance(nodes[i].localPosition,frames[i].Position)>distance
                ||Vector3.Distance(nodes[i].localScale,frames[i].Scale)>distance||Quaternion.Angle(nodes[i].localRotation,frames[i].Rotation)>angle)return true;
            return false;
        }
        private static void ValidateFiniteBounded(Transform[] nodes,Transform root)
        {
            foreach(var item in nodes)
            {
                var q=item.localRotation;
                Require(Finite(item.localPosition)&&Finite(item.localScale)&&float.IsFinite(q.x)&&float.IsFinite(q.y)&&float.IsFinite(q.z)&&float.IsFinite(q.w)
                    &&item.localScale.x>0&&item.localScale.y>0&&item.localScale.z>0,"Every joint remains finite with positive mesh scale.");
                Require((item.position-root.position).sqrMagnitude<9&&item.localPosition.sqrMagnitude<9&&item.localScale.sqrMagnitude<12,
                    "New articulated detail and tricks remain inside a bounded local pet presentation envelope.");
            }
        }
        private static bool Finite(Vector3 v)=>float.IsFinite(v.x)&&float.IsFinite(v.y)&&float.IsFinite(v.z);
        private static void Require(bool condition,string message)
        { checks++;if(!condition)throw new InvalidOperationException("Numerion pet animation validation: "+message); }
    }
}
#endif
