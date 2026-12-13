using System;
using System.Linq;
using Lumen.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        public string FeaturePanel { get; private set; } = "";
        internal bool ShowingBattleForScore => FeaturePanel is "BATTLE" or "BATTLE-DETAILS" or "BATTLE-FORFEIT" or "PROLOGUE" or LumenGame.WildBattlePanel
            or LumenGame.StoryBattlePanel
            || FeaturePanel == "PET-HELPER" && battleHelper;
        private LumenBattlePresentation battlePresentation;
        private bool rebuildingBattleFrame;
        private RawImage battleArenaView;
        private Text battleArenaSummary, battleLeftNumber, battleRightNumber;
        private RectTransform battleTeams;
        private Vector2 battleArenaViewport;
        private Rect battleArenaSafeArea;
        private float battleArenaScale;
        private bool battleArenaQuestion;
        private readonly RectTransform[] battleIdentity = new RectTransform[2], battleFallbackPortrait = new RectTransform[2];
        private readonly string[] battlePortraitSpecies = new string[2];
        public bool IsBattlePlaybackBusy(string battleId) => battlePresentation && battlePresentation.IsPlaybackBusyFor(battleId);
        private void RefreshBattleAfterPlayback()
        {
            if (game && FeaturePanel == "BATTLE" && !game.BattleQuestionOpen) ShowBattle();
            else if (game && FeaturePanel == LumenGame.WildBattlePanel && game.WildBattleQuestion == null) ShowWildBattle();
            else if (game && FeaturePanel == LumenGame.StoryBattlePanel && game.StoryBattleQuestion == null) ShowAcademyStoryBattle();
            else if (FeaturePanel == "PROLOGUE" && prologueNext) prologueNext.interactable = true;
        }
        private void PlayPresentedBattleCue(BattleVisualCue cue, int side)
        {
            if (!battlePresentation) return;
            var tracker = battlePresentation.Tracker;
            if (AcademyPrologue.IsBattle(tracker.BattleId) && side != battlePresentation.ViewerSide && (cue & BattleVisualCue.Strike) != 0)
            {
                game?.Audio?.PresentPrologueCue(AcademyPrologueCue.GuardianStrike);
                cue &= ~BattleVisualCue.Strike;
                if (cue == BattleVisualCue.None) return;
            }
            cue = PlayChronicleBattleCue(cue, side);
            if (cue == BattleVisualCue.None) return;
            var style = LumenBattleEffects.AttackStyleFor(tracker.ActingSpecies(side));
            int opponent = 1 - side;
            BattleAttackStyle? incoming = (cue & BattleVisualCue.Hit) != 0 && (tracker.Cue(opponent) & BattleVisualCue.Strike) != 0
                ? LumenBattleEffects.AttackStyleFor(tracker.ActingSpecies(opponent)) : null;
            game?.Audio?.PlayBattleCue(cue, side == battlePresentation.ViewerSide ? 0 : 1, style, tracker.HPDelta(side), incoming);
        }

        private void CleanupBattlePresentation()
        { if (!rebuildingBattleFrame && battlePresentation) {battlePresentation.ReleaseStage();game?.Audio?.StopBattleSounds();} }

        public void ShowArena()
        {
            Open("Aréna", ""); FeaturePanel = "ARENA";
            CompactLabel(body, "Trénerov vyzveš aj bez pripojenia. Správna matematická odpoveď aktivuje silný ťah.", 16, Muted);
            var party = game.BattleParty();
            if (party.Length == 0)
            {
                CompactButton(body, "Vybrať prvého spoločníka zadarmo", ShowPets, Lime);
            }
            if (PetBattleRules.IsValidState(game.Save.PracticeBattle) && !game.Save.PracticeBattle.Complete)
                CompactButton(body, "Pokračovať · " + game.Save.PracticeBattle.Teams[1].Name + " · kolo " + game.Save.PracticeBattle.Round, game.ResumePracticeBattle, Lime);
            CompactButton(body, "Cesta poznania · " + OfflineJourneyRules.Progress(game.Save.Purchases, game.Profile.Grade) + "/6", () => ShowOfflineJourney(), Lime, 18);
            foreach (var trainer in OfflineTrainerRules.Trainers)
            {
                string id = trainer.Id;
                CompactButton(body, trainer.Name + " · " + trainer.Title, () => ShowOfflineTrainer(id), Lavender, 18);
            }
            CompactButton(body, "Zostava · " + party.Length + "/3", ShowBattlePartySetup, Cream);
            CompactButton(body, "Súboj s hráčom", ShowMultiplayer, Lavender);
            if (game.Online?.Battle != null) CompactButton(body, "Otvoriť online súboj", game.ViewOnlineBattle, Mint);
            ApplyViewportLayout(true);
        }

        public void ShowOfflineTrainer(string id)
        {
            var trainer = OfflineTrainerRules.Find(id); if (trainer == null) { ShowArena(); return; }
            ShowOfflineTrainerSetup(id, game.Profile.Grade, trainer.Topic);
        }

        public void ShowOfflineJourney(int grade = -1, int index = -1)
        {
            grade = grade < 0 ? game.Profile.Grade : CurriculumLabels.NormalizeGrade(grade);
            int progress = OfflineJourneyRules.Progress(game.Save.Purchases, grade);
            var active = game.Save.PracticeBattle;
            bool activeJourney = OfflineJourneyRules.TryRead(active, out var activeStage, out int activeGrade) && !active.Complete;
            if (index < 0) index = activeJourney && activeGrade == grade ? activeStage.Index : Math.Min(progress, OfflineJourneyRules.Stages.Count - 1);
            index = Math.Clamp(index, 0, OfflineJourneyRules.Stages.Count - 1);
            var stage = OfflineJourneyRules.Find(index); int selectedGrade = grade, selectedIndex = index;
            Open("Cesta poznania", ""); FeaturePanel = "OFFLINE-JOURNEY";
            var grades = CSSRow(body, MinimumTargetSize, true);
            for (int value = 7; value <= 9; value++)
            {
                int choice = value;
                CompactButton(grades, choice + ". ročník", () => ShowOfflineJourney(choice), choice == grade ? Selected : Lavender, 16);
            }
            CompactLabel(body, progress + "/6 splnených · výzva " + (index + 1) + "/6", 15, Muted);
            CompactLabel(body, stage.Title, 23, Ink);
            CompactLabel(body, OfflineTrainerRules.Find(stage.TrainerId).Name + " · " + CurriculumLabels.SubjectName(stage.Topic), 16, Muted);
            bool unlocked = OfflineJourneyRules.IsUnlocked(game.Save.Purchases, grade, index), cleared = index < progress;
            if (!unlocked)
                CompactLabel(body, "Zamknuté · najprv dokonči výzvu " + (progress + 1) + ": " + OfflineJourneyRules.Find(progress).Title + ".", 17, Ink);
            else
            {
                CompactLabel(body, cleared ? "Výzva splnená. Ďalší pokus je tréning bez nového bonusu za prvé zvládnutie."
                    : "Vyhraj súboj a vyrieš aspoň 2 matematické úlohy správne.", 17, Ink);
                if (progress == OfflineJourneyRules.Stages.Count) CompactLabel(body, "Cestu v tomto ročníku máš dokončenú.", 17, Ink);
                if (!cleared) CompactLabel(body, "Prvé zvládnutie: +25 XP · +40 mincí · +15 XP spoločníka", 14, Muted);
                if (activeJourney && activeGrade == grade && activeStage.Index == index)
                    CompactButton(body, "Pokračovať · kolo " + active.Round, game.ResumePracticeBattle, Lime, 18);
                else CompactButton(body, game.BattleParty().Length == 0 ? "Vybrať prvého spoločníka" : cleared ? "Zopakovať výzvu" : "Začať výzvu",
                    () => ConfirmJourneyStart(selectedGrade, selectedIndex), Lime, 18);
            }
            var navigation = CSSRow(body);
            if (index > 0) CompactButton(navigation, "Predošlá výzva", () => ShowOfflineJourney(selectedGrade, selectedIndex - 1), Cream);
            if (index + 1 < OfflineJourneyRules.Stages.Count) CompactButton(navigation, "Ďalšia výzva", () => ShowOfflineJourney(selectedGrade, selectedIndex + 1), Lavender);
            CompactButton(body, "Späť do arény", ShowArena, Cream);
            ApplyViewportLayout(true);
        }

        private void ConfirmJourneyStart(int grade, int index)
        {
            if (game.BattleParty().Length == 0) { ShowPets(); return; }
            var active = game.Save.PracticeBattle;
            if (!PetBattleRules.IsValidState(active) || active.Complete) { game.StartJourneyBattle(index, grade); return; }
            Open("Rozpracovaný súboj", ""); FeaturePanel = "OFFLINE-JOURNEY";
            CompactLabel(body, active.Teams[1].Name + " · kolo " + active.Round + ". Novou výzvou tento súboj ukončíš.", 17, Ink);
            CompactButton(body, "Pokračovať v rozpracovanom", game.ResumePracticeBattle, Lime);
            CompactButton(body, "Ukončiť a začať výzvu", () => game.StartJourneyBattle(index, grade, true), Lavender);
            CompactButton(body, "Späť k výzve", () => ShowOfflineJourney(grade, index), Cream);
            ApplyViewportLayout(true);
        }

        private void ShowOfflineTrainerSetup(string id, int grade, Subject topic)
        {
            var trainer = OfflineTrainerRules.Find(id); if (trainer == null) { ShowArena(); return; }
            grade = CurriculumLabels.NormalizeGrade(grade);
            Open(trainer.Name, ""); FeaturePanel = "OFFLINE-TRAINER";
            CompactLabel(body, trainer.Title + " · bez pripojenia", 14, Muted);
            CompactLabel(body, trainer.Tactic, 16, Ink);
            var grades = CSSRow(body, MinimumTargetSize, true);
            for (int value = 7; value <= 9; value++)
            {
                int selected = value;
                CompactButton(grades, selected + ". ročník", () => ShowOfflineTrainerSetup(id, selected, topic), selected == grade ? Selected : Lavender, 16);
            }
            CompactLabel(body, CurriculumLabels.SubjectName(topic), 18, Ink);
            int battleGrade = grade;
            CompactButton(body, game.BattleParty().Length == 0 ? "Vybrať prvého spoločníka" : "Vyzvať trénera", () => ConfirmTrainerStart(id, battleGrade, topic), Lime, 18);
            CompactButton(body, "Zmeniť učivo", () => ShowTrainerTopics(id, battleGrade, topic), Lavender);
            CompactButton(body, "Zostava a výbava", ShowBattlePartySetup, Cream);
            CompactButton(body, "Späť do arény", ShowArena, Cream);
            ApplyViewportLayout(true);
        }

        private void ShowTrainerTopics(string id, int grade, Subject current)
        {
            Open("Učivo pre súboj", ""); FeaturePanel = "OFFLINE-TRAINER";
            foreach (var topic in CurriculumLabels.MathTopics)
            {
                Subject selected = topic;
                CompactButton(body, CurriculumLabels.SubjectName(topic), () => ShowOfflineTrainerSetup(id, grade, selected), topic == current ? Selected : Lavender, 18);
            }
            CompactButton(body, "Späť k trénerovi", () => ShowOfflineTrainerSetup(id, grade, current), Cream);
            ApplyViewportLayout(true);
        }

        private void ConfirmTrainerStart(string id, int grade, Subject topic)
        {
            if (game.BattleParty().Length == 0) { ShowPets(); return; }
            var active = game.Save.PracticeBattle;
            if (!PetBattleRules.IsValidState(active) || active.Complete) { game.StartTrainerBattle(id, grade, topic); return; }
            Open("Rozpracovaný súboj", ""); FeaturePanel = "OFFLINE-TRAINER";
            CompactLabel(body, active.Teams[1].Name + " · kolo " + active.Round + ". Novým súbojom tento tréning ukončíš.", 17, Ink);
            CompactButton(body, "Pokračovať v rozpracovanom", game.ResumePracticeBattle, Lime);
            CompactButton(body, "Ukončiť a vyzvať nového trénera", () => game.StartTrainerBattle(id, grade, topic, true), Lavender);
            CompactButton(body, "Späť k trénerovi", () => ShowOfflineTrainerSetup(id, grade, topic), Cream);
            ApplyViewportLayout(true);
        }

        public void ShowBattlePartySetup()
        {
            Open("Zostava", ""); FeaturePanel = "BATTLE-PARTY";
            var party = game.BattleParty();
            CompactLabel(body, party.Length + " z 3 miest · tréner má rovnaký počet petov ako ty.", 16, Muted);
            if (game.Save.Companions.Owned.Count == 0) CompactButton(body, "Vybrať prvého spoločníka zadarmo", ShowPets, Lime);
            foreach (var pet in game.Save.Companions.Owned)
            {
                var species = CompanionRules.Find(pet.SpeciesId); if (species == null) continue;
                var card = CompactCard(body, party.Contains(pet.SpeciesId) ? Selected : Cream);
                var identity = CSSRow(card, 0, true); var portrait = PetPortrait(identity, species.Id, false, 56); SetWidth(portrait, 56);
                var names = TextColumn(identity); CompactLabel(names, pet.Nickname, 18, Ink); CompactLabel(names, species.Specialty, 14, Muted);
                string id = species.Id;
                CompactButton(card, party.Contains(id) ? "Odobrať zo zostavy" : "Zaradiť do zostavy", () => game.ToggleBattleParty(id), Color.white);
            }
            CompactButton(body, "Výbava a artefakty", ShowArtifacts, Lavender);
            CompactButton(body, "Späť do arény", ShowArena, Lime);
            ApplyViewportLayout(true);
        }

        public void ShowBattle()
        {
            var online = game.Online?.Battle;
            if (online != null && online.status == "challenge")
            {
                Open("Výzva do arény", "DUEL / POZVÁNKA"); FeaturePanel = "BATTLE";
                Label(body, online.opponentId == game.Online.IdentityId ? "Spoluhráč ťa vyzval na matematický súboj." : "Výzva bola odoslaná. Čakáme na prijatie spoluhráčom.", 29, Ink);
                if (online.opponentId == game.Online.IdentityId) ButtonNode(body, "Prijať súboj", () => game.Online.AcceptBattle(online.id), Lime);
                ButtonNode(body, "Odmietnuť / zrušiť výzvu", () => game.Online.DeclineBattle(online.id), Lavender); return;
            }
            var state = game.BattleState;
            if (!PetBattleRules.IsValidState(state)) { ShowArena(); return; }
            int side = game.BattleSide;
            rebuildingBattleFrame = true;
            try { Open(game.IsOnlineBattle ? "Duel hráčov" : "Súboj s " + state.Teams[1].Name, ""); }
            finally { rebuildingBattleFrame = false; }
            FeaturePanel = "BATTLE";
            windowKind = WindowKind.Battle;
            bool waitingForOpponent=game.IsOnlineBattle&&(game.Online.Busy||(online.submitted!=null&&online.submitted.Length>side&&online.submitted[side]));
            string phase=state.Complete?"SÚBOJ UKONČENÝ":waitingForOpponent?"ŤAH ODOSLANÝ":game.BattleQuestionOpen?"VYRIEŠ ÚLOHU":"VYBER ŤAH";
            BuildBattleFrame(body,state,side,phase);
            if (state.Complete)
            {
                CompactLabel(body,state.Winner==side?"Víťazstvo!":state.Winner<0?"Remíza":"Vyhral súper",22,Ink);
                CompactLabel(body,"Správne riešenia: "+state.CorrectAnswers[side]+" · kolá: "+state.RoundsResolved,16,Muted);
                if (!game.IsOnlineBattle && state.RewardClaimed[side]) CompactLabel(body, "Odmena: +60 XP · +100 mincí · +40 XP spoločníka", 15, Muted);
                if (!game.IsOnlineBattle && OfflineJourneyRules.TryRead(state, out var journeyStage, out int journeyGrade))
                    BuildJourneyResult(state, journeyStage, journeyGrade);
                else {
                    var actions=CSSRow(body);
                    CompactButton(actions,"Späť do arény",ShowArena,Lime);
                    if(!game.IsOnlineBattle)CompactButton(actions,"Nový tréning",game.StartPracticeBattle,Lavender);
                }
            }
            else if (waitingForOpponent)
            {
                CompactLabel(body,"Tvoj ťah je potvrdený. Čakáme na súpera…",18,Muted);
            }
            else if (game.BattleQuestionOpen && game.BattleQuestion != null)
            {
                BuildBattleQuestionContent(body,game.BattleQuestion,PetBattleRules.MoveLabel(game.PendingBattleMove,state.Teams[side].Fighter.SpeciesId),SubmitBattleAnswerFromUI);
            }
            else
            {
                BuildBattleActions(body,state,side,(kind,slot)=>game.SelectBattleMove(kind,slot));
            }
            var footer=CSSRow(body);
            if(game.BattleQuestionOpen&&game.Save.Options.PetHelp)CompactButton(footer,"Pomoc",ShowPetHelper,Mint);
            CompactButton(footer,"Priebeh súboja",ShowBattleDetails,Cream);
            ApplyViewportLayout(true);
            RefreshBattleViewport();
        }

        private void BuildJourneyResult(PetBattleState state, OfflineJourneyStage stage, int grade)
        {
            int progress = OfflineJourneyRules.Progress(game.Save.Purchases, grade);
            bool cleared = stage.Index < progress;
            CompactLabel(body, stage.Title + " · postup " + progress + "/6", 18, Ink);
            if (!string.IsNullOrEmpty(game.JourneyRewardMessage)) CompactLabel(body, game.JourneyRewardMessage, 15, Ink);
            else CompactLabel(body, cleared ? "Bonus za prvé zvládnutie už máš uložený."
                : state.Winner == 0 ? "Na splnenie výzvy potrebuješ aspoň 2 správne matematické odpovede. Skús ďalší pokus."
                : "Výzva zatiaľ nie je splnená. Môžeš upraviť taktiku a skúsiť to znova.", 16, Muted);
            if (progress == OfflineJourneyRules.Stages.Count) CompactLabel(body, "Cesta poznania pre " + grade + ". ročník je dokončená.", 17, Ink);
            if (cleared && stage.Index + 1 < OfflineJourneyRules.Stages.Count)
                CompactButton(body, "Ďalšia výzva", () => ShowOfflineJourney(grade, stage.Index + 1), Lime);
            CompactButton(body, cleared ? "Zopakovať výzvu" : "Skúsiť znova", () => ConfirmJourneyStart(grade, stage.Index), Lavender);
            CompactButton(body, "Prehľad cesty", () => ShowOfflineJourney(grade), Cream);
        }

        private void RefreshBattleViewport()
        {
            bool isPrologue = FeaturePanel == "PROLOGUE";
            bool isWild = FeaturePanel == LumenGame.WildBattlePanel;
            bool isStory = FeaturePanel == LumenGame.StoryBattlePanel;
            if ((!isPrologue && !isWild && !isStory && FeaturePanel != "BATTLE") || !ModalOpen || !game || !battleArenaView || !battlePresentation) return;
            var prologue = isPrologue ? game.Prologue : null;
            bool cinematic = prologue != null && prologue.Shot != AcademyPrologueShot.None;
            if (prologue != null) PresentPrologueShot(prologue);
            Vector2 viewport = UiViewportSize;
            if (battleArenaViewport == viewport && battleArenaSafeArea == layoutSafeArea && Mathf.Approximately(battleArenaScale, interfaceScale)) return;
            var state = isPrologue ? prologue?.Battle
                : isWild ? game.WildBattleState
                : isStory ? game.StoryBattleState : game.BattleState;
            if (!PetBattleRules.IsValidState(state)) return;
            battleArenaViewport = viewport; battleArenaSafeArea = layoutSafeArea; battleArenaScale = interfaceScale;
            bool compactQuestion = battleArenaQuestion && viewport.x > viewport.y && viewport.y < 480;
            battleTeams.gameObject.SetActive(!compactQuestion && !cinematic);
            float height = cinematic ? PrologueCinematicHeight(viewport)
                : BattleArenaLayout.PreviewCssHeight(viewport.x, viewport.y, battleArenaQuestion);
            SetBattlePreviewLayout(height);
            if (height > 0 && !cinematic)
            {
                // Measure the wrapped action labels and team cards at the current width before allocating room to the arena.
                Canvas.ForceUpdateCanvases();
                LayoutRebuilder.ForceRebuildLayoutImmediate(modalPanel);
                LayoutRebuilder.ForceRebuildLayoutImmediate(body);
                var scroll = body.GetComponentInParent<UnityEngine.UI.ScrollRect>();
                float available = scroll.viewport.rect.height - LayoutUtility.GetPreferredHeight(body)
                    + LayoutUtility.GetPreferredHeight(battleArenaView.rectTransform);
                height = Mathf.Min(height, available * interfaceScale - 2);
                if (height < 96) height = 0;
                SetBattlePreviewLayout(height);
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(modalPanel);
            LayoutRebuilder.ForceRebuildLayoutImmediate(body);
            if (height > 0)
                battlePresentation.Bind(battleArenaView, battleLeftNumber, battleRightNumber, state,
                    isPrologue || isWild || isStory ? 0 : game.BattleSide, game.Save?.Options?.ReduceMotion ?? false,
                    isWild ? game.CurrentWildBattleBiome : default, storyChapter: isStory ? game.ActiveStoryChapterIndex : -1);
            else battlePresentation.HidePreview();
        }

        private void SetBattlePreviewLayout(float height)
        {
            bool visible = height > 0;
            battleArenaView.gameObject.SetActive(visible);
            battleArenaSummary.gameObject.SetActive(visible && !string.IsNullOrEmpty(battleArenaSummary.text));
            if (visible) SetHeight(battleArenaView.rectTransform, height / interfaceScale);
            for (int side = 0; side < 2; side++) UpdateBattleFallbackPortrait(side, !visible && battleTeams.gameObject.activeSelf && UiViewportSize.x >= 520);
        }
        private void UpdateBattleFallbackPortrait(int side, bool visible)
        {
            if (!battleIdentity[side]) return;
            if (visible && !battleFallbackPortrait[side]) {
                battleFallbackPortrait[side] = PetPortrait(battleIdentity[side], battlePortraitSpecies[side], false, 64);
                SetWidth(battleFallbackPortrait[side], 64); battleFallbackPortrait[side].SetAsFirstSibling();
            }
            if (battleFallbackPortrait[side]) battleFallbackPortrait[side].gameObject.SetActive(visible);
        }

        private void BuildBattleFrame(Transform parent, PetBattleState state, int side, string phase, bool cinematic = false)
        {
            string phaseLabel = phase switch
            {
                "SÚBOJ UKONČENÝ" => "Súboj ukončený",
                "ŤAH ODOSLANÝ" => "Čakáš na súpera",
                "VYRIEŠ ÚLOHU" => "Vyrieš úlohu",
                "NALADIŤ KOMPAS" => "Nalaď kompas",
                "OTVORENÁ BRÁNA" => "Otvorená brána",
                _ => "Vyber ťah"
            };
            var round = cinematic ? null : CompactLabel(parent, "Kolo " + state.Round + " · " + phaseLabel, 17, Ink);
            float arenaHeight = game == null ? 0 : cinematic ? PrologueCinematicHeight(UiViewportSize)
                : BattleArenaLayout.PreviewCssHeight(UiViewportSize.x, UiViewportSize.y, phase == "VYRIEŠ ÚLOHU");
            if (game != null)
            {
                if (!battlePresentation)
                {
                    battlePresentation = GetComponent<LumenBattlePresentation>() ?? gameObject.AddComponent<LumenBattlePresentation>();
                    battlePresentation.BattleCuePresented-=PlayPresentedBattleCue;
                    battlePresentation.BattleCuePresented+=PlayPresentedBattleCue;
                    battlePresentation.RoundPlaybackCompleted-=RefreshBattleAfterPlayback;
                    battlePresentation.RoundPlaybackCompleted+=RefreshBattleAfterPlayback;
                }
                battlePresentation.Observe(state, side, game.Save?.Options?.ReduceMotion ?? false);
                if (round && phase == "VYBER ŤAH" && battlePresentation.IsPlaybackBusyFor(state.Id))
                    Put(round, "Kolo " + state.Round + " · Prebieha ťah");
                if (arenaHeight <= 0) battlePresentation.HidePreview();
            }
            battleArenaQuestion = phase == "VYRIEŠ ÚLOHU"; battleArenaViewport = Vector2.zero;
            var arena = new GameObject("Live battle arena", typeof(RectTransform), typeof(RawImage), typeof(LayoutElement));
            arena.transform.SetParent(parent, false); battleArenaView = arena.GetComponent<RawImage>();
            battleArenaView.color = Color.white; battleArenaView.raycastTarget = false;
            SetHeight(battleArenaView.rectTransform, Mathf.Max(1, arenaHeight) / Mathf.Max(.5f, interfaceScale));
            var outline = arena.AddComponent<Outline>(); outline.effectColor = Frame; outline.effectDistance = new Vector2(1, -1);
            battleLeftNumber = BattleImpactNumber(battleArenaView.transform); battleRightNumber = BattleImpactNumber(battleArenaView.transform);
            string summary = battleArenaQuestion || cinematic ? "" : battlePresentation?.Tracker.Summary ?? "";
            if (summary.Length > 120) summary = summary.Substring(0, 117) + "…";
            battleArenaSummary = CompactLabel(parent, summary, 14, Muted);
            arena.SetActive(arenaHeight > 0);
            battleArenaSummary.gameObject.SetActive(arenaHeight > 0 && summary.Length > 0);
            battleTeams=CSSRow(parent,0,true);battleTeams.name="Battle faceoff";
            BattleTeamCard(battleTeams,state.Teams[side],"Ty",Lavender,arenaHeight <= 0,side);
            var versus=CompactLabel(battleTeams,"VS",13,Muted);versus.alignment=TextAnchor.MiddleCenter;SetWidth(versus.rectTransform,22);
            BattleTeamCard(battleTeams,state.Teams[1-side],"Súper",Mint,arenaHeight <= 0,1-side);
            battleTeams.gameObject.SetActive(!cinematic);
        }

        private Text BattleImpactNumber(Transform parent)
        {
            var text = CompactLabel(parent, "", 20, Ink); text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false;
            text.rectTransform.sizeDelta = new Vector2(120, 32); text.rectTransform.pivot = new Vector2(.5f, .5f);
            var edge = text.gameObject.AddComponent<UnityEngine.UI.Outline>(); edge.effectColor = new Color(.02f, .03f, .04f, .9f); edge.effectDistance = new Vector2(1, -1);
            return text;
        }

        private void BuildBattleQuestionContent(Transform parent,Question question,string move,Action<int> answer)
        {
            CompactLabel(parent,move,16,Muted);
            BuildQuestionBlock(parent,question,answer);
        }

        private void SubmitBattleAnswerFromUI(int option)
        {
            game.SubmitBattleAnswer(option);
            // A busy online request can reject submission before accepting the answer; allow the same retry.
            if(game.BattleQuestionOpen&&body)foreach(var button in body.GetComponentsInChildren<UnityEngine.UI.Button>())
                if(button.name.StartsWith("Answer ",StringComparison.Ordinal))button.interactable=true;
        }

        private void BuildBattleActions(Transform parent,PetBattleState state,int side,Action<PetBattleActionKind,int> choose)
        {
            bool playbackBusy = IsBattlePlaybackBusy(state.Id);
            RectTransform row=null;int index=0;
            foreach(var kind in new[]{PetBattleActionKind.Strike,PetBattleActionKind.Guard,PetBattleActionKind.Focus,PetBattleActionKind.Heal,PetBattleActionKind.QuickStrike})
            {
                var action=kind;var move=PetBattleRules.GetMove(kind,state.Teams[side].Fighter.SpeciesId);
                string error=PetBattleRules.AvailabilityError(state,side,kind);
                string cost=kind==PetBattleActionKind.QuickStrike?"bez úlohy":move.EnergyCost+" E";
                if(!string.IsNullOrEmpty(error))cost=error.Contains("energie")?"chýba energia":"nedostupné";
                if(index++%2==0)row=CSSRow(parent, 0, true);
                var button=CompactButton(row,move.Name+" · "+cost,()=>choose(action,0),kind==PetBattleActionKind.Strike?Lime:Lavender);
                button.interactable=!playbackBusy&&string.IsNullOrEmpty(error);
            }
            var pets=state.Teams[side].Pets;row=null;index=0;
            for(int i=0;i<pets.Length;i++)if(i!=state.Teams[side].Active)
            {
                int slot=i;var pet=pets[i];if(index++%2==0)row=CSSRow(parent, 0, true);
                var button=CompactButton(row,"Vymeniť: "+pet.Nickname+" · "+pet.HP+" HP",()=>choose(PetBattleActionKind.Switch,slot),Cream,16);
                button.interactable=!playbackBusy&&PetBattleRules.CanUse(state,side,PetBattleActionKind.Switch,slot);
            }
        }

        private void BattleTeamCard(Transform parent,PetBattleTeam team,string caption,Color color,bool showPortrait = true,int canonicalSide = -1)
        {
            var card=CompactCard(parent,color);card.name="Fighter "+caption;
            var p=team.Fighter;if(p==null)return;
            var identity=CSSRow(card,0,true);
            if(canonicalSide>=0&&canonicalSide<2) {
                battleIdentity[canonicalSide]=identity; battleFallbackPortrait[canonicalSide]=null; battlePortraitSpecies[canonicalSide]=p.SpeciesId;
                UpdateBattleFallbackPortrait(canonicalSide, showPortrait && UiViewportSize.x>=520);
            }
            var names=TextColumn(identity);
            CompactLabel(names,caption+" · "+p.Nickname,18,Ink);
            CompactLabel(names,p.HP+"/"+p.MaxHP+" HP · "+p.Energy+"/6 E",15,Muted);
            var hp=ImageNode("HP",card,Lavender);SetHeight(hp.rectTransform,6);
            var fill=ImageNode("HP fill",hp.transform,p.HP*3<p.MaxHP?new Color(.88f,.39f,.33f):new Color(.55f,.73f,.58f));
            fill.type=UnityEngine.UI.Image.Type.Filled;fill.fillMethod=UnityEngine.UI.Image.FillMethod.Horizontal;fill.fillAmount=p.HP/(float)Math.Max(1,p.MaxHP);Stretch(fill.rectTransform,Vector2.zero,Vector2.one);
            if(battlePresentation&&canonicalSide>=0)battlePresentation.BindHealthBar(fill,canonicalSide);
            if(p.Shield>0||p.Focused)CompactLabel(card,(p.Shield>0?"Štít "+p.Shield:"")+(p.Focused?" · sústredený":""),13,Muted);
        }

        private void ShowBattleDetails()
        {
            var state=game.BattleState;if(!PetBattleRules.IsValidState(state)){ShowArena();return;}
            int side=game.BattleSide;Open("Ťahy a priebeh","ARÉNA / PODROBNOSTI");FeaturePanel="BATTLE-DETAILS";
            CompactButton(body,"Späť do súboja",ShowBattle,Lime);
            if(!string.IsNullOrEmpty(game.BattleExplanation))CompactLabel(body,game.BattleExplanation,18,Ink);
            var pet=state.Teams[side].Fighter;
            CompactLabel(body,"Použitia: útok "+pet.StrikePP+"/12 · sústredenie "+pet.FocusPP+"/4 · liečenie "+pet.HealPP+"/2",16,Muted);
            foreach(var kind in new[]{PetBattleActionKind.Strike,PetBattleActionKind.Guard,PetBattleActionKind.Focus,PetBattleActionKind.Heal,PetBattleActionKind.QuickStrike})
            {
                var move=PetBattleRules.GetMove(kind,pet.SpeciesId);var card=CompactCard(body,Cream);
                CompactLabel(card,move.Name+" · "+move.EnergyCost+" energie",18,Ink);CompactLabel(card,move.Description,16,Muted);
                string error=PetBattleRules.AvailabilityError(state,side,kind);if(!string.IsNullOrEmpty(error))CompactLabel(card,error,15,Muted);
            }
            if(state.Log?.Length>0)foreach(var line in state.Log.Skip(Math.Max(0,state.Log.Length-8)))CompactLabel(body,line,16,Muted);
            if(!state.Complete)CompactButton(body,"Vzdať súboj…",()=>{Open("Vzdať súboj?","ARÉNA");FeaturePanel="BATTLE-FORFEIT";CompactLabel(body,"Súper získa výhru.",18,Ink);CompactButton(body,"Vzdať",game.EndBattle,Lavender);CompactButton(body,"Pokračovať",ShowBattle,Lime);},Cream);
        }
    }
}
