using System.Collections.Generic;
using UnityEngine;

namespace Lumen.World
{
    public enum CompanionPose { Idle, Walk, Sniff, Look, Play, Sit, Rest, Curious, Affection, Jump, Strike, Hit, Guard, Heal, Defeat, Greet, Stretch }

    /// <summary>Presentation-only species rig. Walking in the world is owned separately by CompanionLife.</summary>
    public sealed class CompanionModelMotion : MonoBehaviour
    {
        private enum SecondaryKind { Other, Tail, Wing, Ear, Antenna, Arm, Finger, Jaw }
        private struct SwayPart { public Transform Transform; public Quaternion Rest; public Vector3 Axis; public float Amplitude, Speed, Phase, Side; public SecondaryKind Kind; }
        private struct Limb { public Transform Transform; public Vector3 Position, Scale; public Quaternion Rotation; public float Phase,GroundY; public bool Eye, Wheel; }
        private readonly List<SwayPart> parts = new List<SwayPart>(8);
        private readonly List<Limb> limbs = new List<Limb>(16);
        private Transform rig, head, mouth, chest;
        private Vector3 restPosition, restScale, headPosition,mouthPosition,mouthScale,chestScale;
        private Quaternion restRotation, headRotation,mouthRotation;
        private float mouthOpen;
        private float clock, poseClock, gaitClock, strideBlend, requestedSpeed=2, requestedTurn, smoothSpeed, smoothTurn, wheelAngle;
        private float requestedGazeYaw,requestedGazePitch,gazeYaw,gazePitch,inertiaPitch;
        private bool hasAttention,locomotionSupplied,battleDriven;
        private float battleSwing,battleRecoil,battleBrace;
        private CompanionPose lastPose;
        public int Style { get; private set; }
        public bool ExternalDriver;
        public int AnimatedPartCount => parts.Count + limbs.Count+(mouth?1:0)+(chest?1:0);
        public CompanionPose Pose => lastPose;
        public Transform VisualRig => rig;
        public Transform HeadRig => head;
        public float LocomotionBlend => strideBlend;
        public float PresentationSpeed => smoothSpeed;
        public float AttentionYaw => gazeYaw;
        public float AttentionPitch => gazePitch;
        public float BattleSwing => battleSwing;
        public float BattleRecoil => battleRecoil;
        public float BattleBrace => battleBrace;
        public Transform MouthRig => mouth;
        public Transform ChestRig => chest;
        public bool RigidBody => Style==2||Style==6||Style==7||Style==9;

        public void Sway(Transform target, Vector3 axis, float amplitude, float speed, float phase)
        {
            string name=target.name.ToLowerInvariant();
            var kind=name.Contains("tail")?SecondaryKind.Tail:name.Contains("wing")?SecondaryKind.Wing:name.Contains("ear")?SecondaryKind.Ear
                :name.Contains("antenna")?SecondaryKind.Antenna:name.Contains("finger joint")?SecondaryKind.Finger:name.Contains("mandible")?SecondaryKind.Jaw:name.Contains("arm")?SecondaryKind.Arm:SecondaryKind.Other;
            parts.Add(new SwayPart { Transform=target,Rest=target.localRotation,Axis=axis,Amplitude=amplitude,Speed=speed,Phase=phase,
                Side=target.localPosition.x<0?-1:1,Kind=kind });
        }

        /// <summary>Optional world-presentation input. Never moves the actor root or changes gameplay.</summary>
        public void SetLocomotion(float metresPerSecond,float degreesPerSecond)
        {
            if(!float.IsFinite(metresPerSecond)||!float.IsFinite(degreesPerSecond))return;
            requestedSpeed=Mathf.Clamp(metresPerSecond,0,10);requestedTurn=Mathf.Clamp(degreesPerSecond,-360,360);locomotionSupplied=true;
        }

        /// <summary>Cosmetic channels sampled from a retained confirmed round, never an autonomous attack or guessed hit.</summary>
        public void SetBattleIntent(float swing,float recoil,float brace)
        {
            if(!float.IsFinite(swing)||!float.IsFinite(recoil)||!float.IsFinite(brace)||WorldAnimation.Frozen)return;
            battleDriven=true;battleSwing=Mathf.Clamp01(swing);battleRecoil=Mathf.Clamp01(recoil);battleBrace=Mathf.Clamp01(brace);
        }

        /// <summary>Optional actor-local owner direction. Calm world poses track it without turning the actor root.</summary>
        public void SetAttention(Vector3 localDirection)
        {
            if(!float.IsFinite(localDirection.x)||!float.IsFinite(localDirection.y)||!float.IsFinite(localDirection.z)
                ||localDirection.sqrMagnitude<.01f)return;
            requestedGazeYaw=Mathf.Clamp(Mathf.Atan2(localDirection.x,localDirection.z)*Mathf.Rad2Deg,-58,58);
            requestedGazePitch=Mathf.Clamp(-Mathf.Atan2(localDirection.y,new Vector2(localDirection.x,localDirection.z).magnitude)*Mathf.Rad2Deg,-23,16);
            hasAttention=true;
        }

        public void Configure(int style, Transform visual)
        {
            Style=Mathf.Clamp(style,1,CompanionModels.MaximumVisualId);rig=visual;
            restPosition=rig.localPosition;restRotation=rig.localRotation;restScale=rig.localScale;
            head=MakeHeadRig(visual,Style);if(head){headRotation=head.localRotation;headPosition=head.localPosition;}
            string chestName = Style switch
            {
                1 => "Fox oval body",
                3 => "Owl round body",
                4 => "Slime rounded body",
                5 => "Dragon body",
                10 => "Rabbit pear body",
                11 => "Machor breathing body",
                12 => "Kvapka breathing body",
                13 => "Iskrovec breathing body",
                14 => "Krysolit breathing body",
                _ => null
            };
            chest=chestName!=null?visual.Find(chestName):null;
            if(chest)chestScale=chest.localScale;
            limbs.Clear();
            foreach(var item in rig.GetComponentsInChildren<Transform>(true))
            {
                string name=item.name;
                if(name=="Companion crafted mouth pivot"){mouth=item;mouthPosition=item.localPosition;mouthRotation=item.localRotation;mouthScale=item.localScale;}
                bool eye=name=="Companion eye"||name=="Companion eye glint"||name=="Owl pupil"||name=="Owl eye glint";
                bool foot=name.Contains("paw")||name.Contains("hoof")||name.Contains("foot")||name.Contains("upper legs");
                bool wheel=name.Contains("copper wheel");
                if(!eye&&!foot&&!wheel)continue;
                float phase=Style==10?(item.localPosition.z>.1f?Mathf.PI:0):
                    (item.localPosition.x<0?Mathf.PI:0)+(Style==9?(Mathf.RoundToInt((item.localPosition.z+.28f)/.23f)%2)*Mathf.PI:(item.localPosition.z<0?Mathf.PI:0));
                limbs.Add(new Limb{Transform=item,Position=item.localPosition,Rotation=item.localRotation,Scale=item.localScale,
                    Eye=eye,Wheel=wheel,Phase=phase,GroundY=restPosition.y+(restRotation*Vector3.Scale(restScale,item.localPosition)).y});
            }
            ResetPose();
        }

        private static Transform MakeHeadRig(Transform visual,int style)
        {
            if(style==4||style==8)return null;
            if(style==7)return visual.Find("Turtle head pivot");
            var pivot=new GameObject("Expressive companion head").transform;pivot.SetParent(visual,false);
            pivot.localPosition = style switch
            {
                2 => new Vector3(0, .28f, .15f),
                9 => new Vector3(0, .05f, .39f),
                11 => new Vector3(0, .19f, .25f),
                12 => new Vector3(0, .10f, .28f),
                13 => new Vector3(0, .11f, .24f),
                14 => new Vector3(0, .16f, .27f),
                _ => new Vector3(0, .24f, .26f)
            };
            // Snapshot the original children once: all facial pieces travel with the same head.
            var children=new List<Transform>();foreach(Transform child in visual)if(child!=pivot)children.Add(child);
            foreach(var child in children)
            {
                string name=child.name;
                bool face=name.StartsWith("Companion eye")||name.Contains("head")||name.Contains("muzzle")||name.Contains("snout")||name.Contains("nose")
                    ||name.Contains("nostril")||name.Contains("cheek")||name.Contains("whisker")||name.Contains("visor")||name.Contains("brow")||name.Contains("mouth")
                    ||name.Contains("antenna")||name.Contains("signal orb")||name.Contains(" ear")||name.Contains("horn")||name.Contains("mandible")
                    ||name.StartsWith("Owl facial")||name.StartsWith("Owl pupil")||name.StartsWith("Owl eye")||name=="Owl beak";
                if(face)child.SetParent(pivot,true);
            }
            return pivot;
        }

        public void ResetPose()
        {
            clock=Style*.37f;poseClock=gaitClock=strideBlend=smoothSpeed=smoothTurn=wheelAngle=0;requestedSpeed=2;requestedTurn=0;lastPose=CompanionPose.Idle;
            requestedGazeYaw=requestedGazePitch=gazeYaw=gazePitch=inertiaPitch=0;hasAttention=locomotionSupplied=battleDriven=false;
            battleSwing=battleRecoil=battleBrace=0;
            mouthOpen=0;
            if(rig){rig.localPosition=restPosition;rig.localRotation=restRotation;rig.localScale=restScale;}
            if(head){head.localRotation=headRotation;head.localPosition=headPosition;}
            if(mouth){mouth.localPosition=mouthPosition;mouth.localRotation=mouthRotation;mouth.localScale=mouthScale;}
            if(chest)chest.localScale=chestScale;
            foreach(var part in parts)if(part.Transform)part.Transform.localRotation=part.Rest;
            foreach(var part in limbs)if(part.Transform){part.Transform.localPosition=part.Position;part.Transform.localRotation=part.Rotation;part.Transform.localScale=part.Scale;}
        }

        public void ApplyPose(float deltaTime,CompanionPose pose,float intensity=1)
        {
            if(!rig||WorldAnimation.Frozen||!float.IsFinite(deltaTime)||deltaTime<=0||!float.IsFinite(intensity))return;
            float dt=Mathf.Min(deltaTime,.1f),strength=Mathf.Clamp(intensity,0,2),blend=1-Mathf.Exp(-dt*12);
            if(lastPose!=pose){lastPose=pose;poseClock=0;}poseClock+=dt;clock+=dt;
            bool play=pose==CompanionPose.Play,affection=pose==CompanionPose.Affection,greeting=pose==CompanionPose.Greet,stretch=pose==CompanionPose.Stretch;
            bool moving=pose==CompanionPose.Walk||play&&locomotionSupplied&&requestedSpeed>.08f;
            bool lively=play||affection||greeting||pose==CompanionPose.Jump;
            strideBlend=Mathf.MoveTowards(strideBlend,moving?1:0,dt*5);
            float previousSpeed=smoothSpeed;
            smoothSpeed=Mathf.MoveTowards(smoothSpeed,moving?requestedSpeed:0,dt*12);
            smoothTurn=Mathf.Lerp(smoothTurn,moving||pose==CompanionPose.Look?requestedTurn:0,blend);
            inertiaPitch=Mathf.Lerp(inertiaPitch,Mathf.Clamp((smoothSpeed-previousSpeed)/dt*.45f,-7,7),1-Mathf.Exp(-dt*7));
            bool attends=hasAttention&&(pose==CompanionPose.Idle||pose==CompanionPose.Look||pose==CompanionPose.Sit||pose==CompanionPose.Curious||affection||greeting);
            gazeYaw=Mathf.Lerp(gazeYaw,attends?requestedGazeYaw:0,1-Mathf.Exp(-dt*5));
            gazePitch=Mathf.Lerp(gazePitch,attends?requestedGazePitch:0,1-Mathf.Exp(-dt*5));
            float run=Mathf.Clamp01((smoothSpeed-2)/4),turn=Mathf.Clamp(smoothTurn/160,-1,1);
            gaitClock+=dt*(Style==7?4+run*3:Style==9?12+run*10:Style==10?6+run*6:7+run*9);
            float gait=gaitClock,stride=strideBlend,trick=Mathf.Repeat(poseClock,2.8f);
            wheelAngle=Mathf.Repeat(wheelAngle+smoothSpeed*dt*520,360);
            float bob=stride*(Style==10?.10f+run*.08f:Style==4?.08f:Style==2?.012f:.025f+run*.025f)*Mathf.Abs(Mathf.Sin(gait));
            bob+=(1-stride)*(RigidBody?.001f:.006f)*Mathf.Sin(clock*(Style==10?2.1f:Style==1?1.65f:1.4f));
            float pitch=stride*run*7+inertiaPitch,roll=-turn*(4+run*5),yaw=0,z=0,lower=0,squash=1,x=0;
            if(Style==8)bob+=Mathf.Sin(clock*1.8f)*.035f;
            if(pose==CompanionPose.Sniff){pitch=12+Mathf.Sin(clock*4)*2;lower=-.03f;}
            if(pose==CompanionPose.Look)yaw=Mathf.Sin(clock*1.2f)*9;
            if(pose==CompanionPose.Curious)roll=Mathf.Sin(clock*1.8f)*6;
            if(pose==CompanionPose.Sit){lower=-.045f;pitch=-6;squash=RigidBody?1:Style==4?.92f:.96f;}
            if(pose==CompanionPose.Rest){lower=-.06f;pitch=4;squash=RigidBody?1:Style==4?.80f:.95f;bob=(RigidBody?.001f:.003f)*Mathf.Sin(clock);}
            if(affection)
            {
                // Petting is a receptive gesture, distinct from the energetic play trick.
                roll=Mathf.Sin(poseClock*2.6f)*5;pitch=Style==1||Style==6?-5:2;
                if(Style==4)squash=.88f+Mathf.Sin(clock*2)*.025f;
                if(Style==8){roll=12*Mathf.Sin(poseClock*1.7f);bob+=.025f;}
            }
            if(play)
            {
                float hop=Hop(trick,.20f,.72f),crouch=1-Mathf.Clamp01(trick/.22f);
                lower-=crouch*.035f;squash=1-crouch*.10f;
                if(Style==1){bob+=hop*.19f;yaw=Mathf.Sin(trick*3.1f)*26;pitch=trick>1.3f?12*Mathf.Sin((trick-1.3f)*2):0;}
                else if(Style==2){yaw=Mathf.Sin(trick*2.3f)*18;roll=Mathf.Sin(trick*4.2f)*8;bob+=hop*.045f;}
                else if(Style==3){bob+=hop*.23f;pitch=-8;roll=Mathf.Sin(trick*2)*7;}
                else if(Style==4){bob+=hop*.23f;squash*=1+Mathf.Sin(trick*6)*.17f;roll=Mathf.Sin(trick*4)*9;}
                else if(Style==5){bob+=hop*.22f;yaw=Mathf.Sin(trick*2.3f)*21;pitch=-9;}
                else if(Style==6){pitch=14*Mathf.Max(0,Mathf.Sin(trick*2));lower-=.025f;roll=Mathf.Sin(trick*2)*4;}
                else if(Style==7){yaw=Mathf.Sin(trick*3)*17;roll=Mathf.Sin(trick*3)*4;bob+=hop*.025f;}
                else if(Style==8){roll=Mathf.Sin(trick*2.8f)*22;x=Mathf.Sin(trick*2.2f)*.10f;bob+=.06f+hop*.07f;}
                else if(Style==9){pitch=-6;roll=Mathf.Sin(trick*5)*7;bob+=hop*.055f;}
                else if(Style==10){bob+=(hop+Hop(trick,1.35f,.65f))*.23f;pitch=-8;}
                else if(Style==11){bob+=hop*.13f;pitch=-12*hop;roll=Mathf.Sin(trick*4f)*4;}
                else if(Style==12){bob+=hop*.11f;roll=Mathf.Sin(trick*5f)*11;z=Mathf.Sin(trick*3f)*.075f;}
                else if(Style==13){bob+=(hop+Hop(trick,1.12f,.48f))*.14f;yaw=Mathf.Sin(trick*6f)*22;}
                else {bob+=hop*.14f;pitch=-6;roll=Mathf.Sin(trick*3f)*9;}
            }
            float welcome=Mathf.Sin(Mathf.PI*Mathf.Clamp01(poseClock/1.6f));
            float extension=stretch?Mathf.Sin(Mathf.PI*Mathf.Clamp01(poseClock/2.1f)):0;
            if(greeting)
            {
                // A short recognition gesture, separate from endless play or reward celebration.
                if(Style==1||Style==6){pitch=welcome*13;lower=-welcome*.035f;roll=Mathf.Sin(poseClock*4)*3;}
                else if(Style==2){yaw=Mathf.Sin(poseClock*3)*8;roll=Mathf.Sin(poseClock*4)*4;}
                else if(Style==3||Style==5){bob+=welcome*.06f;pitch=-welcome*5;}
                else if(Style==4){squash=1+Mathf.Sin(poseClock*7)*.09f*welcome;bob+=welcome*.06f;}
                else if(Style==7){pitch=-welcome*4;}
                else if(Style==8){roll=welcome*13;bob+=welcome*.05f;}
                else if(Style==9){pitch=-welcome*6;roll=Mathf.Sin(poseClock*5)*3;}
                else {bob+=Hop(poseClock,.20f,.55f)*.09f;pitch=-welcome*4;}
            }
            if(stretch)
            {
                pitch=extension*(Style==3||Style==8?-7:12);lower=-extension*(Style==7?.018f:.035f);
                squash=1-extension*(RigidBody?0:.035f);roll=extension*Mathf.Sin(poseClock*2)*2;
                if(Style==4){squash=1+extension*.16f;bob+=extension*.035f;}
            }
            if(pose==CompanionPose.Jump){bob+=Hop(poseClock,.04f,.65f)*(Style==7?.06f:.18f);pitch=-5;}
            if(pose==CompanionPose.Strike){float hit=Mathf.Sin(Mathf.PI*Mathf.Clamp01(poseClock/.48f));pitch=hit*19*strength;z=hit*.20f*strength;}
            if(pose==CompanionPose.Hit){float hit=Mathf.Sin(Mathf.PI*Mathf.Clamp01(poseClock/.34f));roll=-hit*14;z=-hit*.10f;}
            if(pose==CompanionPose.Guard){lower=-.06f;pitch=9;squash=RigidBody?1:Style==4?.88f:.96f;}
            if(pose==CompanionPose.Heal){bob+=Mathf.Sin(poseClock*4)*.04f;roll=Mathf.Sin(poseClock*2)*3;}
            if(pose==CompanionPose.Defeat){lower=-.15f;roll=78;pitch=8;squash=RigidBody?1:.92f;bob=0;}
            if(battleDriven&&pose!=CompanionPose.Defeat)
            {
                // The same confirmed swing has a different physical weight for each species. Rigid shells/armour
                // articulate without gel squash, and all recoil travels back from the opponent-facing muzzle.
                float swing=battleSwing,impact=battleRecoil,brace=battleBrace;
                if(Style==1){pitch=19*swing-5*brace;lower=-.035f*brace;z=.12f*swing;roll=-7*impact;}
                else if(Style==2){pitch=3*swing+3*brace;yaw=9*swing;z=.05f*swing;lower=0;}
                else if(Style==3){pitch=-10*swing+4*brace;bob+=.055f*swing;z=.08f*swing;}
                else if(Style==4){squash=1-.15f*brace+.13f*swing-.10f*impact;bob+=.05f*swing;z=.08f*swing;}
                else if(Style==5){pitch=11*swing-3*brace;bob+=.035f*swing;z=.10f*swing;}
                else if(Style==6){pitch=12*swing+6*brace;lower=-.025f*brace;z=.06f*swing;}
                else if(Style==7){pitch=-3*swing+2*brace;yaw=3*swing;lower=0;z=.025f*swing;}
                else if(Style==8){pitch=-9*swing;roll=11*swing-7*impact;z=.11f*swing;}
                else if(Style==9){pitch=7*swing+3*brace;lower=-.015f*brace;z=.045f*swing;}
                else if(Style==10){pitch=-8*swing+5*brace;bob+=.09f*swing;z=.09f*swing;}
                else if(Style==11){pitch=17*swing+4*brace;lower=-.055f*brace;z=.11f*swing;}
                else if(Style==12){pitch=-9*swing+4*brace;roll=8*swing;bob+=.07f*swing;z=.095f*swing;}
                else if(Style==13){pitch=13*swing;roll=6*swing;bob+=.037f*swing;z=.14f*swing;}
                else {pitch=10*swing+8*brace;lower=-.032f*brace;z=.08f*swing;}
                z-=impact*(RigidBody?.055f:.10f);pitch+=impact*(RigidBody?-4:-9);
                if(Style!=1&&Style!=8)roll-=impact*(RigidBody?4:9);
                if(RigidBody)squash=1;
            }
            if(Style==4&&!play)squash*=1+Mathf.Sin(moving?gait:clock*2)*(moving?.10f:.022f);
            if(RigidBody)squash=1;
            if(!head&&attends){yaw+=gazeYaw*.28f;pitch+=gazePitch*.25f;}
            rig.localPosition=Vector3.Lerp(rig.localPosition,restPosition+new Vector3(x,bob+lower,z),blend);
            rig.localRotation=Quaternion.Slerp(rig.localRotation,restRotation*Quaternion.Euler(pitch,yaw,roll),blend);
            rig.localScale=Vector3.Lerp(rig.localScale,Vector3.Scale(restScale,new Vector3(1+(1-squash)*.35f,squash,1+(1-squash)*.2f)),blend);
            if(chest)
            {
                float breath=(pose==CompanionPose.Defeat||pose==CompanionPose.Strike||pose==CompanionPose.Hit?0:Mathf.Sin(clock*(Style==10?2.5f:Style==3?1.9f:1.55f)))*(pose==CompanionPose.Rest?.65f:1);
                chest.localScale=Vector3.Lerp(chest.localScale,Vector3.Scale(chestScale,new Vector3(1+breath*.004f,1+breath*.008f,1+breath*.007f)),blend);
            }
            if(mouth)
            {
                float opening=play?Mathf.Max(0,Mathf.Sin(poseClock*4))*.9f:greeting?welcome*.55f:pose==CompanionPose.Curious?.22f
                    :pose==CompanionPose.Rest?Hop(poseClock,.1f,1.25f)*.8f:affection?.18f:0;
                if(battleDriven&&pose!=CompanionPose.Defeat)opening=Mathf.Max(opening,battleSwing*(Style==7?.22f:.65f)+battleRecoil*.12f);
                mouthOpen=Mathf.Lerp(mouthOpen,opening,blend);
                mouth.localPosition=Vector3.Lerp(mouth.localPosition,mouthPosition+Vector3.down*(Style==2?0:.008f*mouthOpen),blend);
                mouth.localRotation=Quaternion.Slerp(mouth.localRotation,mouthRotation*Quaternion.Euler(Style==2?0:mouthOpen*8,0,0),blend);
                mouth.localScale=Vector3.Lerp(mouth.localScale,Vector3.Scale(mouthScale,new Vector3(Style==2?1+mouthOpen*.08f:1,1+mouthOpen*.7f,1)),blend);
            }
            for(int i=0;i<parts.Count;i++)
            {
                var part=parts[i];if(!part.Transform)continue;
                float amplitude=part.Amplitude*(pose==CompanionPose.Rest?.15f:pose==CompanionPose.Defeat?0:lively?1.8f:1);
                float angle=Mathf.Sin(clock*part.Speed*(moving?1.7f:1)+part.Phase)*amplitude;
                if(part.Kind==SecondaryKind.Tail)
                    angle=Mathf.Sin(clock*(greeting?6.5f:affection?5.5f:play?4.1f:part.Speed)+part.Phase)*amplitude+(moving?-turn*14:0);
                else if(part.Kind==SecondaryKind.Ear)
                {
                    float twitch=Mathf.Pow(Mathf.Max(0,Mathf.Sin(clock*.9f+part.Phase)),16);
                    angle=angle*.55f+twitch*amplitude*1.4f+(greeting?part.Side*8*welcome:affection?-part.Side*10:play?Mathf.Sin(trick*5+part.Phase)*8:0);
                    if(stretch)angle+=part.Side*extension*12;
                }
                else if(part.Kind==SecondaryKind.Wing)
                {
                    float wingAmplitude=play?(Style==9?32:Style==8?30:44):moving?amplitude*(1+run*.8f):amplitude;
                    if(pose==CompanionPose.Rest||pose==CompanionPose.Defeat)wingAmplitude=0;
                    angle=part.Side*Mathf.Sin(clock*(moving||play?(Style==8?3.4f:Style==9?10:7+run*3):part.Speed)+part.Phase*.25f)*wingAmplitude;
                    if(affection)angle=part.Side*(Style==9?9:-12)+Mathf.Sin(clock*2)*3;
                    if(greeting)angle+=part.Side*welcome*(Style==9?14:Style==8?16:24);
                    if(stretch)angle=part.Side*extension*(Style==8?22:32);
                }
                else if(part.Kind==SecondaryKind.Antenna)angle+=Mathf.Sin(clock*5+part.Phase)*(play?12:affection||greeting?7:2);
                else if(part.Kind==SecondaryKind.Arm&&Style==2)
                    angle+=part.Side*(play?35+Mathf.Sin(trick*5)*18:greeting?(part.Side>0?44+Mathf.Sin(poseClock*8)*20:6)*welcome:stretch?extension*35:affection?26:0);
                else if(part.Kind==SecondaryKind.Finger)
                    angle=angle*.3f-part.Side*(affection?19:greeting?12:play?10:2);
                else if(part.Kind==SecondaryKind.Jaw)
                    angle=pose==CompanionPose.Rest||pose==CompanionPose.Defeat?0:part.Side*(play?12+Mathf.Sin(clock*4)*3:greeting?7*welcome:affection?3:2+Mathf.Sin(clock*2)*1.5f);
                if(battleDriven&&pose!=CompanionPose.Defeat)
                {
                    if(part.Kind==SecondaryKind.Tail)angle+=-battleSwing*(Style==5?24:17)+battleRecoil*9;
                    else if(part.Kind==SecondaryKind.Wing)angle+=part.Side*(battleSwing*(Style==3?35:Style==8?27:20)-battleBrace*8);
                    else if(part.Kind==SecondaryKind.Ear)angle+=part.Side*(-battleSwing*(Style==10?22:12)+battleRecoil*9);
                    else if(part.Kind==SecondaryKind.Antenna)angle+=-battleSwing*11+battleRecoil*8;
                    else if(part.Kind==SecondaryKind.Arm&&Style==2)angle+=part.Side*(battleSwing*46+battleBrace*17);
                    else if(part.Kind==SecondaryKind.Finger)angle-=part.Side*(battleSwing*23+battleBrace*9);
                    else if(part.Kind==SecondaryKind.Jaw)angle+=part.Side*battleSwing*17;
                }
                part.Transform.localRotation=Quaternion.Slerp(part.Transform.localRotation,part.Rest*Quaternion.AngleAxis(angle,part.Axis),blend);
            }
            float blink=Mathf.Repeat(clock+Style*.19f,5.7f),eyeOpen=blink<.17f?Mathf.Max(.07f,Mathf.Abs(blink-.085f)/.085f):1;
            if(affection){float soft=Mathf.Repeat(poseClock,1.4f);if(soft>.9f&&soft<1.2f)eyeOpen=.22f;}
            if(battleDriven)eyeOpen*=1-battleRecoil*.35f;
            if(pose==CompanionPose.Rest||pose==CompanionPose.Defeat)eyeOpen=.08f;
            for(int i=0;i<limbs.Count;i++)
            {
                var part=limbs[i];if(!part.Transform)continue;
                if(part.Eye){part.Transform.localScale=Vector3.Lerp(part.Transform.localScale,Vector3.Scale(part.Scale,new Vector3(1,eyeOpen,1)),1-Mathf.Exp(-dt*45));continue;}
                bool grounded=pose!=CompanionPose.Play&&pose!=CompanionPose.Jump&&pose!=CompanionPose.Hit&&pose!=CompanionPose.Defeat&&Style!=8;
                if(part.Wheel)
                {
                    part.Transform.localRotation=GroundLimbRotation(part,part.Rotation*Quaternion.AngleAxis(wheelAngle,Vector3.up),grounded);
                    part.Transform.localPosition=Vector3.Lerp(part.Transform.localPosition,GroundLimb(part,part.Position,grounded),blend);continue;
                }
                float wave=Mathf.Sin(gait+part.Phase),lift=Mathf.Max(0,wave)*(Style==7?.022f:.045f+run*.035f)*stride;
                float reach=Mathf.Cos(gait+part.Phase)*(Style==7?.035f:.055f+run*.065f)*stride;
                float limbPitch=wave*(Style==9?19:Style==7?6:15+run*12)*stride;
                if(Style==2){lift=reach=limbPitch=0;} // Wheels roll; the track chassis does not paddle like an animal.
                if(affection&&(Style==1||Style==5||Style==6||Style==10)&&part.Position.x>0&&part.Position.z>.1f)
                { lift+=.13f;reach+=.035f;limbPitch=-32; }
                if(play&&Style==6&&part.Position.z>.1f){limbPitch-=22*Mathf.Max(0,Mathf.Sin(trick*2));}
                if(stretch&&part.Position.z>.1f&&Style!=2){reach+=extension*.06f;limbPitch-=extension*15;}
                if(greeting&&Style==10&&part.Position.x>0&&part.Position.z>.1f){lift+=welcome*.10f;limbPitch-=welcome*26;}
                if(battleDriven&&pose!=CompanionPose.Defeat&&part.Position.z>.1f)
                {
                    // Front paws/hooves reach into a release while the rear pair remain the planted counterweight.
                    if(Style!=2&&Style!=7&&Style!=9){reach+=battleSwing*.055f;limbPitch-=battleSwing*15;}
                    if(Style==10)lift+=battleSwing*.065f;
                    limbPitch+=battleBrace*5;
                }
                part.Transform.localPosition=Vector3.Lerp(part.Transform.localPosition,GroundLimb(part,part.Position+new Vector3(0,lift,reach),grounded),blend);
                part.Transform.localRotation=Quaternion.Slerp(part.Transform.localRotation,GroundLimbRotation(part,part.Rotation*Quaternion.Euler(limbPitch,0,0),grounded),blend);
            }
            if(head)
            {
                float nod=pose==CompanionPose.Sniff?18+Mathf.Sin(clock*5)*4:pose==CompanionPose.Rest?13:pose==CompanionPose.Curious?-10:affection?-8+Mathf.Sin(clock*2.8f)*4:Mathf.Sin(clock*1.1f)*2;
                float look=attends?gazeYaw:pose==CompanionPose.Look&&Mathf.Abs(turn)<.02f?Mathf.Sin(clock*.8f)*25:play&&Style==2?Mathf.Sin(trick*3)*35:affection?Mathf.Sin(clock*2)*9:turn*14;
                nod+=gazePitch*.65f;if(greeting)nod-=welcome*7;if(stretch)nod+=extension*(Style==7?-8:7);
                float headRoll=pose==CompanionPose.Curious?12:greeting?welcome*7:affection?9* Mathf.Sin(clock*1.3f):0;
                if(battleDriven&&pose!=CompanionPose.Defeat){nod+=battleSwing*(Style==6?-16:Style==2?-3:Style==3?-9:-7)+battleRecoil*6;look=0;headRoll*=.25f;}
                head.localRotation=Quaternion.Slerp(head.localRotation,headRotation*Quaternion.Euler(nod,look,headRoll),blend);
                Vector3 offset=Style==7?(pose==CompanionPose.Rest?new Vector3(0,-.035f,-.10f):greeting||stretch?new Vector3(0,0,.07f*(greeting?welcome:extension)):pose==CompanionPose.Curious||play?new Vector3(0,0,.065f):Vector3.zero):Vector3.zero;
                if(battleDriven&&Style==7&&pose!=CompanionPose.Defeat)offset+=new Vector3(0,0,battleSwing*.075f-battleBrace*.035f);
                head.localPosition=Vector3.Lerp(head.localPosition,headPosition+offset,blend);
            }
        }

        private Vector3 GroundLimb(Limb limb,Vector3 target,bool grounded)
        {
            if(!grounded||limb.Transform.parent!=rig)return target;
            float coefficient=(rig.localRotation*Vector3.up).y*rig.localScale.y;
            if(Mathf.Abs(coefficient)<.25f)return target;
            float posedY=(rig.localPosition+rig.localRotation*Vector3.Scale(rig.localScale,target)).y;
            float desiredY=limb.GroundY+(target.y-limb.Position.y)*restScale.y;
            target.y+=Mathf.Clamp((desiredY-posedY)/coefficient,-.18f,.18f);return target;
        }
        private Quaternion GroundLimbRotation(Limb limb,Quaternion target,bool grounded)
            =>grounded&&limb.Transform.parent==rig?Quaternion.Inverse(rig.localRotation)*restRotation*target:target;

        private static float Hop(float time,float start,float duration)
        { return Mathf.Max(0,Mathf.Sin(Mathf.PI*Mathf.Clamp01((time-start)/duration))); }

        private void Update()
        {
            if(!ExternalDriver)ApplyPose(Time.deltaTime,CompanionPose.Idle);
        }
    }
}
