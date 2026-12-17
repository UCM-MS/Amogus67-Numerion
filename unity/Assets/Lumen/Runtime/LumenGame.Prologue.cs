using Lumen.Core;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class LumenGame
    {
        private const string PendingPrologue = "academy-prologue:pending";
        internal AcademyPrologue Prologue { get; private set; }
        public bool PrologueActive => Prologue != null;

        internal bool CanPlayPrologue => !headless && Hud && !Connected && !SharedConnected && !RaceActive &&
            !PulseArenaActive && !WildWorldActive && !CourseActive && !PhotoMode && !(VR != null && VR.Active);

        private bool TryStartOpeningPrologue()
        {
            if (!CanPlayPrologue || !Save.Purchases.Contains(PendingPrologue)) return false;
            StartPrologue();
            return true;
        }

        internal void ReplayPrologue()
        {
            if (!CanPlayPrologue || PrologueActive) return;
            StartPrologue();
        }

        private void StartPrologue()
        {
            Prologue = new AcademyPrologue();
            Hud.ShowPrologue();
            Audio?.PresentPrologueCue(AcademyPrologueCue.StoryShadow);
        }

        internal void ContinuePrologueOpening()
        {
            if (Prologue?.ContinueOpening() != true) return;
            Audio?.PresentChronicleCue(AcademyAudio.PrologueScoreIndex, ChronicleEncounterCue.Windup);
            Hud.ShowPrologue();
        }

        internal void ChoosePrologueMove(PetBattleActionKind move)
        {
            if (Prologue?.Choose(move) == true) Hud.ShowPrologue();
        }

        internal void AnswerPrologue(int index)
        {
            if (Prologue?.Answer(index) != true) return;
            Hud.ShowPrologue();
            Audio?.PresentPrologueCue(AcademyPrologueCue.StoryRift);
        }

        internal void RetreatFromPrologue()
        {
            if (Prologue?.Retreat() != true) return;
            Hud.ShowPrologue();
            Audio?.PresentPrologueCue(AcademyPrologueCue.StorySurge);
        }

        internal void EndPrologue()
        {
            if (!PrologueActive) return;
            bool escaped = Prologue.Battle.Complete;
            Prologue = null;
            Audio?.SetChronicleScore(-1, 1f, false);
            if (!Save.Purchases.Remove(PendingPrologue))
            {
                Hud.ShowTutorial();
                return;
            }

            yaw = 180;
            pitch = AcademyArrivalPitch;
            cameraDistance = AcademyArrivalDistance;
            TeleportOffline(world.SpawnPosition);
            if (offline) offline.transform.rotation = Quaternion.Euler(0, yaw, 0);
            EnterAcademy(true);
            Hud.ShowPrologueArrival(escaped);
            Audio?.PresentPrologueCue(AcademyPrologueCue.Arrival);
        }
    }
}
