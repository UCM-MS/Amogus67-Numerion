using System;
using System.Linq;

namespace Lumen.Core
{
    public enum AcademyStoryMechanic { None, Tide, Mirrors, Forecast }

    /// <summary>The visible phase of a boss cycle. Burst and Deflected are confirmed only after resolution.</summary>
    public readonly struct AcademyStoryRoundCue
    {
        public string Title { get; }
        public string Hint { get; }
        public int Step { get; }
        public int Steps { get; }
        public bool Threat { get; }
        public bool Burst { get; }
        public bool Deflected { get; }

        internal AcademyStoryRoundCue(string title, string hint, int step, int steps, bool threat,
            bool burst = false, bool deflected = false)
        {
            Title = title;
            Hint = hint;
            Step = step;
            Steps = steps;
            Threat = threat;
            Burst = burst;
            Deflected = deflected;
        }
    }

    public static partial class AcademyStoryRules
    {
        private const string TideSurge = "Plná nádrž spúšťa prílivovú vlnu.";
        private const string MirrorDeflection = "Odraz prepúšťa len dve pätiny sily útoku.";
        private const string SignalSurge = "Červený signál spustil dodatočný výboj.";

        public static bool IsTopicThematic(AcademyStoryChapter chapter, Subject topic)
        {
            if (chapter == null || !CurriculumLabels.IsMathTopic(topic)) return false;
            return chapter.Mechanic switch
            {
                AcademyStoryMechanic.Tide => topic == Subject.Mathematics || topic == Subject.Science,
                AcademyStoryMechanic.Mirrors => topic == Subject.History,
                AcademyStoryMechanic.Forecast => topic == Subject.Languages,
                _ => true
            };
        }

        internal static string MechanicTitle(AcademyStoryMechanic mechanic) => mechanic switch
        {
            AcademyStoryMechanic.Tide => "Štyri štvrtiny prílivu",
            AcademyStoryMechanic.Mirrors => "Osi zrkadlenia",
            AcademyStoryMechanic.Forecast => "Predpoveď výboja",
            _ => ""
        };

        internal static string MechanicHint(AcademyStoryMechanic mechanic) => mechanic switch
        {
            AcademyStoryMechanic.Tide => "Pri 1/4 má tvoj výpad +8 sily. Pri 4/4 príde vlna. Správne vyriešený štít zachytí jej dodatočnú silu.",
            AcademyStoryMechanic.Mirrors => "Dve polohy zrkadiel prepustia iba 40 % sily útoku. Sústredený výpad ich prelomí. Tretia poloha odhalí slabé miesto.",
            AcademyStoryMechanic.Forecast => "Počet červených svetiel zo štyroch určuje šancu výboja. Správne Sústredenie zastaví výboj v tomto kole.",
            _ => ""
        };

        public static AcademyStoryRoundCue RoundCue(PetBattleState state)
        {
            return TryRead(state, out var chapter, out _, out _) && !state.Complete
                ? CueFor(chapter.Mechanic, state.Round) : default;
        }

        public static AcademyStoryRoundCue ResolvedCue(PetBattleState state)
        {
            if (state == null || state.RoundsResolved <= 0 || !TryRead(state, out var chapter, out _, out _)) return default;
            return CueFor(chapter.Mechanic, state.RoundsResolved, state.Log);
        }

        private static AcademyStoryRoundCue CueFor(AcademyStoryMechanic mechanic, int round, string[] log = null)
        {
            int step = CycleStep(mechanic, round);
            switch (mechanic)
            {
                case AcademyStoryMechanic.Tide:
                    bool full = step == 3;
                    string tideHint = step == 0 ? "Nízka hladina posilní výpad o 8."
                        : full ? "Prichádza vlna. Ochranný štít po správnej odpovedi ju stlmí."
                        : "Hladina stúpa o jednu štvrtinu za kolo.";
                    return new AcademyStoryRoundCue("Príliv " + (step + 1) + "/4", tideHint, step, 4, full,
                        log?.Contains(TideSurge, StringComparer.Ordinal) == true);
                case AcademyStoryMechanic.Mirrors:
                    string axis = step == 0 ? "Odraz cez os x" : step == 1 ? "Odraz cez os y" : "Otvorené zrkadlá";
                    string mirrorHint = step < 2 ? "Odraz oslabí úder. Sústredený výpad si zachová silu."
                        : "Teraz má výpad +8 sily.";
                    return new AcademyStoryRoundCue(axis, mirrorHint, step, 3, step < 2,
                        deflected: log?.Contains(MirrorDeflection, StringComparer.Ordinal) == true);
                case AcademyStoryMechanic.Forecast:
                    int red = step == 0 ? 1 : 3;
                    string forecastHint = step == 0 ? "Jedno červené svetlo. Výboj má malú šancu."
                        : "Tri červené svetlá. Zváž štít alebo správne Sústredenie.";
                    return new AcademyStoryRoundCue("Riziko výboja " + red + "/4", forecastHint, step, 2, step == 1,
                        log?.Contains(SignalSurge, StringComparer.Ordinal) == true);
                default:
                    return default;
            }
        }

        private static int CycleStep(AcademyStoryMechanic mechanic, int round) => mechanic switch
        {
            AcademyStoryMechanic.Tide => (round - 1) % 4,
            AcademyStoryMechanic.Mirrors => (round - 1) % 3,
            AcademyStoryMechanic.Forecast => (round - 1) / 2 % 2,
            _ => 0
        };

        /// <summary>Validate and resolve a local story round through the shared battle engine.</summary>
        public static PetBattleResult ResolveTurn(PetBattleState state, PetBattleCommand playerMove)
        {
            if (!TryRead(state, out var chapter, out _, out _) || playerMove == null
                || state.Complete || state.PendingActions[0] != null || state.PendingActions[1] != null)
                return new PetBattleResult { Error = "Toto kolo sa nedá odohrávať." };

            int round = state.Round;
            var enemyMove = ChooseAi(state, chapter);
            if (enemyMove == null || !PetBattleRules.CanUse(state, 1, enemyMove.Kind, enemyMove.TargetSlot))
                return new PetBattleResult { Error = "Ťah súpera sa nepodarilo pripraviť." };

            var effects = EffectsFor(state, chapter.Mechanic, playerMove);
            var result = PetBattleRules.Submit(state, 0, round, playerMove);
            return result.Accepted ? PetBattleRules.Submit(state, 1, round, enemyMove, effects) : result;
        }

        private static PetBattleCommand ChooseBossAction(PetBattleState state, AcademyStoryMechanic mechanic, PetBattleCommand command)
        {
            int step = CycleStep(mechanic, state.Round);
            bool bigAttack = mechanic switch
            {
                AcademyStoryMechanic.Tide => step == 3,
                AcademyStoryMechanic.Mirrors => step == 1 && state.Round % 2 == 0,
                AcademyStoryMechanic.Forecast => state.Round % 2 == 0,
                _ => false
            };
            command.Kind = bigAttack && PetBattleRules.CanUse(state, 1, PetBattleActionKind.Strike)
                ? PetBattleActionKind.Strike : PetBattleActionKind.QuickStrike;
            command.Correct = true;
            command.TargetSlot = 0;
            command.Topic = -1;
            return command;
        }

        private static PetBattleRoundEffects EffectsFor(PetBattleState state, AcademyStoryMechanic mechanic, PetBattleCommand player)
        {
            int step = CycleStep(mechanic, state.Round);
            switch (mechanic)
            {
                case AcademyStoryMechanic.Tide:
                    if (step == 0)
                        return new PetBattleRoundEffects { LeftStrikeBonus = 8, LeftStrikeLine = "Nízka hladina posilnila výpad o 8." };
                    if (step == 3 && player.Kind == PetBattleActionKind.Guard && player.Correct)
                        return new PetBattleRoundEffects { RightAttackLine = "Ochranný štít zachytil prílivovú vlnu." };
                    if (step == 3)
                        return new PetBattleRoundEffects { RightAttackDelta = 9, RightAttackLine = TideSurge };
                    break;
                case AcademyStoryMechanic.Mirrors:
                    if (step == 2)
                        return new PetBattleRoundEffects { LeftStrikeBonus = 8, LeftStrikeLine = "Otvorené zrkadlá odhalili slabé miesto." };
                    if (player.Kind != PetBattleActionKind.Strike || !state.Teams[0].Fighter.Focused)
                        return new PetBattleRoundEffects { ReflectLeftAttack = true, ReflectionLine = MirrorDeflection };
                    return new PetBattleRoundEffects { LeftStrikeLine = "Sústredený výpad prelomil zrkadlový odraz." };
                case AcademyStoryMechanic.Forecast:
                    if (!SignalWillSurge(state.Seed, state.Round, step)) break;
                    if (player.Kind == PetBattleActionKind.Focus && player.Correct)
                        return new PetBattleRoundEffects { RightAttackLine = "Sústredenie prerušilo dodatočný výboj." };
                    return new PetBattleRoundEffects { RightAttackDelta = 11, RightAttackLine = SignalSurge };
            }
            return default;
        }

        private static bool SignalWillSurge(int seed, int round, int step)
        {
            uint value = unchecked((uint)seed + (uint)round * 0x9e3779b9u);
            value ^= value >> 16;
            value = unchecked(value * 0x7feb352du);
            value ^= value >> 15;
            value = unchecked(value * 0x846ca68bu);
            value ^= value >> 16;
            return (value & 3u) < (step == 0 ? 1u : 3u);
        }
    }
}
