namespace Lumen.Runtime
{
    internal enum PulseTeamPhase { Countdown, Active, Between, Finished }
    internal enum PulseTeamTransition { None, Started, Scored, NextRound, Finished }

    // Solo follows the online arena's team rules. The game supplies current living fighters;
    // the clock only advances while the local match is unpaused.
    internal sealed class PulseTeamRounds
    {
        public const int WinningRounds = 4;
        private const float RoundSeconds = 60;
        private const float MatchSeconds = 15 * 60;
        private const float IntermissionSeconds = 3;
        private const float RoundCountdownSeconds = 2.5f;

        public PulseTeamPhase Phase { get; private set; } = PulseTeamPhase.Countdown;
        public int Round { get; private set; } = 1;
        public int BlueScore { get; private set; }
        public int AmberScore { get; private set; }
        public int RoundWinner { get; private set; } = -1;
        public int Winner { get; private set; } = -1;
        public float Deadline { get; private set; }

        public PulseTeamTransition Update(float clock, int blueLiving, int amberLiving, int blueShield, int amberShield)
        {
            if (Phase == PulseTeamPhase.Finished) return PulseTeamTransition.None;
            if (clock >= MatchSeconds)
            {
                Phase = PulseTeamPhase.Finished;
                return PulseTeamTransition.Finished;
            }
            if (Phase == PulseTeamPhase.Countdown && clock >= Deadline)
            {
                Phase = PulseTeamPhase.Active;
                Deadline += RoundSeconds;
                return PulseTeamTransition.Started;
            }
            if (Phase == PulseTeamPhase.Between && clock >= Deadline)
            {
                Phase = PulseTeamPhase.Countdown;
                Deadline = clock + RoundCountdownSeconds;
                Round++;
                return PulseTeamTransition.NextRound;
            }
            if (Phase != PulseTeamPhase.Active || blueLiving > 0 && amberLiving > 0 && clock < Deadline)
                return PulseTeamTransition.None;

            int difference = blueLiving - amberLiving;
            if (difference == 0) difference = blueShield - amberShield;
            RoundWinner = difference == 0 ? -1 : difference > 0 ? 0 : 1;
            if (RoundWinner == 0) BlueScore++;
            if (RoundWinner == 1) AmberScore++;
            if (BlueScore >= WinningRounds || AmberScore >= WinningRounds)
            {
                Winner = RoundWinner;
                Phase = PulseTeamPhase.Finished;
                return PulseTeamTransition.Finished;
            }

            Phase = PulseTeamPhase.Between;
            Deadline = clock + IntermissionSeconds;
            return PulseTeamTransition.Scored;
        }
    }
}
