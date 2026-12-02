using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Lumen.World
{
    public struct NpcSpeechContext
    {
        public bool TutorialActive, HasCompanion;
        public int TutorialStep, Grade;
    }

    /// <summary>Local mentor callouts projected from actual 3D actors. Two retained, non-interactive cards at most.</summary>
    public sealed class NpcSpeechPresentation : MonoBehaviour
    {
        public const float NearDistance = 5, FarDistance = 16, SpeechSeconds = 6.8f;
        private sealed class Speaker
        {
            public NpcMentorMotion Mentor;
            public int Role, NextLine;
            public float NextAt;
            public bool Greeted;
        }
        private sealed class Slot
        {
            public RectTransform Rect;
            public Text Name, Words;
            public CanvasGroup Group;
            public NpcSpeechBubbleGraphic Graphic;
            public Speaker Speaker;
            public float Start, End;
            public Rect Frame;
        }
        private RectTransform host;
        private readonly Slot[] slots = new Slot[2];
        private readonly List<NpcMentorMotion> roster = new List<NpcMentorMotion>(8);
        private readonly List<Speaker> speakers = new List<Speaker>(8);
        private readonly List<Rect> obstacles = new List<Rect>(16);
        private readonly Vector3[] corners = new Vector3[4];
        private readonly RaycastHit[] rayHits = new RaycastHit[16];
        private float nextStart, quietUntil, rosterAt;
        private bool initialized;
        public int VisibleCount
        {
            get { int count=0; for(int i=0;i<slots.Length;i++) if(slots[i]!=null && slots[i].Rect && slots[i].Rect.gameObject.activeSelf)count++;return count; }
        }

        public static NpcSpeechPresentation Create(RectTransform parent, Font regular, Font strong)
        {
            var owner=new GameObject("Mentor speech / projected 3D callouts",typeof(RectTransform),typeof(CanvasGroup),typeof(NpcSpeechPresentation));
            var rect=owner.GetComponent<RectTransform>();rect.SetParent(parent,false);
            rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
            rect.SetAsFirstSibling();
            var group=owner.GetComponent<CanvasGroup>();group.interactable=false;group.blocksRaycasts=false;
            var controller=owner.GetComponent<NpcSpeechPresentation>();controller.Initialize(rect,regular,strong);return controller;
        }

        public void Initialize(RectTransform surface, Font regular, Font strong)
        {
            host=surface;
            regular=regular?regular:Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");strong=strong?strong:regular;
            for(int i=0;i<slots.Length;i++)slots[i]=CreateSlot(i,regular,strong);
            initialized=true;RefreshRoster(0);
        }

        private Slot CreateSlot(int index,Font regular,Font strong)
        {
            var panel=new GameObject("Mentor speech "+index,typeof(RectTransform),typeof(CanvasGroup),typeof(CanvasRenderer),typeof(NpcSpeechBubbleGraphic));
            var rect=panel.GetComponent<RectTransform>();rect.SetParent(host,false);rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.pivot=new Vector2(.5f,0);
            var slot=new Slot { Rect=rect,Group=panel.GetComponent<CanvasGroup>(),Graphic=panel.GetComponent<NpcSpeechBubbleGraphic>() };
            slot.Group.interactable=false;slot.Group.blocksRaycasts=false;slot.Graphic.raycastTarget=false;slot.Graphic.color=new Color(.95f,.94f,.88f,.98f);
            slot.Name=MakeText(rect,"Mentor name",strong,new Color(.40f,.29f,.13f));
            slot.Words=MakeText(rect,"Short spoken tip",regular,new Color(.12f,.18f,.21f));
            panel.SetActive(false);return slot;
        }

        private static Text MakeText(RectTransform parent,string name,Font font,Color color)
        {
            var node=new GameObject(name,typeof(RectTransform),typeof(Text));node.transform.SetParent(parent,false);
            var text=node.GetComponent<Text>();text.font=font;text.color=color;text.supportRichText=false;
            text.raycastTarget=false;text.alignment=TextAnchor.UpperLeft;text.lineSpacing=1.04f;
            text.horizontalOverflow=HorizontalWrapMode.Wrap;text.verticalOverflow=VerticalWrapMode.Truncate;return text;
        }

        private void RefreshRoster(float now)
        {
            NpcMentorMotion.CopyActive(roster);
            for(int i=speakers.Count-1;i>=0;i--)if(!speakers[i].Mentor || !roster.Contains(speakers[i].Mentor))speakers.RemoveAt(i);
            for(int i=0;i<roster.Count && speakers.Count<8;i++)
            {
                var mentor=roster[i];bool found=false;
                for(int j=0;j<speakers.Count;j++)if(speakers[j].Mentor==mentor){found=true;break;}
                if(found)continue;
                int role=Role(mentor.NpcId);
                speakers.Add(new Speaker { Mentor=mentor,Role=role,NextAt=now+2.2f+role*2.7f });
            }
            rosterAt=now+3;
        }

        public void Tick(Camera camera,Vector3 playerPosition,bool visible,bool reduceMotion,float uiScale,bool touch,
            NpcSpeechContext context,IReadOnlyList<RectTransform> blocked,float now,float deltaTime)
        {
            if(!initialized||!host)return;
            if(!float.IsFinite(now)||!float.IsFinite(deltaTime)||deltaTime<0||!Finite(playerPosition)||!float.IsFinite(uiScale))
            { HideAll();return; }
            if(!visible||!camera||!camera.isActiveAndEnabled||!gameObject.activeInHierarchy)
            { HideAll();quietUntil=now+1;return; }
            if(now>=rosterAt)RefreshRoster(now);
            for(int i=0;i<speakers.Count;i++)if(speakers[i].Mentor && speakers[i].Mentor.IsTalking)
            { HideAll();quietUntil=now+1;return; }
            float scale=Mathf.Clamp(uiScale,.85f,1.2f);
            bool narrow=host.rect.width*scale<620||host.rect.height*scale<460;
            int maximum=narrow?1:2;
            Vector2 size=new Vector2(Mathf.Min(236/scale,host.rect.width-16/scale),92/scale);
            Rect safe=host.rect;
            safe.xMin+=8/scale;safe.xMax-=8/scale;safe.yMax-=8/scale;
            safe.yMin+=(touch&&host.rect.height>host.rect.width?150:64)/scale;
            obstacles.Clear();
            if(blocked!=null)for(int i=0;i<blocked.Count;i++)
            {
                var rect=blocked[i];if(!rect||!rect.gameObject.activeInHierarchy)continue;
                rect.GetWorldCorners(corners);Vector3 a=host.InverseTransformPoint(corners[0]),b=host.InverseTransformPoint(corners[2]);
                obstacles.Add(Rect.MinMaxRect(a.x-4/scale,a.y-4/scale,b.x+4/scale,b.y+4/scale));
            }
            for(int i=0;i<slots.Length;i++)
            {
                var slot=slots[i];if(slot.Speaker==null)continue;
                if(i>=maximum||now>=slot.End||!Eligible(slot.Speaker,playerPosition,4.5f,18)
                    ||!TryAnchor(camera,slot.Speaker.Mentor,out var anchor)
                    ||!TryPlace(safe,anchor,size,obstacles,140/scale,out var frame))
                { HideSlot(slot);continue; }
                Place(slot,frame,anchor,size,scale);
                slot.Group.alpha=reduceMotion?1:Mathf.Min(Mathf.Clamp01((now-slot.Start)/.18f),Mathf.Clamp01((slot.End-now)/.30f));
                obstacles.Add(frame);
            }
            if(now<nextStart||now<quietUntil||VisibleCount>=maximum||safe.height<size.y||size.x<150/scale)return;
            Speaker chosen=null;Vector2 chosenAnchor=Vector2.zero;Rect chosenFrame=default;
            for(int i=0;i<speakers.Count;i++)
            {
                var candidate=speakers[i];
                if(now<candidate.NextAt||IsInSlot(candidate)||!Eligible(candidate,playerPosition,NearDistance,FarDistance))continue;
                if(chosen!=null&&candidate.NextAt>=chosen.NextAt)continue;
                if(!TryAnchor(camera,candidate.Mentor,out var anchor)||!TryPlace(safe,anchor,size,obstacles,140/scale,out var frame))continue;
                chosen=candidate;chosenAnchor=anchor;chosenFrame=frame;
            }
            if(chosen==null)return;
            Slot free=null;for(int i=0;i<maximum;i++)if(slots[i].Speaker==null){free=slots[i];break;}
            if(free==null)return;
            bool greet=!chosen.Greeted;
            free.Speaker=chosen;free.Start=now;free.End=now+SpeechSeconds;
            free.Name.text=CampusResidents.Name(chosen.Mentor.NpcId);
            free.Words.text=CampusResidents.Speech(chosen.Mentor.NpcId,chosen.NextLine++)??LineFor(chosen.Role,chosen.NextLine-1,context);
            chosen.NextAt=now+28+chosen.Role*2;chosen.Greeted=true;
            chosen.Mentor.SetAmbientSpeech(true,greet);
            Place(free,chosenFrame,chosenAnchor,size,scale);free.Group.alpha=reduceMotion?1:0;
            free.Rect.gameObject.SetActive(true);nextStart=now+3.8f;
        }

        private void Place(Slot slot,Rect frame,Vector2 anchor,Vector2 size,float scale)
        {
            slot.Frame=frame;slot.Rect.sizeDelta=size;slot.Rect.anchoredPosition=new Vector2(frame.center.x,frame.yMin);
            float tail=Mathf.Clamp(anchor.x-frame.center.x,-size.x*.5f+16/scale,size.x*.5f-16/scale),tailHeight=8/scale;
            if(Mathf.Abs(slot.Graphic.TailOffset-tail)>.05f||Mathf.Abs(slot.Graphic.TailHeight-tailHeight)>.05f)
            { slot.Graphic.TailOffset=tail;slot.Graphic.TailHeight=tailHeight;slot.Graphic.SetVerticesDirty(); }
            TextRect(slot.Name,new Vector2(12,-9)/scale,new Vector2(size.x-24/scale,16/scale));
            TextRect(slot.Words,new Vector2(12,-27)/scale,new Vector2(size.x-24/scale,54/scale));
            slot.Name.fontSize=Mathf.Max(10,Mathf.RoundToInt(13/scale));slot.Words.fontSize=Mathf.Max(10,Mathf.RoundToInt(15/scale));
        }
        private static void TextRect(Text text,Vector2 position,Vector2 size)
        {
            var rect=text.rectTransform;rect.anchorMin=rect.anchorMax=new Vector2(0,1);rect.pivot=new Vector2(0,1);
            rect.anchoredPosition=position;rect.sizeDelta=size;
        }

        private bool TryAnchor(Camera camera,NpcMentorMotion mentor,out Vector2 anchor)
        {
            anchor=Vector2.zero;if(!mentor)return false;
            Vector3 head=mentor.transform.position+Vector3.up*1.65f;
            var view=camera.WorldToViewportPoint(head);
            if(!Finite(view)||view.z<=.15f||view.x<0||view.x>1||view.y<0||view.y>1)return false;
            if(!Unobstructed(camera.transform.position,head,mentor.transform,mentor.BoundPlayer))return false;
            Vector3 projected=camera.WorldToScreenPoint(mentor.transform.position+Vector3.up*2.72f);
            if(!Finite(projected)||projected.z<=.15f)return false;
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(host,projected,null,out anchor);
        }

        public bool Unobstructed(Vector3 origin,Vector3 head,Transform actor,Transform localPlayer)
        {
            if(!Finite(origin)||!Finite(head))return false;
            Vector3 direction=head-origin;float distance=direction.magnitude;
            if(distance<.15f)return false;
            int count=Physics.RaycastNonAlloc(origin,direction/distance,rayHits,distance-.12f,~0,QueryTriggerInteraction.Ignore);
            if(count==rayHits.Length)return false;
            for(int i=0;i<count;i++)
            {
                var item=rayHits[i].collider;if(!item)continue;
                Transform hit=item.transform;
                if(actor&&(hit==actor||hit.IsChildOf(actor)))continue;
                if(localPlayer&&(hit==localPlayer||hit.IsChildOf(localPlayer)))continue;
                return false;
            }
            return true;
        }

        public static bool TryPlace(Rect safe,Vector2 anchor,Vector2 size,IReadOnlyList<Rect> blocked,float maximumShift,out Rect frame)
        {
            frame=default;
            if(!Finite(anchor)||!Finite(size)||!float.IsFinite(safe.xMin)||!float.IsFinite(safe.yMin)||!float.IsFinite(safe.width)||!float.IsFinite(safe.height)
                ||size.x<=0||size.y<=0||safe.width<size.x||safe.height<size.y||!float.IsFinite(maximumShift)||maximumShift<=0)return false;
            for(int attempt=0;attempt<4;attempt++)
            {
                float dx=attempt==2?-size.x*.52f:attempt==3?size.x*.52f:0;
                float dy=attempt==1?size.y+6:0;
                float left=Mathf.Clamp(anchor.x-size.x*.5f+dx,safe.xMin,safe.xMax-size.x);
                float bottom=Mathf.Clamp(anchor.y+6+dy,safe.yMin,safe.yMax-size.y);
                var candidate=new Rect(left,bottom,size.x,size.y);
                // Keep its pointer attached above the actual actor rather than floating somewhere else.
                if(bottom<anchor.y+1||Mathf.Abs(candidate.center.x-anchor.x)>maximumShift||bottom-anchor.y>maximumShift)continue;
                bool overlap=false;
                if(blocked!=null)for(int i=0;i<blocked.Count;i++)if(candidate.Overlaps(blocked[i])){overlap=true;break;}
                if(!overlap){frame=candidate;return true;}
            }
            return false;
        }

        private static bool Eligible(Speaker speaker,Vector3 player,float near,float far)
        {
            var mentor=speaker.Mentor;if(!mentor||!mentor.gameObject.activeInHierarchy||mentor.IsTalking)return false;
            Vector3 delta=mentor.transform.position-player;
            return Mathf.Abs(delta.y)<3.5f&&new Vector2(delta.x,delta.z).sqrMagnitude>=near*near&&new Vector2(delta.x,delta.z).sqrMagnitude<=far*far;
        }
        private bool IsInSlot(Speaker speaker)
        { for(int i=0;i<slots.Length;i++)if(slots[i].Speaker==speaker)return true;return false; }
        private static int Role(string id)=>CampusResidents.RoleIndex(id);
        public static string NameFor(int role)=>role==1?"Tobi":role==2?"Ema":"Mira";
        public static string LineFor(int role,int line,NpcSpeechContext context)
        {
            int index=((line%4)+4)%4;
            if(role==1)
            {
                switch(index)
                {
                    case 0:return "Knižnica má učivo aj krátke testy pre tvoj ročník.";
                    case 1:return "Pri sčítaní zlomkov potrebuješ spoločný menovateľ.";
                    case 2:return "Výsledok si over odhadom. Dáva jeho veľkosť zmysel?";
                    default:return "Rovnicu skontroluj dosadením. Obe strany majú byť rovnaké.";
                }
            }
            if(role==2)
            {
                switch(index)
                {
                    case 0:return context.HasCompanion?"Príď do arény! Najprv si môžeš skúsiť tréningový duel.":"Prvého spoločníka získaš zadarmo v záhrade. Ukážem ti cestu.";
                    case 1:return "Správne riešenie nabije silný ťah. Sleduj aj svoju energiu.";
                    case 2:return "Do tímu si vyber petov s rôznymi matematickými schopnosťami.";
                    default:return "Štít, výmena aj liečenie majú svoj čas. Naplánuj ďalší ťah.";
                }
            }
            switch(index)
            {
                case 0:return context.TutorialActive?"Vitaj! Príď bližšie a spolu prejdeme tvoje prvé kroky.":"Ahoj, objaviteľ! Môžem ti ukázať zaujímavé miesta akadémie.";
                case 1:return "Na mape si vyber cieľ. Šípka ťa povedie k mostu alebo portálu.";
                case 2:return "Za mostom nájdeš pavilón čísel a zlomkov. Skús prvý príklad.";
                default:return "Tvoj pet ti pripomenie postup. Výsledok potom nájdeš sám.";
            }
        }
        private static bool Finite(Vector3 value)=>float.IsFinite(value.x)&&float.IsFinite(value.y)&&float.IsFinite(value.z);
        private static bool Finite(Vector2 value)=>float.IsFinite(value.x)&&float.IsFinite(value.y);

        private static void HideSlot(Slot slot)
        {
            if(slot.Speaker!=null&&slot.Speaker.Mentor)slot.Speaker.Mentor.SetAmbientSpeech(false);
            slot.Speaker=null;if(slot.Rect)slot.Rect.gameObject.SetActive(false);if(slot.Group)slot.Group.alpha=0;
        }
        public void HideAll() { for(int i=0;i<slots.Length;i++)if(slots[i]!=null)HideSlot(slots[i]); }
        private void OnDisable()=>HideAll();
        private void OnDestroy()=>HideAll();
    }

    /// <summary>A small original speech shape, without textures, animations or pointer events.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class NpcSpeechBubbleGraphic : MaskableGraphic
    {
        public float TailOffset, TailHeight=8;
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();Rect r=rectTransform.rect;float bevel=4,tail=Mathf.Clamp(TailHeight,0,r.height*.2f),bottom=r.yMin+tail;
            mesh.AddVert(new Vector2(r.center.x,(bottom+r.yMax)*.5f),color,Vector2.zero);
            mesh.AddVert(new Vector2(r.xMin+bevel,bottom),color,Vector2.zero);mesh.AddVert(new Vector2(r.xMax-bevel,bottom),color,Vector2.zero);
            mesh.AddVert(new Vector2(r.xMax,bottom+bevel),color,Vector2.zero);mesh.AddVert(new Vector2(r.xMax,r.yMax-bevel),color,Vector2.zero);
            mesh.AddVert(new Vector2(r.xMax-bevel,r.yMax),color,Vector2.zero);mesh.AddVert(new Vector2(r.xMin+bevel,r.yMax),color,Vector2.zero);
            mesh.AddVert(new Vector2(r.xMin,r.yMax-bevel),color,Vector2.zero);mesh.AddVert(new Vector2(r.xMin,bottom+bevel),color,Vector2.zero);
            for(int i=0;i<8;i++)mesh.AddTriangle(0,i+1,(i+1)%8+1);
            int first=mesh.currentVertCount;float x=r.center.x+TailOffset;
            mesh.AddVert(new Vector2(x-6,bottom),color,Vector2.zero);mesh.AddVert(new Vector2(x,r.yMin),color,Vector2.zero);
            mesh.AddVert(new Vector2(x+6,bottom),color,Vector2.zero);mesh.AddTriangle(first,first+1,first+2);
        }
    }
}
