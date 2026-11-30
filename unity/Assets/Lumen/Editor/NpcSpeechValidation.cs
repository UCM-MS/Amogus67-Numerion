#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using Lumen.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace Lumen.Editor
{
    public static class NpcSpeechValidation
    {
        private static int checks;
        [MenuItem("Numerion/Validate Distant Mentor Speech")]
        public static void Run()
        {
            checks=0;GameObject fixture=null,canvasOwner=null;bool frozen=WorldAnimation.Frozen;
            try
            {
                WorldAnimation.Frozen=false;
                var regular=Resources.Load<Font>("Fonts/BarlowSemiCondensed-Regular")??Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                var strong=Resources.Load<Font>("Fonts/BarlowSemiCondensed-SemiBold")??regular;
                canvasOwner=new GameObject("Numerion speech validation canvas",typeof(RectTransform),typeof(Canvas));
                canvasOwner.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
                var host=new GameObject("Actual retained speech host",typeof(RectTransform)).GetComponent<RectTransform>();
                host.SetParent(canvasOwner.transform,false);host.anchorMin=host.anchorMax=new Vector2(.5f,.5f);host.sizeDelta=new Vector2(1000,700);
                Canvas.ForceUpdateCanvases();
                fixture=new GameObject("Numerion isolated distant-speech actors");
                Vector3 origin=new Vector3(4000,0,4000);
                var player=new GameObject("Speech validator local actor");player.transform.SetParent(fixture.transform,false);player.transform.position=origin;
                var actors=new NpcMentorMotion[3];string[] ids={"npc-mira","npc-tobi","npc-ema"};
                for(int role=0;role<3;role++)
                {
                    var npc=new GameObject(ids[role]);npc.transform.SetParent(fixture.transform,false);
                    npc.transform.position=origin+new Vector3((role-1)*1.4f,.05f,role==1?11:9);
                    var body=npc.AddComponent<CapsuleCollider>();body.center=Vector3.up*.94f;body.height=1.78f;body.radius=.3f;body.isTrigger=true;
                    actors[role]=npc.AddComponent<NpcMentorMotion>();actors[role].Initialize(null,ids[role]);
                }
                NpcMentorMotion.BindAll(player.transform);
                var cameraObject=new GameObject("Speech validation camera",typeof(Camera));cameraObject.transform.SetParent(fixture.transform,false);
                var camera=cameraObject.GetComponent<Camera>();camera.transform.position=origin+new Vector3(0,3,-4);
                camera.transform.LookAt(origin+new Vector3(0,1.65f,9));camera.fieldOfView=60;
                camera.pixelRect=new Rect(0,0,Mathf.Max(1,Screen.width),Mathf.Max(1,Screen.height));
                Physics.SyncTransforms();
                var speech=NpcSpeechPresentation.Create(host,regular,strong);
                var context=new NpcSpeechContext{TutorialActive=true,HasCompanion=false,Grade=7};
                var blocked=new List<RectTransform>();
                int maximum=0;int[] starts=new int[3];bool[] previous=new bool[3];float lastStart=-100;
                for(int tick=0;tick<=200;tick++)
                {
                    float now=tick*.1f;speech.Tick(camera,origin,true,true,1,false,context,blocked,now,.1f);
                    maximum=Mathf.Max(maximum,speech.VisibleCount);Require(speech.VisibleCount<=2,"At most two actual retained speech cards may be visible.");
                    for(int role=0;role<3;role++)
                    {
                        bool active=actors[role].AmbientSpeaking;
                        if(active&&!previous[role])
                        {
                            starts[role]++;Require(now-lastStart>=3.79f,"New mentor callouts are staggered rather than appearing as a wall of text.");lastStart=now;
                        }
                        if(active)
                        {
                            var before=actors[role].transform.position;actors[role].Advance(.05f,origin,true);
                            Require(actors[role].Engaged&&!actors[role].Walking&&actors[role].transform.position==before,"A distant speaking mentor pauses its actual local walk and faces the bound actor.");
                        }
                        previous[role]=active;
                    }
                }
                Require(maximum==2,"The production scheduler can show two spatially separated callouts on a wide host.");
                Require(starts.All(n=>n==1),"All three mentors speak once in the initial window; per-mentor cooldown prevents repetition.");
                speech.Tick(camera,origin,true,true,1,false,context,blocked,31,.1f);
                Require(speech.VisibleCount>0,"An eligible mentor can speak again after its actual cooldown.");
                speech.Tick(camera,origin,false,true,1,false,context,blocked,31.1f,.1f);
                Require(speech.VisibleCount==0&&actors.All(a=>!a.AmbientSpeaking),"Opening a modal suppresses all bubbles and releases mentor speech poses.");
                host.sizeDelta=new Vector2(320,520);Canvas.ForceUpdateCanvases();
                WorldAnimation.Frozen=true;
                speech.Tick(camera,origin,true,true,1,true,context,blocked,66,.1f);
                Require(speech.VisibleCount==1,"Narrow/mobile viewports retain one short readable bubble, even with reduced motion.");
                Require(speech.GetComponentsInChildren<CanvasGroup>().Where(g=>g.gameObject.activeInHierarchy).All(g=>Mathf.Abs(g.alpha-1)<.001f),"Reduced motion uses fully visible static text rather than fades or typewriter effects.");
                var allText=speech.GetComponentsInChildren<Text>(true);
                Require(allText.All(t=>!t.supportRichText&&!t.raycastTarget),"NPC content is plain, non-interactive text.");
                Require(speech.GetComponentsInChildren<CanvasGroup>(true).All(g=>!g.blocksRaycasts&&!g.interactable),"Speech cannot steal controls from the game or mobile HUD.");
                NpcMentorMotion.SetTalking("npc-tobi",true);speech.Tick(camera,origin,true,true,1,true,context,blocked,66.1f,.1f);
                Require(speech.VisibleCount==0&&actors.All(a=>!a.AmbientSpeaking),"A real dialogue latch suppresses other ambient speakers too.");NpcMentorMotion.SetTalking(null,false);
                WorldAnimation.Frozen=false;
                speech.Tick(camera,origin+Vector3.right*100,true,true,1,true,context,blocked,100,.1f);
                Require(speech.VisibleCount==0,"Mentors outside the 16m callout neighborhood do not create distant overlays.");
                speech.Tick(camera,actors[0].transform.position,true,true,1,true,context,blocked,101,.1f);
                Require(speech.VisibleCount==0,"Close interaction distance takes precedence over distant callouts.");
                host.sizeDelta=new Vector2(1000,700);Canvas.ForceUpdateCanvases();
                var fullBlock=new GameObject("Actual full HUD blocker",typeof(RectTransform)).GetComponent<RectTransform>();
                fullBlock.SetParent(host,false);fullBlock.anchorMin=Vector2.zero;fullBlock.anchorMax=Vector2.one;fullBlock.offsetMin=fullBlock.offsetMax=Vector2.zero;blocked.Add(fullBlock);
                speech.Tick(camera,origin,true,true,1,false,context,blocked,110,.1f);
                Require(speech.VisibleCount==0,"Actual HUD rectangles can suppress bubbles when no unobstructed placement exists.");blocked.Clear();Object.DestroyImmediate(fullBlock.gameObject);
                Quaternion facing=camera.transform.rotation;camera.transform.rotation=facing*Quaternion.Euler(0,180,0);
                speech.Tick(camera,origin,true,true,1,false,context,blocked,111,.1f);
                Require(speech.VisibleCount==0,"Actors behind the viewing camera never clamp into visible overlays.");camera.transform.rotation=facing;
                var target=actors[1].transform;Vector3 head=target.position+Vector3.up*1.65f;
                Require(speech.Unobstructed(camera.transform.position,head,target,player.transform),"The actual distant actor has a clear baseline line of sight.");
                var wall=new GameObject("Actual speech occlusion wall",typeof(BoxCollider));wall.transform.SetParent(fixture.transform,false);
                wall.transform.position=Vector3.Lerp(camera.transform.position,head,.5f);wall.GetComponent<BoxCollider>().size=new Vector3(6,4,.8f);Physics.SyncTransforms();
                Require(!speech.Unobstructed(camera.transform.position,head,target,player.transform),"A real solid wall hides a mentor callout.");
                wall.GetComponent<BoxCollider>().isTrigger=true;Physics.SyncTransforms();
                Require(speech.Unobstructed(camera.transform.position,head,target,player.transform),"A nonblocking trigger volume does not hide speech.");
                wall.GetComponent<BoxCollider>().isTrigger=false;wall.transform.SetParent(player.transform,true);Physics.SyncTransforms();
                Require(speech.Unobstructed(camera.transform.position,head,target,player.transform),"Owned actor colliders are excluded from the actual occlusion query.");Object.DestroyImmediate(wall);
                Require(!speech.Unobstructed(new Vector3(float.NaN,0,0),head,target,player.transform),"Invalid ray input fails closed.");
                for(int i=0;i<16;i++)
                {
                    var solid=new GameObject("Saturated occlusion "+i,typeof(BoxCollider));solid.transform.SetParent(fixture.transform,false);
                    solid.transform.position=Vector3.Lerp(camera.transform.position,head,.12f+i*.04f);solid.GetComponent<BoxCollider>().size=new Vector3(1,2,.04f);
                }
                Physics.SyncTransforms();Require(!speech.Unobstructed(camera.transform.position,head,target,player.transform),"A saturated bounded ray buffer fails closed.");
                ValidatePlacementAndTypography(regular,host);
                speech.HideAll();Require(speech.VisibleCount==0&&actors.All(a=>!a.AmbientSpeaking),"Explicit cleanup releases every retained speech state.");
                var speechObject=speech.gameObject;Object.DestroyImmediate(speechObject);Require(!speechObject,"Destroying the controller removes its retained cards through normal ownership.");
                Debug.Log("NUMERION_NPC_SPEECH_PASSED: "+checks+" checks; actual three-mentor scheduling/stagger/cooldown, max two/one mobile cards, dialogue/reduced-motion/input suppression, real wall/trigger/owned/saturated occlusion, screen/HUD bounds and Slovak font layout. Cosmetic client-local speech, no GPU output or network synchronization claim.");
            }
            finally
            {
                WorldAnimation.Frozen=frozen;NpcMentorMotion.SetTalking(null,false);NpcMentorMotion.BindAll(null);
                if(canvasOwner)Object.DestroyImmediate(canvasOwner);if(fixture)Object.DestroyImmediate(fixture);
            }
        }

        private static void ValidatePlacementAndTypography(Font font,RectTransform parent)
        {
            var labelObject=new GameObject("Actual speech typography fixture",typeof(RectTransform),typeof(Text));labelObject.transform.SetParent(parent,false);
            try
            {
                var text=labelObject.GetComponent<Text>();text.font=font;text.supportRichText=false;text.lineSpacing=1.04f;
                text.horizontalOverflow=HorizontalWrapMode.Wrap;text.verticalOverflow=VerticalWrapMode.Truncate;
                foreach(var window in new[]{new Vector2(320,520),new Vector2(390,796),new Vector2(844,342),new Vector2(1004,716),new Vector2(1280,672),new Vector2(768,976)})
                    foreach(float scale in new[]{.85f,1,1.2f})
                    {
                        var safe=new Rect(-window.x/(2*scale)+8/scale,-window.y/(2*scale)+64/scale,(window.x-16)/scale,(window.y-72)/scale);
                        var size=new Vector2(236/scale,92/scale);var anchor=new Vector2(0,safe.yMin+12/scale);
                        Require(NpcSpeechPresentation.TryPlace(safe,anchor,size,null,140/scale,out var frame),"A compact readable bubble fits each supported viewport/scale.");
                        Require(safe.Contains(frame.min)&&safe.Contains(frame.max-new Vector2(.001f,.001f)),"Clamped bubble frame remains inside the safe viewport.");
                        var blocked=new List<Rect>{frame};
                        if(NpcSpeechPresentation.TryPlace(safe,anchor,size,blocked,140/scale,out var second))
                            Require(!frame.Overlaps(second),"Retained bubbles cannot overlap each other.");
                        Require(!NpcSpeechPresentation.TryPlace(safe,anchor,size,new[]{safe},140/scale,out _),"A fully occupied HUD is left unobscured.");
                        labelObject.GetComponent<RectTransform>().sizeDelta=new Vector2(212/scale,54/scale);text.fontSize=Mathf.RoundToInt(15/scale);
                        for(int role=0;role<3;role++)for(int line=0;line<4;line++)foreach(bool starter in new[]{false,true})
                        {
                            text.text=NpcSpeechPresentation.LineFor(role,line,new NpcSpeechContext{TutorialActive=starter,HasCompanion=starter,Grade=7});
                            var settings=text.GetGenerationSettings(text.rectTransform.rect.size);text.cachedTextGenerator.Populate(text.text,settings);
                            Require(text.cachedTextGenerator.lineCount<=3&&text.preferredHeight<=text.rectTransform.rect.height+.8f,
                                "Every complete Slovak mentor tip fits three actual font lines at every supported scale.");
                            Require(text.text.Length<=85&&!text.text.Contains("<"),"Callouts stay brief and contain no markup.");
                        }
                    }
                Require(!NpcSpeechPresentation.TryPlace(new Rect(0,0,500,500),new Vector2(float.NaN,2),new Vector2(236,92),null,140,out _),"Invalid screen anchor fails closed.");
                Require(!NpcSpeechPresentation.TryPlace(new Rect(float.NaN,0,500,500),Vector2.zero,new Vector2(236,92),null,140,out _),"Invalid safe viewport fails closed.");
            }
            finally { Object.DestroyImmediate(labelObject); }
        }
        private static void Require(bool condition,string message)
        { checks++;if(!condition)throw new InvalidOperationException("Numerion mentor speech validation: "+message); }
    }
}
#endif
