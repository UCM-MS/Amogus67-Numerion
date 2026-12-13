#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Lumen.Core;
using Lumen.Runtime;
using Lumen.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace Lumen.Editor
{
    public static class MobileExperienceValidation
    {
        private const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        private static int checks,pages,keyboardLayouts;
        [MenuItem("Numerion/Validate Mobile Experience")]
        public static void Run()
        {
            checks=pages=keyboardLayouts=0;GameObject fixture=null,eventsOwner=null;EventSystem events=null,previousEvents=EventSystem.current;
            LumenGame game=null;LumenTouchControls previousControls=LumenTouchControls.Instance;bool registered=false;
            var errors=new List<string>();Application.LogCallback capture=(message,stack,type)=>{if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors.Add(message);};
            Application.logMessageReceived+=capture;
            try
            {
                CheckSave();fixture=new GameObject("Actual Numerion mobile experience");fixture.hideFlags=HideFlags.DontSave;
                eventsOwner=new GameObject("Mobile experience events",typeof(EventSystem));events=eventsOwner.GetComponent<EventSystem>();
                var registry=(IList)typeof(EventSystem).GetField("m_EventSystems",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
                registered=!registry.Contains(events);if(registered)typeof(EventSystem).GetMethod("OnEnable",Private).Invoke(events,null);EventSystem.current=events;
                var touchOwner=new GameObject("Shared mobile input");touchOwner.transform.SetParent(fixture.transform,false);
                var touch=touchOwner.AddComponent<LumenTouchControls>();touch.Initialize(null);touch.SetEnabled(true);
                CheckTouch(touch,events);
                var root=new GameObject("Actual mobile pages",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));root.transform.SetParent(fixture.transform,false);root.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;
                var hud=root.AddComponent<LumenHud>();Set(hud,"canvas",root.GetComponent<Canvas>());
                var owner=new GameObject("Inactive mobile game owner");owner.SetActive(false);owner.transform.SetParent(fixture.transform,false);
                game=owner.AddComponent<LumenGame>();Set(hud,"game",game);Property(game,"Hud",hud);Property(game,"Touch",touch);
                var save=new GameSave{HasCreatedProfile=true};ProfileRules.Normalize(save.Profile);Property(game,"Save",save);
                touch.Initialize(game);
                var catalog=ContentCatalog.CreateDefault();Property(game,"Catalog",catalog);Property(game,"Learning",new LearningService(catalog));
                var actor=new GameObject("Synthetic mobile explorer");actor.transform.SetParent(owner.transform,false);Set(game,"offline",actor);
                Set(game,"offlineController",actor.AddComponent<CharacterController>());
                var font=Resources.Load<Font>("Fonts/BarlowSemiCondensed-Regular")??Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");Set(hud,"font",font);Set(hud,"strongFont",font);Set(hud,"headingFont",font);Call(hud,"BuildHud");
                CompanionRules.ClaimStarter(save.Companions,CompanionRules.Species[0].Id);CompanionRules.Equip(save.Companions,CompanionRules.Species[0].Id);
                var question=catalog.Questions.OrderByDescending(q=>q.Prompt.Length+q.Options.Max(x=>x.Length)).First();
                var collection=new CompanionCollection{Owned=new List<CompanionProgress>{new CompanionProgress{SpeciesId="ember",Nickname="Iskra"},new CompanionProgress{SpeciesId="bolt",Nickname="Volt"},new CompanionProgress{SpeciesId="astra",Nickname="Astra"}},EquippedId="ember"};
                var battle=PetBattleRules.CreatePractice(collection,"mobile-experience",17);
                foreach(Vector2 view in new[]{new Vector2(320,520),new Vector2(390,796),new Vector2(844,342),new Vector2(600,342),new Vector2(768,976)})
                    foreach(float scale in new[]{.85f,1f,1.2f})
                    {
                        Viewport(hud,root,touch,view,scale);Clear(hud);hud.ShowTitle();Refresh(hud);CheckPage(hud,scale,"title "+view);CheckTitleTabs(hud,scale,view);
                        Clear(hud);Call(hud,"ShowMenu");Refresh(hud);Require(hud.FeaturePanel=="MOBILE-MENU","Touch opens the real mobile menu.");CheckPage(hud,scale,"menu "+view);
                        var menuButtons = Body(hud).GetComponentsInChildren<Button>();
                        string[] menu = menuButtons.Select(button => button.GetComponentInChildren<Text>().text).ToArray();
                        Require(menu.SequenceEqual(new[] { "Pokračovať v úvode", "Príbeh akadémie", "Mapa", "Denník úloh",
                            "Učebnice a testy", "Herné zóny", "Preteky", "Hrať spolu", "Gestá", "Obchod", "Všetky funkcie" }),
                            "Mobile menu leads with the current journey, followed by Story and the main destinations.");
                        var openStory = menuButtons[1].onClick;
                        Clear(hud); openStory.Invoke(); Refresh(hud);
                        Require(hud.FeaturePanel == "STORY", "The mobile Story shortcut opens the real chronicle.");
                        CheckPage(hud, scale, "story " + view);
                        Clear(hud);hud.ShowActivityZones();Refresh(hud);CheckPage(hud,scale,"activity zones "+view);
                        var zoneButtons = Body(hud).GetComponentsInChildren<Button>();
                        Require(zoneButtons.Length == 6, "The zone picker shows five destinations and one primary action.");
                        var selectRace = zoneButtons[2].onClick;
                        Clear(hud); selectRace.Invoke(); Refresh(hud);
                        Require(Body(hud).GetComponentsInChildren<Button>().Last().GetComponentInChildren<Text>().text == "Vybrať trať",
                            "Selecting racing shows its own action rather than stacking destination details.");
                        CheckPulseArenaPages(hud,view,scale);
                        Clear(hud);hud.ShowTargetRange();Refresh(hud);CheckPage(hud,scale,"target range "+view);
                        Clear(hud);hud.ShowSettings();Refresh(hud);CheckPage(hud,scale,"audio settings "+view);
                        CheckSettingsSliderGeometry(hud,scale,"audio settings "+view);
                        Require(Body(hud).GetComponentsInChildren<Slider>().Length==4,"The first settings page exposes the four audio controls.");
                        Clear(hud);Call(hud,"ShowSettingsSection",1);Refresh(hud);CheckPage(hud,scale,"control settings "+view);
                        CheckSettingsSliderGeometry(hud,scale,"control settings "+view);
                        Require(Body(hud).GetComponentsInChildren<Slider>().Length==3,"The control settings keep camera and interface sliders separate.");
                        Clear(hud);Call(hud,"ShowSettingsSection",2);Refresh(hud);CheckPage(hud,scale,"game settings "+view);
                        Clear(hud);hud.ShowPetCare();Refresh(hud);CheckPage(hud,scale,"care "+view);
                        Clear(hud);Call(hud,"Open","Tematická výzva","MATEMATIKA");Call(hud,"BuildStudyQuestionContent",Body(hud),question,UiLayoutValidation.StudyScreenFixture(question,5),(Action<int>)(_=>{}),(Action)(()=>{}),(Action)(()=>{}));Refresh(hud);CheckPage(hud,scale,"question "+view);
                        Clear(hud);Call(hud,"Open","Kolo1 · tréning","ARÉNA");Call(hud,"BuildBattleFrame",Body(hud),battle,0,"VYRIEŠ ÚLOHU",false);Call(hud,"BuildBattleQuestionContent",Body(hud),question,"Matematický útok",(Action<int>)(_=>{}));Refresh(hud);CheckPage(hud,scale,"battle question "+view);
                    }
                var failures=new List<Exception>();
                try{CheckSettingsTap(hud,root,touch,events,save);}catch(Exception error){failures.Add(error);}
                try{CheckKeyboard(hud,root,touch,events);}catch(Exception error){failures.Add(error);}
                try{CheckChatKeyboard(hud,root,touch,events);}catch(Exception error){failures.Add(error);}
                try{CheckPulseArenaTouch(hud,root,touch,events,game);}catch(Exception error){failures.Add(error);}
                if(failures.Count>0)throw new AggregateException("Independent mobile input/keyboard cases failed.",failures);
                Require(save.Profile.Progress.Coins==0&&save.Profile.Progress.XP==0,"Layout and settings checks never grant progression.");
                Require(errors.Count==0,"No actual mobile experience errors: "+string.Join(" | ",errors));
                Debug.Log("NUMERION_MOBILE_EXPERIENCE_PASSED: "+checks+" checks / "+pages+" actual title/menu/settings/care/question/arena pages / "+keyboardLayouts+" keyboard layouts; JsonUtility preferences,mirrored thumbs,toggle sprint,deadzone feedback,44CSS slider/label controls,scroll reachability,arena touch and pause routing,keyboard inset once and retained profile draft/model across orientation. Keyboard focus/occlusion are simulated; no physical OS keyboard,GPU or mobile-device claim.");
            }
            finally
            {
                if(game)Property(game,"Save",null);if(fixture)Object.DestroyImmediate(fixture);
                if(events&&registered)typeof(EventSystem).GetMethod("OnDisable",Private).Invoke(events,null);if(eventsOwner)Object.DestroyImmediate(eventsOwner);if(previousEvents)EventSystem.current=previousEvents;
                if(previousControls)typeof(LumenTouchControls).GetProperty("Instance").SetValue(null,previousControls);Application.logMessageReceived-=capture;
            }
        }
        private static void CheckSave()
        {
            var source=new GameSave();source.Options.TouchLeftHanded=true;source.Options.TouchSprintToggle=true;source.Options.AmbienceVolume=.27f;source.Options.MouseSensitivity=1.7f;source.Profile.Progress.Coins=122;
            var copy=SaveNormalization.NormalizeSaveJson(SaveNormalization.ToJson(source));
            Require(copy.Options.TouchLeftHanded&&copy.Options.TouchSprintToggle&&Mathf.Abs(copy.Options.AmbienceVolume-.27f)<.001f&&Mathf.Abs(copy.Options.MouseSensitivity-1.7f)<.001f&&copy.Profile.Progress.Coins==122,"Actual complete save JsonUtility round trip retains both touch preferences,ambience,sensitivity and progress.");
            var legacy=SaveNormalization.NormalizeSaveJson("{\"Options\":{\"MouseSensitivity\":1.4,\"MasterVolume\":0}}");Require(!legacy.Options.TouchLeftHanded&&!legacy.Options.TouchSprintToggle&&legacy.Options.MasterVolume==0,"Older explicit options keep normal handedness/hold sprint and legitimate muted audio.");
        }
        private static void CheckTouch(LumenTouchControls touch,EventSystem events)
        {
            Configure(touch,new Vector2(390,796));var stick=touch.SafeArea.Find("Movement stick").GetComponent<LumenTouchVector>();var sprint=touch.SafeArea.Find("Sprint · hold").GetComponent<LumenTouchButton>();var look=touch.SafeArea.Find("Camera swipe area").GetComponent<LumenTouchVector>();
            Vector2 centre=Point(stick.transform,Vector2.zero);var finger=Pointer(events,1,centre);ExecuteEvents.Execute(stick.gameObject,finger,ExecuteEvents.pointerDownHandler);
            finger.position=Point(stick.transform,Vector2.right*stick.TravelRadius*.06f);ExecuteEvents.Execute(stick.gameObject,finger,ExecuteEvents.dragHandler);Require(touch.Move==Vector2.zero&&stick.Knob.anchoredPosition==Vector2.zero,"Deadzone suppresses both movement and misleading thumb drift.");
            finger.position=Point(stick.transform,Vector2.right*stick.TravelRadius*.6f);ExecuteEvents.Execute(stick.gameObject,finger,ExecuteEvents.dragHandler);Require(touch.Move.x>0&&Vector2.Distance(stick.Knob.anchoredPosition,touch.Move*stick.TravelRadius)<.01f,"Thumb graphic matches the exact effective movement.");
            ExecuteEvents.Execute(stick.gameObject,finger,ExecuteEvents.pointerUpHandler);Require(!stick.HasPointer&&stick.Feedback.color==stick.IdleTint,"Release returns the thumb and its visual state.");
            Vector2 normal=stick.GetComponent<RectTransform>().anchoredPosition;touch.ConfigurePreferences(true,false);Configure(touch,new Vector2(390,796));Require(stick.GetComponent<RectTransform>().anchorMin.x==1&&Mathf.Abs(stick.GetComponent<RectTransform>().anchoredPosition.x+normal.x)<.1f,"Left handed layout mirrors the actual fixed thumb position.");
            touch.ConfigurePreferences(false,true);Configure(touch,new Vector2(390,796));var tap=Pointer(events,2,Vector2.zero);
            ExecuteEvents.Execute(sprint.gameObject,tap,ExecuteEvents.pointerDownHandler);ExecuteEvents.Execute(sprint.gameObject,tap,ExecuteEvents.pointerUpHandler);touch.SetInputAllowed(true);Require(touch.Sprint&&sprint.Caption.text.Contains("zapnutý"),"Tap sprint stays on with a readable state after release.");
            ExecuteEvents.Execute(sprint.gameObject,tap,ExecuteEvents.pointerDownHandler);Require(!touch.Sprint,"The second tap disables sprint immediately.");ExecuteEvents.Execute(sprint.gameObject,tap,ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(sprint.gameObject,tap,ExecuteEvents.pointerDownHandler);ExecuteEvents.Execute(sprint.gameObject,tap,ExecuteEvents.pointerUpHandler);touch.SetInputAllowed(false);touch.SetInputAllowed(true);Require(!touch.Sprint,"A modal clears latched sprint before returning to the world.");
            var swipe=Pointer(events,3,new Vector2(200,400));ExecuteEvents.Execute(look.gameObject,swipe,ExecuteEvents.pointerDownHandler);swipe.position+=Vector2.right*30;ExecuteEvents.Execute(look.gameObject,swipe,ExecuteEvents.dragHandler);touch.SetInputAllowed(true);Require(look.GestureUsed&&!touch.SafeArea.Find("Camera gesture hint").gameObject.activeSelf,"Camera discoverability hint retires after actual meaningful swipe input.");
            var hintPlate=touch.SafeArea.Find("Camera hint backplate").GetComponent<Image>();Require(!hintPlate.raycastTarget&&hintPlate.color.a>.9f&&!hintPlate.gameObject.activeSelf,"Camera hint has a dark non-raycast backplate and retires it with the text.");
            touch.ConfigurePreferences(false,false);touch.ReleaseInput();
        }
        private static void CheckPulseArenaPages(LumenHud hud,Vector2 view,float scale)
        {
            var selectArena = ArenaButton(hud,"Pulzná aréna").onClick;
            Clear(hud); selectArena.Invoke(); Refresh(hud);
            var enter = ArenaButton(hud,"Vybrať zápas");
            Require(enter.interactable,"Activity zones expose the 3D arena entry.");
            var openArena = enter.onClick;
            Clear(hud); openArena.Invoke();Refresh(hud);CheckPage(hud,scale,"arena briefing "+view);
            Require(hud.FeaturePanel=="PULSE-ARENA"&&ArenaButton(hud,"Vstúpiť do arény").interactable
                &&ArenaButton(hud,"Tréning na terče").interactable,"The solo briefing offers the real start and optional target practice.");

            Clear(hud);Call(hud,"ShowPulseArenaPause");Refresh(hud);CheckPage(hud,scale,"arena pause "+view);
            Require(hud.FeaturePanel=="PULSE-PAUSE"&&ArenaButton(hud,"Pokračovať v zápase").interactable
                &&ArenaButton(hud,"Odísť z arény").interactable,"Arena pause exposes both resume and leave.");

            Clear(hud);hud.ShowPulseArenaResults(10,8,"Viktor z akadémie",29,21);Refresh(hud);CheckPage(hud,scale,"arena results "+view);
            Require(hud.FeaturePanel=="PULSE-RESULTS"&&ArenaButton(hud,"Hrať znova").interactable
                &&ArenaButton(hud,"Späť do akadémie").interactable,"Arena results expose replay and return.");
        }

        private static Button ArenaButton(LumenHud hud,string caption)
            => Body(hud).GetComponentsInChildren<Button>().Single(b=>b.GetComponentInChildren<Text>().text==caption);

        private static void CheckPulseArenaTouch(LumenHud hud,GameObject root,LumenTouchControls touch,EventSystem events,LumenGame game)
        {
            var view=new Vector2(320,520);
            Viewport(hud,root,touch,view,1.2f);Clear(hud);
            touch.ConfigureLayout(view,view,new Rect(8,14,304,492));
            var fire=touch.SafeArea.Find("Interact").GetComponent<LumenTouchButton>();
            var reload=touch.SafeArea.Find("Sprint · hold").GetComponent<LumenTouchButton>();
            var reticle=(RectTransform)Get(hud,"pulseArenaReticle");
            try
            {
                // Set only presentation state. The fixture never calls StartPulseArena or CloseModal.
                Property(game,"PulseArenaActive",true);
                touch.SetInputAllowed(true);
                Call(hud,"RefreshPulseArenaReticle");
                Canvas.ForceUpdateCanvases();
                var fireRect=(RectTransform)fire.transform;
                Require(fire.gameObject.activeInHierarchy&&fire.Caption.text=="Pulz"&&fireRect.rect.width>=44
                    &&fireRect.rect.height>=44&&RectFits(touch.SafeArea,fireRect),"The mobile fire action stays visible and inside the inset safe area.");
                Require(reticle.gameObject.activeSelf&&reticle.anchorMin==Vector2.one*.5f&&reticle.anchorMax==Vector2.one*.5f
                    &&reticle.GetComponentsInChildren<Graphic>().All(g=>!g.raycastTarget),"The live reticle sits at the camera center and passes pointer input through.");
                var tap=Pointer(events,57,Point(fireRect,Vector2.zero));
                ExecuteEvents.Execute(fire.gameObject,tap,ExecuteEvents.pointerDownHandler);
                ExecuteEvents.Execute(fire.gameObject,tap,ExecuteEvents.pointerUpHandler);
                Require(touch.ConsumeInteract()&&!touch.ConsumeInteract(),"The arena action uses the real single-consumption touch path.");
                var reloadRect=(RectTransform)reload.transform;
                Require(reload.gameObject.activeInHierarchy&&reload.Caption.text=="Dobiť"&&!reload.HoldOnly&&!reload.ToggleMode
                    &&reloadRect.rect.width>=44&&reloadRect.rect.height>=44&&RectFits(touch.SafeArea,reloadRect)
                    &&!RectsOverlap(fireRect,reloadRect),"Reload keeps its own safe and reachable thumb target.");
                tap=Pointer(events,58,Point(reloadRect,Vector2.zero));
                ExecuteEvents.Execute(reload.gameObject,tap,ExecuteEvents.pointerDownHandler);
                ExecuteEvents.Execute(reload.gameObject,tap,ExecuteEvents.pointerUpHandler);
                Require(touch.ConsumePulseArenaReload()&&!touch.ConsumePulseArenaReload()&&!touch.Sprint,
                    "The reload tap is consumed once without engaging world sprint.");

                hud.ToggleMenu();Refresh(hud);Call(hud,"RefreshPulseArenaReticle");
                Require(hud.FeaturePanel=="PULSE-PAUSE"&&!touch.Visible&&!reticle.gameObject.activeSelf,
                    "The normal menu action pauses an active arena and hides play controls.");
            }
            finally
            {
                Property(game,"PulseArenaActive",false);
                Clear(hud);Call(hud,"RefreshPulseArenaReticle");touch.SetInputAllowed(true);
            }
            Require(!fire.gameObject.activeSelf&&fire.Caption.text=="Objav"&&!reticle.gameObject.activeSelf,
                "Leaving the simulated arena restores contextual discovery and clears the reticle.");
            Require(reload.HoldOnly&&reload.Caption.text.StartsWith("Beh",StringComparison.Ordinal),
                "Leaving the arena restores the original sprint control.");
        }

        private static void CheckSettingsTap(LumenHud hud,GameObject root,LumenTouchControls touch,EventSystem events,GameSave save)
        {
            Viewport(hud,root,touch,new Vector2(320,520),1);Clear(hud);Call(hud,"ShowSettingsSection",1);Refresh(hud);
            var label=Body(hud).GetComponentsInChildren<Text>().Single(t=>t.text=="Ovládanie pre ľavákov");var data=Pointer(events,42,Vector2.zero);data.eligibleForClick=true;
            ExecuteEvents.Execute(label.gameObject,data,ExecuteEvents.pointerClickHandler);Require(save.Options.TouchLeftHanded&&touch.LeftHanded,"Tapping the actual settings caption changes and applies the persisted preference.");
            save.Options.TouchLeftHanded=false;gameOptions(hud).TouchSprintToggle=false;touch.ConfigurePreferences(false,false);
        }
        private static void CheckSettingsSliderGeometry(LumenHud hud,float scale,string context)
        {
            foreach(var slider in Body(hud).GetComponentsInChildren<Slider>())
            {
                var track=slider.GetComponent<RectTransform>();var grip=slider.handleRect.Find("Visible brass grip").GetComponent<RectTransform>();
                var label=slider.transform.parent.GetComponentsInChildren<Text>().Single();float original=slider.value;
                foreach(float position in new[]{0f,.5f,1f})
                {
                    // This invokes the real UpdateVisuals path, including its stretch-Y handle anchors.
                    slider.SetValueWithoutNotify(Mathf.Lerp(slider.minValue,slider.maxValue,position));slider.handleRect.ForceUpdateRectTransforms();
                    string step=context+" UI="+scale+" value="+position+" handle="+slider.handleRect.rect;
                    Require(slider.handleRect.rect.width*scale>=43.5f&&slider.handleRect.rect.height*scale>=43.5f&&slider.handleRect.rect.height*scale<=44.5f,step+" exact44CSS hit target without added stretch height.");
                    Require(RectFits(track,slider.handleRect)&&RectFits(slider.handleRect,grip),step+" hitbox and visible grip stay inside the actual track.");
                    Require(grip.rect.width*scale<=12.5f&&grip.rect.height*scale<=26.5f&&grip.rect.height*scale>=25.5f,step+" bounded12x26CSS visible brass grip.");
                    Require(!RectsOverlap(slider.handleRect,label.rectTransform),step+" handle cannot overlap its label.");
                    Require(slider.GetComponent<Image>().raycastTarget&&slider.handleRect.GetComponent<Image>().raycastTarget&&!grip.GetComponent<Image>().raycastTarget,step+" transparent44CSS input areas retain pointer routing.");
                    var rail=slider.transform.Find("Slider rail").GetComponent<RectTransform>();Require(rail.rect.height*scale<=4.5f&&RectFits(track,rail),step+" thin4CSS rail stays inside the hit track.");
                }
                slider.SetValueWithoutNotify(original);
            }
        }
        private static GameOptions gameOptions(LumenHud hud)=>(Get(hud,"game") as LumenGame).Save.Options;
        private static void CheckKeyboard(LumenHud hud,GameObject root,LumenTouchControls touch,EventSystem events)
        {
            Viewport(hud,root,touch,new Vector2(320,520),1.2f);Clear(hud);Call(hud,"Open","Tvoja postava","POSTAVA");typeof(LumenHud).GetProperty("FeaturePanel").SetValue(hud,"PROFILE");
            Call(hud,"BuildProfileContent","Nika",7,new PlayerAppearance{OutfitColor=2},new AvatarAppearance{ColorIndex=2},(Action<string,int,int,int,int,int>)((a,b,c,d,e,f)=>{}),true,false);Refresh(hud);
            var input=((ScrollRect)Get(hud,"profileControlsScroll")).content.GetComponentInChildren<InputField>();input.SetTextWithoutNotify("Nika draft");var preview=(LumenCharacterPreview)Get(hud,"profilePreview");object stage=Get(preview,"stage");Require(stage!=null,"The profile fixture owns a real isolated model,not a replaced placeholder.");
            input.shouldActivateOnSelect=false;events.SetSelectedGameObject(input.gameObject);typeof(InputField).GetField("m_AllowInput",Private).SetValue(input,true);
            var keyboardFailures=new List<Exception>();
            foreach(var item in new[]{new Vector3(320,520,240),new Vector3(844,342,100),new Vector3(320,520,240)})
            {
                try
                {
                keyboardLayouts++;var view=new Vector2(item.x,item.y);Set(hud,"layoutPreviewSize",view);root.GetComponent<RectTransform>().sizeDelta=view/1.2f;touch.SetViewport(view,item.z,true);hud.RefreshMobileExperience();Refresh(hud);
                var safe=(RectTransform)Get(hud,"modalSafeRoot");Require(Mathf.Abs(safe.offsetMin.y*1.2f-item.z)<1,"Browser keyboard overlap is applied exactly once.");
                var footer=(RectTransform)Get(hud,"profileFooter");Require(Inside(Body(hud),footer),"Profile save stays completely above the keyboard.");
                var scroll=(ScrollRect)Get(hud,"profileControlsScroll");
                Require(Inside(scroll.viewport,input.GetComponent<RectTransform>()),"The current name field stays visible while typing. case="+item+" field="+RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport,input.transform)+" viewport="+scroll.viewport.rect+" scroll="+scroll.content.anchoredPosition+" normalized="+scroll.verticalNormalizedPosition);
                Require(preview.RenderingSuspended&&ReferenceEquals(stage,Get(preview,"stage"))&&input.text=="Nika draft"&&preview.DraftAppearance.ColorIndex==2,"Keyboard/orientation suspends only rendering and preserves the exact model and draft.");
                }
                catch(Exception error){keyboardFailures.Add(new InvalidOperationException("Profile keyboard "+item+": "+error.Message,error));}
            }
            typeof(InputField).GetField("m_AllowInput",Private).SetValue(input,false);events.SetSelectedGameObject(null);touch.SetViewport(new Vector2(320,520),0,false);hud.RefreshMobileExperience();Refresh(hud);
            Require(!preview.RenderingSuspended&&ReferenceEquals(stage,Get(preview,"stage"))&&((CanvasGroup)Get(hud,"profilePreviewVisibility")).alpha==1&&input.text=="Nika draft","Closing the keyboard restores the same visible preview without committing the draft.");
            if(keyboardFailures.Count>0)throw new AggregateException("Profile keyboard cases failed.",keyboardFailures);
        }
        private static void Viewport(LumenHud hud,GameObject root,LumenTouchControls touch,Vector2 view,float scale)
        {
            // uGUI Slider.Rebuild invokes callbacks in UNITY_EDITOR. Match the actual saved UI preference,
            // otherwise those legitimate callbacks reset the fixture's private scale to an unrelated value.
            gameOptions(hud).InterfaceScale=scale;
            Set(hud,"layoutPreviewSize",view);Set(hud,"interfaceScale",scale);root.GetComponent<RectTransform>().sizeDelta=view/scale;root.transform.localScale=Vector3.one*scale;touch.SetViewport(view,0,false);Configure(touch,view);
        }
        private static void Configure(LumenTouchControls c,Vector2 view)
        {c.ControlCanvas.renderMode=RenderMode.WorldSpace;c.ControlCanvas.transform.localPosition=Vector3.zero;c.ControlCanvas.transform.localScale=Vector3.one;((RectTransform)c.ControlCanvas.transform).sizeDelta=view;c.ConfigureLayout(view,view,new Rect(Vector2.zero,view));c.SetInputAllowed(true);Canvas.ForceUpdateCanvases();}
        private static void Clear(LumenHud hud)
        {hud.CleanupProfilePreview();var old=(GameObject)Get(hud,"modal");if(old)Object.DestroyImmediate(old);Set(hud,"modal",null);}
        private static RectTransform Body(LumenHud hud)=>(RectTransform)Get(hud,"body");
        private static void Refresh(LumenHud hud)
        {
            if(LumenTouchControls.Instance)LumenTouchControls.Instance.SetInputAllowed(!hud.ModalOpen);
            hud.RefreshMobileExperience();Call(hud,"ApplyViewportLayout",true);
            for(int i=0;i<4;i++){Canvas.ForceUpdateCanvases();foreach(var b in hud.GetComponentsInChildren<MonoBehaviour>(true))if(b.GetType().Name=="LumenMenuTabLayout")Call(b,"LateUpdate");LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)Get(hud,"modalPanel"));LayoutRebuilder.ForceRebuildLayoutImmediate(Body(hud));}
            Call(hud,"RefreshProfileEditor");
        }
        private static void CheckChatKeyboard(LumenHud hud,GameObject root,LumenTouchControls touch,EventSystem events)
        {
            Viewport(hud,root,touch,new Vector2(320,520),1);Clear(hud);Call(hud,"Open","Chat miestnosti","SPOLU");typeof(LumenHud).GetProperty("FeaturePanel").SetValue(hud,"CHAT");
            Call(hud,"BuildChatContent",(Action)(()=>{}),(Action<string>)(_=>{}),(Action)(()=>{}));Refresh(hud);
            var input=(InputField)Get(hud,"chatInput");var send=(Button)Get(hud,"chatSend");
            var reactions=(RectTransform)Get(hud,"chatReactionGrid");
            Require(!reactions.gameObject.activeInHierarchy,"Chat starts with the reactions closed on a narrow viewport.");
            ((Button)Get(hud,"chatExtrasButton")).onClick.Invoke();Refresh(hud);
            Require(Inside(Body(hud),input.GetComponent<RectTransform>())&&Inside(Body(hud),send.GetComponent<RectTransform>()),"Normal narrow chat keeps its actual composer and send action inside the fixed page. body="+Body(hud).rect+" input="+RectTransformUtility.CalculateRelativeRectTransformBounds(Body(hud),input.transform)+" send="+RectTransformUtility.CalculateRelativeRectTransformBounds(Body(hud),send.transform));
            input.SetTextWithoutNotify("Správa ostane rozpísaná");input.shouldActivateOnSelect=false;events.SetSelectedGameObject(input.gameObject);typeof(InputField).GetField("m_AllowInput",Private).SetValue(input,true);
            touch.SetViewport(new Vector2(320,520),240,true);hud.RefreshMobileExperience();Refresh(hud);keyboardLayouts++;
            Require(Inside(Body(hud),input.GetComponent<RectTransform>())&&Inside(Body(hud),send.GetComponent<RectTransform>()),"Keyboard-aware chat keeps the actual composer and send action above the keyboard.");
            Require(!reactions.gameObject.activeInHierarchy&&input.text=="Správa ostane rozpísaná","Typing temporarily yields reaction space and preserves the unsent draft.");
            typeof(InputField).GetField("m_AllowInput",Private).SetValue(input,false);events.SetSelectedGameObject(null);touch.SetViewport(new Vector2(320,520),0,false);hud.RefreshMobileExperience();Refresh(hud);
            Require(reactions.gameObject.activeInHierarchy&&input.text=="Správa ostane rozpísaná","Closing the keyboard restores the open reactions and draft without sending.");
        }
        private static void CheckPage(LumenHud hud,float scale,string context)
        {
            pages++;var body=Body(hud);var scroll=body.GetComponentInParent<LumenScrollRect>();Require(scroll&&scroll.viewport.rect.height*scale>=44,context+" has a useful real viewport.");
            Require(Mathf.Abs((float)Get(hud,"interfaceScale")-scale)<.001f,context+" saved settings and measured UI scale agree.");
            Require(RectFits((RectTransform)Get(hud,"modalSafeRoot"),(RectTransform)Get(hud,"modalPanel")),context+" complete modal stays inside the safe area.");
            Require(RectFits((RectTransform)Get(hud,"modalPanel"),scroll.viewport),context+" actual viewport stays inside its modal rather than overflowing its parent layout.");
            Require(!LumenTouchControls.Instance.Visible,context+" hides world touch controls while a modal is open.");
            foreach(var selectable in body.GetComponentsInChildren<Selectable>())
            {
                var rect=selectable.GetComponent<RectTransform>();Require(rect.rect.width*scale>=43.5f&&rect.rect.height*scale>=43.5f,context+"44CSS target "+selectable.name+" UIscale="+scale+" rect="+rect.rect);
                var b=RectTransformUtility.CalculateRelativeRectTransformBounds(body,rect);Require(b.min.x>=body.rect.xMin-1&&b.max.x<=body.rect.xMax+1,context+" horizontal bounds "+selectable.name);
                if(scroll.vertical){float hidden=Mathf.Max(0,body.rect.height-scroll.viewport.rect.height);float offset=Mathf.Clamp(body.rect.yMax-b.center.y-scroll.viewport.rect.height*.5f,0,hidden);scroll.StopMovement();scroll.verticalNormalizedPosition=hidden>.001f?1-offset/hidden:1;Canvas.ForceUpdateCanvases();Require(Inside(scroll.viewport,rect),context+" actual scroll reaches "+selectable.name);}
            }
            foreach(var text in body.GetComponentsInChildren<Text>())Require(text.preferredHeight<=text.rectTransform.rect.height+1,context+" complete text "+text.text);
        }
        private static void CheckTitleTabs(LumenHud hud,float scale,Vector2 viewport)
        {
            Require(!(RectTransform)Get(hud,"titleNavigation")&&!(GameObject)Get(hud,"titlePlayerCard"),"The title has no separate navigation rail or competing profile card.");
            var buttons=Body(hud).GetComponentsInChildren<Button>();
            var labels=buttons.Select(b=>b.GetComponentInChildren<Text>().text).ToArray();
            Require(buttons.Length==3&&labels.Contains("Postava")&&labels.Contains("Nastavenia")&&(labels.Contains("Pokračovať")||labels.Contains("Nová výprava")),"The title offers one play action, character and settings.");
            var scroll=Body(hud).GetComponentInParent<LumenScrollRect>();
            foreach(var button in buttons)
            {
                var rect=button.GetComponent<RectTransform>();var text=button.GetComponentInChildren<Text>();
                Require(rect.rect.width*scale>=43.5f&&rect.rect.height*scale>=43.5f,"Title action retains a44CSS target at"+viewport+" UI="+scale);
                Require(Inside(scroll.viewport,rect),"Title actions are immediately visible without scrolling at"+viewport+" UI="+scale);
                Require(text.preferredHeight<=text.rectTransform.rect.height+1,"Title action caption fits at"+viewport+" UI="+scale);
            }
        }
        private static bool RectFits(RectTransform view,RectTransform rect)
        {var corners=new Vector3[4];rect.GetWorldCorners(corners);foreach(var corner in corners){Vector3 p=view.InverseTransformPoint(corner);if(p.x<view.rect.xMin-1||p.x>view.rect.xMax+1||p.y<view.rect.yMin-1||p.y>view.rect.yMax+1)return false;}return true;}
        private static bool RectsOverlap(RectTransform a,RectTransform b)
        {var x=new Vector3[4];var y=new Vector3[4];a.GetWorldCorners(x);b.GetWorldCorners(y);return x[0].x<y[2].x-.1f&&x[2].x>y[0].x+.1f&&x[0].y<y[2].y-.1f&&x[2].y>y[0].y+.1f;}
        private static bool Inside(RectTransform view,RectTransform rect){var b=RectTransformUtility.CalculateRelativeRectTransformBounds(view,rect);return b.min.y>=view.rect.yMin-1&&b.max.y<=view.rect.yMax+1&&b.min.x>=view.rect.xMin-1&&b.max.x<=view.rect.xMax+1;}
        private static Vector2 Point(Transform value,Vector2 local)=>RectTransformUtility.WorldToScreenPoint(null,value.TransformPoint(local));
        private static PointerEventData Pointer(EventSystem events,int id,Vector2 point)=>new PointerEventData(events){pointerId=id,position=point,button=PointerEventData.InputButton.Left};
        private static object Get(object o,string name)=>o.GetType().GetField(name,Private).GetValue(o);
        private static void Set(object o,string name,object value)=>o.GetType().GetField(name,Private).SetValue(o,value);
        private static void Property(object o,string name,object value)=>o.GetType().GetProperty(name).SetValue(o,value);
        private static object Call(object o,string name,params object[] args)=>o.GetType().GetMethod(name,Private).Invoke(o,args);
        private static void Require(bool value,string message){checks++;if(!value)throw new InvalidOperationException("Mobile experience: "+message);}
    }
}
#endif
