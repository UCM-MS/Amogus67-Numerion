using System;
using System.Collections.Generic;
using System.Linq;
using Lumen.Core;
using Lumen.Networking;
using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class LumenGame
    {
        public OnlineAcademyClient Online { get; private set; }
        public bool SharedConnected => Online != null && Online.InRoom;
        public Subject BattleTopic = Subject.Mathematics;
        public Question BattleQuestion { get; private set; }
        public PetBattleActionKind PendingBattleMove { get; private set; }
        public int PendingBattleSlot { get; private set; }
        public bool BattleQuestionOpen { get; private set; }
        public string BattleExplanation { get; private set; } = "";
        private string journeyRewardBattleId = "", journeyRewardMessage = "";
        public string JourneyRewardMessage => !IsOnlineBattle && Save?.PracticeBattle?.Id == journeyRewardBattleId ? journeyRewardMessage : "";
        private bool preferPractice;
        public PetBattleState BattleState => SaveNormalization.NormalizeBattleState(IsOnlineBattle ? Online.Battle.state : Save.PracticeBattle);
        public bool IsOnlineBattle => !preferPractice && Online?.Battle?.state != null && (Online.Battle.status == "active" || Online.Battle.status == "finished");
        public int BattleSide => IsOnlineBattle ? Online.Battle.side : 0;

        private bool HasActiveBattleScore()
        {
            if (PrologueActive && Hud.FeaturePanel == "PROLOGUE") return true;
            if (Hud.FeaturePanel == WildBattlePanel)
                return WildBattleState != null && (!WildBattleState.Complete || Hud.IsBattlePlaybackBusy(WildBattleState.Id));
            if (Hud.FeaturePanel == StoryBattlePanel)
                return StoryBattleState != null && (!StoryBattleState.Complete || Hud.IsBattlePlaybackBusy(StoryBattleState.Id));
            if (!Hud.ShowingBattleForScore || Online?.Battle?.status == "challenge") return false;
            var battle = IsOnlineBattle ? Online.Battle.state : Save.PracticeBattle;
            return battle != null && (!battle.Complete || Hud.IsBattlePlaybackBusy(battle.Id));
        }

        private readonly Dictionary<string, AvatarVisual> sharedAvatars = new Dictionary<string, AvatarVisual>();
        private readonly Dictionary<string, OnlinePeer> sharedTargets = new Dictionary<string, OnlinePeer>();
        private readonly Dictionary<string, string> sharedLooks = new Dictionary<string, string>();
        private readonly Dictionary<string, SharedPeerPlayback> sharedPlayback = new Dictionary<string, SharedPeerPlayback>();
        private readonly HashSet<string> sharedPresent = new HashSet<string>(StringComparer.Ordinal);
        private string sharedPlaybackRoom = "";
        private string sharedRoster = "";
        private float pendingRespawnUntil;
        private Vector3 pendingRespawnPosition;
        private int questionRound;

        private void InitializeSharedAcademy()
        {
            Save.Artifacts ??= new ArtifactInventory(); Save.BattleParty ??= new List<string>(); ArtifactRules.Normalize(Save.Artifacts);
            Online = gameObject.AddComponent<OnlineAcademyClient>(); Online.Initialize(Presence, () => Save);
            Online.InitializeWildWorld(WildPresence);
            Online.StatusChanged += message => {
                Notify(message);
                if (!Online.Busy) {
                    if (Hud.FeaturePanel == "CLOUD") Hud.ShowCloud();
                    else if (Hud.FeaturePanel == "BATTLE") Hud.ShowBattle();
                }
            };
            Online.RoomChanged += ReceiveSharedRoom; Online.BattleChanged += ReceiveSharedBattle;
            Online.RoomMessagesChanged += ReceiveRoomChat;
            Online.ProfileLoaded += loaded => {
                ProfileStore.Save(Save); // Keep the previous local version recoverable in the normal backup.
                int frames = Save.FrameLimit, textures = Save.TextureSize; bool vsync = Save.VSync; var deviceOptions = Save.Options;
                Save = loaded; ProfileRules.Normalize(Profile);
                SaveNormalization.Normalize(Save);
                Save.Companions ??= new CompanionCollection(); Save.Artifacts ??= new ArtifactInventory();
                Save.Collected ??= new List<string>(); Save.Purchases ??= new List<string>(); Save.BattleParty ??= new List<string>(); Save.Tutorial ??= new AcademyTutorial();
                CompanionRules.Normalize(Save.Companions); ArtifactRules.Normalize(Save.Artifacts);
                Save.FrameLimit = frames; Save.TextureSize = textures; Save.VSync = vsync; Save.Options = deviceOptions ?? new GameOptions(); ApplyUserOptions();
                offlineAvatar.SetName(Profile.DisplayName); RefreshCompanion(); ProfileStore.Save(Save);
                foreach (var item in world.Collectibles.Where(i => !i.IsBeacon)) item.SetCollected(Save.Collected.Contains(item.Id));
                if (Hud.FeaturePanel == "CLOUD") Hud.ShowCloud();
            };
        }
        public string[] BattleParty()
        {
            var owned = Save.Companions.Owned;
            var selected = Save.BattleParty.Where(id => owned.Any(p => p.SpeciesId == id)).Distinct().Take(3).ToArray();
            if (selected.Length > 0) return selected;
            return owned.OrderByDescending(p => p.SpeciesId == Save.Companions.EquippedId).Take(3).Select(p => p.SpeciesId).ToArray();
        }
        public void ToggleBattleParty(string id)
        {
            if (Online?.Battle?.status == "active") { Notify("Zostavu zmeníš po skončení súboja."); return; }
            if (!Save.Companions.Owned.Any(p => p.SpeciesId == id)) return;
            if (Save.BattleParty.Count == 0) Save.BattleParty = BattleParty().ToList();
            if (Save.BattleParty.Contains(id)) { if (Save.BattleParty.Count > 1) Save.BattleParty.Remove(id); }
            else if (Save.BattleParty.Count < 3) Save.BattleParty.Add(id);
            else { Notify("V aréne môžeš mať najviac troch spoločníkov."); return; }
            ProfileStore.Save(Save); Hud.ShowBattlePartySetup();
        }
        private OnlinePresence Presence()
        {
            var a = Profile.Appearance;
            var p = RaceOnlineActive ? raceReturn : PulseArenaOnlineActive ? pulseReturnPosition : WildWorldActive ? wildReturnPosition : PlayerPosition;
            return new OnlinePresence { name = Profile.DisplayName, skin = a.SkinTone, outfit = a.OutfitColor, hair = a.HairStyle,
                accessory = a.Accessory, pet = Save.Companions.EquippedId ?? "", petGear = Save.Companions.Equipped?.Gear ?? 0,
                grade = Profile.Grade, x = p.x, y = p.y, z = p.z, yaw = offline != null ? offline.transform.eulerAngles.y : yaw, party = BattleParty() };
        }
        private void ClearSharedPeers()
        {
            foreach (var avatar in sharedAvatars.Values) if (avatar) {
                LumenEmoteBubble.Clear(avatar.transform); avatar.CancelEmote(); avatar.gameObject.SetActive(false);
                if (Application.isPlaying) Destroy(avatar.gameObject); else DestroyImmediate(avatar.gameObject);
            }
            foreach (var playback in sharedPlayback.Values) playback.Reset();
            sharedAvatars.Clear(); sharedTargets.Clear(); sharedLooks.Clear(); sharedPlayback.Clear(); sharedPresent.Clear();
            sharedPlaybackRoom = ""; sharedRoster = "";
        }
        private void ReceiveSharedRoom(OnlineRoom room)
        {
            bool localWild = ApplySharedWildSnapshot(room);
            string code = room?.code ?? "";
            bool joinedRoom = code != sharedPlaybackRoom;
            if (joinedRoom) { ClearSharedPeers(); sharedPlaybackRoom = code; }
            ResetRoomChatContext(room); sharedPresent.Clear();
            if (room != null) foreach (var peer in room.players ?? Array.Empty<OnlinePeer>()) {
                if (peer == null || string.IsNullOrWhiteSpace(peer.id) || peer.id.Length > 128) continue;
                if (peer.id == Online?.IdentityId) {
                    if (RaceOnlineActive || PulseArenaOnlineActive || localWild) continue;
                    if (!SharedPeerPlayback.IsValidSnapshot(peer)) continue;
                    Vector3 approved = new Vector3(peer.x, peer.y, peer.z);
                    if (Time.unscaledTime < pendingRespawnUntil) {
                        if (Vector3.Distance(approved, pendingRespawnPosition) < 2) pendingRespawnUntil = 0;
                    } else if (joinedRoom && !Connected && (PlayerPosition - approved).sqrMagnitude > 6.25f)
                        TeleportOffline(approved);
                    else ReconcileSharedWalker(room, peer, room.SentAcademyPosition, approved, 2.5f);
                    continue;
                }
                if (PulseArenaOnlineActive || IsRemotePulseParticipant(peer.id) || OnlineWildPose.IsValid(peer.wild) != localWild) continue;
                sharedPresent.Add(peer.id);
                if (!sharedPlayback.TryGetValue(peer.id, out var playback)) {
                    if (sharedPlayback.Count >= 16) continue; // Existing server room cap; malformed rosters cannot grow cosmetic actors without bound.
                    playback = new SharedPeerPlayback();
                    if (!playback.TryReceive(peer, Time.unscaledTime, localWild)) continue;
                    sharedPlayback[peer.id] = playback;
                } else if (!playback.TryReceive(peer, Time.unscaledTime, localWild)) continue;
                sharedTargets[peer.id] = peer;
                if (!sharedAvatars.TryGetValue(peer.id, out var avatar) || !avatar) {
                    avatar = AvatarFactory.Create(peer.name); avatar.transform.SetPositionAndRotation(playback.TargetPosition, playback.TargetRotation); playback.ApplyPendingSnap(avatar);
                    avatar.ConfigureCompanionWorld(); sharedAvatars[peer.id] = avatar;
                }
                playback.ApplyPendingSnap(avatar);
                string look = peer.name + ":" + peer.skin + ":" + peer.outfit + ":" + peer.hair + ":" + peer.accessory + ":" + peer.pet + ":" + peer.petGear;
                if (!sharedLooks.TryGetValue(peer.id, out var previous) || previous != look) {
                    var species = CompanionRules.Find(peer.pet);
                    var appearance = Appearance(new NetworkAppearance(peer.skin, peer.outfit, peer.hair, peer.accessory));
                    appearance.Pet = species?.Visual ?? 0;
                    appearance.PetGear = peer.petGear;
                    avatar.SetName(peer.name); avatar.SetNameVisible(Save.Options.ShowNames);
                    avatar.ApplyAppearance(appearance); sharedLooks[peer.id] = look;
                }
            }
            foreach (string id in sharedAvatars.Keys.Where(id => !sharedPresent.Contains(id)).ToArray()) {
                var avatar = sharedAvatars[id];
                if (avatar) { LumenEmoteBubble.Clear(avatar.transform); avatar.CancelEmote(); avatar.gameObject.SetActive(false);
                    if (Application.isPlaying) Destroy(avatar.gameObject); else DestroyImmediate(avatar.gameObject); }
                sharedAvatars.Remove(id); sharedLooks.Remove(id); sharedTargets.Remove(id);
                if (sharedPlayback.TryGetValue(id, out var playback)) playback.Reset(); sharedPlayback.Remove(id);
            }
            // Null or invalid roster entries are not players and cannot break the roster summary.
            string roster = room == null ? "" : string.Join("|", (room.players ?? Array.Empty<OnlinePeer>()).Where(p => p != null && !string.IsNullOrWhiteSpace(p.id) && p.id.Length <= 128).Select(p => p.id));
            if (roster != sharedRoster) { sharedRoster = roster; if (Hud && Hud.FeaturePanel == "ONLINE") Hud.ShowMultiplayer(); }
        }

        private static bool SharedWalkerNeedsCorrection(Vector3? sent, Vector3 approved, long sampleStamp, long serverTime, float tolerance)
            => sent.HasValue && serverTime > 0 && sampleStamp == serverTime
                && (sent.Value - approved).sqrMagnitude > tolerance * tolerance;

        private void ReconcileSharedWalker(OnlineRoom room, OnlinePeer self, Vector3? sent, Vector3 approved, float tolerance)
        {
            if (Connected || self == null || !SharedWalkerNeedsCorrection(sent, approved, self.seenAt, room.serverTime, tolerance))
                return;
            // Compare against the submitted position. Motion after the request was sent is expected.
            if ((PlayerPosition - approved).sqrMagnitude > .04f) TeleportOffline(approved);
        }

        private void UpdateSharedAcademy(float dt)
        {
            bool wild = SharedWildWorldActive;
            bool canUseRealtime = SharedConnected && !RaceOnlineActive && !PulseArenaOnlineActive && (!WildWorldActive || wild);
            string mode = wild ? "wild" : "academy";
            float now = Time.unscaledTime;
            foreach (var pair in sharedAvatars)
            {
                if (!pair.Value || !sharedTargets.ContainsKey(pair.Key) || !sharedPlayback.TryGetValue(pair.Key, out var playback)) continue;
                if (canUseRealtime && Online.TryGetRealtimePose(mode, "", pair.Key, 0, out var pose))
                    playback.TryReceiveRealtime(new Vector3(pose.x, pose.y, pose.z), pose.yaw, pose.poseAt, now, wild);
                playback.Advance(pair.Value, dt, now, !PhotoMode, canUseRealtime);
            }
        }
        private void ReceiveSharedBattle(OnlineBattle battle)
        {
            if (battle != null) {
                if (battle.status == "active" || battle.status == "challenge") preferPractice = false;
                foreach (var drop in battle.artifactRewards ?? Array.Empty<OnlineArtifactReward>()) GrantArtifact(drop.id, (Subject)Math.Clamp(drop.topic, 0, 5), drop.grade);
                if (!string.IsNullOrEmpty(battle.rewardId)) ApplyProgressReward(battle.rewardId, battle.rewardXP, battle.rewardCoins, battle.rewardPetXP);
                if (battle.status == "challenge" && battle.opponentId == Online.IdentityId) Notify("Nová výzva do arény. Otvor Arénu spoločníkov a prijmi súboj.");
                if (!string.IsNullOrEmpty(battle.explanation)) BattleExplanation = battle.explanation;
            }
            bool keepQuestion = BattleQuestionOpen && battle?.status == "active" && battle.round == questionRound
                && battle.question?.id == BattleQuestion?.Id && !(battle.submitted?.ElementAtOrDefault(battle.side) ?? false);
            if (!keepQuestion) BattleQuestionOpen = false;
            if (Hud.FeaturePanel == "BATTLE" || Hud.FeaturePanel == "ARENA") Hud.ShowBattle();
            else if (Hud.FeaturePanel == "ONLINE") Hud.ShowMultiplayer();
        }
        public void RequestSharedRespawn(string destination, int checkpoint, Vector3 position)
        {
            if (SharedConnected && WildWorldActive) { Notify("Najprv sa vráť z Divočiny cez návratový portál."); return; }
            if (SharedConnected) { pendingRespawnPosition = position; pendingRespawnUntil = Time.unscaledTime + 4; Online.Respawn(destination, checkpoint); }
            TeleportOffline(position);
        }
        public void StartPracticeBattle()
        {
            if (PetBattleRules.IsValidState(Save.PracticeBattle) && !Save.PracticeBattle.Complete) { ResumePracticeBattle(); return; }
            if (OfflineJourneyRules.TryRead(Save.PracticeBattle, out var stage, out int journeyGrade)) { Hud.ShowOfflineJourney(journeyGrade, stage.Index); return; }
            if (OfflineTrainerRules.TryRead(Save.PracticeBattle, out var previous, out int grade, out var topic))
                StartTrainerBattle(previous.Id, grade, topic);
            else StartTrainerBattle("tobi", Profile.Grade, BattleTopic);
        }
        public void ResumePracticeBattle()
        {
            if (Online?.Battle?.status == "active") { preferPractice = false; Hud.ShowBattle(); return; }
            if (!PetBattleRules.IsValidState(Save.PracticeBattle) || Save.PracticeBattle.Complete) { Hud.ShowArena(); return; }
            if (OfflineTrainerRules.TryRead(Save.PracticeBattle, out _, out int grade, out var topic)) { SetStudyGrade(grade); BattleTopic = topic; }
            preferPractice = true; BattleQuestionOpen = false; BattleExplanation = ""; ProfileStore.Save(Save); Hud.ShowBattle();
        }
        public void StartTrainerBattle(string trainerId, int grade, Subject topic, bool replaceCurrent = false)
            => StartLocalPractice((selected, sequence) => OfflineTrainerRules.Create(selected, trainerId, grade, topic, Guid.NewGuid().ToString("N"), sequence), grade, topic, replaceCurrent);
        public void StartJourneyBattle(int index, int grade, bool replaceCurrent = false)
        {
            var stage = OfflineJourneyRules.Find(index);
            if (stage == null || !OfflineJourneyRules.IsUnlocked(Save.Purchases, grade, index)) { Notify("Najprv dokonči predchádzajúcu výzvu tohto ročníka."); Hud.ShowOfflineJourney(grade, index); return; }
            StartLocalPractice((selected, sequence) => OfflineJourneyRules.Create(selected, index, grade, Save.Purchases, Guid.NewGuid().ToString("N"), sequence), grade, stage.Topic, replaceCurrent);
        }
        private void StartLocalPractice(Func<CompanionCollection, int, PetBattleState> create, int grade, Subject topic, bool replaceCurrent)
        {
            if (BattleParty().Length == 0) { Notify("Najprv si vyber prvého spoločníka zadarmo."); Hud.ShowPets(); return; }
            if (Online?.Battle?.status == "active") { preferPractice = false; Hud.ShowBattle(); return; }
            if (PetBattleRules.IsValidState(Save.PracticeBattle) && !Save.PracticeBattle.Complete && !replaceCurrent) { ResumePracticeBattle(); return; }
            var selected = new CompanionCollection { Owned = BattleParty().Select(id => Save.Companions.Owned.First(p => p.SpeciesId == id)).ToList(), EquippedId = Save.Companions.EquippedId };
            int sequence = Save.PracticeBattleSequence == int.MaxValue ? 1 : Math.Max(0, Save.PracticeBattleSequence) + 1;
            var next = create(selected, sequence);
            if (next == null) { Notify("Vyber platného trénera, ročník a učivo."); return; }
            if (PetBattleRules.IsValidState(Save.PracticeBattle) && !Save.PracticeBattle.Complete)
                PetBattleRules.Forfeit(Save.PracticeBattle, 0, Save.PracticeBattle.Round);
            Save.PracticeBattleSequence = sequence; Save.PracticeBattle = next; BattleTopic = topic; SetStudyGrade(grade);
            for (int i = 0; i < next.Teams[0].Pets.Length; i++) {
                var bonus = ArtifactRules.Bonus(Save.Artifacts, next.Teams[0].Pets[i].SpeciesId);
                PetBattleRules.SetLoadoutBonus(next, 0, i, bonus.HP, bonus.Attack);
            }
            preferPractice = true; BattleQuestionOpen = false; BattleQuestion = null; BattleExplanation = "";
            journeyRewardBattleId = journeyRewardMessage = ""; ProfileStore.Save(Save); Hud.ShowBattle();
        }
        public void ViewOnlineBattle() { preferPractice = false; BattleQuestionOpen = false; Hud.ShowBattle(); }
        public void SelectBattleMove(PetBattleActionKind kind, int slot = 0)
        {
            var state = BattleState; int side = BattleSide;
            if (state == null || !PetBattleRules.CanUse(state, side, kind, slot)) { Notify(PetBattleRules.AvailabilityError(state, side, kind, slot)); return; }
            if (Hud && Hud.IsBattlePlaybackBusy(state.Id)) return;
            PendingBattleMove = kind; PendingBattleSlot = slot;
            if (!PetBattleRules.RequiresAnswer(kind)) { SubmitBattleAnswer(-1); return; }
            if (IsOnlineBattle) {
                var q = Online.Battle.question; if (q == null) { Notify("Čakáme na matematickú úlohu zo servera."); return; }
                BattleQuestion = new Question { Id = q.id, Grade = q.grade, Subject = (Subject)Math.Clamp(q.subject, 0, 5), Prompt = q.prompt, Options = q.options, CorrectOption = -1 };
            } else {
                if (OfflineTrainerRules.TryRead(state, out _, out int grade, out var topic)) { SetStudyGrade(grade); BattleTopic = topic; }
                BattleQuestion = Learning.BeginQuestion(Profile, BattleTopic, DateTime.UtcNow, true);
            }
            questionRound = state.Round; BattleQuestionOpen = BattleQuestion != null; Hud.ShowBattle();
        }
        public void SubmitBattleAnswer(int answer)
        {
            var state = BattleState; if (state == null || state.Complete) return;
            if (IsOnlineBattle) {
                if (Online.Busy) { Notify("Počkaj na dokončenie predchádzajúcej akcie a potvrď odpoveď znova."); return; }
                Online.SubmitBattle(state.Round, PendingBattleMove, PendingBattleSlot, answer, Online.Battle.question?.id ?? "");
                BattleQuestionOpen = false; Hud.ShowBattle(); return;
            }
            bool correct = false;
            if (PetBattleRules.RequiresAnswer(PendingBattleMove)) {
                if (!BattleQuestionOpen || BattleQuestion == null || answer < 0 || answer >= BattleQuestion.Options.Length) return;
                CurrentSubject = BattleQuestion.Subject;
                var result = Learning.SubmitAnswer(Profile, BattleQuestion.Id, answer, DateTime.UtcNow);
                if (!result.Accepted) { Notify(result.Error); return; }
                correct = result.Correct; BattleExplanation = (correct ? "Správne. " : "Správne riešenie: " + BattleQuestion.Options[result.CorrectOption] + ". ") + result.Explanation;
                RewardCompanionAnswer(result);
            } else BattleExplanation = "Rýchly výpad je slabý garantovaný útok bez otázky. Nezískava artefakt ani vedomostnú odmenu.";
            int round = state.Round;
            var command = new PetBattleCommand { Kind = PendingBattleMove, TargetSlot = PendingBattleSlot, Correct = correct,
                Topic = BattleQuestion == null ? -1 : (int)BattleQuestion.Subject, ActionId = PetBattleRules.ActionId(state, 0) };
            var accepted = PetBattleRules.Submit(state, 0, round, command);
            if (!accepted.Accepted) { Notify(accepted.Error); return; }
            var ai = OfflineJourneyRules.Choose(state) ?? OfflineTrainerRules.Choose(state) ?? PetBattleRules.ChooseAi(state, 1); if (ai != null) {
                if (!OfflineTrainerRules.TryRead(state, out _, out _, out _)) {
                    ai.Correct = ((state.Seed * 17 + round * 11) & 15) > 2; ai.Topic = (int)PetBattleRules.GetTopicAffinity(state.Teams[1].Fighter.SpeciesId);
                }
                PetBattleRules.Submit(state, 1, round, ai);
            }
            if (state.Complete) {
                var reward = PetBattleRules.ClaimVictory(state, 0); if (reward.Claimed) ApplyProgressReward("battle:" + state.Id, reward.XP, reward.Coins, reward.PetXP);
                var clear = OfflineJourneyRules.EvaluateCompletion(state, Save.Purchases);
                if (clear.Eligible) {
                    journeyRewardBattleId = state.Id;
                    journeyRewardMessage = "Nový bonus: +" + clear.XP + " XP · +" + clear.Coins + " mincí · +" + clear.PetXP + " XP spoločníka";
                    ApplyProgressReward(clear.Receipt, clear.XP, clear.Coins, clear.PetXP);
                }
            }
            BattleQuestionOpen = false; ProfileStore.Save(Save); Hud.ShowBattle();
        }
        public void EndBattle()
        {
            if (IsOnlineBattle) Online.ForfeitBattle();
            else if (Save.PracticeBattle != null) { PetBattleRules.Forfeit(Save.PracticeBattle, 0, Save.PracticeBattle.Round); ProfileStore.Save(Save); }
            BattleQuestionOpen = false; Hud.ShowArena();
        }
        public void ApplyProgressReward(string receipt, int xp, int coins, int petXP)
        {
            if (string.IsNullOrEmpty(receipt) || Save.Purchases.Contains(receipt)) return;
            Save.Purchases.Add(receipt); Profile.Progress.XP += Math.Max(0, xp); Profile.Progress.Coins += Math.Max(0, coins); Profile.Progress.PetXP += Math.Max(0, petXP);
            if (Save.Companions.Equipped != null) Save.Companions.Equipped.XP += Math.Max(0, petXP);
            RefreshCompanion(); ProfileStore.Save(Save);
        }
        public void GrantArtifact(string receipt, Subject topic, int grade = 0)
        {
            if (receipt == "question:" || string.IsNullOrEmpty(receipt)) return;
            var drop = ArtifactRules.RewardCorrect(Save.Artifacts, receipt, topic, grade == 0 ? Profile.Grade : grade,
                PendingExplorerChestItems());
            if (!drop.Awarded) return;
            RememberArtifactReward(drop);
            Notify("Nová odmena · Truhlica vedomostí vo Výbave");
            ProfileStore.Save(Save);
        }
    }
}
