using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Lumen.Core
{
    public sealed class AcademyStoryChapter
    {
        public string Id { get; }
        public string Title { get; }
        public string Speaker { get; }
        public string Opponent { get; }
        public string Intro { get; }
        public string Victory { get; }
        public string Hint { get; }
        public Subject FallbackTopic { get; }
        public string[] EnemySpecies => (string[])enemySpecies.Clone();
        public bool Boss { get; }
        public AcademyStoryMechanic Mechanic { get; }
        public string MechanicTitle => AcademyStoryRules.MechanicTitle(Mechanic);
        public string MechanicHint => AcademyStoryRules.MechanicHint(Mechanic);
        public int MinimumCorrect { get; }
        public int XP { get; }
        public int Coins { get; }
        public int PetXP { get; }
        public string Receipt => "academy-story:v1:" + Id;

        private readonly string[] enemySpecies;

        internal AcademyStoryChapter(string id, string title, string speaker, string opponent,
            string intro, string victory, string hint, Subject fallbackTopic, bool boss, int minimumCorrect,
            int xp, int coins, int petXP, params string[] enemySpecies)
            : this(id, title, speaker, opponent, intro, victory, hint, fallbackTopic, boss, minimumCorrect,
                xp, coins, petXP, AcademyStoryMechanic.None, enemySpecies)
        {
        }

        internal AcademyStoryChapter(string id, string title, string speaker, string opponent,
            string intro, string victory, string hint, Subject fallbackTopic, bool boss, int minimumCorrect,
            int xp, int coins, int petXP, AcademyStoryMechanic mechanic, params string[] enemySpecies)
        {
            Id = id;
            Title = title;
            Speaker = speaker;
            Opponent = opponent;
            Intro = intro;
            Victory = victory;
            Hint = hint;
            FallbackTopic = fallbackTopic;
            Boss = boss;
            Mechanic = mechanic;
            MinimumCorrect = minimumCorrect;
            XP = xp;
            Coins = coins;
            PetXP = petXP;
            this.enemySpecies = enemySpecies;
        }
    }

    public static partial class AcademyStoryRules
    {
        private const string BattlePrefix = "academy-story";
        private const string Version = "v1";

        public static IReadOnlyList<AcademyStoryChapter> Chapters { get; } = Array.AsReadOnly(new[]
        {
            new AcademyStoryChapter("fountain", "Svetlo vo fontáne", "Tobi", "Tobi",
                "Od výboja pri Prasknutej bráne sa fontána točí opačne. So Zlomkom sme v nej našli úlomok so znakom strážcu. Skúsiš najprv cvičný súboj?",
                "Zlomko vylovil úlomok. Keď ho priložíš k rámu kompasu, ručička ukáže ku kupole. Zanes ho Kláre.",
                "Ochranný štít doplní energiu. Začni výpadom a použi štít, keď ti energia dôjde.",
                Subject.Mathematics, false, 2, 45, 60, 20, "zlomko"),
            new AcademyStoryChapter("dome", "Ticho pod kupolou", "Klára", "Klára a Rovnik",
                "Úlomok rozsvietil iba polovicu kompasu. Rovnik drží druhú v ochrannom poli. Keď si v súboji poradíš s jeho obranou, pustí ju.",
                "Kompas znova ukazuje cez Prasknutú bránu. Strážca nám vtedy zatarasil cestu. Teraz vidíš, kde sa jeho svetlo láme. Môžeš sa k nemu vrátiť.",
                "Ak sa Rovnik sústredí, priprav si štít. Sústredenie posilní jeho ďalší výpad.",
                Subject.Nature, true, 2, 65, 90, 30, "rovnik"),
            new AcademyStoryChapter("threshold", "Návrat k bráne", "Mira", "Strážca prahu",
                "Pamätáš si bránu, ktorou sme utiekli? Strážca je stále za ňou. Najprv zlom jeho kryštálový obal. Aj keď stíchne, ešte neodkladaj kompas.",
                "Za obalom sa skrývala Astra. Zhasla poslednú iskru a brána zostala otvorená. Teraz cez ňu môžeme bezpečne prejsť.",
                "Strážca má dve fázy. Proti kryštálovému obalu si obnov energiu štítom, aby si ju mal aj na druhú fázu.",
                Subject.History, true, 3, 100, 140, 45, "prizma", "astra"),
            new AcademyStoryChapter("weir", "Srdce prílivu", "Tobi", "Prílivník",
                "Astra našla pod bránou servisnú cestu. Voda tam stúpa proti prúdu a Kvapka už nestíha strážiť odtok. Pozri sa na štyri rysky na stene.",
                "Voda klesla a odkryla mosadznú doštičku. Sú na nej dve šípky, nakreslené presne oproti sebe. Klára ich spozná.",
                "Voda pri 1/4 zosilní tvoj výpad. Pred vlnou pri 4/4 použi ochranný štít a vyrieš jeho úlohu.",
                Subject.Mathematics, true, 3, 120, 155, 50, AcademyStoryMechanic.Tide, "kvapka"),
            new AcademyStoryChapter("mirror", "Zrkadlový archív", "Klára", "Zrkadlový kartograf",
                "Doštička patrí do mapy servisnej cesty. V archíve ju stráži Kartograf. Súboj vedie podľa troch polôh zrkadiel. Kým sú odrazy pri ňom, tvoj zásah stráca silu.",
                "Mapa sa zložila do správneho tvaru. Odrazy ukázali vežu za priehradou a dráhu svetla, ktoré sme videli hneď pred únikom z brány.",
                "Výpad cez zrkadlá má menší účinok. Prejdi ním po správnej úlohe na Sústredenie alebo zaútoč, keď sa zrkadlá rozostúpia.",
                Subject.History, true, 3, 145, 180, 60, AcademyStoryMechanic.Mirrors, "geora"),
            new AcademyStoryChapter("signal", "Veža štyroch signálov", "Mira", "Počtár ozvien",
                "Ten signál si pamätám. Zaznel tesne predtým, ako nás Strážca pri bráne zastavil. Na veži sa vždy rozsvietia štyri svetlá. Červené ti povedia, aká veľká je šanca výboja.",
                "Veža pošle nový signál a Astra otvorí bezpečný priechod. Už rozumieme, pred čím nás Strážca chránil, keď sme sem prvýkrát prišli.",
                "Pri troch červených svetlách rátaj s vyššou šancou výboja. Správne Sústredenie ho v tomto kole preruší, ochranný štít stlmí zásah.",
                Subject.Languages, true, 4, 180, 230, 75, AcademyStoryMechanic.Forecast, "datax")
        });

        public static AcademyStoryChapter FirstGuardian { get; } =
            Chapters.Single(chapter => chapter.Id == "threshold");

        public static bool IsComplete(AcademyStoryChapter chapter, IEnumerable<string> receipts)
            => chapter != null && receipts?.Contains(chapter.Receipt, StringComparer.Ordinal) == true;

        public static bool IsUnlocked(AcademyStoryChapter chapter, IEnumerable<string> receipts)
        {
            if (chapter == null) return false;
            foreach (var candidate in Chapters)
            {
                if (candidate == chapter) return true;
                if (!IsComplete(candidate, receipts)) return false;
            }
            return false;
        }

        public static AcademyStoryChapter NextChapter(IEnumerable<string> receipts)
            => Chapters.FirstOrDefault(chapter => !IsComplete(chapter, receipts));

        /// <summary>Prefer a current-grade weakness supported by at least two answers. Use the chapter topic with no evidence.</summary>
        public static Subject? ChooseTopic(AcademyStoryChapter chapter, PlayerProfile profile, ContentCatalog catalog)
        {
            if (chapter == null || profile == null || catalog == null) return null;
            int grade = CurriculumLabels.NormalizeGrade(profile.Grade);
            var available = new HashSet<Subject>(catalog.Questions.Where(question => question.Grade == grade
                && IsTopicThematic(chapter, question.Subject)).Select(question => question.Subject));
            if (available.Count == 0) return null;

            var weakest = profile.Progress?.Mastery?
                .Where(record => record != null && record.Grade == grade && available.Contains(record.Subject)
                    && record.TotalAnswers >= 2 && record.CorrectAnswers < record.TotalAnswers)
                // Start with one correct and one wrong answer so a tiny sample cannot dominate a larger one.
                .OrderBy(record => (Math.Clamp(record.CorrectAnswers, 0, record.TotalAnswers) + 1d) / (record.TotalAnswers + 2d))
                .ThenBy(record => record.Score)
                .ThenByDescending(record => record.TotalAnswers)
                .ThenBy(record => record.Subject)
                .FirstOrDefault();
            if (weakest != null) return weakest.Subject;
            if (available.Contains(chapter.FallbackTopic)) return chapter.FallbackTopic;
            return CurriculumLabels.MathTopics.First(available.Contains);
        }

        public static PetBattleState CreateBattle(AcademyStoryChapter chapter, CompanionCollection party,
            int grade, Subject topic, string nonce, int seed)
        {
            if (!Chapters.Contains(chapter) || grade < 7 || grade > 9 || !IsTopicThematic(chapter, topic)
                || nonce == null || nonce.Length != 32 || !nonce.All(Uri.IsHexDigit)) return null;

            var selected = party?.Owned?
                .Where(pet => pet != null && CompanionRules.Find(pet.SpeciesId) != null)
                .GroupBy(pet => pet.SpeciesId).Select(group => group.First())
                .OrderByDescending(pet => pet.SpeciesId == party.EquippedId).Take(3).ToArray()
                ?? Array.Empty<CompanionProgress>();
            var species = selected.Length == 0 ? new[] { "ember" } : selected.Select(pet => pet.SpeciesId).ToArray();
            if (species.Length == 1 && LoanedSupportSpecies(chapter, species[0]) is string support)
                species = new[] { species[0], support };
            string id = BattlePrefix + ":" + Version + ":" + chapter.Id + ":"
                + grade.ToString(CultureInfo.InvariantCulture) + ":" + ((int)topic).ToString(CultureInfo.InvariantCulture)
                + ":" + nonce;
            var battle = PetBattleRules.Create(id, species, chapter.EnemySpecies, seed);
            battle.IsPractice = true;
            battle.Teams[0].Name = "Tvoj tím";
            battle.Teams[1].Name = chapter.Opponent;
            for (int slot = 0; slot < selected.Length; slot++)
                if (!string.IsNullOrWhiteSpace(selected[slot].Nickname))
                    battle.Teams[0].Pets[slot].Nickname = ProfileRules.CleanName(selected[slot].Nickname);
            if (chapter.Id == "threshold")
                battle.Teams[1].Pets[0].Nickname = "Strážca prahu";
            else if (chapter.Mechanic != AcademyStoryMechanic.None)
            {
                battle.Teams[1].Fighter.Nickname = chapter.Opponent;
                if (chapter.Mechanic == AcademyStoryMechanic.Forecast)
                    PetBattleRules.SetLoadoutBonus(battle, 1, 0, 8, 0);
            }
            foreach (var enemy in battle.Teams[1].Pets)
                enemy.HealPP = 0;
            battle.Log = new[] { chapter.Speaker + ": „" + chapter.Intro + "“" };
            return battle;
        }

        public static string LoanedSupportSpecies(AcademyStoryChapter chapter, string leadSpecies)
            => chapter != null && (chapter.Id == "threshold" || chapter.Mechanic != AcademyStoryMechanic.None)
                ? (leadSpecies == "ratio" ? "zlomko" : "ratio") : null;

        /// <summary>Keep mode, chapter and study selection in the existing battle ID.</summary>
        public static bool TryRead(PetBattleState state, out AcademyStoryChapter chapter, out int grade, out Subject topic)
        {
            chapter = null;
            grade = 7;
            topic = Subject.Mathematics;
            if (state?.IsPractice != true || state.Id?.StartsWith(BattlePrefix + ":", StringComparison.Ordinal) != true
                || !PetBattleRules.IsValidState(state)) return false;
            string[] parts = state.Id.Split(':');
            if (parts.Length != 6 || parts[1] != Version
                || !int.TryParse(parts[3], NumberStyles.None, CultureInfo.InvariantCulture, out int parsedGrade)
                || parsedGrade < 7 || parsedGrade > 9
                || !int.TryParse(parts[4], NumberStyles.None, CultureInfo.InvariantCulture, out int parsedTopic)
                || !CurriculumLabels.IsMathTopic((Subject)parsedTopic)
                || parts[5].Length != 32 || !parts[5].All(Uri.IsHexDigit)) return false;
            chapter = Chapters.FirstOrDefault(candidate => candidate.Id == parts[2]);
            if (chapter == null || !IsTopicThematic(chapter, (Subject)parsedTopic)) return false;
            grade = parsedGrade;
            topic = (Subject)parsedTopic;
            return true;
        }

        public static PetBattleCommand ChooseAi(PetBattleState state)
        {
            if (!TryRead(state, out var chapter, out _, out _)) return null;
            return ChooseAi(state, chapter);
        }

        private static PetBattleCommand ChooseAi(PetBattleState state, AcademyStoryChapter chapter)
        {
            var command = PetBattleRules.ChooseAi(state, 1);
            if (command == null) return null;
            if (chapter.Mechanic != AcademyStoryMechanic.None)
                return ChooseBossAction(state, chapter.Mechanic, command);

            if (chapter.Id == "fountain" && command.Kind == PetBattleActionKind.Strike && state.Round % 3 != 0)
                command.Kind = PetBattleActionKind.QuickStrike;
            else if (chapter.Id == "dome")
            {
                int cycle = state.Round % 4;
                if (cycle == 1 && PetBattleRules.CanUse(state, 1, PetBattleActionKind.Focus))
                    command.Kind = PetBattleActionKind.Focus;
                else if (cycle == 3 && command.Kind == PetBattleActionKind.Strike)
                    command.Kind = PetBattleActionKind.QuickStrike;
            }
            else if (chapter.Id == "threshold" && command.Kind == PetBattleActionKind.Strike)
            {
                // The shell's recovery turns foreshadow Astra's faster rhythm in the second phase.
                int attackCadence = state.Teams[1].Active == 0 ? 3 : 2;
                if (state.Round % attackCadence != 0) command.Kind = PetBattleActionKind.QuickStrike;
            }

            uint roll = unchecked((uint)state.Seed * 17u + (uint)state.Round * 11u) & 15u;
            command.Correct = roll >= (chapter.Boss ? 6u : 8u);
            command.Topic = -1;
            return command;
        }

        public static bool CanClear(PetBattleState state, IEnumerable<string> receipts)
            => state?.Complete == true && state.Winner == 0 && TryRead(state, out var chapter, out _, out _)
                && state.CorrectAnswers[0] >= chapter.MinimumCorrect
                && IsUnlocked(chapter, receipts);
    }
}
