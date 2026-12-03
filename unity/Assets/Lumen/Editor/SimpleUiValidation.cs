#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Lumen.Core;
using Lumen.Runtime;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace Lumen.Editor
{
    /// <summary>Exercises the production HUD and screen builders. GPU proofs render actual uGUI,
    /// with a synthetic local profile and no world, rather than pretending to be browser captures.</summary>
    public static class SimpleUiValidation
    {
        private const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        private static int checks;

        [MenuItem("Numerion/Validate Simple UI")]
        public static void Run()
        {
            checks=0;var errors=new List<string>();
            Application.LogCallback capture=(message,stack,type)=>{if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors.Add(message);};
            Application.logMessageReceived+=capture;
            try
            {
                using(var fixture=new Fixture())
                foreach(var view in new[]{new Vector2(1280,720),new Vector2(320,520),new Vector2(390,796),new Vector2(844,342)})
                foreach(float scale in new[]{.85f,1f,1.2f})
                {
                    fixture.Viewport(view,scale,view.x<1000);
                    fixture.Clear();fixture.Hud.ShowTitle();fixture.Layout();
                    var title=fixture.Body.GetComponentsInChildren<Button>();var captions=title.Select(Caption).ToArray();
                    Require(title.Length==3&&captions.Contains("Pokračovať")&&captions.Contains("Postava")&&captions.Contains("Nastavenia"),"Three clear title actions remain reachable.");
                    foreach(var b in title)Require(b.GetComponent<RectTransform>().rect.height*scale>=43.5f,"Title keeps44CSS actions.");
                    fixture.Clear();fixture.Save.Tutorial.Active=false;fixture.RefreshHud();
                    foreach(string field in new[]{"hudBrand","hudStats","hudControls","hudQuickbar","hudChat"})
                        Require(!((RectTransform)Get(fixture.Hud,field)).gameObject.activeInHierarchy,"Quiet solo HUD hides"+field);
                    var goal=(RectTransform)Get(fixture.Hud,"hudQuest");var menu=(RectTransform)Get(fixture.Hud,"hudMenu");
                    Require(goal.gameObject.activeInHierarchy&&menu.gameObject.activeInHierarchy,"World keeps one goal and menu.");
                    Require(!Overlap(goal,menu),"Goal and menu stay separate at"+view+" scale"+scale);
                    int visible=((RectTransform)Get(fixture.Hud,"hudRoot")).GetComponentsInChildren<Text>().Count(t=>!string.IsNullOrWhiteSpace(t.text));
                    Require(visible<=4,"Default solo HUD has at most four short text labels, got"+visible);
                    Require(menu.rect.height*scale>=43.5f,"World menu remains a44CSS target.");
                    fixture.Save.Tutorial.Active=true;fixture.RefreshHud();
                    var guide=(RectTransform)Get(fixture.Hud,"hudGuide");
                    Require(guide.gameObject.activeInHierarchy&&!goal.gameObject.activeInHierarchy,"Tutorial replaces the current goal rather than stacking another goal.");
                    Require(!Overlap(guide,menu),"Current tutorial instruction never covers the menu button.");
                    Require(!((Text)Get(fixture.Hud,"tutorialKicker")).gameObject.activeInHierarchy,"Tutorial hides its redundant kicker.");
                    fixture.Save.Tutorial.Active=false;
                    CheckStudy(fixture,scale,view);
                    Require(fixture.Save.Profile.Progress.Coins==0&&fixture.Save.Profile.Progress.XP==0,"UI inspection never awards learning progression.");
                }
                Require(errors.Count==0,"No actual Unity errors:"+string.Join(" | ",errors));
                Debug.Log("NUMERION_SIMPLE_UI_PASSED: "+checks+" production title/quietHUD/tutorial/study checks at4viewports and3scales; real topic-navigation callbacks, horizontal grades, 44CSS actions and reachable study content. Headless layout evidence; no GPU/browser/device claim.");
            }
            finally{Application.logMessageReceived-=capture;}
        }

        [MenuItem("Numerion/Capture Simple UI Proof")]
        public static void CaptureAll()
        {
            if(GraphicsSettings.currentRenderPipeline!=null||SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)
                throw new InvalidOperationException("Use the built-in Web projection with a real GPU and omit -nographics.");
            string directory=Path.GetFullPath(Path.Combine(Application.dataPath,"../Artifacts/simple-ui-proof"));
            string[] args=Environment.GetCommandLineArgs();for(int i=0;i+1<args.Length;i++)if(args[i]=="-numerionUiProofDir")directory=Path.GetFullPath(args[i+1]);
            Directory.CreateDirectory(directory);var captures=new List<string>();
            using(var fixture=new Fixture())
            foreach(var view in new[]{new Vector2(1280,720),new Vector2(390,796),new Vector2(844,342)})
            {
                fixture.Viewport(view,1,view.x<1000);
                string prefix=((int)view.x)+"x"+((int)view.y)+"-";
                fixture.Clear();fixture.Hud.ShowTitle();fixture.Layout();Capture(fixture,directory,prefix+"title.png",view);captures.Add(prefix+"title.png");
                fixture.Clear();fixture.Save.Tutorial.Active=false;fixture.RefreshHud();Capture(fixture,directory,prefix+"hud.png",view);captures.Add(prefix+"hud.png");
                fixture.Clear();Call(fixture.Hud,"ShowMenu");fixture.Layout();Capture(fixture,directory,prefix+"menu.png",view);captures.Add(prefix+"menu.png");
                fixture.Clear();fixture.Hud.ShowQuestion(fixture.Catalog.Questions.OrderByDescending(q=>q.Prompt.Length).First());fixture.Layout();Capture(fixture,directory,prefix+"question.png",view);captures.Add(prefix+"question.png");
                fixture.Clear();fixture.Hud.ShowStudy();fixture.Layout();Capture(fixture,directory,prefix+"study.png",view);captures.Add(prefix+"study.png");
                fixture.Clear();Call(fixture.Hud,"ShowStudyTopic",fixture.Catalog.Sections[0].Subject);fixture.Layout();Capture(fixture,directory,prefix+"study-topic.png",view);captures.Add(prefix+"study-topic.png");
            }
            string report="{\n  \"scope\":\"Actual production uGUI builders rendered by Unity Editor GPU on a world-space canvas; synthetic local profile, no game world, not browser or physical-device evidence\",\n  \"engine\":\""+Application.unityVersion+"\",\n  \"graphics\":\""+SystemInfo.graphicsDeviceType+"\",\n  \"frames\":"+captures.Count+",\n  \"files\":["+string.Join(",",captures.Select(f=>"\""+f+"\""))+"]\n}\n";
            File.WriteAllText(Path.Combine(directory,"ui-capture.json"),report);
            Debug.Log("NUMERION_SIMPLE_UI_GPU_PROOF_PASSED: "+captures.Count+" actual UI frames in"+directory);
        }

        private static void CheckStudy(Fixture f,float scale,Vector2 view)
        {
            f.Clear();f.Hud.ShowStudy();f.Layout();
            Require(f.Hud.FeaturePanel=="study"&&((Text)Get(f.Hud,"modalHeading")).text=="Učivo","Study starts with one clear topic index.");
            var buttons=f.Body.GetComponentsInChildren<Button>();
            var grades=Enumerable.Range(7,3).Select(g=>buttons.Single(b=>Caption(b)==g+". ročník")).ToArray();
            var row=grades[0].transform.parent.GetComponent<RectTransform>();
            Require(grades.All(b=>b.transform.parent==row),"Grade selectors share one row.");
            foreach(var a in grades)
            {
                var rect=a.GetComponent<RectTransform>();
                Require(Mathf.Abs(rect.anchoredPosition.y-grades[0].GetComponent<RectTransform>().anchoredPosition.y)<1,"Grade selectors stay horizontal at"+view+" scale"+scale);
                foreach(var b in grades)if(a!=b)Require(!Overlap(rect,b.GetComponent<RectTransform>()),"Grade selectors do not overlap.");
            }
            var topics=buttons.Where(b=>f.Catalog.Sections.Any(s=>s.Name==Caption(b))).ToArray();
            Require(topics.Length==f.Catalog.Sections.Count&&f.Catalog.Sections.All(s=>topics.Count(b=>Caption(b)==s.Name)==1),"Every actual catalog topic appears exactly once.");
            int extra=buttons.Except(grades).Except(topics).Count();
            Require(extra==(f.Save.ActiveStudyTest==null?0:1),"Only an existing test adds a resume action to the topic index.");
            CheckReachable(f,scale,"study index "+view);
            foreach(var section in f.Catalog.Sections)
            {
                f.Clear();f.Hud.ShowStudy();f.Layout();
                var link=f.Body.GetComponentsInChildren<Button>().Single(b=>Caption(b)==section.Name);
                f.InvokeNavigation(link);f.Layout();
                Require(f.Hud.FeaturePanel=="study-topic"&&((Text)Get(f.Hud,"modalHeading")).text==section.Name,"Actual topic callback opens the selected subject:"+section.Name);
                var actions=f.Body.GetComponentsInChildren<Button>().Select(Caption).ToArray();
                Require(actions.Contains("Test")&&actions.Contains("Precvičovať")&&actions.Contains("Späť k témam"),"Selected subject keeps test,practice and return actions.");
                bool hasLesson=LessonCatalog.GetLessons(f.Save.Profile.Grade,section.Subject).Any();
                Require(actions.Contains("Učebnica")==hasLesson,"Textbook action matches the actual lesson catalog.");
                Require(!f.Body.GetComponentsInChildren<Text>().Any(t=>f.Catalog.Sections.Any(s=>s.Subject!=section.Subject&&t.text==s.Name)),"Selected topic does not stack unrelated subject panels.");
                CheckReachable(f,scale,"study topic "+section.Name+" "+view);
                Require(f.Save.Profile.Progress.Coins==0&&f.Save.Profile.Progress.XP==0&&f.Save.ActiveStudyTest==null,"Topic navigation does not answer a question,start a test or award progression.");
            }
        }

        private static void CheckReachable(Fixture f,float scale,string context)
        {
            var body=f.Body;var scroll=body.GetComponentInParent<LumenScrollRect>();
            Require(scroll&&scroll.viewport.rect.height*scale>=44,context+" has a useful viewport.");
            foreach(var button in body.GetComponentsInChildren<Button>())
            {
                var rect=button.GetComponent<RectTransform>();var text=button.GetComponentInChildren<Text>();
                Require(rect.rect.height*scale>=43.5f&&rect.rect.width*scale>=43.5f,context+" keeps44CSS targets:"+Caption(button));
                Require(text.preferredHeight<=text.rectTransform.rect.height+1,context+" caption fits:"+Caption(button));
                var bounds=RectTransformUtility.CalculateRelativeRectTransformBounds(body,rect);
                Require(bounds.min.x>=body.rect.xMin-1&&bounds.max.x<=body.rect.xMax+1,context+" has no horizontal overflow.");
                float hidden=Mathf.Max(0,body.rect.height-scroll.viewport.rect.height);
                float offset=Mathf.Clamp(body.rect.yMax-bounds.center.y-scroll.viewport.rect.height*.5f,0,hidden);
                scroll.StopMovement();scroll.verticalNormalizedPosition=hidden>.001f?1-offset/hidden:1;Canvas.ForceUpdateCanvases();
                var visible=RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport,rect);
                Require(visible.min.y>=scroll.viewport.rect.yMin-1&&visible.max.y<=scroll.viewport.rect.yMax+1,context+" scroll reaches:"+Caption(button));
            }
        }

        private static void Capture(Fixture f,string directory,string name,Vector2 view)
        {
            var cameraOwner=new GameObject("Actual UI proof camera");cameraOwner.hideFlags=HideFlags.DontSave;
            var camera=cameraOwner.AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=view.y*.5f;camera.transform.position=new Vector3(0,0,-10);
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.12f,.16f,.17f);camera.nearClipPlane=.1f;camera.farClipPlane=30;
            var texture=new RenderTexture((int)view.x,(int)view.y,24,RenderTextureFormat.ARGB32);texture.Create();var previous=RenderTexture.active;
            Texture2D read=null;
            try
            {
                camera.targetTexture=texture;f.Layout();Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=texture;
                read=new Texture2D(texture.width,texture.height,TextureFormat.RGB24,false);read.ReadPixels(new Rect(0,0,texture.width,texture.height),0,0);read.Apply();
                var pixels=read.GetPixels32();var colours=new HashSet<uint>();foreach(var p in pixels)colours.Add(((uint)p.r<<16)|((uint)p.g<<8)|p.b);
                if(colours.Count<24)throw new InvalidOperationException("GPU UI proof is blank or incomplete:"+name+" colours"+colours.Count);
                File.WriteAllBytes(Path.Combine(directory,name),read.EncodeToPNG());
            }
            finally{camera.targetTexture=null;RenderTexture.active=previous;if(read)Object.DestroyImmediate(read);texture.Release();Object.DestroyImmediate(texture);Object.DestroyImmediate(cameraOwner);}
        }

        private sealed class Fixture:IDisposable
        {
            public readonly GameObject Root;public readonly GameObject CanvasRoot;public readonly LumenHud Hud;
            public readonly LumenGame Game;public readonly GameSave Save;public readonly ContentCatalog Catalog;
            private readonly LumenTouchControls touch,previousTouch;
            public RectTransform Body=>(RectTransform)Get(Hud,"body");
            public Fixture()
            {
                previousTouch=LumenTouchControls.Instance;Root=new GameObject("Simple UI production fixture");Root.hideFlags=HideFlags.DontSave;
                var touchOwner=new GameObject("Proof touch context");touchOwner.transform.SetParent(Root.transform,false);touch=touchOwner.AddComponent<LumenTouchControls>();touch.Initialize(null);
                CanvasRoot=new GameObject("Production UI canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));CanvasRoot.transform.SetParent(Root.transform,false);
                CanvasRoot.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;Hud=CanvasRoot.AddComponent<LumenHud>();Set(Hud,"canvas",CanvasRoot.GetComponent<Canvas>());
                var owner=new GameObject("Inactive proof owner");owner.SetActive(false);owner.transform.SetParent(Root.transform,false);Game=owner.AddComponent<LumenGame>();
                Save=new GameSave{HasCreatedProfile=true};ProfileRules.Normalize(Save.Profile);Save.Tutorial.Active=false;
                Catalog=ContentCatalog.CreateDefault();Property(Game,"Save",Save);Property(Game,"Catalog",Catalog);Property(Game,"Learning",new LearningService(Catalog));Property(Game,"Hud",Hud);Property(Game,"Touch",touch);Property(Game,"Toast","");
                var actor=new GameObject("Proof actor position");actor.transform.SetParent(owner.transform,false);Set(Game,"offline",actor);Set(Hud,"game",Game);touch.Initialize(Game);
                Font font=Resources.Load<Font>("Fonts/BarlowSemiCondensed-Regular")??Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                Set(Hud,"font",font);Set(Hud,"strongFont",Resources.Load<Font>("Fonts/BarlowSemiCondensed-SemiBold")??font);Set(Hud,"headingFont",Get(Hud,"strongFont"));
                Call(Hud,"CreateRoundedSprite");Call(Hud,"BuildHud");
            }
            public void Viewport(Vector2 view,float scale,bool mobile)
            {
                Save.Options.InterfaceScale=scale;Set(Hud,"layoutPreviewSize",view);Set(Hud,"interfaceScale",scale);
                var rect=CanvasRoot.GetComponent<RectTransform>();rect.sizeDelta=view/scale;CanvasRoot.transform.localScale=Vector3.one*scale;
                touch.SetEnabled(mobile);touch.SetViewport(view,0,false);touch.ControlCanvas.renderMode=RenderMode.WorldSpace;
                touch.ConfigureLayout(view,view,new Rect(Vector2.zero,view));
                // Separate production touch surface from the UI-only proof camera. Mobile input/layout
                // is still exercised by MobileExperienceValidation; these images isolate main HUD.
                touch.ControlCanvas.transform.position=new Vector3(0,0,200);
                Call(Hud,"ApplyViewportLayout",true);
            }
            public void Clear()
            {
                Hud.CleanupProfilePreview();var modal=(GameObject)Get(Hud,"modal");if(modal)Object.DestroyImmediate(modal);
                Set(Hud,"modal",null);Set(Hud,"body",null);Set(Hud,"titleOpen",false);Set(Hud,"profileRequired",false);Set(Hud,"nextRefresh",0f);
                typeof(LumenHud).GetProperty("FeaturePanel").SetValue(Hud,"");
            }
            public void RefreshHud(){Set(Hud,"nextRefresh",0f);Hud.Refresh();Layout();}
            public void InvokeNavigation(Button button)
            {
                // Execute the real callback while taking responsibility for the old Editor fixture
                // surface. Runtime Open uses deferred Destroy, which is not an EditMode operation.
                var previous=(GameObject)Get(Hud,"modal");Set(Hud,"modal",null);if(previous)previous.SetActive(false);
                try{button.onClick.Invoke();}finally{if(previous)Object.DestroyImmediate(previous);}
            }
            public void Layout()
            {
                Call(Hud,"ApplyViewportLayout",true);
                for(int i=0;i<4;i++)
                {
                    Canvas.ForceUpdateCanvases();foreach(var b in Hud.GetComponentsInChildren<MonoBehaviour>(true))if(b&&b.GetType().Name=="LumenMenuTabLayout")Call(b,"LateUpdate");
                    var panel=(RectTransform)Get(Hud,"modalPanel");if(panel)LayoutRebuilder.ForceRebuildLayoutImmediate(panel);if(Body)LayoutRebuilder.ForceRebuildLayoutImmediate(Body);
                }
            }
            public void Dispose(){Property(Game,"Save",null);Object.DestroyImmediate(Root);if(previousTouch)typeof(LumenTouchControls).GetProperty("Instance").SetValue(null,previousTouch);}
        }
        private static bool Overlap(RectTransform a,RectTransform b)
        {var r=RectTransformUtility.CalculateRelativeRectTransformBounds(a,b);return r.min.x<a.rect.xMax-.5f&&r.max.x>a.rect.xMin+.5f&&r.min.y<a.rect.yMax-.5f&&r.max.y>a.rect.yMin+.5f;}
        private static string Caption(Button b)=>b.GetComponentInChildren<Text>().text;
        private static object Get(object o,string n)=>o.GetType().GetField(n,Private).GetValue(o);
        private static void Set(object o,string n,object v)=>o.GetType().GetField(n,Private).SetValue(o,v);
        private static void Property(object o,string n,object v)=>o.GetType().GetProperty(n).SetValue(o,v);
        private static object Call(object o,string n,params object[] args)=>o.GetType().GetMethod(n,Private).Invoke(o,args);
        private static void Require(bool value,string message){checks++;if(!value)throw new InvalidOperationException("Simple UI:"+message);}
    }
}
#endif
