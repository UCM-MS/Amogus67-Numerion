using System.Collections.Generic;
using System.Globalization;

namespace Lumen.Core
{
    public static class RaceMementos
    {
        public const int MotifCount = 3;
        public const int LicenceMaxLevel = 4;

        public static (int Level, int NextTrack) LicenceProgress(ICollection<string> receipts)
        {
            int level = 0;
            int nextTrack = -1;
            for (int track = 0; track < LicenceMaxLevel; track++)
            {
                if (Find(receipts, track) >= 0) level++;
                else if (nextTrack < 0) nextTrack = track;
            }
            return (level, nextTrack);
        }

        public static string LicenceTitle(int level) => level switch
        {
            1 => "Jazdec",
            2 => "Navigátor",
            3 => "Pilot",
            LicenceMaxLevel => "Majster okruhov",
            _ => "Nováčik"
        };

        public static string MotifName(int motif) => motif switch
        {
            0 => "Kompas",
            1 => "Oblak",
            2 => "Iskra",
            _ => ""
        };

        public static int Find(ICollection<string> receipts, int track)
        {
            if (receipts == null || track < 0) return -1;
            for (int motif = 0; motif < MotifCount; motif++)
                if (receipts.Contains(Receipt(track, motif))) return motif;
            return -1;
        }

        public static bool TryAward(ICollection<string> receipts, int track, int motif)
        {
            if (receipts == null || track < 0 || motif < 0 || motif >= MotifCount || Find(receipts, track) >= 0)
                return false;
            receipts.Add(Receipt(track, motif));
            return true;
        }

        private static string Receipt(int track, int motif) => "race-memento.v1:" +
            track.ToString(CultureInfo.InvariantCulture) + ":" + motif.ToString(CultureInfo.InvariantCulture);
    }
}
