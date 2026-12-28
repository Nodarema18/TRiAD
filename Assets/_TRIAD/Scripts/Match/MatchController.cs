using System;

namespace Triad.Core
{
    /// <summary>The match clock and its state machine.</summary>
    public sealed class MatchController
    {
        private readonly MatchConfig config;

        public MatchController(MatchConfig config)
        {
            this.config = config;
            State = MatchState.WaitingForPlayers;
        }

        public event Action<MatchState> StateChanged;

        public MatchState State { get; private set; }

        /// <summary>Seconds left in the current state.</summary>
        public float StateRemaining { get; private set; }

        public bool CombatEnabled
        {
            get { return State == MatchState.ActiveMatch || State == MatchState.FinalMinute; }
        }

        public bool IsOver
        {
            get { return State == MatchState.MatchFinished || State == MatchState.Results; }
        }

        /// <summary>The time for the HUD: preparation countdown, then match time left.</summary>
        public float ClockRemaining
        {
            get
            {
                switch (State)
                {
                    case MatchState.Preparation:
                    case MatchState.FinalMinute: return StateRemaining;
                    case MatchState.ActiveMatch: return StateRemaining + config.finalMinuteSeconds;
                    default: return 0f;
                }
            }
        }

        /// <summary>Leaves the lobby. Ignored if the match has already begun.</summary>
        public bool Begin()
        {
            if (State != MatchState.WaitingForPlayers)
            {
                return false;
            }

            Enter(MatchState.TeamAssignment, 0f);
            return true;
        }

        public void Tick(float deltaTime)
        {
            if (State == MatchState.WaitingForPlayers || State == MatchState.Results || deltaTime <= 0f)
            {
                return;
            }

            StateRemaining -= deltaTime;

            // A loop, so one long frame cannot skip a state or lose time.
            while (StateRemaining <= 0f && State != MatchState.Results)
            {
                Enter(Next(State), StateRemaining);
            }
        }

        private static MatchState Next(MatchState state)
        {
            return (MatchState)((int)state + 1);
        }

        private void Enter(MatchState next, float carriedOver)
        {
            State = next;
            StateRemaining = next == MatchState.Results ? 0f : DurationOf(next) + carriedOver;
            if (StateChanged != null)
            {
                StateChanged(next);
            }
        }

        private float DurationOf(MatchState state)
        {
            switch (state)
            {
                case MatchState.TeamAssignment: return config.teamAssignmentSeconds;
                case MatchState.Preparation: return config.preparationSeconds;
                case MatchState.ActiveMatch: return Math.Max(0f, config.matchSeconds - config.finalMinuteSeconds);
                case MatchState.FinalMinute: return Math.Min(config.finalMinuteSeconds, config.matchSeconds);
                case MatchState.MatchFinished: return config.finishedSeconds;
                default: return 0f;
            }
        }
    }
}
