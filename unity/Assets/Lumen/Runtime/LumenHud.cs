using System;
using System.Collections.Generic;
using System.Linq;
using Lumen.Core;
using Lumen.Networking;
using Lumen.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using RenderMode = Lumen.Graphics.RenderMode;

namespace Lumen.Runtime
{
    /// <summary>Native, resolution-independent uGUI. Every menu action calls the real game service.</summary>
    public sealed partial class LumenHud : MonoBehaviour
    {
        public bool ModalOpen => modal != null && modal.activeSelf;
        private LumenGame game;
        private Canvas canvas;
        private Font font;
        private Sprite rounded;
        private Texture2D roundedTexture;
        private GameObject modal;
        private RectTransform body;
        private RectTransform hudRoot;
        private GameObject tutorialCard;
        private Text tutorialTitle, tutorialText;
        private Button tutorialAction;
        private bool titleOpen;
        private Text level, xp, objective, status, toast, target, liveNetwork, liveRoster, liveVR, hudMenuCaption;
        private Button vrStart, vrStop;
        private Image xpFill;
        private Button interact;
        private GameObject toastCard, targetCard;
        private float nextRefresh;
        private bool profileRequired;
        // Kept as shared semantic aliases so every feature uses the same restrained game palette.
        private static readonly Color Cream = new Color32(245, 239, 221, 252);
        private static readonly Color Ink = new Color32(35, 61, 72, 255);
        private static readonly Color Muted = new Color32(78, 101, 102, 255);
        private static readonly Color Purple = new Color32(88, 80, 111, 255);
        private static readonly Color Lavender = new Color32(238, 230, 208, 255);
        private static readonly Color Lime = new Color32(216, 183, 111, 255);
        private static readonly Color Mint = new Color32(220, 233, 222, 255);
        private static readonly Color Selected = new Color32(225, 205, 156, 255);
        private static readonly Color ButtonInk = new Color32(40, 43, 37, 255);

        public void Initialize(LumenGame owner)
        {
            game = owner;
            font = Resources.Load<Font>("Fonts/BarlowSemiCondensed-Regular") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            strongFont = Resources.Load<Font>("Fonts/BarlowSemiCondensed-SemiBold") ?? font;
            headingFont = strongFont;
            CreateRoundedSprite();
            var root = new GameObject("NUMERION · Native interface", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderModeCanvas(); canvas.sortingOrder = 100;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = .5f;
            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var events = new GameObject("NUMERION · Input", typeof(EventSystem), typeof(InputSystemUIInputModule));
                events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }
            BuildHud(); ApplyViewportLayout(true); Refresh();
        }

        private static UnityEngine.RenderMode RenderModeCanvas() => UnityEngine.RenderMode.ScreenSpaceOverlay;


        private void BuildHud()
        {
            hudRoot = new GameObject("Adventure HUD · safe area", typeof(RectTransform)).GetComponent<RectTransform>();
            hudRoot.SetParent(canvas.transform, false); Stretch(hudRoot, Vector2.zero, Vector2.one);
            hudBrand=HudBlock("Academy signature",SoftInk);
            Label(hudBrand,"NUMERION",28,Chalk);
            var progress = ImageNode("Postup hráča", hudRoot, AdventureShadow);
            progress.raycastTarget = false;
            hudStats = progress.rectTransform;
            level=Label(hudStats,"ÚR. 1",22,Brass);
            xp=Label(hudStats,"0/150 XP",22,Chalk);
            var track=ImageNode("Experience",hudStats,AdventureLine);track.raycastTarget=false;
            xpFill=ImageNode("Experience fill",track.transform,AdventureGold);xpFill.raycastTarget=false;
            xpFill.type=Image.Type.Filled;xpFill.fillMethod=Image.FillMethod.Horizontal;Stretch(xpFill.rectTransform,Vector2.zero,Vector2.one);
            hudQuest=HudBlock("Current objective",SoftInk);
            objective=Label(hudQuest,"Preskúmaj akadémiu",26,Chalk);
            status=Label(hudQuest,"",18,Muted);
            ConfigureAdventureObjective();
            hudControls=HudBlock("Keyboard hints",new Color(.075f,.12f,.17f,.78f));
            var hint=Label(hudControls,"WASD · E interakcia · M mapa · K učivo",20,Chalk);
            var menu = ButtonNode(hudRoot,"PONUKA",ToggleMenu,AdventureShadow,Chalk,15);
            hudMenu = menu.GetComponent<RectTransform>();
            hudMenuCaption = ButtonText(menu);
            BuildAdventureMap();
            BuildAdventureCompanion();
            BuildAdventureChrome();
            hudChat=ButtonNode(hudRoot,"Chat ↵",ShowChat,AdventureShadow,Chalk,16).GetComponent<RectTransform>();
            hudQuickbar=new GameObject("Field shortcuts",typeof(RectTransform),typeof(HorizontalLayoutGroup)).GetComponent<RectTransform>();hudQuickbar.SetParent(hudRoot,false);
            var quick=hudQuickbar.GetComponent<HorizontalLayoutGroup>();quick.spacing=6;quick.childControlWidth=true;quick.childControlHeight=true;quick.childForceExpandWidth=true;
            ButtonNode(hudQuickbar,"Gestá",ShowEmotes,AdventureShadow,Chalk,16);
            hudInteraction=HudBlock("Nearby interaction",SoftInk);targetCard=hudInteraction.gameObject;
            var interactionRow=Row(hudInteraction,50);
            target=Label(interactionRow,"Priblíž sa ku kiosku",24,Chalk);
            interact=ButtonNode(interactionRow,"E · Objaviť",()=>game.Interact(),Lime,Ink,24);SetWidth(interact.GetComponent<RectTransform>(),190);
            hudNotification=HudBlock("Discovery notification",Cream);toastCard=hudNotification.gameObject;
            toast=Label(hudNotification,"",24,Ink);toast.alignment=TextAnchor.MiddleCenter;
            BuildTutorialHud();
            BuildNavigationHud();
            BuildNpcSpeech();
            BuildPulseArenaHud();
            BuildRaceHud();
        }

        public void Refresh()
        {
            if (game == null) return;
            RefreshPulseArenaReticle();
            RefreshRaceHudMotion();
            RefreshMobileExperience();
            ApplyViewportLayout();
            RefreshAdventureMinimap();
            RefreshBattleViewport();
            RefreshProfileEditor();
            RefreshNpcSpeech();
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + .12f;
            RefreshMap();
            RefreshChat();
            hudRoot.gameObject.SetActive(!titleOpen && !ModalOpen);
            bool racing = RefreshRaceHud();
            RefreshAdventureVisibility();
            if (racing) return;
            if (game.PulseArenaActive)
            {
                RefreshPulseArenaHud();
                return;
            }
            var p = game.Profile.Progress;
            RefreshAdventureProgress(p.XP, p.Level, p.Coins);
            RestoreQuestTracking();
            var trackedQuest = string.IsNullOrEmpty(trackedQuestId)
                ? null : ResolveTrackedQuest(game.Learning.GetQuests(game.Profile, DateTime.UtcNow));
            string nextObjective = trackedQuest == null
                ? (game.Save.Tutorial.Complete ? "Vyber si ďalšiu úlohu" : "Prvé kroky v akadémii")
                : trackedQuest.Complete ? "Odmena čaká v denníku" : QuestProgressLabel(trackedQuest);
            Put(objective, game.CourseActive
                ? $"Dráha · {game.CourseSeconds:0.0} s · bod {game.CourseCheckpoint + 1}" : nextObjective);
            int island=game.ActiveExpeditionIndex;
            var firstJourneyTask = CurrentFirstJourneyTask();
            if (!game.RaceActive && !game.CourseActive && trackedQuest == null && firstJourneyTask.Station != null)
                Put(objective, firstJourneyTask.Title);
            else if (HasAdventureStoryObjective && !game.CourseActive) Put(objective, game.StoryObjective);
            else if(!game.RaceActive && !game.CourseActive && trackedQuest == null && island>=0 && !game.Save.Tutorial.Active)
            {
                int steps=ExpeditionFieldGuide.Steps(game.Profile,game.Save.Purchases,island);
                string action=!ExpeditionFieldGuide.OpenedTextbook(game.Save.Purchases,game.Profile.Grade,island)?"Otvor učebnicu"
                    :!ExpeditionFieldGuide.PassedTest(game.Profile,island)?"Zvládni tematický test"
                    :!ExpeditionFieldGuide.Claimed(game.Save.Purchases,game.Profile.Grade,island)?"Vyzdvihni odmenu vo Výpravách":"Výprava splnená";
                Put(objective,action+" · "+steps+"/3");
            }
            if (game.WildWorldActive) Put(objective, WildTrailObjective());
            if (game.PhotoMode) Put(objective, "Fotorežim · Esc späť do hry");
            Put(hudMenuCaption, game.PhotoMode ? "UKONČIŤ" : "PONUKA");
            string networkStatus = game.SharedConnected ? game.Online.Room.players.Length + " hráčov · " + game.Online.RoomCode
                : game.Connected ? game.Session.PlayerCount + " hráčov · LAN" : "";
            RefreshAdventureObjectiveStatus(networkStatus);
            hudChat.gameObject.SetActive(game.SharedConnected && !game.RaceActive && !game.PhotoMode);
            Put(toast, game.Toast); toastCard.SetActive(!string.IsNullOrEmpty(game.Toast) && !ModalOpen);
            hudQuest.sizeDelta = new Vector2(hudQuest.sizeDelta.x, (status.gameObject.activeSelf ? AdventureGoalWithStatusHeight : 48) / interfaceScale);
            hudNotification.sizeDelta = new Vector2(hudNotification.sizeDelta.x, Mathf.Clamp(toast.preferredHeight + 16, 48, 130));
            bool hasTarget = game.Target != null && !ModalOpen && !game.RaceActive && !game.PhotoMode;
            targetCard.SetActive(hasTarget);
            if (hasTarget)
            {
                Put(target, game.Target.Prompt ?? "Objav nové vedomosti");
                Put(ButtonText(interact), game.Target.Mode == "npc" ? "E · Rozhovor" : "E · Otvoriť");
            }
            if (liveNetwork != null) Put(liveNetwork, NetworkSummary());
            if (liveRoster != null) Put(liveRoster, game.SharedConnected ? string.Join("\n", game.Online.Room.players.Select(e => e.name + (e.id == game.Online.IdentityId ? "  ·  ty" : ""))) : string.Join("\n", NetworkExplorer.All.Where(e => e != null).Select(e => e.DisplayName + (e.IsOwner ? "  ·  ty" : ""))));
            if (liveVR != null) Put(liveVR, game.VR != null ? game.VR.Status : "VR nie je dostupné v tomto spustení.");
            if (vrStart != null) vrStart.interactable = game.VR != null && !game.VR.Active && !game.VR.Busy;
            if (vrStop != null) vrStop.interactable = game.VR != null && game.VR.Active && !game.VR.Busy;
            RefreshTutorialHud();
            if (tutorialCard.activeSelf && hasTarget)
            {
                if (firstJourneyTask.Station == game.Target.Id || IsTutorialInteractionTarget(game.Target))
                    tutorialCard.SetActive(false);
                else targetCard.SetActive(false);
            }
            RefreshNavigation();
            if (game.PhotoMode)
            {
                hudQuest.gameObject.SetActive(true);
                tutorialCard.SetActive(false);
                navigationHud.gameObject.SetActive(false);
            }
            if(FeaturePanel=="PET-CARE"&&petCareStatus)Put(petCareStatus,game.CompanionStatus);
        }

        private void TutorialAction()
        {
            if (CurrentFirstJourneyTask().Station != null) GuideCurrentFirstJourney();
            else RunTutorialAction();
        }
        public void ToggleMenu()
        {
            if (game.PhotoMode) ExitPhotoMode();
            else if (titleOpen) game.EnterAcademy();
            else if (ModalOpen && (FeaturePanel is "lesson" or "study-topic" or "study" or "ARTIFACT-DETAIL" or ChronicleCinematicPanel) && modalClose) modalClose.onClick.Invoke();
            else if (ModalOpen) CloseModal();
            else if (game.RaceActive) ShowRacePause();
            else if (game.PulseArenaActive) ShowPulseArenaPause();
            else ShowMenu();
        }

        internal void ExitPhotoMode()
        {
            if (!game.PhotoMode) return;
            bool exited = game.Graphics.ExitPhotoMode(out string result);
            if (exited && ModalOpen) CloseModal();
            game.Notify(exited ? "Späť v hre" : result);
        }

        public void CloseModal()
        {
            if (FeaturePanel == "PROLOGUE" && game.PrologueActive) { game.Audio?.StopMira(); game.EndPrologue(); return; }
            if (FeaturePanel == LumenGame.WildBattlePanel) game.CancelWildBattle();
            if (FeaturePanel == LumenGame.StoryBattlePanel) game.EndAcademyStoryBattle();
            if (FeaturePanel == "RACE") game.StopRacePreview();
            if (FeaturePanel == "FIRST-PLAYER" && profileRequired) { ShowTitle(); return; }
            if (profileRequired) { game.Notify("Vyber meno a ročník pre svoju výpravu."); return; }
            if (modal != null && !game.Save.HasCreatedProfile) { ShowTitle(); return; }
            game?.Audio?.StopMira();
            RememberModalScroll();
            CleanupBattlePresentation();
            CleanupProfilePreview();
            CleanupNpcPresentation();
            if (modal != null) { modal.SetActive(false); Destroy(modal); }
            modal = null; body = null; liveNetwork = null; liveRoster = null; liveVR = null; vrStart = null; vrStop = null;
            titleOpen = false; hudRoot.gameObject.SetActive(true);
            EventSystem.current?.SetSelectedGameObject(null);
            nextRefresh = 0;
            FeaturePanel = "";
            ProfileStore.Save(game.Save);
        }


        private void ShowMenu() { if(!ShowMobileMenu())ShowMenuGroup(0); }

        private void ShowMenuGroup(int section)
        {
            menuSection=Mathf.Clamp(section,0,3);
            Open("Ponuka", game.WildWorldActive ? "DIVOČINA" : "AKADÉMIA"); windowKind = WindowKind.Menu; FeaturePanel = "MENU";
            SetModalScrollContext("menu/" + menuSection);
            Put(ButtonText(modalClose), "Hrať");
            menuEntryIndex=0;menuEntryRow=null;
            var tabs=new GameObject("Menu sections",typeof(RectTransform),typeof(GridLayoutGroup),typeof(LayoutElement),typeof(LumenMenuTabLayout)).GetComponent<RectTransform>();tabs.SetParent(body,false);
            tabs.GetComponent<LayoutElement>().minWidth=0;
            var grid=tabs.GetComponent<GridLayoutGroup>();grid.spacing=new Vector2(6,6);grid.constraint=GridLayoutGroup.Constraint.FixedColumnCount;grid.constraintCount=4;
            SetHeight(tabs,MinimumTargetSize);
            string[] names = { "Svet", "Spoločníci", "Online", "Možnosti" };
            for(int i=0;i<names.Length;i++)
            {
                int selected=i;
                var tab=ButtonNode(tabs,names[i],()=>ShowMenuGroup(selected),i==menuSection?Selected:Lavender,Ink,20);
                ButtonText(tab).alignment = TextAnchor.MiddleCenter;
                tab.GetComponent<LumenButtonFocus>()?.MarkActive(i==menuSection);
            }
            Rule(body, Frame);
            switch(menuSection)
            {
                case 0:
                    BuildWorldMenu();
                    break;
                case 1:
                    CompactLabel(body,"Úroveň "+game.Profile.Progress.Level+" · "+game.Profile.Progress.Coins.ToString("N0")+" mincí",15,Muted);
                    NavigationLink(body,"Moji spoločníci",ShowPets);
                    NavigationLink(body,"Aréna",ShowArena);
                    NavigationLink(body,"Výbava",ShowArtifacts);
                    NavigationLink(body,"Obchod akadémie",ShowAcademyShop);
                    NavigationLink(body,"Pomoc spoločníka",ShowPetHelper);
                    break;
                case 2:
                    NavigationLink(body,"Hrať s priateľmi",ShowMultiplayer);
                    NavigationLink(body,"Chat",ShowChat);
                    NavigationLink(body,"Gestá · B",ShowEmotes);
                    break;
                default:
                    NavigationLink(body,"Nastavenia",ShowSettings);
                    NavigationLink(body,"Moja postava",()=>ShowProfile(false));
                    NavigationLink(body,"Ako hrať",ShowTutorial);
                    NavigationLink(body,"Ďalšie možnosti",()=>
                    {
                        Open("Ďalšie možnosti","NUMERION");windowKind=WindowKind.Menu;FeaturePanel="OPTIONS-MENU";
                        NavigationLink(body,"Obraz a výkon",ShowGraphics);
                        NavigationLink(body,"Virtuálna realita",ShowVR);
                        NavigationLink(body,"Hlavná ponuka",ShowTitle);
#if !UNITY_WEBGL
                        if(!Application.isMobilePlatform) NavigationLink(body,"Ukončiť hru",()=>{ProfileStore.Save(game.Save);Application.Quit();});
#endif
                        CompactButton(body,"Späť do ponuky",()=>ShowMenuGroup(3),Cream,17);
                        ApplyViewportLayout(true);
                    });
                    break;
            }
            ApplyViewportLayout(true);
        }

        private void BuildCurrentJourney(Transform parent)
        {
            if (game.WildWorldActive)
            {
                CompactLabel(parent, WildTrailObjective(), 17, Chalk);
                CompactButton(parent, "Denník Divočiny", ShowWildWorld, Lime, 19);
                return;
            }
            RestoreQuestTracking();
            var tracked = string.IsNullOrEmpty(trackedQuestId)
                ? null : ResolveTrackedQuest(game.Learning.GetQuests(game.Profile, DateTime.UtcNow));
            var guide = game.Save.Tutorial;
            var firstJourneyTask = CurrentFirstJourneyTask();
            if (tracked != null)
            {
                CompactLabel(parent, QuestProgressLabel(tracked), 17, Chalk);
                CompactButton(parent, tracked.Complete ? "Prevziať odmenu" : "Pokračovať v úlohe",
                    tracked.Complete ? (Action)ShowQuestJournal : () => StartQuestTracking(tracked), Lime, 19);
            }
            else if (firstJourneyTask.Station != null)
                CompactButton(parent, firstJourneyTask.Action, GuideCurrentFirstJourney, Lime, 19);
            else if (guide.Active && !guide.Complete)
                CompactButton(parent, guide.Step == 0 ? "Idem sa prejsť" : TutorialActionCaption(guide.Step),
                    () => RunTutorialAction(true), Lime, 19);
            else if (HasAdventureStoryObjective)
                CompactButton(parent, game.StoryObjective, ShowAcademyStory, Lime, 19);
            else if (game.ActiveExpeditionIndex >= 0)
                CompactButton(parent, "Pokračovať vo výprave", ShowCurrentExpedition, Lime, 19);
            else if (!guide.Complete)
                CompactButton(parent, "Pokračovať v úvode", ShowTutorial, Lime, 19);
            else
                CompactButton(parent, "Vybrať úlohu", ShowQuestJournal, Lime, 19);
        }

        private void BuildWorldMenu()
        {
            BuildCurrentJourney(body);
            Rule(body, Frame);
            AtlasMenuAction(body, "Príbeh akadémie", ShowAcademyStory, AtlasMark.Gates);
            var tools = CSSRow(body, MinimumTargetSize, true);
            AtlasMenuAction(tools, "Mapa", ShowMap, AtlasMark.Compass);
            AtlasMenuAction(tools, "Učebnice a testy", ShowSchoolStudy, AtlasMark.Book);
            var activities = CSSRow(body, MinimumTargetSize, true);
            AtlasMenuAction(activities, "Preteky", ShowRaceHub, AtlasMark.Race);
            AtlasMenuAction(activities, "Herné zóny", ShowActivityZones, AtlasMark.Gates);
            var social = CSSRow(body, MinimumTargetSize, true);
            AtlasMenuAction(social, "Gestá", ShowEmotes, AtlasMark.Gestures);
            AtlasMenuAction(social, "Obchod", ShowAcademyShop, AtlasMark.Shop);
            if (!game.Save.Tutorial.Complete || !string.IsNullOrEmpty(trackedQuestId) || game.ActiveExpeditionIndex >= 0)
                CompactButton(body, TouchInterface ? "Denník úloh" : "Denník úloh · J", ShowQuestJournal, Lavender, 17);
        }


        public void ShowTitle()
        {
            Open("Numerion","AKADÉMIA OBJAVOV");
            windowKind=WindowKind.Title;FeaturePanel="TITLE";titleOpen=true;hudRoot.gameObject.SetActive(false);
            profileRequired=!game.Save.HasCreatedProfile;
            StyleAtlasTitle();
            modalClose.gameObject.SetActive(false);
            var play = NavigationLink(body,game.Save.HasCreatedProfile?"Pokračovať":"Nová výprava",()=>game.EnterAcademy(),true,true);
            var options=CSSRow(body,MinimumTargetSize,true);
            CompactButton(options,"Postava",()=>ShowProfile(!game.Save.HasCreatedProfile),Lavender,16);
            CompactButton(options,"Nastavenia",ShowSettings,Lavender,16);
            ApplyViewportLayout(true);
            if (!TouchInterface) EventSystem.current?.SetSelectedGameObject(play.gameObject);
        }

        public void ShowTutorial() => ShowTutorialGuide();

        public void ShowProfile(bool initial) { ShowProfileEditor(initial); }

        public void ShowQuestion(Question question)
        {
            Open("Úloha", game.TopicName(game.CurrentSubject));
            FeaturePanel = "QUESTION";
            SetModalScrollContext(question == null ? null : "question/" + question.Id);
            if (question == null)
            {
                Label(body, "V tejto sekcii už máš všetky nové otázky hotové.", 30, Ink);
                ButtonNode(body, "Vybrať ďalšiu sekciu", ShowMap, Lime); return;
            }
            Label(body, CurriculumLabels.Grade(question.Grade), 20, Muted);
            Label(body, question.Prompt, 32, Ink);
            var answerButtons = new List<Button>();RectTransform answerRow=null;
            for (int i = 0; i < question.Options.Length; i++)
            {
                int answer = i;
                if(i%2==0)answerRow=Row(body,0);
                var button = ButtonNode(answerRow, ((char)('A' + i)) + "   " + question.Options[i], () =>
                {
                    foreach (var b in answerButtons) b.interactable = false;
                    game.Answer(answer);
                }, Lavender, Ink, 26);
                answerButtons.Add(button);
            }
            if (game.Save.Options.PetHelp) ButtonNode(body, "Nápoveda", ShowPetHelper, Mint, Ink, 23);
        }

        public void ShowAnswer(AnswerResult answer)
        {
            Open(answer.Accepted ? answer.Correct ? "Správne" : "Skús to nabudúce" : "Odpoveď sa neuložila", "");
            SetModalScrollContext(null);
            if (!answer.Accepted)
            {
                Label(body, answer.Error, 28, Ink);
                ButtonNode(body, "Ďalšia výzva", () => game.BeginQuiz(game.CurrentSubject), Lime); return;
            }
            if (game.CurrentQuestion != null && answer.CorrectOption >= 0 && answer.CorrectOption < game.CurrentQuestion.Options.Length)
                Label(body, "Správna odpoveď: " + game.CurrentQuestion.Options[answer.CorrectOption], 30, Purple);
            Label(body, answer.Explanation, 28, Ink);
            Label(body, answer.Practice ? "Precvičovanie · bez ďalšej odmeny"
                : answer.Correct ? $"+{answer.XpAwarded} XP  ·  +{answer.CoinsAwarded} mincí  ·  +{answer.PetXpAwarded} XP spoločníka"
                : "Pozri si postup a pokračuj ďalšou úlohou.", 22, Muted);
            if (answer.Streak > 1 && !answer.Practice) Label(body, "Séria správnych odpovedí: " + answer.Streak, 26, Purple);
            bool tutorialHandoff = AddTutorialAnswerAction(answer);
            ButtonNode(body, "Ďalšia výzva  →", () => game.BeginQuiz(game.CurrentSubject), tutorialHandoff ? Lavender : Lime);
            ButtonNode(body, "Späť do sveta", CloseModal, Lavender);
        }

        public void ShowWaiting(string message)
        {
            Open("Spojenie s akadémiou", "MULTIPLAYER / VÝSKUM");
            Label(body, message, 30, Ink);
            liveNetwork = Label(body, NetworkSummary(), 24, Muted);
            ButtonNode(body, "Vrátiť sa na ostrov", CloseModal, Lavender);
        }

        public void ShowCurriculum()
        {
            Open("Učivo", "MATEMATIKA / VÝSKUMNÉ SEKCIE");
            Label(body, "Vyber matematickú sekciu pre svoj ročník alebo vstúp do výpravy cez portál.", 24, Muted);
            var shortcuts=CSSRow(body);
            ButtonNode(shortcuts,"Mapa",ShowMap,Lavender);
            ButtonNode(shortcuts,"Výpravy a portály",ShowExpeditions,Lime);
            foreach (var section in game.Catalog.Sections)
            {
                Subject subject = section.Subject;
                var station = game.World.Stations.FirstOrDefault(s => s.Mode == "quiz" && LumenGame.ParseSubject(s.Subject) == subject);
                string location = station == null ? "" : $"  ·  ostrov [{station.transform.position.x:0}, {station.transform.position.z:0}]";
                var mastery = game.Learning.GetMastery(game.Profile, subject);
                MenuCard(section.Name, section.Description + "\nZvládnutie " + mastery.Score + "%" + location, () => game.BeginQuiz(subject), Lavender);
            }
            MenuCard("Nebeská dráha", game.Save.ParkourBest > 0 ? $"Najlepší čas {game.Save.ParkourBest:0.0} s · skoky a kontrolné body" : "Prekonaj plošiny po poradí · prvé dokončenie +100 mincí", () => game.StartCourse(), Lime);
            if (game.CourseActive) ButtonNode(body, "Vrátiť na kontrolný bod " + (game.CourseCheckpoint + 1), () => { game.CourseRespawn(); CloseModal(); }, Lavender);
        }

        public void ShowJournal()
        {
            Open("Zvládnuté učivo", "DENNÍK / POSTUP");
            var p = game.Profile.Progress;
            Label(body, game.Profile.DisplayName + " · úroveň " + p.Level + " · " + p.XP + " XP", 30, Ink);
            Label(body, "Najlepšia séria " + p.BestStreak + "  ·  nové vyriešené otázky " + p.Attempts.Count + "  ·  dokončené sekcie " + game.Learning.CompletedSections(game.Profile) + "/6", 24, Muted);
            RectTransform masteryRow=null;int masteryIndex=0;
            foreach (var subject in CurriculumLabels.MathTopics)
            {
                var m = game.Learning.GetMastery(game.Profile, subject);
                if(masteryIndex++%2==0)masteryRow=CardRow(body);
                var card = Card(masteryRow, Cream);
                Label(card, game.TopicName(subject), 28, Ink);
                Label(card, $"Zvládnutie {m.Score}%  ·  správne {m.CorrectAnswers}/{m.TotalAnswers}  ·  ďalšia náročnosť {m.TargetDifficulty}/4", 24, Muted);
                ProgressBar(card, m.Score / 100f, Purple);
            }
            Label(body, "Odomknuté objavy", 30, Ink);
            foreach (string unlock in game.Learning.GetUnlocks(game.Profile)) Label(body, "✓  " + unlock, 24, Purple);
        }

        public void ShowPets()
        {
            Open("Spoločníci", "ZBIERKA / TRÉNING / LIAHNUTIE");
            var collection = game.Save.Companions;
            AddTutorialCompanionAction(collection);
            if(collection.Equipped!=null)ButtonNode(body,"Spoločný čas s "+collection.Equipped.Nickname,ShowPetCare,Lime);
            Label(body, "Zbierka " + collection.Owned.Count + "/" + CompanionRules.Species.Length + "  ·  " + collection.Eggs + " vajíčok  ·  " + game.Profile.Progress.Coins + " mincí", 28, Purple);
            if (!collection.StarterClaimed) Label(body, "Vyber si prvého spoločníka zadarmo alebo ho chyť v Divočine. Z vajíčka najprv dostaneš druh z liahne, ktorý ešte nemáš.", 25, Ink);
            RectTransform companionRow=null;int companionIndex=0;
            foreach (var species in CompanionRules.Species)
            {
                string speciesId = species.Id;
                var owned = collection.Owned.FirstOrDefault(p => p.SpeciesId == speciesId);
                bool equipped = collection.EquippedId == speciesId;
                if(companionIndex++%2==0) companionRow=CardRow(body);
                var card = Card(companionRow, equipped ? Selected : Cream);
                PetPortrait(card, speciesId, owned == null);
                Label(card, (owned?.Nickname ?? species.Name) + (equipped ? "  ·  NA VÝPRAVE" : owned == null ? "  ·  NEOBJAVENÝ" : "  ·  V ZBIERKE"), 30, Ink);
                Label(card, species.Specialty + "\n" + species.Description, 24, Muted);
                if (owned == null)
                {
                    if (!CompanionRules.IsHatcherySpecies(speciesId)) Label(card, "Chytíš v Divočine", 22, Muted);
                    else if (!collection.StarterClaimed) ButtonNode(card, "Vybrať " + species.Name + "  ·  zadarmo", () => game.ClaimStarter(speciesId), Lime);
                    continue;
                }
                Label(card, "Úroveň " + owned.Level + "  ·  " + (owned.XP % 100) + "/100 XP  ·  puto " + owned.Bond, 25, Purple);
                ProgressBar(card, (owned.XP % 100) / 100f, Purple);
                if (!equipped) ButtonNode(card, "Vziať na výpravu", () => game.EquipCompanion(speciesId), Lime);
                else
                {
                    var train = ButtonNode(card, "Trénovať  ·  75 mincí  →  +60 XP", () => game.TrainPet(), Lime);
                    train.interactable = game.Profile.Progress.Coins >= CompanionRules.TrainingCost;
                    var gearRow = Row(card, 78);
                    for (int i = 0; i < 3; i++)
                    {
                        int chosen = i; int needed = i == 1 ? 3 : i == 2 ? 5 : 1;
                        var gear = ButtonNode(gearRow, (owned.Gear == i ? "✓  " : "") + new[] { "Bez doplnku", "Šatka · ú. 3", "Korunka · ú. 5" }[i], () => game.SetCompanionGear(chosen), Cream, Ink, 22);
                        gear.interactable = owned.Level >= needed;
                    }
                    Label(card, "Puto a XP získava za nové správne odpovede, keď je na výprave. Šatka sa odomkne na 3. a korunka na 5. úrovni.", 22, Muted);
                }
            }
            if (collection.StarterClaimed)
            {
                var eggs = Card(body, Lavender);
                Label(eggs, "LIAHEŇ OBJAVOV", 27, Purple);
                Label(eggs, "Vajíčko za každé 3 nové správne odpovede · teraz " + collection.CorrectTowardsEgg + "/3. Vajíčko získaš aj za prvé dokončenie dráhy a za úvod. Po dokončení zbierky duplicitný druh dá +120 XP.", 24, Ink);
                var hatch = ButtonNode(eggs, "Vyliahnuť vajíčko  ·  máš " + collection.Eggs, () => game.HatchCompanion(), Lime); hatch.interactable = collection.Eggs > 0;
                var buy = ButtonNode(eggs, "Vajíčko za 200 herných mincí", () => game.BuyCompanionEgg(), Cream); buy.interactable = game.Profile.Progress.Coins >= CompanionRules.EggCost;
            }
            if (collection.Owned.Count > 0) ButtonNode(body, "Zostava a tréning v aréne", ShowArena, Lavender);
            ButtonNode(body, "Späť na výpravu", CloseModal, Lime);
        }

        public void ShowHatchResult(CompanionProgress pet, bool duplicate)
        {
            Open(duplicate ? "Tvoje puto zosilnelo!" : "Nový objav v zbierke!", "LIAHEŇ / " + CompanionRules.Find(pet.SpeciesId).Name.ToUpperInvariant());
            Label(body, pet.Nickname, 52, Purple);
            Label(body, CompanionRules.Find(pet.SpeciesId).Description, 29, Ink);
            Label(body, duplicate ? "+120 XP pre spoločníka · aktuálna úroveň " + pet.Level : "Tento spoločník teraz patrí do tvojej zbierky. Vezmi ho preskúmať akadémiu.", 26, Muted);
            ButtonNode(body, "Vziať na výpravu", () => game.EquipCompanion(pet.SpeciesId), Lime);
            ButtonNode(body, "Otvoriť zbierku", ShowPets, Lavender);
        }

        public void ShowQuests() => ShowGoals(true);
        public void ShowStudyGoals() => ShowGoals(false);

        internal static string QuestReward(int coins, int xp, int petXp)
        {
            string reward = $"+{coins} mincí";
            if (xp > 0) reward += $" · +{xp} XP";
            if (petXp > 0) reward += $" · +{petXp} XP spoločníka";
            return reward;
        }

        private void ShowGoals(bool daily)
        {
            Open(daily ? "Denné úlohy" : "Ciele podľa učiva", "DENNÍK / ODMENY");
            FeaturePanel = "QUEST-GOALS";
            CompactLabel(body, daily
                ? $"Máš {game.Profile.Progress.Coins:N0} mincí · Nové úlohy o 00:00 UTC"
                : $"Matematika · {game.Profile.Grade}. ročník", 16, Muted);
            var quests = game.Learning.GetQuests(game.Profile, DateTime.UtcNow);
            ResolveTrackedQuest(quests);
            CompactButton(body, "Späť do denníka", ShowQuestJournal, Lavender, 17);
            foreach (var quest in quests)
            {
                if (quest.Id.StartsWith("daily.", StringComparison.Ordinal) != daily) continue;
                bool tracked = quest.Id == trackedQuestId;
                var card = Card(body, tracked ? Selected : quest.Claimed ? Mint : Cream);
                CompactLabel(card, QuestProgressLabel(quest), 20, Ink);
                CompactLabel(card, quest.Description, 16, Muted);
                ProgressBar(card, (float)quest.Current / quest.Target, quest.Claimed ? new Color(.3f,.65f,.4f) : Purple);
                string id = quest.Id;
                if (quest.Complete && !quest.Claimed)
                    CompactButton(card, "Prevziať " + QuestReward(quest.Coins, quest.XP, quest.PetXP), () => game.Claim(id), Lime, 17);
                else
                    CompactLabel(card, quest.Claimed ? "Odmena prevzatá" : QuestReward(quest.Coins, quest.XP, quest.PetXP), 16, Muted);
                if (!quest.Claimed && !quest.Complete)
                    CompactButton(card, tracked ? "Sleduješ · ukázať cestu" : "Sledovať úlohu",
                        () => StartQuestTracking(quest), tracked ? Lime : Lavender, 17);
            }
            ApplyViewportLayout(true);
        }

        private void ShowLegacyLAN()
        {
            Open("Priamy ostrov", "LOKÁLNA SIEŤ / WINDOWS");
            liveNetwork = Label(body, NetworkSummary(), 28, Purple);
            Label(body, "Stretnite sa na rovnakom ostrove, zbierajte spoločné majáky a riešte otázky overované hostiteľom. Mená a vzhľad postáv sa prenášajú ostatným.", 26, Ink);
            if (game.Session.State != SessionState.Offline)
            {
                if (game.Session.State == SessionState.Host)
                    CompactLabel(body, LocalHostInvitation(), 20, Ink);
                var roster = Card(body, Mint);
                Label(roster, "Hráči na ostrove", 28, Ink);
                liveRoster = Label(roster, string.Join("\n", NetworkExplorer.All.Where(e => e != null).Select(e => e.DisplayName + (e.IsOwner ? "  ·  ty" : ""))), 24, Ink);
                var leave = ButtonNode(body, "Odpojiť a pokračovať sólo", () => { game.Disconnect(); ShowMultiplayer(); }, Lavender);
                leave.interactable = game.Session.State != SessionState.Disconnecting;
                ButtonNode(body, "Vrátiť sa na ostrov", CloseModal, Lime);
                return;
            }
            var address = Input(body, "IP adresa hostiteľa", "", false, 45);
            var port = Input(body, "UDP port", NetworkSession.DefaultPort.ToString(), true, 5);
            var error = Label(body, "V lokálnej sieti zadaj IP adresu počítača hostiteľa.", 22, Muted);
            Action<bool> connect = host =>
            {
                if (!ushort.TryParse(port.text, out ushort parsed) || parsed == 0)
                { error.text = "Zadaj platný port od 1 do 65535."; return; }
                bool started = host ? game.Session.StartHost(game.Profile.DisplayName, game.NetworkLook(), parsed)
                    : game.Session.Join(address.text, game.Profile.DisplayName, game.NetworkLook(), parsed);
                error.text = game.Session.Status;
                if (started) ShowLegacyLAN();
            };
            ButtonNode(body, "Vytvoriť spoločný ostrov", () => connect(true), Lime);
            ButtonNode(body, "Pripojiť sa k hostiteľovi", () => connect(false), Lavender);
            CompactLabel(body, "Hostiteľ otvorí ostrov. Ostatní na rovnakej Wi-Fi zadajú jeho adresu a rovnaký port. Po odchode hostiteľa sa ostrov zatvorí.", 18, Muted);
            CompactButton(body, "Späť na miestnosti s kódom", ShowMultiplayer, Cream, 17);
        }

        private string LocalHostInvitation()
        {
            #if !UNITY_WEBGL
            try
            {
                var ips = System.Net.Dns.GetHostAddresses(System.Net.Dns.GetHostName())
                    .Where(ip => ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork && !System.Net.IPAddress.IsLoopback(ip))
                    .Select(ip => ip.ToString()).Distinct().ToArray();
                if (ips.Length > 0) return "Adresa pre spoluhráča: " + string.Join(" / ", ips) + " · UDP " + game.Session.ListenPort;
            }
            catch (System.Net.Sockets.SocketException) { }
            #endif
            return "Spoluhráč zadá IPv4 adresu tvojho počítača zo sietí vo Windowse.";
        }

        public void ShowGraphics()
        {
            Open("Svet vo väčšom detaile.", "GRAFIKA / NATÍVNY HDRP");
            Label(body, SystemInfo.graphicsDeviceName + "  ·  " + SystemInfo.graphicsDeviceType + "  ·  " + SystemInfo.graphicsMemorySize + " MB", 24, Purple);
            Label(body, game.Graphics.LastStatus, 26, Ink);
            bool ray = game.Graphics.RayTracingAvailable(out string reason);
            Label(body, reason, 22, Muted);
            var message = Label(body, "Path tracing pozastaví pohyb a postupne vyčistí obraz. Esc ťa vráti do hry.", 24, Muted);
            Action<RenderMode> select = mode =>
            {
                bool changed = game.Graphics.TrySetMode(mode, out string result);
                message.text = result; game.Notify(result);
                if (changed) CloseModal();
            };
            ButtonNode(body, "HDRP rasterizácia", () => select(RenderMode.Raster), Lavender);
            var rt = ButtonNode(body, "Ray tracing · odrazy a osvetlenie", () => select(RenderMode.RayTracing), Lavender); rt.interactable = ray;
            var pt = ButtonNode(body, $"Path tracing · fotorežim · {Lumen.Graphics.GraphicsController.PhotoSamples} vzoriek", () => select(RenderMode.PathTracing), Lavender); pt.interactable = ray;
            if (game.PhotoMode) ButtonNode(body, "Ukončiť fotorežim", ExitPhotoMode, Lime);

            Label(body, "Výkon a kvalita", 30, Ink);
            var options = game.Save.Options;
            var upscaler = options.Upscaler;
            var preset = options.UpscalingQuality;
            var availableUpscalers = new List<RenderUpscaler> { RenderUpscaler.Native };
            var unavailableUpscalers = new HashSet<string>();
            foreach (var method in new[] { RenderUpscaler.Dlss, RenderUpscaler.Fsr2, RenderUpscaler.XeSS })
            {
                if (game.Graphics.UpscalingAvailable(method, out string detail)) availableUpscalers.Add(method);
                else if (unavailableUpscalers.Add(detail)) Label(body, detail, 20, Muted);
            }
            Label(body, "Škálovanie obrazu · " + game.Graphics.UpscalingStatus, 22, Ink);
            var methodButton = ButtonNode(body, Lumen.Graphics.GraphicsController.UpscalerName(upscaler), null, Cream);
            var qualityButton = ButtonNode(body, Lumen.Graphics.GraphicsController.UpscalePresetName(preset), null, Cream);
            methodButton.interactable = availableUpscalers.Count > 1 || upscaler != RenderUpscaler.Native;
            qualityButton.interactable = upscaler != RenderUpscaler.Native && availableUpscalers.Contains(upscaler);
            methodButton.onClick.AddListener(() =>
            {
                int index = availableUpscalers.IndexOf(upscaler);
                upscaler = availableUpscalers[(index + 1) % availableUpscalers.Count];
                ButtonText(methodButton).text = Lumen.Graphics.GraphicsController.UpscalerName(upscaler);
                methodButton.interactable = availableUpscalers.Count > 1;
                qualityButton.interactable = upscaler != RenderUpscaler.Native;
            });
            qualityButton.onClick.AddListener(() =>
            {
                preset = (UpscalePreset)(((int)preset + 1) % 3);
                ButtonText(qualityButton).text = Lumen.Graphics.GraphicsController.UpscalePresetName(preset);
            });

            int[] caps = { -1, 60, 120, 144, 165, 240 };
            int limit = game.Save.FrameLimit;
            var cap = ButtonNode(body, FrameLabel(limit), null, Cream);
            cap.onClick.AddListener(() =>
            {
                int index = Array.IndexOf(caps, limit); limit = caps[(index + 1) % caps.Length];
                ButtonText(cap).text = FrameLabel(limit);
            });
            var vsync = CheckBox(body, "VSync · synchronizovať s obnovovaním monitora", game.Save.VSync);
            int textureSize = game.Save.TextureSize;
            var textures = ButtonNode(body, TextureLabel(textureSize), null, Cream);
            textures.onClick.AddListener(() => { textureSize = textureSize >= 4096 ? 2048 : 4096; ButtonText(textures).text = TextureLabel(textureSize); });
            Label(body, "4K textúry sú plné zdrojové mapy. Rozlíšenie obrazu a limit FPS sú samostatné nastavenia. VRR (G-SYNC/FreeSync) závisí aj od monitora, systému a ovládača.", 22, Muted);
            ButtonNode(body, "Použiť a uložiť nastavenia", () =>
            {
                game.Save.FrameLimit = limit; game.Save.VSync = vsync.isOn; game.Save.TextureSize = textureSize;
                options.Upscaler = upscaler; options.UpscalingQuality = preset;
                game.Graphics.SetUpscalingPreference(upscaler, preset);
                NativePerformance.Apply(game.Save); ProfileStore.Save(game.Save);
                game.Notify("Nastavenia uložené · " + game.Graphics.UpscalingStatus);
                ShowGraphics();
            }, Lime);
            Label(body, $"Aktuálny obraz: {Screen.width} × {Screen.height}  ·  monitor {Screen.currentResolution.refreshRateRatio.value:0.#} Hz", 24, Ink);
            var displayModes = Screen.resolutions.Where(r => r.width >= 1280).GroupBy(r => new { r.width, r.height })
                .Select(g => g.OrderByDescending(r => r.refreshRateRatio.value).First()).OrderByDescending(r => r.width * r.height).Take(5).ToArray();
            foreach (var resolution in displayModes)
            {
                Resolution selected = resolution;
                ButtonNode(body, $"Obraz {selected.width} × {selected.height} · {selected.refreshRateRatio.value:0.#} Hz", () =>
                {
                    Screen.SetResolution(selected.width, selected.height, FullScreenMode.FullScreenWindow, selected.refreshRateRatio);
                    game.Notify("Požadované rozlíšenie " + selected.width + " × " + selected.height);
                }, Cream, Ink, 24);
            }
        }

        public void ShowVR()
        {
            Open("Virtuálna realita", "PC / OPENXR");
            liveVR = Label(body, game.VR != null ? game.VR.Status : "VR nie je dostupné v tomto spustení.", 26, Ink);
            Label(body, "Pripoj PC OpenXR headset a nastav jeho aktívny runtime. Režim sa zapne až po rozpoznaní bežiaceho displeja a sledovanej polohy headsetu.", 24, Muted);
            vrStart = ButtonNode(body, "Spustiť PC VR", () => game.VR?.StartXR(), Lime);
            vrStop = ButtonNode(body, "Ukončiť VR a hrať na monitore", () => { game.VR?.StopXR(); ShowVR(); }, Lavender);
            vrStart.interactable = game.VR != null && !game.VR.Active && !game.VR.Busy;
            vrStop.interactable = game.VR != null && game.VR.Active && !game.VR.Busy;
            Label(body, "OVLÁDANIE", 26, Purple);
            Label(body, "Ľavá páčka: pohyb podľa smeru pohľadu. Pravá páčka: otočenie po 30°. A: skok. B alebo tlačidlo menu: otvorenie ponuky. Pravý spúšťač: interakcia pri stanici alebo výber tlačidla lúčom v ponuke. Pravá páčka v ponuke: posúvanie obsahu.", 24, Ink);
            Label(body, "Meno a adresu hostiteľa môžeš zadať klávesnicou počítača; virtuálna klávesnica zatiaľ nie je súčasťou hry. Profil si môžeš pripraviť pred vstupom do VR.", 22, Muted);
            Label(body, "Pre Windows PC VR cez OpenXR vrátane kompatibilného headsetu pripojeného k počítaču. Vo VR je dostupná rasterizácia; DXR a fotorežim si môžeš vybrať po návrate na monitor.", 22, Muted);
        }

        private string NetworkSummary()
        {
            if (game.Online != null && (game.SharedConnected || game.Online.Busy)) return game.Online.Status + "\n" + (game.SharedConnected ? "Miestnosť " + game.Online.RoomCode + " · " + game.Online.Room.players.Length + "/16 hráčov · PC + web" : "Pripájanie…");
            if (game.Session == null) return "Sólo svet";
            return game.Session.Status + $"\n{game.Session.PlayerCount}/{NetworkSession.MaxPlayers} hráčov  ·  {game.Session.TickRate} Hz  ·  RTT {game.Session.PingMs} ms";
        }


        private void Open(string title, string eyebrow)
        {
            if (game && !(rebuildingBattleFrame && game.PrologueActive)) game.Audio?.StopMira();
            if (!rebuildingBattleFrame && FeaturePanel == LumenGame.StoryBattlePanel && game.StoryBattleState != null)
                game.EndAcademyStoryBattle();
            RememberModalScroll();
            CleanupBattlePresentation();
            CleanupProfilePreview();
            CleanupNpcPresentation();
            FeaturePanel="";windowKind=WindowKind.Page;titleOpen=false;hudRoot.gameObject.SetActive(false);
            if(modal!=null){modal.SetActive(false);Destroy(modal);}
            titlePlayerCard=null;titleNavigation=null;liveNetwork=null;liveRoster=null;liveVR=null;vrStart=null;vrStop=null;profileRequired=false;
            modal=new GameObject("NUMERION · "+title,typeof(RectTransform),typeof(Image));modal.transform.SetParent(canvas.transform,false);
            modal.GetComponent<Image>().color=new Color(.025f,.035f,.045f,.52f);Stretch(modal.GetComponent<RectTransform>(),Vector2.zero,Vector2.one);
            modalSafeRoot=new GameObject("Window safe area",typeof(RectTransform)).GetComponent<RectTransform>();modalSafeRoot.SetParent(modal.transform,false);Stretch(modalSafeRoot,Vector2.zero,Vector2.one);
            var panel=ImageNode("Atlas page",modalSafeRoot,Cream);modalPanel=panel.rectTransform;
            DecorateAtlasPage(panel);
            var stack=Stack(modalPanel,16,8);
            modalKicker=Label(stack,eyebrow,18,Muted);
            modalKicker.gameObject.SetActive(false);
            var header=Row(stack,64);
            modalHeading=Label(header,title,43,Ink);modalHeading.font=ChooseFont(title,headingFont);
            modalClose=ButtonNode(header,"Späť",CloseModal,Lavender,Ink,22);SetWidth(modalClose.GetComponent<RectTransform>(),72);
            AtlasHeaderRule(stack);
            var scrollObject=new GameObject("Scrollable content",typeof(RectTransform),typeof(LumenScrollRect));scrollObject.transform.SetParent(stack,false);
            var flex=scrollObject.AddComponent<LayoutElement>();flex.flexibleHeight=1;flex.minHeight=60;
            var viewport=new GameObject("Viewport",typeof(RectTransform),typeof(RectMask2D),typeof(Image));viewport.transform.SetParent(scrollObject.transform,false);
            viewport.GetComponent<Image>().color=Color.clear;
            var viewportRect=viewport.GetComponent<RectTransform>();Stretch(viewportRect,Vector2.zero,Vector2.one);
            var content=new GameObject("Content",typeof(RectTransform));content.transform.SetParent(viewport.transform,false);
            body=content.GetComponent<RectTransform>();body.anchorMin=new Vector2(0,1);body.anchorMax=Vector2.one;body.pivot=new Vector2(.5f,1);body.sizeDelta=Vector2.zero;
            Stack(body,2,6);content.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;
            var scroll=scrollObject.GetComponent<LumenScrollRect>();scroll.viewport=viewportRect;scroll.content=body;scroll.horizontal=false;scroll.vertical=true;
            scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=44;
            AddScrollIndicator(scroll,scrollObject.transform,viewportRect);
            Cursor.lockState=CursorLockMode.None;Cursor.visible=true;nextRefresh=0;
            ApplyViewportLayout(true);
            modal.AddComponent<LumenModalFocus>().Configure(body);
            AttachModalScroll(scroll, title, eyebrow);
        }

        private void MenuCard(string title, string description, Action action, Color color)
        {
            var card = Card(body, color);
            var button = ButtonNode(card, title + "  →", action, color, Ink, 28);
            Label(card, description, 24, Muted);
        }

        private RectTransform FixedCard(string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, Color color)
        {
            var image = ImageNode(name, hudRoot, color); Anchor(image.rectTransform, anchor, pivot, position, size);
            return Stack(image.rectTransform, 16, 4);
        }

        private RectTransform Card(Transform parent, Color color)
        {
            var image = ImageNode("Card", parent, color);
            var sizing=image.gameObject.AddComponent<LayoutElement>();sizing.flexibleWidth=1;sizing.minWidth=0;
            var frame=image.gameObject.AddComponent<Outline>();frame.effectColor=color==Selected?Brass:Frame;frame.effectDistance=new Vector2(1,-1);frame.useGraphicAlpha=true;
            var result = Stack(image.rectTransform, 10, 6);
            return result;
        }

        private RectTransform Stack(RectTransform rect, int padding, float spacing)
        {
            var group = rect.gameObject.AddComponent<VerticalLayoutGroup>(); group.padding = new RectOffset(padding,padding,padding,padding);
            group.spacing = spacing; group.childControlWidth = true; group.childControlHeight = true; group.childForceExpandWidth = true; group.childForceExpandHeight = false;
            return rect;
        }

        private RectTransform Row(Transform parent, float height)
        {
            var row = new GameObject("Row", typeof(RectTransform), typeof(LumenAdaptiveRow)); row.transform.SetParent(parent, false);
            var group = row.GetComponent<LumenAdaptiveRow>(); group.spacing = 8; group.childControlWidth = true; group.childControlHeight = true;
            group.childForceExpandWidth = false; group.childForceExpandHeight = true; group.childAlignment = TextAnchor.MiddleLeft;
            group.BaseHeight=height*.68f;
            // The group owns its measured height. A fixed preferred height would clip stacked touch buttons.
            var sizing=row.AddComponent<LayoutElement>();sizing.minHeight=-1;sizing.preferredHeight=-1;sizing.flexibleHeight=0;
            return row.GetComponent<RectTransform>();
        }

        private static int UiTextSize(int designSize) => Mathf.Max(12,Mathf.RoundToInt(designSize*.68f));

        private Text Label(Transform parent, string value, int size, Color color)
        {
            var obj = new GameObject("Text", typeof(RectTransform), typeof(Text)); obj.transform.SetParent(parent, false);
            var text = obj.GetComponent<Text>(); text.font = ChooseFont(value,size>=28?strongFont:font); text.fontSize = UiTextSize(size); text.color = AtlasTextColor(parent, color); text.text = value ?? "";
            text.supportRichText = false; text.raycastTarget = false; text.alignment = TextAnchor.MiddleLeft;
            text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Overflow; text.lineSpacing = 1.08f;
            var element = obj.AddComponent<LayoutElement>(); element.minHeight = text.fontSize * 1.3f; element.flexibleWidth = 1;
            return text;
        }

        private Button ButtonNode(Transform parent, string label, Action action, Color background, Color? foreground = null, int fontSize = 26)
        {
            if(background==Color.white) background=Lavender;
            var image = ImageNode("Button · " + label, parent, background);
            var button = image.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            var colors = button.colors; colors.highlightedColor = new Color(1.22f,1.22f,1.22f); colors.pressedColor = new Color(.76f,.76f,.76f);
            colors.selectedColor = new Color(1.16f,1.16f,1.16f); colors.disabledColor = new Color(.7f,.7f,.7f,1); colors.fadeDuration = .08f; button.colors = colors;
            if (action != null) button.onClick.AddListener(() =>
            {
                if (game.Audio) game.Audio.RunButtonAction(action);
                else action();
            });
            var text = Label(image.transform, label, fontSize, background==Lime?ButtonInk:foreground ?? Ink); text.alignment = TextAnchor.MiddleLeft;
            Stretch(text.rectTransform, Vector2.zero, Vector2.one); text.rectTransform.offsetMin = new Vector2(12,6); text.rectTransform.offsetMax = new Vector2(-12,-6);
            var element = image.gameObject.AddComponent<LayoutElement>(); element.minHeight = MinimumTargetSize; element.flexibleWidth = 1;
            var buttonLayout=image.gameObject.AddComponent<LumenButtonLayout>();buttonLayout.Caption=text;buttonLayout.MinimumHeight=MinimumTargetSize;
            var border=image.gameObject.AddComponent<Outline>();border.effectDistance=new Vector2(1,-1);border.useGraphicAlpha=true;
            var feedback=image.gameObject.AddComponent<LumenButtonFocus>();feedback.Initialize(button,text,border,background==Selected,Brass,Frame);
            return button;
        }

        private InputField Input(Transform parent, string label, string value, bool number, int limit)
        {
            Label(parent, label, 24, Ink);
            var image = ImageNode("Input · " + label, parent, new Color32(255, 251, 237, 255));
            var border=image.gameObject.AddComponent<Outline>();border.effectColor=Frame;border.effectDistance=new Vector2(1,-1);
            var field = image.gameObject.AddComponent<InputField>(); field.targetGraphic = image;
            var text = Label(image.transform, "", 28, Ink); Stretch(text.rectTransform, Vector2.zero, Vector2.one);
            text.rectTransform.offsetMin = new Vector2(18,8); text.rectTransform.offsetMax = new Vector2(-18,-8);
            field.textComponent = text; field.characterLimit = limit; field.lineType = InputField.LineType.SingleLine;
            field.contentType = number ? InputField.ContentType.IntegerNumber : InputField.ContentType.Standard;
            field.text = value; field.selectionColor = new Color(.91f,.67f,.30f,.35f);
            var element = image.gameObject.AddComponent<LayoutElement>(); element.minHeight = MinimumTargetSize; element.preferredHeight = Mathf.Max(MinimumTargetSize,48);
            return field;
        }

        private Toggle CheckBox(Transform parent, string label, bool initial)
        {
            var row = CSSRow(parent, MinimumTargetSize, true);
            var square = ImageNode("Toggle", row, Lavender); SetWidth(square.rectTransform, MinimumTargetSize);
            square.GetComponent<LayoutElement>().minHeight=MinimumTargetSize;
            var check = ImageNode("Check", square.transform, Brass); Stretch(check.rectTransform, new Vector2(.20f,.20f), new Vector2(.8f,.8f));
            var toggle = square.gameObject.AddComponent<Toggle>(); toggle.targetGraphic = square; toggle.graphic = check; toggle.isOn = initial;
            Label(row, label, 24, Ink);
            return toggle;
        }

        private void Palette(Transform parent, string label, Color[] colors, int current, Action<int> change)
        {
            Label(parent, label, 26, Ink); RectTransform row=null; var buttons = new List<Button>();
            for (int i = 0; i < colors.Length; i++)
            {
                if(i%4==0) row=CSSRow(parent,MinimumTargetSize,true);
                int chosen = i;
                var button = ButtonNode(row, i == current ? "✓" : "", () =>
                {
                    for (int k = 0; k < buttons.Count; k++) ButtonText(buttons[k]).text = k == chosen ? "✓" : "";
                    change(chosen);
                }, colors[i], colors[i].grayscale > .55f ? ButtonInk : Color.white, 30);
                buttons.Add(button);
            }
        }

        private void ProgressBar(Transform parent, float value, Color color)
        {
            var track = ImageNode("Progress", parent, Lavender); SetHeight(track.rectTransform, 6);
            var fill = ImageNode("Progress fill", track.transform, color); fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal; fill.fillAmount = Mathf.Clamp01(value);
            Stretch(fill.rectTransform, Vector2.zero, Vector2.one);
        }

        private Image ImageNode(string name, Transform parent, Color color)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image)); obj.transform.SetParent(parent, false);
            var image = obj.GetComponent<Image>(); image.sprite = rounded; image.type = Image.Type.Sliced; image.color = color;
            return image;
        }

        private void CreateRoundedSprite()
        {
            const int size = 64; const float radius = 12;
            roundedTexture = new Texture2D(size,size,TextureFormat.RGBA32,false) { name = "NUMERION UI corners", filterMode = FilterMode.Bilinear };
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(radius - x - .5f, x + .5f - (size - radius));
                float dy = Mathf.Max(radius - y - .5f, y + .5f - (size - radius));
                float distance = Mathf.Sqrt(Mathf.Max(0,dx) * Mathf.Max(0,dx) + Mathf.Max(0,dy) * Mathf.Max(0,dy));
                pixels[y*size+x] = new Color(1,1,1,Mathf.Clamp01(radius - distance + .5f));
            }
            roundedTexture.SetPixels(pixels); roundedTexture.Apply(false,true);
            rounded = Sprite.Create(roundedTexture, new Rect(0,0,size,size), new Vector2(.5f,.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(radius,radius,radius,radius));
        }

        private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
        { rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero; }
        private static void Anchor(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        { rect.anchorMin = anchor; rect.anchorMax = anchor; rect.pivot = pivot; rect.anchoredPosition = position; rect.sizeDelta = size; }
        private static void SetHeight(RectTransform rect, float height)
        { var layout = rect.GetComponent<LayoutElement>() ?? rect.gameObject.AddComponent<LayoutElement>(); layout.minHeight = height; layout.preferredHeight = height; layout.flexibleHeight = 0; }
        private static void SetWidth(RectTransform rect, float width)
        { var layout = rect.GetComponent<LayoutElement>() ?? rect.gameObject.AddComponent<LayoutElement>(); layout.minWidth = width; layout.preferredWidth = width; layout.flexibleWidth = 0; }
        private static void Put(Text text, string value) { if (text != null && text.text != value) { text.font=ChooseFont(value,text.font);text.text=value??""; } }
        private static Text ButtonText(Button button) => button.GetComponentInChildren<Text>();
        private static void Tint(Button button, Color color) { button.GetComponent<Image>().color=color;var feedback=button.GetComponent<LumenButtonFocus>();if(feedback)feedback.MarkActive(color==Selected); }
        private static string HairLabel(int value) { return new[] { "Účes: krátky s ofinou", "Účes: rozstrapatený", "Účes: dlhý s drdolom", "Účes: bez vlasov" }[Mathf.Clamp(value,0,3)] + "  ·  zmeniť →"; }
        private static string AccessoryLabel(int value) { var item=WardrobeCatalog.Find(value);return (item!=null?"Doplnok: "+item.Name:new[] { "Doplnok: bez doplnku", "Doplnok: čiapka", "Doplnok: batoh", "Doplnok: akademický klobúk" }[Mathf.Clamp(value,0,3)]) + "  ·  zmeniť →"; }
        private static string FrameLabel(int value) => value <= 0 ? "Limit FPS: odomknutý" : "Limit FPS: " + value;
        private static string TextureLabel(int value) => value >= 4096 ? "Textúry: 4K · plný detail" : "Textúry: 2K · úspora pamäte";
        private void OnDestroy() { CleanupBattlePresentation(); CleanupNpcSpeech(); ReleaseAtlasStyle(); if (rounded != null) Destroy(rounded); if (roundedTexture != null) Destroy(roundedTexture); }
    }

    /// <summary>Answers grow with wrapped text; lengthy advanced options never overlap adjacent rows.</summary>
    internal sealed class LumenButtonLayout : MonoBehaviour, ILayoutElement
    {
        public Text Caption;
        public float MinimumHeight=64;
        public void CalculateLayoutInputHorizontal() { }
        public float maxWidth => -1;
        public float maxHeight => -1;
        public void CalculateLayoutInputVertical() { }
        public float minWidth => -1;
        public float preferredWidth => -1;
        public float flexibleWidth => -1;
        public float minHeight => MinimumHeight;
        public float preferredHeight => Mathf.Max(MinimumHeight, Caption != null ? Caption.preferredHeight + 14 : MinimumHeight);
        public float flexibleHeight => -1;
        public int layoutPriority => 1;
    }
}
