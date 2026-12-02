using UnityEngine;

namespace Lumen.World
{
    public enum CompanionAction { Pet, Play, Recall, Wait, Follow }
    public enum CompanionActivity { Following, Exploring, Sniffing, Looking, Playing, Sitting, Resting, Curious, Affection, Returning, Waiting, Jumping }

    /// <summary>Client-local, reward-free companion behaviour. No rigidbody, network messages or gameplay collision.</summary>
    public sealed class CompanionLife : MonoBehaviour
    {
        public const float IdleRadius=2.2f, MaximumOwnerDistance=8, Footprint=.32f;
        private Transform owner,ignoreRoot;
        private Transform lastParent;
        private CompanionModelMotion motion;
        private readonly RaycastHit[] floors=new RaycastHit[16],sweeps=new RaycastHit[16];
        private readonly Collider[] overlaps=new Collider[16];
        private Vector3 worldPosition,lastOwner,goal;
        private Quaternion worldRotation;
        private float floorY,clock,remaining,idleDelay,actionCooldown,jumpCooldown,retry,motionRetry,lastStepSpeed,lastTurnRate;
        private int style,idleIndex;
        private bool initialized,hasFloor,follow=true,wasAway;
        public CompanionActivity Activity { get; private set; }=CompanionActivity.Looking;
        public CompanionPose Pose => motion?motion.Pose:CompanionPose.Idle;
        public bool Following => follow;
        public bool HasSafePosition => hasFloor;
        public Transform Owner => owner;
        public int Style => style;
        public string Status => Activity==CompanionActivity.Exploring?"Skúma okolie":Activity==CompanionActivity.Sniffing?"Hľadá zaujímavú stopu"
            :Activity==CompanionActivity.Playing?"Hrá sa":Activity==CompanionActivity.Sitting?"Sedí pri tebe":Activity==CompanionActivity.Resting?"Odpočíva"
            :Activity==CompanionActivity.Affection?"Teší sa z pohladenia":Activity==CompanionActivity.Curious?"Zvedavo sa rozhliada"
            :Activity==CompanionActivity.Waiting?"Čaká na teba":Activity==CompanionActivity.Jumping?"Reaguje na tvoj skok"
            :Activity==CompanionActivity.Returning?"Vracia sa k tebe":Activity==CompanionActivity.Following?"Ide s tebou":"Sleduje ťa";

        public void Initialize(Transform worldOwner,CompanionModelMotion presentation)
        {
            owner=worldOwner;motion=presentation;style=motion?motion.Style:1;
            if(motion)motion.ExternalDriver=true;
            clock=style*.41f;idleIndex=style%6;remaining=0;idleDelay=1.2f;actionCooldown=jumpCooldown=0;follow=true;
            initialized=owner&&motion;hasFloor=false;retry=0;
            if(!initialized)return;
            CacheOwnerRoot();lastOwner=owner.position;worldRotation=owner.rotation;
            RecoverNearOwner();
        }

        private void CacheOwnerRoot()
        {
            if(!owner)return;
            lastParent=owner.parent;
            var character=owner.GetComponentInParent<CharacterController>();
            ignoreRoot=character?character.transform:owner;
        }

        private void LateUpdate()=>Advance(Time.deltaTime);
        private void OnEnable(){retry=0;}
        private void OnDisable(){hasFloor=false;}

        public bool Interact(CompanionAction action)
        {
            if((uint)action>(uint)CompanionAction.Follow||!initialized||!owner||!owner.gameObject.activeInHierarchy||WorldAnimation.Frozen||!Finite(owner.position)||actionCooldown>0)return false;
            if(action==CompanionAction.Recall||action==CompanionAction.Follow)
            { follow=true;remaining=0;idleDelay=1.4f;Activity=CompanionActivity.Returning;goal=Home();actionCooldown=.7f;return true; }
            if(!hasFloor||FlatDistance(worldPosition,owner.position)>3.2f)return false;
            actionCooldown=1.4f;
            if(action==CompanionAction.Wait){follow=false;remaining=0;Activity=CompanionActivity.Waiting;return true;}
            if(action==CompanionAction.Pet){Activity=CompanionActivity.Affection;remaining=2.4f;return true;}
            if(action==CompanionAction.Play){Activity=CompanionActivity.Playing;remaining=3.2f;return true;}
            return false;
        }

        public void Advance(float seconds)
        {
            if(!initialized||!owner||!motion||!float.IsFinite(seconds)||seconds<=0||!Finite(owner.position))return;
            if(owner.parent!=lastParent)CacheOwnerRoot();
            if(gameObject.layer==31)return; // Portraits should never bind this brain; fail closed if one is moved into that stage.
            if(WorldAnimation.Frozen)
            { worldPosition=transform.position;worldRotation=transform.rotation;lastOwner=owner.position;return; }
            float dt=Mathf.Min(seconds,.1f);clock+=dt;actionCooldown=Mathf.Max(0,actionCooldown-dt);jumpCooldown=Mathf.Max(0,jumpCooldown-dt);
            lastStepSpeed=lastTurnRate=0;
            motionRetry=Mathf.Max(0,motionRetry-dt);
            Vector3 ownerDelta=owner.position-lastOwner;lastOwner=owner.position;
            bool ownerMoving=new Vector2(ownerDelta.x,ownerDelta.z).sqrMagnitude>.000025f;
            float distance=FlatDistance(worldPosition,owner.position);
            if(!hasFloor||ownerDelta.sqrMagnitude>36||distance>MaximumOwnerDistance||Mathf.Abs(worldPosition.y-owner.position.y)>5)
            {
                retry-=dt;
                if(retry<=0){RecoverNearOwner();retry=.18f;}
                return;
            }
            if(distance>3.3f)wasAway=true;
            if(wasAway&&distance<1.8f&&!ownerMoving){wasAway=false;Activity=CompanionActivity.Curious;remaining=1.1f;}
            if(ownerDelta.y>.018f&&ownerDelta.y/dt>1.2f&&jumpCooldown<=0)
            { Activity=CompanionActivity.Jumping;remaining=.75f;jumpCooldown=2.3f; }
            if(!follow&&distance>4.8f){follow=true;Activity=CompanionActivity.Returning;remaining=0;}
            bool special=remaining>0&&(Activity==CompanionActivity.Affection||Activity==CompanionActivity.Playing||Activity==CompanionActivity.Jumping||Activity==CompanionActivity.Curious);
            if(ownerMoving&&follow)
            {
                if(!special||distance>3){Activity=CompanionActivity.Following;remaining=0;}
                goal=Home();idleDelay=1.4f;
            }
            else if(!follow&&!special){Activity=CompanionActivity.Waiting;remaining=0;}
            if(special&&remaining>0)
            {
                remaining=Mathf.Max(0,remaining-dt);
                FaceOwner(dt);Present(PoseFor(Activity),dt);WritePose();return;
            }
            if(follow&&(ownerMoving||Activity==CompanionActivity.Following||Activity==CompanionActivity.Returning))
            {
                if(!ownerMoving&&Activity==CompanionActivity.Following)Activity=CompanionActivity.Returning;
                bool moved=MoveToward(goal,dt,distance>3?8.8f:3.6f);
                if(FlatDistance(worldPosition,goal)<.28f&&!ownerMoving)
                { Activity=CompanionActivity.Looking;idleDelay=1.2f;remaining=0; }
                Present(moved?CompanionPose.Walk:CompanionPose.Look,dt);WritePose();return;
            }
            if(Activity==CompanionActivity.Exploring)
            {
                bool moved=MoveToward(goal,dt,style==7?.45f:style==2?.85f:1.05f);remaining-=dt;
                if(remaining<=0||FlatDistance(worldPosition,goal)<.22f){Activity=CompanionActivity.Sniffing;remaining=1.8f;}
                Present(moved?CompanionPose.Walk:CompanionPose.Curious,dt);WritePose();return;
            }
            if(!follow){FaceOwner(dt);Present(CompanionPose.Sit,dt);WritePose();return;}
            idleDelay=Mathf.Max(0,idleDelay-dt);remaining=Mathf.Max(0,remaining-dt);
            if(idleDelay<=0&&remaining<=0)ChooseIdle();
            if(Activity==CompanionActivity.Looking||Activity==CompanionActivity.Curious||Activity==CompanionActivity.Affection)FaceOwner(dt);
            Present(PoseFor(Activity),dt);WritePose();
        }

        private void ChooseIdle()
        {
            int choice=idleIndex++%7;
            if(choice==0)
            {
                float angle=(style*57+idleIndex*73)*Mathf.Deg2Rad,radius=1.15f+(style%3)*.3f;
                Vector3 target=owner.position+new Vector3(Mathf.Cos(angle)*radius,0,Mathf.Sin(angle)*radius);
                if(TryFloor(target,floorY,false,out var floor)&&ClearAt(floor))
                { goal=floor;Activity=CompanionActivity.Exploring;remaining=2.4f;return; }
                choice=1;
            }
            Activity=choice==1?CompanionActivity.Sniffing:choice==2?CompanionActivity.Looking:choice==3?CompanionActivity.Sitting
                :choice==4?CompanionActivity.Curious:choice==5?CompanionActivity.Resting:CompanionActivity.Playing;
            if((style==2||style==3||style==8)&&Activity==CompanionActivity.Sniffing)Activity=CompanionActivity.Curious;
            remaining=Activity==CompanionActivity.Resting?4:Activity==CompanionActivity.Sitting?3:1.7f;
        }

        private bool MoveToward(Vector3 target,float dt,float speed)
        {
            if(motionRetry>0)return false;
            Vector3 delta=target-worldPosition;delta.y=0;if(delta.sqrMagnitude<.025f)return false;
            float length=Mathf.Min(delta.magnitude,speed*dt);
            for(int attempt=0;attempt<5;attempt++)
            {
                float angle=attempt==0?0:attempt==1?42:attempt==2?-42:attempt==3?78:-78;
                Vector3 direction=Quaternion.Euler(0,angle*(style%2==0?-1:1),0)*delta.normalized;
                Vector3 at=worldPosition+direction*length;
                if(!owner||FlatDistance(at,owner.position)>(Activity==CompanionActivity.Exploring?IdleRadius:MaximumOwnerDistance))continue;
                if(!TryFloor(at,floorY,false,out var floor)||!ClearAt(floor)||!ClearSweep(direction,length))continue;
                Quaternion facing=Quaternion.LookRotation(direction),nextRotation=Quaternion.RotateTowards(worldRotation,facing,260*dt);
                lastTurnRate=Vector3.SignedAngle(worldRotation*Vector3.forward,nextRotation*Vector3.forward,Vector3.up)/dt;
                worldRotation=nextRotation;
                if(Quaternion.Angle(nextRotation,facing)>65)return false;
                floorY=floor.y;worldPosition=new Vector3(floor.x,floorY+RootHeight(style),floor.z);lastStepSpeed=length/dt;return true;
            }
            motionRetry=.10f;return false;
        }

        private void RecoverNearOwner()
        {
            if(!owner||!Finite(owner.position))return;
            for(int index=0;index<9;index++)
            {
                Vector3 offset=index==0?new Vector3(.95f,0,-.65f):index==8?Vector3.zero:
                    Quaternion.Euler(0,index*51,0)*Vector3.forward*(index%2==0?1.15f:.65f);
                Vector3 at=owner.position+owner.rotation*offset;
                if(!TryFloor(at,owner.position.y,true,out var floor)||!ClearAt(floor))continue;
                floorY=floor.y;worldPosition=floor+Vector3.up*RootHeight(style);worldRotation=owner.rotation;
                hasFloor=true;lastOwner=owner.position;goal=worldPosition;Activity=CompanionActivity.Curious;remaining=.8f;idleDelay=1.2f;
                if(motion.VisualRig)motion.VisualRig.gameObject.SetActive(true);WritePose();return;
            }
            hasFloor=false;if(motion.VisualRig)motion.VisualRig.gameObject.SetActive(false);
        }

        private Vector3 Home()=>owner.position+owner.rotation*new Vector3(.95f,0,-.65f);
        private void FaceOwner(float dt)
        {
            Vector3 direction=owner.position-worldPosition;direction.y=0;if(direction.sqrMagnitude<=.04f)return;
            var next=Quaternion.RotateTowards(worldRotation,Quaternion.LookRotation(direction),100*dt);
            lastTurnRate=Vector3.SignedAngle(worldRotation*Vector3.forward,next*Vector3.forward,Vector3.up)/dt;worldRotation=next;
        }
        private void Present(CompanionPose pose,float dt)
        { motion.SetLocomotion(pose==CompanionPose.Walk?lastStepSpeed:0,lastTurnRate);motion.ApplyPose(dt,pose); }
        private void WritePose(){transform.position=worldPosition;transform.rotation=worldRotation;}
        private static CompanionPose PoseFor(CompanionActivity state)=>state==CompanionActivity.Sniffing?CompanionPose.Sniff:state==CompanionActivity.Playing?CompanionPose.Play
            :state==CompanionActivity.Sitting||state==CompanionActivity.Waiting?CompanionPose.Sit:state==CompanionActivity.Resting?CompanionPose.Rest
            :state==CompanionActivity.Curious?CompanionPose.Curious:state==CompanionActivity.Affection?CompanionPose.Affection:state==CompanionActivity.Jumping?CompanionPose.Jump:CompanionPose.Look;
        public static float RootHeight(int species)=>species==1?.50f:species==3?.62f:species==4?.43f:species==7?.38f:species==8?.78f:.47f;
        private static bool Finite(Vector3 value)=>float.IsFinite(value.x)&&float.IsFinite(value.y)&&float.IsFinite(value.z);
        private static float FlatDistance(Vector3 a,Vector3 b){a.y=b.y=0;return Vector3.Distance(a,b);}
        private bool Own(Collider item)=>item&&ignoreRoot&&(item.transform==ignoreRoot||item.transform.IsChildOf(ignoreRoot));

        private bool ProbeSurface(Vector3 at,out RaycastHit surface)
        {
            surface=default;if(!owner||!Finite(at))return false;
            Vector3 start=new Vector3(at.x,owner.position.y+3,at.z);
            int count=Physics.RaycastNonAlloc(start,Vector3.down,floors,11,~0,QueryTriggerInteraction.Ignore);if(count==floors.Length)return false;
            float nearest=float.PositiveInfinity;bool found=false;
            for(int i=0;i<count;i++)
            {
                var hit=floors[i];if(!hit.collider||Own(hit.collider)||hit.normal.y<.55f||hit.point.y>owner.position.y+.5f||hit.point.y<owner.position.y-5)continue;
                if(hit.distance<nearest){nearest=hit.distance;surface=hit;found=true;}
            }
            return found;
        }
        private bool TryFloor(Vector3 at,float reference,bool allowChange,out Vector3 floor)
        {
            floor=default;if(!ProbeSurface(at,out var center)||(!allowChange&&Mathf.Abs(center.point.y-reference)>.35f))return false;
            for(int edge=0;edge<4;edge++)
            {
                Vector3 offset=edge==0?Vector3.right:edge==1?Vector3.left:edge==2?Vector3.forward:Vector3.back;
                if(!ProbeSurface(at+offset*Footprint,out var rim)||Mathf.Abs(rim.point.y-center.point.y)>.18f)return false;
            }
            floor=new Vector3(at.x,center.point.y,at.z);return true;
        }
        private bool ClearAt(Vector3 floor)
        {
            int count=Physics.OverlapCapsuleNonAlloc(floor+Vector3.up*.29f,floor+Vector3.up*.96f,.25f,overlaps,~0,QueryTriggerInteraction.Ignore);
            if(count==overlaps.Length)return false;
            for(int i=0;i<count;i++)if(overlaps[i]&&!Own(overlaps[i]))return false;
            return true;
        }
        private bool ClearSweep(Vector3 direction,float length)
        {
            Vector3 floor=new Vector3(worldPosition.x,floorY,worldPosition.z);
            int count=Physics.CapsuleCastNonAlloc(floor+Vector3.up*.29f,floor+Vector3.up*.96f,.25f,direction,sweeps,length+.025f,~0,QueryTriggerInteraction.Ignore);
            if(count==sweeps.Length)return false;
            for(int i=0;i<count;i++)if(sweeps[i].collider&&!Own(sweeps[i].collider)&&sweeps[i].point.y>floorY+.18f)return false;
            return true;
        }
    }
}
