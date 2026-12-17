using Lumen.Core;
using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class LumenGame
    {
        private int justAwardedRaceMemento = -1;
        private string justAwardedRaceId;

        private void AwardRaceMemento(int track, string onlineId = null)
        {
            justAwardedRaceMemento = -1;
            if (track < 0 || track >= RaceTracks.Count || Save?.Purchases == null) return;
            if (RaceMementos.Find(Save.Purchases, track) >= 0) return;
            if (!RaceMementos.TryAward(Save.Purchases, track, Random.Range(0, RaceMementos.MotifCount))) return;
            justAwardedRaceMemento = track;
            justAwardedRaceId = onlineId;
            ProfileStore.Save(Save);
        }

        internal bool JustAwardedRaceMemento(int track, string onlineId = null) =>
            track == justAwardedRaceMemento && onlineId == justAwardedRaceId;
    }
}
