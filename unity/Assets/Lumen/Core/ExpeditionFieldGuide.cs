using System.Collections.Generic;

namespace Lumen.Core
{
    /// <summary>Small, persistent expedition objectives stored in the existing receipt journal.
    /// Visiting is recorded by world position; opening a textbook does not claim comprehension.
    /// A full passed topic test supplies the independent learning requirement.</summary>
    public static class ExpeditionFieldGuide
    {
        public const int RewardXP = 35, RewardCoins = 100, RewardPetXP = 15;
        public static bool Valid(int grade, int island) => grade >= 7 && grade <= 9 && island >= 0 && island < 3;
        public static Subject Topic(int island) => island == 1 ? Subject.History : island == 2 ? Subject.Nature : Subject.Mathematics;
        public static string Key(int grade, int island, string stage) => "expedition." + stage + ".g" + grade + ".i" + island;
        public static string RewardKey(int grade, int island) => Key(grade, island, "complete");
        public static bool Visited(IList<string> journal, int grade, int island) => Valid(grade, island) && journal != null && journal.Contains(Key(grade, island, "visit"));
        public static bool OpenedTextbook(IList<string> journal, int grade, int island) => Valid(grade, island) && journal != null && journal.Contains(Key(grade, island, "book"));
        public static bool Claimed(IList<string> journal, int grade, int island) => Valid(grade, island) && journal != null && journal.Contains(RewardKey(grade, island));
        public static bool PassedTest(PlayerProfile profile, int island)
        {
            return profile != null && Valid(profile.Grade, island) && profile.Progress != null
                && profile.Progress.ClaimedQuestIds != null
                && profile.Progress.ClaimedQuestIds.Contains("study.pass.g" + profile.Grade + ".s" + (int)Topic(island));
        }
        public static bool RecordVisit(IList<string> journal, int grade, int island)
        {
            if (!Valid(grade, island) || journal == null || Visited(journal, grade, island)) return false;
            journal.Add(Key(grade, island, "visit")); return true;
        }
        public static bool RecordTextbook(IList<string> journal, int grade, int island)
        {
            if (!Visited(journal, grade, island) || OpenedTextbook(journal, grade, island)) return false;
            journal.Add(Key(grade, island, "book")); return true;
        }
        public static int Steps(PlayerProfile profile, IList<string> journal, int island)
        {
            if (profile == null || !Valid(profile.Grade, island)) return 0;
            return (Visited(journal, profile.Grade, island) ? 1 : 0)
                + (OpenedTextbook(journal, profile.Grade, island) ? 1 : 0) + (PassedTest(profile, island) ? 1 : 0);
        }
        public static bool CanClaim(PlayerProfile profile, IList<string> journal, int island)
            => profile != null && Steps(profile, journal, island) == 3 && !Claimed(journal, profile.Grade, island);
    }
}
