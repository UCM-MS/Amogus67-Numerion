using System;
using Lumen.Core;
using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class LumenGame
    {
        private WildWorldStage wildWorld;
        private Vector3 wildReturnPosition;
        private Quaternion wildReturnRotation;
        private float wildReturnYaw, wildReturnPitch, wildReturnDistance;
        private bool sharedWildWorld;
        private WildEncounter pendingWildEncounter;
        private Question pendingWildQuestion;
        private readonly int[] wildAttempts = new int[WildWorldRules.Encounters.Count];
        private int wildSurveyMask;
        private int wildSurveyStation = -1;
        private OnlineQuestion pendingWildSurvey;

        public bool WildWorldActive => wildWorld?.Root != null && wildWorld.Root.activeSelf;
        public bool SharedWildWorldActive => sharedWildWorld && WildWorldActive && SharedConnected;
        internal int WildSurveyMask => wildSurveyMask;
        internal int WildSurveyTuned => (wildSurveyMask & 1) + ((wildSurveyMask >> 1) & 1) + ((wildSurveyMask >> 2) & 1);
        internal int WildFieldNotesCollected
        {
            get
            {
                int count = 0;
                foreach (var note in AcademyWorld.WildFieldSites)
                    if (HasWildFieldNote(note)) count++;
                return count;
            }
        }
        internal bool HasWildFieldNote(WildFieldSite note) => Save?.Purchases?.Contains(note.Receipt) == true;
        internal FieldAnswer SubmitWildCartography(WildFieldSite site, Question question, int option)
        {
            var result = WildCartography.Submit(Profile, Save.Purchases, site.Id, question.Id, option);
            if (result == FieldAnswer.Recorded)
            {
                RefreshCompanion();
                ProfileStore.Save(Save);
            }
            if (result != FieldAnswer.Unavailable) Audio?.Answer(result != FieldAnswer.Incorrect);
            return result;
        }
        internal int WildTrailCompleted => WildWorldRules.CompletedTrailStages(Save.Purchases);
        internal WildTrailStage CurrentWildTrailStage
        {
            get
            {
                int index = WildTrailCompleted;
                return index < WildWorldRules.Trail.Count ? WildWorldRules.Trail[index] : null;
            }
        }

        public void EnterWildWorld()
        {
            if (headless || world == null || offlineController == null || RaceActive || PulseArenaActive || PhotoMode) return;
            if (Connected || (VR != null && VR.OwnsCamera))
            {
                Notify("Divočina je dostupná v sólo svete a v online miestnosti mimo LAN a VR.");
                return;
            }
            if (!Save.HasCreatedProfile) { Hud.ShowProfile(true); return; }
            if (WildWorldActive) { Hud.CloseModal(); return; }

            if (SharedConnected)
            {
                if (Online.Battle?.status is "active" or "challenge")
                {
                    Notify("Do Divočiny môžeš vyraziť po ukončení súboja alebo výzvy.");
                    return;
                }
                Notify(Online.MoveToWildZone(true)
                    ? "Čakám na otvorenie Divočiny v miestnosti…"
                    : "Počkaj na dokončenie akcie v miestnosti a otvor Divočinu znova.");
                return;
            }

            wildReturnPosition = CourseActive ? world.SpawnPosition : PlayerPosition;
            wildReturnRotation = offline.transform.rotation;
            wildReturnYaw = yaw;
            ActivateWildWorld(AcademyWorld.WildWorldArrival, 0f);
        }

        private void ActivateWildWorld(Vector3 destination, float heading)
        {
            StopCourseForExpedition();
            wildWorld ??= AcademyWorld.BuildWildWorld(world.Root.transform);
            if (!WildWorldActive)
            {
                wildReturnPitch = pitch;
                wildReturnDistance = cameraDistance;
                pitch = 12f;
                cameraDistance = 3.95f;
                wildWorld.Root.SetActive(true);
                world.Stations.AddRange(wildWorld.Stations);
                world.Stations.AddRange(wildWorld.FieldNotes);
                AddWildExpeditionMarkers();
                AddWildRareSites();
            }
            RefreshWildStations();
            SetWildSurveyVisible(SharedWildWorldActive);
            CloseWildWorldPanel();
            FaceExpeditionArrival(heading);
            TeleportOffline(destination);
            tutorialLastPosition = destination;
            Audio?.Portal();
        }

        public void ReturnFromWildWorld()
        {
            if (!WildWorldActive) return;
            if (SharedWildWorldActive)
            {
                Notify(Online.MoveToWildZone(false)
                    ? "Čakám na návrat do akadémie…"
                    : "Počkaj na dokončenie akcie v miestnosti a otvor portál znova.");
                return;
            }
            DisableWildWorld();
            CloseWildWorldPanel();
            TeleportOffline(wildReturnPosition);
            offline.transform.rotation = wildReturnRotation;
            yaw = wildReturnYaw;
            tutorialLastPosition = wildReturnPosition;
            Audio?.Portal();
            Notify("Späť v akadémii");
        }

        private void CloseWildWorldPanel()
        {
            if (Hud && Hud.FeaturePanel.StartsWith("WILD-", StringComparison.Ordinal)) Hud.CloseModal();
        }

        private OnlineWildPose WildPresence()
        {
            if (!SharedWildWorldActive || !offline) return null;
            Vector3 position = PlayerPosition;
            return new OnlineWildPose { x = position.x, y = position.y, z = position.z, yaw = offline.transform.eulerAngles.y };
        }

        /// <summary>Move the local player only after the room confirms which island they occupy.</summary>
        private bool ApplySharedWildSnapshot(OnlineRoom room)
        {
            if (room == null)
            {
                sharedWildWorld = false;
                Online?.ClearWildReset();
                SetWildSurveyVisible(false);
                if (Hud && Hud.FeaturePanel == "WILD-SURVEY") Hud.CloseModal();
                return false;
            }

            OnlinePeer self = null;
            foreach (var peer in room.players ?? Array.Empty<OnlinePeer>())
                if (peer != null && peer.id == Online?.IdentityId) { self = peer; break; }
            if (self == null) return SharedWildWorldActive;

            if (OnlineWildPose.IsValid(self.wild))
            {
                Vector3 approved = self.wild.Position;
                if (!SharedWildWorldActive)
                {
                    if (!WildWorldActive)
                    {
                        wildReturnPosition = SharedPeerPlayback.IsValidSnapshot(self)
                            ? new Vector3(self.x, self.y, self.z) : world.SpawnPosition;
                        wildReturnYaw = float.IsFinite(self.yaw) ? self.yaw : yaw;
                        wildReturnRotation = Quaternion.Euler(0f, wildReturnYaw, 0f);
                    }
                    pendingRespawnUntil = 0;
                    sharedWildWorld = true;
                    Online?.ClearWildReset();
                    ActivateWildWorld(approved, self.wild.yaw);
                    ApplyWildSurvey(room.wildSurvey, false);
                }
                else
                {
                    if (Online.WildResetPending)
                    {
                        // An in-flight pre-fall sample may still arrive before the reset is accepted.
                        if (Vector3.Distance(approved, AcademyWorld.WildWorldArrival) <= .5f) Online.ClearWildReset();
                    }
                    else if (PlayerPosition.y > -2f)
                        ReconcileSharedWalker(room, self, room.SentWildPosition, approved, 2.5f);
                    ApplyWildSurvey(room.wildSurvey, true);
                }
                return true;
            }

            if (!sharedWildWorld) return false;
            sharedWildWorld = false;
            Online?.ClearWildReset();
            pendingRespawnUntil = 0;
            DisableWildWorld();
            CloseWildWorldPanel();
            Vector3 returnPosition = SharedPeerPlayback.IsValidSnapshot(self)
                ? new Vector3(self.x, self.y, self.z) : wildReturnPosition;
            TeleportOffline(returnPosition);
            FaceExpeditionArrival(float.IsFinite(self.yaw) ? self.yaw : wildReturnYaw);
            tutorialLastPosition = returnPosition;
            Audio?.Portal();
            Notify("Späť v akadémii");
            return false;
        }

        private void DisableWildWorld()
        {
            if (!WildWorldActive) return;
            LeaveWildBattle(false);
            weakenedCreature = null;
            aimedCreature = flyingCapsuleTarget = null;
            wildWorld.EngagedCreature = null;
            foreach (var station in wildWorld.Stations) world.Stations.Remove(station);
            foreach (var station in wildWorld.FieldNotes) world.Stations.Remove(station);
            RemoveWildExpeditionMarkers();
            RemoveWildRareSites();
            SetWildSurveyVisible(false);
            wildWorld.Root.SetActive(false);
            pitch = wildReturnPitch;
            cameraDistance = wildReturnDistance;
            pendingWildEncounter = null;
            pendingWildQuestion = null;
            if (Target && Target.Mode == "wild-world") Target = null;
        }

        private void UpdateWildWorld(float dt)
        {
            if (!WildWorldActive) return;
            string panel = Hud ? Hud.FeaturePanel : "";
            wildWorld.EngagedCreature = flyingCapsuleTarget ? flyingCapsuleTarget
                : panel == WildBattlePanel ? wildBattleEncounter?.Creature
                : panel == WildCapturePanel ? aimedCreature : null;
            Vector3 position = PlayerPosition;
            if (SharedWildWorldActive)
            {
                if (position.y < -2.25f && TryReturnToWildWorldAfterFall()) position = PlayerPosition;
                wildWorld.AdvanceHabitatLife(position, dt);
                AdvanceWildRareSites(position, dt);
                CheckWildExpeditionCatch();
                return;
            }
            bool relocated = !RaceActive && !PulseArenaActive && !AcademyWorld.IsInsideWildRegion(position.x, position.z, 12f);
            if (!Connected && !SharedConnected && !relocated)
            {
                wildWorld.AdvanceHabitatLife(position, dt);
                AdvanceWildRareSites(position, dt);
                CheckWildExpeditionCatch();
                return;
            }
            DisableWildWorld();
            CloseWildWorldPanel();
        }

        private bool TryReturnToWildWorldAfterFall()
        {
            if (!WildWorldActive || Connected || (SharedConnected && !SharedWildWorldActive)) return false;
            LeaveWildBattle(false);
            weakenedCreature = null;
            aimedCreature = flyingCapsuleTarget = null;
            if (Hud && Hud.FeaturePanel is WildBattlePanel or WildCapturePanel) Hud.CloseModal();
            if (SharedWildWorldActive) Online.RequestWildReset();
            TeleportOffline(AcademyWorld.WildWorldArrival);
            FaceExpeditionArrival(0f);
            tutorialLastPosition = AcademyWorld.WildWorldArrival;
            Notify("Si späť pri vstupe do Divočiny.");
            return true;
        }

        private void InteractWithWildWorld()
        {
            if (!WildWorldActive || Target == null || Connected || (SharedConnected && !SharedWildWorldActive)) return;
            if (Target.Id == AcademyWorld.WildWorldReturnId) { ReturnFromWildWorld(); return; }
            if (TryInteractWildExpeditionMarker(Target)) return;
            if (TryInteractWildRare(Target)) return;
            if (SharedWildWorldActive)
                for (int i = 0; i < wildWorld.Survey.Length; i++)
                    if (Target == wildWorld.Survey[i].Station) { BeginWildSurvey(i); return; }
            for (int i = 0; i < wildWorld.FieldNotes.Length; i++)
                if (Target == wildWorld.FieldNotes[i]) { ReadWildFieldNote(i); return; }
            foreach (var encounter in WildWorldRules.Encounters)
            {
                if (encounter.StationId != Target.Id) continue;
                BeginWildEncounter(encounter);
                return;
            }
        }

        private void ReadWildFieldNote(int index)
        {
            var station = wildWorld.FieldNotes[index];
            if (RaceActive || PulseArenaActive || PhotoMode
                || (PlayerPosition - station.transform.position).sqrMagnitude > station.InteractionRadius * station.InteractionRadius) return;
            WildFieldSite note = AcademyWorld.WildFieldSites[index];
            bool first = !HasWildFieldNote(note);
            if (first)
            {
                ApplyProgressReward(note.Receipt, WildFieldSite.XP, WildFieldSite.Coins, 0);
                RefreshWildFieldNotes();
                Audio?.PlayWildDiscoveryCue(index);
            }
            Hud.ShowWildFieldNote(note, first);
        }

        private void RefreshWildFieldNotes()
        {
            for (int index = 0; index < wildWorld.FieldNotes.Length; index++)
            {
                WildFieldSite note = AcademyWorld.WildFieldSites[index];
                wildWorld.FieldNotes[index].Prompt = (HasWildFieldNote(note) ? "Znovu prečítať · " : "Prečítať zápis · ") + note.Title;
            }
        }

        private void SetWildSurveyVisible(bool visible)
        {
            if (wildWorld == null) return;
            foreach (var signal in wildWorld.Survey)
            {
                var station = signal.Station;
                if (visible && !world.Stations.Contains(station)) world.Stations.Add(station);
                if (!visible)
                {
                    world.Stations.Remove(station);
                    if (Target == station) Target = null;
                }
                station.gameObject.SetActive(visible);
            }
            if (!visible)
            {
                wildSurveyStation = -1;
                pendingWildSurvey = null;
                wildSurveyMask = 0;
            }
        }

        private void ApplyWildSurvey(OnlineWildSurvey progress, bool play)
        {
            int previous = wildSurveyMask;
            int mask = (progress?.mask ?? 0) & 7;
            if (play && mask == previous) return;
            wildSurveyMask = mask;
            for (int i = 0; i < wildWorld.Survey.Length; i++)
                wildWorld.Survey[i].SetTuned(i, (mask & 1 << i) != 0);
            Hud.RefreshWildSurveySummary();
            if (!play || (mask & ~previous) == 0) return;
            if (mask == 7) { Audio?.WildCoopComplete(); Notify("Výprava splnená · naladili ste všetky tri signály."); }
            else { Audio?.WildCoopProgress(); Notify("Signál naladený · " + WildSurveyTuned + "/3"); }
        }

        internal void BeginWildSurvey(int station)
        {
            if (!NearWildSurvey(station)) return;
            wildSurveyStation = station;
            pendingWildSurvey = null;
            if ((wildSurveyMask & 1 << station) != 0)
            {
                Hud.ShowWildSurveyStation(station, "Tento signál už tím naladil.");
                return;
            }
            Hud.ShowWildSurveyStation(station, "Načítavam otázku…");
            if (!Online.RequestWildSurvey(station, (question, error) =>
            {
                if (wildSurveyStation != station || Hud.FeaturePanel != "WILD-SURVEY" || !SharedWildWorldActive) return;
                if (question == null || question.options == null || question.options.Length != 4)
                {
                    Hud.ShowWildSurveyStation(station, string.IsNullOrEmpty(error) ? "Otázka nie je dostupná." : error, retry: true);
                    return;
                }
                pendingWildSurvey = question;
                Hud.ShowWildSurveyStation(station, "", question);
            }))
                Hud.ShowWildSurveyStation(station, "Počkaj na dokončenie akcie v miestnosti.", retry: true);
        }

        internal void SubmitWildSurvey(int station, OnlineQuestion question, int option)
        {
            if (wildSurveyStation != station || !ReferenceEquals(pendingWildSurvey, question) || Hud.FeaturePanel != "WILD-SURVEY") return;
            if (!NearWildSurvey(station))
            {
                Hud.ShowWildSurveyStation(station, "Priblíž sa späť k signálu.", retry: true);
                return;
            }
            pendingWildSurvey = null;
            if (!Online.SubmitWildSurvey(station, question.id, option, (answer, error) =>
            {
                if (wildSurveyStation != station || Hud.FeaturePanel != "WILD-SURVEY" || !SharedWildWorldActive) return;
                if (answer == null)
                {
                    Hud.ShowWildSurveyStation(station, string.IsNullOrEmpty(error) ? "Odpoveď sa nepodarilo overiť." : error, retry: true);
                    return;
                }
                if (!answer.correct) Audio?.Answer(false);
                Hud.ShowWildSurveyStation(station, answer.correct ? "Signál naladený." : "Skús ďalšiu otázku.",
                    explanation: answer.explanation, retry: !answer.correct);
            }))
                Hud.ShowWildSurveyStation(station, "Počkaj na dokončenie akcie v miestnosti.", retry: true);
        }

        private bool NearWildSurvey(int station)
        {
            if (!SharedWildWorldActive || station < 0 || station >= wildWorld.Survey.Length || RaceActive || PulseArenaActive || PhotoMode) return false;
            var target = wildWorld.Survey[station].Station;
            return (PlayerPosition - target.transform.position).sqrMagnitude <= target.InteractionRadius * target.InteractionRadius;
        }

        internal void BeginWildEncounter(WildEncounter encounter, bool showQuestion = false)
        {
            if (capsuleInFlight) return;
            int index = EncounterIndex(encounter);
            if (index < 0 || !NearWildEncounter(index)) { Hud.CloseModal(); return; }
            if (WildCaptureTargetVisible(encounter)) RecordWildAtlasSighting(encounter.SpeciesId);
            pendingWildEncounter = encounter;
            pendingWildQuestion = null;
            int trailIndex = WildWorldRules.TrailStageIndex(encounter);
            bool currentTrailStage = trailIndex == WildTrailCompleted;
            bool locked = trailIndex > WildTrailCompleted;
            if (!locked && WildWorldRules.CanRecruit(Save.Companions) && (currentTrailStage || !WildWorldRules.Owns(Save.Companions, encounter)))
                pendingWildQuestion = WildWorldRules.SelectQuestion(Catalog, encounter, Profile.Grade, wildAttempts[index], trailIndex);
            if (showQuestion && pendingWildQuestion != null) wildAttempts[index]++;
            Hud.ShowWildEncounter(encounter, pendingWildQuestion, showQuestion);
        }

        internal void SubmitWildEncounter(WildEncounter encounter, Question question, int option)
        {
            int index = EncounterIndex(encounter);
            if (!NearWildEncounter(index) || Hud.FeaturePanel != "WILD-ENCOUNTER"
                || pendingWildEncounter != encounter || pendingWildQuestion == null || pendingWildQuestion != question
                || question.Grade != Profile.Grade || option < 0 || option >= question.Options.Length
                || WildWorldRules.IsTrailEncounterLocked(Save.Purchases, encounter)) return;

            pendingWildEncounter = null;
            pendingWildQuestion = null;
            bool correct = option == question.CorrectOption;
            var pet = WildWorldRules.TryRecruit(Save.Companions, encounter, question, option);
            var stage = WildWorldRules.MatchTrailAnswer(Save.Purchases, encounter, question, Profile.Grade, option);
            if (stage != null && WildWorldRules.CanRecruit(Save.Companions))
            {
                int stageIndex = WildWorldRules.TrailStageIndex(encounter);
                if (stageIndex == WildWorldRules.Trail.Count - 1)
                    AcademyUnlocks.GrantEmote(Save.Purchases, AcademyUnlocks.WildQuestEmote);
                ApplyProgressReward(stage.Receipt, stage.XP, stage.Coins, stage.PetXP);
                RefreshWildStations();
                Audio?.PlayWildDiscoveryCue(stageIndex);
            }
            else if (pet != null)
            {
                RefreshWildStations();
                ProfileStore.Save(Save);
                Audio?.Hatch();
            }
            else Audio?.Answer(correct);
            Hud.ShowWildResult(encounter, question, correct, pet != null, stage);
        }

        private void RefreshWildStations()
        {
            int completed = WildTrailCompleted;
            for (int i = 0; i < WildWorldRules.Encounters.Count; i++)
            {
                var encounter = WildWorldRules.Encounters[i];
                int trailIndex = WildWorldRules.TrailStageIndex(encounter);
                bool owned = WildWorldRules.Owns(Save.Companions, encounter);
                wildWorld.Stations[i + 1].Prompt = trailIndex > completed ? "Stopa: " + encounter.Habitat
                    : trailIndex == completed ? "Výprava: " + WildWorldRules.Trail[trailIndex].Title
                    : owned ? "V zbierke: " + encounter.Species.Name : "Pozorovať: " + encounter.Species.Name;
            }
            wildWorld.RevealRareCompanion(completed >= WildWorldRules.Trail.Count - 1);
            RefreshWildFieldNotes();
        }

        private bool NearWildEncounter(int index)
        {
            if (!WildWorldActive || index < 0 || Connected || (SharedConnected && !SharedWildWorldActive)
                || RaceActive || PulseArenaActive || PhotoMode) return false;
            var station = wildWorld.Stations[index + 1];
            return (PlayerPosition - station.transform.position).sqrMagnitude <= station.InteractionRadius * station.InteractionRadius;
        }

        internal static int EncounterIndex(WildEncounter encounter)
        {
            for (int i = 0; i < WildWorldRules.Encounters.Count; i++)
                if (ReferenceEquals(WildWorldRules.Encounters[i], encounter)) return i;
            return -1;
        }
    }
}
