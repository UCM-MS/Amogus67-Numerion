using System.Collections.Generic;
using Lumen.Core;

namespace Lumen.Runtime
{
    internal enum FirstJourneyStage { Inactive, Foundations, Library, Market, Expedition, Chronicle, Complete, Paused }

    public sealed partial class LumenGame
    {
        private const string FirstJourneyStarted = "academy-first-journey:v1:started";
        private const string FirstJourneyPaused = "academy-first-journey:v1:paused";
        private const string FirstJourneyLibrary = "academy-first-journey:v1:library";
        private const string FirstJourneyMarket = "academy-first-journey:v1:market";

        internal FirstJourneyStage FirstJourney => ResolveFirstJourney(Save, ActiveExpeditionIndex);
        internal bool FirstJourneyNeedsLibrary => FirstJourney == FirstJourneyStage.Library;
        internal bool FirstJourneyNeedsMarketChest => FirstJourney == FirstJourneyStage.Market;
        internal bool FirstJourneyNeedsExpedition => FirstJourney == FirstJourneyStage.Expedition;
        internal bool FirstJourneyNeedsChronicle => FirstJourney == FirstJourneyStage.Chronicle;
        internal bool FirstJourneyFirstIslandSolved => FirstIslandSolved(Save.Purchases);

        private static bool FirstIslandSolved(IList<string> receipts) =>
            OfflineFieldExpeditionRules.Solved(receipts, 7, 0)
            || OfflineFieldExpeditionRules.Solved(receipts, 8, 0)
            || OfflineFieldExpeditionRules.Solved(receipts, 9, 0);

        internal static FirstJourneyStage ResolveFirstJourney(GameSave save, int activeExpedition)
        {
            var receipts = save?.Purchases;
            if (receipts == null || !receipts.Contains(FirstJourneyStarted)) return FirstJourneyStage.Inactive;
            bool read = receipts.Contains(FirstJourneyLibrary);
            bool triedMarket = receipts.Contains(FirstJourneyMarket);
            bool fieldSolved = triedMarket && FirstIslandSolved(receipts);
            if (read && fieldSolved && activeExpedition < 0 && AcademyStoryRules.IsComplete(AcademyStoryRules.FirstGuardian, receipts))
                return FirstJourneyStage.Complete;
            if (receipts.Contains(FirstJourneyPaused)) return FirstJourneyStage.Paused;
            if (!save.Tutorial.Complete) return FirstJourneyStage.Foundations;
            if (!read) return FirstJourneyStage.Library;
            if (!triedMarket) return FirstJourneyStage.Market;
            return !fieldSolved || activeExpedition >= 0 ? FirstJourneyStage.Expedition : FirstJourneyStage.Chronicle;
        }

        private void RecordFirstJourneyMira()
        {
            var guide = Save.Tutorial;
            if (guide.TalkedToMira) return;
            guide.TalkedToMira = true;
            if (guide.Active && FirstJourney == FirstJourneyStage.Inactive)
                Save.Purchases.Add(FirstJourneyStarted);
            ProfileStore.Save(Save);
        }

        internal void ResumeFirstJourney()
        {
            if (!Save.Tutorial.TalkedToMira || FirstJourney == FirstJourneyStage.Complete) return;
            if (!Save.Purchases.Contains(FirstJourneyStarted)) Save.Purchases.Add(FirstJourneyStarted);
            Save.Purchases.Remove(FirstJourneyPaused);
            if (!Save.Tutorial.Complete) Save.Tutorial.Active = true;
            ProfileStore.Save(Save);
        }

        private void PauseFirstJourney()
        {
            var stage = FirstJourney;
            if (stage is FirstJourneyStage.Inactive or FirstJourneyStage.Paused or FirstJourneyStage.Complete) return;
            Save.Purchases.Add(FirstJourneyPaused);
        }

        internal bool RecordFirstJourneyLibraryReviewed()
        {
            if (!FirstJourneyNeedsLibrary) return false;
            Save.Purchases.Add(FirstJourneyLibrary);
            ProfileStore.Save(Save);
            return true;
        }

        internal void RecordFirstJourneyMarketChestOpened()
        {
            if (!FirstJourneyNeedsMarketChest || !IsAtAcademyShop) return;
            Save.Purchases.Add(FirstJourneyMarket);
            ProfileStore.Save(Save);
        }
    }
}
