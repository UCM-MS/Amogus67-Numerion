using System.Collections.Generic;
using UnityEngine;

namespace Lumen.World
{
    public enum CompanionPose { Idle, Walk, Sniff, Look, Play, Sit, Rest, Curious, Affection, Jump, Strike, Hit, Guard, Heal, Defeat }

    /// <summary>Presentation-only species rig. Walking in the world is owned separately by CompanionLife.</summary>
    public sealed class CompanionModelMotion : MonoBehaviour
    {
        private enum SecondaryKind { Other, Tail, Wing, Ear, Antenna, Arm }
        private struct SwayPart { public Transform Transform; public Quaternion Rest; public Vector3 Axis; public float Amplitude, Speed, Phase, Side; public SecondaryKind Kind; }
        private struct Limb { public Transform Transform; public Vector3 Position, Scale; public Quaternion Rotation; public float Phase; public bool Eye, Wheel; }
        private readonly List<SwayPart> parts = new List<SwayPart>(8);
        private readonly List<Limb> limbs = new List<Limb>(16);
        private Transform rig, head;
        private Vector3 restPosition, restScale, headPosition;
        private Quaternion restRotation, headRotation;
        private float clock, poseClock, gaitClock, strideBlend, requestedSpeed=2, requestedTurn, smoothSpeed, smoothTurn, wheelAngle;
        private CompanionPose lastPose;
        public int Style { get; private set; }
        public bool ExternalDriver;
        public int AnimatedPartCount => parts.Count + limbs.Count;
        public CompanionPose Pose => lastPose;
        public Transform VisualRig => rig;
        public float LocomotionBlend => strideBlend;
        public float PresentationSpeed => smoothSpeed;

        public void Sway(Transform target, Vector3 axis, float amplitude, float speed, float phase)
        {
            string name=target.name.ToLowerInvariant();
            var kind=name.Contains("tail")?SecondaryKind.Tail:name.Contains("wing")?SecondaryKind.Wing:name.Contains("ear")?SecondaryKind.Ear
                :name.Contains("antenna")?SecondaryKind.Antenna:name.Contains("arm")?SecondaryKind.Arm:SecondaryKind.Other;
            parts.Add(new SwayPart { Transform=target,Rest=target.localRotation,Axis=axis,Amplitude=amplitude,Speed=speed,Phase=phase,
                Side=target.localPosition.x<0?-1:1,Kind=kind });
        }

        /// <summary>Optional world-presentation input. Never moves the actor root or changes gameplay.</summary>
        public void SetLocomotion(float metresPerSecond,float degreesPerSecond)
        {
            if(!float.IsFinite(metresPerSecond)||!float.IsFinite(degreesPerSecond))return;
            requestedSpeed=Mathf.Clamp(metresPerSecond,0,10);requestedTurn=Mathf.Clamp(degreesPerSecond,-360,360);
        }

        public void Configure(int style, Transform visual)
        {
            Style=Mathf.Clamp(style,1,10);rig=visual;
            restPosition=rig.localPosition;restRotation=rig.localRotation;restScale=rig.localScale;
            head=MakeHeadRig(visual,Style);if(head){headRotation=head.localRotation;headPosition=head.localPosition;}
            limbs.Clear();
            foreach(var item in rig.GetComponentsInChildren<Transform>(true))
            {
                string name=item.name;
                bool eye=name=="Companion eye"||name=="Companion eye glint"||name=="Owl pupil"||name=="Owl eye glint";
                bool foot=name.Contains("paw")||name.Contains("hoof")||name.Contains("foot")||name.Contains("upper legs");
                bool wheel=name.Contains("copper wheel");
                if(!eye&&!foot&&!wheel)continue;
                float phase=Style==10?(item.localPosition.z>.1f?Mathf.PI:0):
                    (item.localPosition.x<0?Mathf.PI:0)+(Style==9?(Mathf.RoundToInt((item.localPosition.z+.28f)/.23f)%2)*Mathf.PI:(item.localPosition.z<0?Mathf.PI:0));
                limbs.Add(new Limb{Transform=item,Position=item.localPosition,Rotation=item.localRotation,Scale=item.localScale,
                    Eye=eye,Wheel=wheel,Phase=phase});
            }
            ResetPose();
        }

        private static Transform MakeHeadRig(Transform visual,int style)
        {
            if(style==4||style==8)return null;
            if(style==7)return visual.Find("Turtle head pivot");
            var pivot=new GameObject("Expressive companion head").transform;pivot.SetParent(visual,false);
            pivot.localPosition=style==2?new Vector3(0,.28f,.15f):style==9?new Vector3(0,.05f,.39f):new Vector3(0,.24f,.26f);
            // Snapshot the original children once: all facial pieces travel with the same head.
            var children=new List<Transform>();foreach(Transform child in visual)if(child!=pivot)children.Add(child);
            foreach(var child in children)
            {
                string name=child.name;
                bool face=name.StartsWith("Companion eye")||name.Contains("head")||name.Contains("muzzle")||name.Contains("nose")
                    ||name.Contains("nostril")||name.Contains("cheek")||name.Contains("whisker")||name.Contains("visor")||name.Contains("brow")
                    ||name.Contains("antenna")||name.Contains("signal orb")||name.Contains(" ear")||name.Contains("horn")||name.Contains("mandible")||name.Contains("crown")
                    ||name.StartsWith("Owl facial")||name.StartsWith("Owl pupil")||name.StartsWith("Owl eye")||name=="Owl beak";
                if(face)child.SetParent(pivot,true);
            }
            return pivot;
        }

        public void ResetPose()
        {
            clock=Style*.37f;poseClock=gaitClock=strideBlend=smoothSpeed=smoothTurn=wheelAngle=0;requestedSpeed=2;requestedTurn=0;lastPose=CompanionPose.Idle;
            if(rig){rig.localPosition=restPosition;rig.localRotation=restRotation;rig.localScale=restScale;}
            if(head){head.localRotation=headRotation;head.localPosition=headPosition;}
            foreach(var part in parts)if(part.Transform)part.Transform.localRotation=part.Rest;
            foreach(var part in limbs)if(part.Transform){part.Transform.localPosition=part.Position;part.Transform.localRotation=part.Rotation;part.Transform.localScale=part.Scale;}
        }

        public void ApplyPose(float deltaTime,CompanionPose pose,float intensity=1)
        {
            if(!rig||WorldAnimation.Frozen||!float.IsFinite(deltaTime)||deltaTime<=0||!float.IsFinite(intensity))return;
            float dt=Mathf.Min(deltaTime,.1f),strength=Mathf.Clamp(intensity,0,2),blend=1-Mathf.Exp(-dt*12);
            if(lastPose!=pose){lastPose=pose;poseClock=0;}poseClock+=dt;clock+=dt;
            bool moving=pose==CompanionPose.Walk,play=pose==CompanionPose.Play,affection=pose==CompanionPose.Affection;
            bool lively=play||affection||pose==CompanionPose.Jump;
            strideBlend=Mathf.MoveTowards(strideBlend,moving?1:0,dt*5);
            smoothSpeed=Mathf.MoveTowards(smoothSpeed,moving?requestedSpeed:0,dt*12);
            smoothTurn=Mathf.Lerp(smoothTurn,moving||pose==CompanionPose.Look?requestedTurn:0,blend);
            float run=Mathf.Clamp01((smoothSpeed-2)/4),turn=Mathf.Clamp(smoothTurn/160,-1,1);
            gaitClock+=dt*(Style==7?4+run*3:Style==9?12+run*10:Style==10?6+run*6:7+run*9);
            float gait=gaitClock,stride=strideBlend,trick=Mathf.Repeat(poseClock,2.8f);
            wheelAngle=Mathf.Repeat(wheelAngle+smoothSpeed*dt*520,360);
            float bob=stride*(Style==10?.10f+run*.08f:Style==4?.08f:Style==2?.012f:.025f+run*.025f)*Mathf.Abs(Mathf.Sin(gait));
            bob+=(1-stride)*.007f*Mathf.Sin(clock*1.7f);
            float pitch=stride*run*7,roll=-turn*(4+run*5),yaw=0,z=0,lower=0,squash=1,x=0;
            if(Style==3||Style==8)bob+=Mathf.Sin(clock*(Style==8?1.8f:2.2f))*.035f;
            if(pose==CompanionPose.Sniff){pitch=12+Mathf.Sin(clock*4)*2;lower=-.03f;}
            if(pose==CompanionPose.Look)yaw=Mathf.Sin(clock*1.2f)*9;
            if(pose==CompanionPose.Curious)roll=Mathf.Sin(clock*1.8f)*6;
            if(pose==CompanionPose.Sit){lower=-.045f;pitch=-6;squash=.92f;}
            if(pose==CompanionPose.Rest){lower=-.06f;pitch=4;squash=.80f;bob=.004f*Mathf.Sin(clock);}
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
                else {bob+=(hop+Hop(trick,1.35f,.65f))*.23f;pitch=-8;}
            }
            if(pose==CompanionPose.Jump){bob+=Hop(poseClock,.04f,.65f)*(Style==7?.06f:.18f);pitch=-5;}
            if(pose==CompanionPose.Strike){float hit=Mathf.Sin(Mathf.PI*Mathf.Clamp01(poseClock/.48f));pitch=hit*19*strength;z=hit*.20f*strength;}
            if(pose==CompanionPose.Hit){float hit=Mathf.Sin(Mathf.PI*Mathf.Clamp01(poseClock/.34f));roll=-hit*14;z=-hit*.10f;}
            if(pose==CompanionPose.Guard){lower=-.06f;pitch=9;squash=.88f;}
            if(pose==CompanionPose.Heal){bob+=Mathf.Sin(poseClock*4)*.04f;roll=Mathf.Sin(poseClock*2)*3;}
            if(pose==CompanionPose.Defeat){lower=-.15f;roll=78;pitch=8;squash=.85f;bob=0;}
            if(Style==4&&!play)squash*=1+Mathf.Sin(moving?gait:clock*2)*(moving?.10f:.022f);
            rig.localPosition=Vector3.Lerp(rig.localPosition,restPosition+new Vector3(x,bob+lower,z),blend);
            rig.localRotation=Quaternion.Slerp(rig.localRotation,restRotation*Quaternion.Euler(pitch,yaw,roll),blend);
            rig.localScale=Vector3.Lerp(rig.localScale,Vector3.Scale(restScale,new Vector3(1+(1-squash)*.35f,squash,1+(1-squash)*.2f)),blend);
            for(int i=0;i<parts.Count;i++)
            {
                var part=parts[i];if(!part.Transform)continue;
                float amplitude=part.Amplitude*(pose==CompanionPose.Rest?.15f:pose==CompanionPose.Defeat?0:lively?1.8f:1);
                float angle=Mathf.Sin(clock*part.Speed*(moving?1.7f:1)+part.Phase)*amplitude;
                if(part.Kind==SecondaryKind.Tail)
                    angle=Mathf.Sin(clock*(affection?5.5f:play?4.1f:part.Speed)+part.Phase)*amplitude+(moving?-turn*14:0);
                else if(part.Kind==SecondaryKind.Ear)
                {
                    float twitch=Mathf.Pow(Mathf.Max(0,Mathf.Sin(clock*.9f+part.Phase)),16);
                    angle=angle*.55f+twitch*amplitude*1.4f+(affection?-part.Side*10:play?Mathf.Sin(trick*5+part.Phase)*8:0);
                }
                else if(part.Kind==SecondaryKind.Wing)
                {
                    float wingAmplitude=play?(Style==9?32:Style==8?30:44):moving?amplitude*(1+run*.8f):amplitude;
                    if(pose==CompanionPose.Rest||pose==CompanionPose.Defeat)wingAmplitude=0;
                    angle=part.Side*Mathf.Sin(clock*(moving||play?(Style==8?3.4f:Style==9?10:7+run*3):part.Speed)+part.Phase*.25f)*wingAmplitude;
                    if(affection)angle=part.Side*(Style==9?9:-12)+Mathf.Sin(clock*2)*3;
                }
                else if(part.Kind==SecondaryKind.Antenna)angle+=Mathf.Sin(clock*5+part.Phase)*(play?12:affection?7:2);
                else if(part.Kind==SecondaryKind.Arm&&Style==2)
                    angle+=part.Side*(play?35+Mathf.Sin(trick*5)*18:affection?26:0);
                part.Transform.localRotation=Quaternion.Slerp(part.Transform.localRotation,part.Rest*Quaternion.AngleAxis(angle,part.Axis),blend);
            }
            float blink=Mathf.Repeat(clock+Style*.19f,5.7f),eyeOpen=blink<.17f?Mathf.Max(.07f,Mathf.Abs(blink-.085f)/.085f):1;
            if(affection){float soft=Mathf.Repeat(poseClock,1.4f);if(soft>.9f&&soft<1.2f)eyeOpen=.22f;}
            if(pose==CompanionPose.Rest||pose==CompanionPose.Defeat)eyeOpen=.08f;
            for(int i=0;i<limbs.Count;i++)
            {
                var part=limbs[i];if(!part.Transform)continue;
                if(part.Eye){part.Transform.localScale=Vector3.Lerp(part.Transform.localScale,Vector3.Scale(part.Scale,new Vector3(1,eyeOpen,1)),1-Mathf.Exp(-dt*45));continue;}
                if(part.Wheel){part.Transform.localRotation=part.Rotation*Quaternion.AngleAxis(wheelAngle,Vector3.up);continue;}
                float wave=Mathf.Sin(gait+part.Phase),lift=Mathf.Max(0,wave)*(Style==7?.022f:.045f+run*.035f)*stride;
                float reach=Mathf.Cos(gait+part.Phase)*(Style==7?.035f:.055f+run*.065f)*stride;
                float limbPitch=wave*(Style==9?19:Style==7?6:15+run*12)*stride;
                if(Style==2){lift=reach=limbPitch=0;} // Wheels roll; the track chassis does not paddle like an animal.
                if(affection&&(Style==1||Style==5||Style==6||Style==10)&&part.Position.x>0&&part.Position.z>.1f)
                { lift+=.13f;reach+=.035f;limbPitch=-32; }
                if(play&&Style==6&&part.Position.z>.1f){limbPitch-=22*Mathf.Max(0,Mathf.Sin(trick*2));}
                part.Transform.localPosition=Vector3.Lerp(part.Transform.localPosition,part.Position+new Vector3(0,lift,reach),blend);
                part.Transform.localRotation=Quaternion.Slerp(part.Transform.localRotation,part.Rotation*Quaternion.Euler(limbPitch,0,0),blend);
            }
            if(head)
            {
                float nod=pose==CompanionPose.Sniff?18+Mathf.Sin(clock*5)*4:pose==CompanionPose.Rest?13:pose==CompanionPose.Curious?-10:affection?-8+Mathf.Sin(clock*2.8f)*4:Mathf.Sin(clock*1.1f)*2;
                float look=pose==CompanionPose.Look&&Mathf.Abs(turn)<.02f?Mathf.Sin(clock*.8f)*25:play&&Style==2?Mathf.Sin(trick*3)*35:affection?Mathf.Sin(clock*2)*9:turn*14;
                float headRoll=pose==CompanionPose.Curious?12:affection?9* Mathf.Sin(clock*1.3f):0;
                head.localRotation=Quaternion.Slerp(head.localRotation,headRotation*Quaternion.Euler(nod,look,headRoll),blend);
                Vector3 offset=Style==7?(pose==CompanionPose.Rest?new Vector3(0,-.035f,-.10f):pose==CompanionPose.Curious||play?new Vector3(0,0,.065f):Vector3.zero):Vector3.zero;
                head.localPosition=Vector3.Lerp(head.localPosition,headPosition+offset,blend);
            }
        }

        private static float Hop(float time,float start,float duration)
        { return Mathf.Max(0,Mathf.Sin(Mathf.PI*Mathf.Clamp01((time-start)/duration))); }

        private void Update()
        {
            if(!ExternalDriver)ApplyPose(Time.deltaTime,CompanionPose.Idle);
        }
    }
}
