using System;
using System.Collections.Generic;
using System.Linq;

namespace Lumen.Core
{
    public sealed class WildExpeditionStage
    {
        internal WildExpeditionStage(string id, string title, string objective, string region, string briefing, string finding, int xp, int coins)
        {
            Id = id;
            Title = title;
            Objective = objective;
            Region = region;
            Briefing = briefing;
            Finding = finding;
            XP = xp;
            Coins = coins;
            Receipt = WildExpeditionRules.Receipt(id);
        }

        public string Id { get; }
        public string Title { get; }
        public string Objective { get; }
        public string Region { get; }
        public string Briefing { get; }
        public string Finding { get; }
        public int XP { get; }
        public int Coins { get; }
        public string Receipt { get; }
    }

    public static class WildExpeditionRules
    {
        public const int CatchStep = 1;
        public const string Title = "Za hranicou mapy";
        public static readonly IReadOnlyList<WildExpeditionStage> Stages = Array.AsReadOnly(new[]
        {
            new WildExpeditionStage("trailhead", "Odkaz hliadky", "Prečítaj odkaz hliadky", "Vstupný háj",
                "Otvor zápis v prvej stanici pri chodníku. Hliadka ti nechala pokyny aj smer k jazierku.",
                "Pridaj do zbierky divokého spoločníka. Pri jazierku nájdeš Zlomka. Keď ťa zbadá, chvíľu počkaj, kým sa upokojí.", 10, 10),
            new WildExpeditionStage("first-catch", "Prvý úlovok", "Chyť divokého spoločníka", "Vstupný háj",
                "Priblíž sa k tvorovi, otvor stretnutie a vyber Chytiť. Do výpravy sa započíta každý bežný druh z Divočiny.",
                "Spoločník je v bezpečí. Prejdi západným mostom na Medené terasy a po ďalšom moste pokračuj k lesnej hliadke.", 25, 35),
            new WildExpeditionStage("forest", "Záznam z hmly", "Prečítaj zápis v lese", "Hmlistý les",
                "Za Medenými terasami pokračuj mostom na juhozápad. Zastav pri značke lesnej hliadky.",
                "Hmla sa drží nad koreňmi a nízko nad zemou. Ak chceš pokračovať, sleduj most na severe lesa do Krištáľovej kotliny.", 35, 50),
            new WildExpeditionStage("basin", "Záznam z kotliny", "Preskúmaj kryštálové značky", "Krištáľová kotlina",
                "Prejdi severným mostom z lesa a nájdi prieskumný zápis medzi kryštálmi.",
                "Kryštály pri vode rastú v rovnakých tvaroch, hoci majú rôznu veľkosť. Údaje doplň pri kompase na vyhliadke za zápisníkom.", 45, 65),
            new WildExpeditionStage("vista", "Mapa je úplná", "Zaznač trasu pri kompase", "Krištáľová kotlina",
                "Od prieskumného zápisu vyjdi ku kompasu na južnom brehu jazera. Zanes trasu do mapy Akadémie.",
                "Na mape sú obe nové oblasti. Pozoruj ich aj pri ďalších návštevách. V machu sa niekedy objaví Volt a pri kryštáloch Astra.", 65, 90)
        });
        private static readonly string[] CatchReceipts =
            WildWorldRules.Encounters.Select(encounter => WildCaptureRules.Receipt(encounter.SpeciesId)).ToArray();

        public static int Completed(IReadOnlyCollection<string> receipts)
        {
            if (receipts == null) return 0;
            int next = 0;
            while (next < Stages.Count && receipts.Contains(Stages[next].Receipt)) next++;
            return next;
        }

        public static string Receipt(string id) => "wild-expedition:" + id;

        public static int CaptureTarget(IReadOnlyCollection<string> receipts, CompanionCollection collection)
        {
            if (receipts == null) return -1;
            for (int i = 0; i < WildWorldRules.Encounters.Count; i++)
                if (IsCommon(i) && receipts.Contains(CatchReceipts[i])) return -1;
            // Profiles with the complete original roster remain eligible for the first expedition.
            for (int i = 0; i < WildWorldRules.Encounters.Count; i++)
            {
                var encounter = WildWorldRules.Encounters[i];
                if (IsCommon(i) && CompanionRules.IsHatcherySpecies(encounter.SpeciesId)
                    && !WildWorldRules.Owns(collection, encounter)) return i;
            }
            return -1;
        }

        private static bool IsCommon(int index) => WildWorldRules.Encounters[index].SpeciesId != "prizma";
    }
}
