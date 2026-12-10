using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class LumenGame
    {
        public void EnterCompanionIsle()
        {
            if (headless || offlineController == null || RaceActive) return;
            if (Connected || SharedConnected)
            {
                Notify("Ostrov spoločníkov otvoríš v sólo svete. Súboj s hráčom zostáva v ponuke Hranie.");
                return;
            }
            TravelCompanionIsle(AcademyWorld.CompanionIsleArrival, 0);
            Notify("Ostrov spoločníkov · priamo pred tebou je Tobi. Priblíž sa a vyzvi ho klávesom E alebo tlačidlom Objav.");
        }

        private void InteractWithCompanionIsle()
        {
            string id = Target.Id;
            if (id == AcademyWorld.CompanionIslePortalId) EnterCompanionIsle();
            else if (id == AcademyWorld.CompanionIsleReturnId)
            {
                if (Connected || SharedConnected)
                {
                    Notify("Na návrat z ostrova prejdi do sólo sveta.");
                    return;
                }
                TravelCompanionIsle(AcademyWorld.CompanionIsleHubArrival, 0);
                Notify("Si späť v akadémii.");
            }
            else
            {
                var trainer = AcademyWorld.TrainerForCompanionIsleStation(id);
                if (trainer != null) Hud.ShowOfflineTrainer(trainer.Id);
            }
        }

        private void TravelCompanionIsle(Vector3 destination, float heading)
        {
            StopCourseForExpedition();
            Hud.CloseModal();
            FaceExpeditionArrival(heading);
            TeleportOffline(destination);
            Audio?.Portal();
            if (ViewCamera != null) UpdateCamera(1);
        }
    }
}
