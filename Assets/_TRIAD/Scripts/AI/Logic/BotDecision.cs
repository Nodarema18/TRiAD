namespace Triad.Core
{
    /// <summary>Everything a bot knows at the moment it decides.</summary>
    public struct BotContext
    {
        public Faction Self;
        public BotState Current;
        public float SecondsInState;
        public bool CombatEnabled;

        public bool ThreatVisible;
        public float ThreatDistance;
        public float SecondsSinceThreat;

        public bool HasPrey;
        public bool PreyVisible;
        public bool PreyIsolated;
        public float PreyDistance;
        public float SecondsSincePrey;

        public bool HeardNoise;
        /// <summary>A Mimic wearing an identity it chose, and so playing a role.</summary>
        public bool Disguised;
        public float DisguiseHeld;
        public bool RecentlyHurt;
        public MimicPersonalityProfile Personality;
    }

    /// <summary>
    /// The finite-state machine's transition rules. A pure function: the same context
    /// always gives the same state, which is what makes the AI testable.
    /// </summary>
    public static class BotDecision
    {
        public static BotState Decide(BotContext context, AiConfig config)
        {
            if (!context.CombatEnabled)
            {
                return BotState.Idle;
            }

            if (ShouldEscape(context, config))
            {
                return BotState.Escape;
            }

            if (context.Current == BotState.Escape)
            {
                return BotState.Recover;
            }

            if (context.Current == BotState.Recover && context.SecondsInState < config.recoverSeconds)
            {
                return BotState.Recover;
            }

            bool preyKnown = context.HasPrey && (context.PreyVisible || context.SecondsSincePrey < config.loseTargetSeconds);
            if (preyKnown)
            {
                return context.Self == Faction.Mimics && context.Personality != null
                    ? DecideMimicApproach(context)
                    : BotState.Hunt;
            }

            if (context.HeardNoise)
            {
                return BotState.Investigate;
            }

            return BotState.Patrol;
        }

        private static bool ShouldEscape(BotContext context, AiConfig config)
        {
            if (context.ThreatVisible)
            {
                // Hiders see a Mimic's true form, so it does have to run; but in the middle
                // of an act it waits longer, because Seekers would notice it bolting.
                float limit = context.Disguised && !context.RecentlyHurt ? config.fleeDistance * config.inRoleFleeShare : config.fleeDistance;
                if (context.ThreatDistance <= limit)
                {
                    return true;
                }
            }

            return context.Current == BotState.Escape && context.SecondsSinceThreat < config.escapeMemorySeconds;
        }

        private static BotState DecideMimicApproach(BotContext context)
        {
            MimicPersonalityProfile profile = context.Personality;

            // Once committed, finish the attack unless the target gets away.
            if (context.Current == BotState.Hunt)
            {
                return BotState.Hunt;
            }

            if (context.Disguised)
            {
                bool ready = context.DisguiseHeld >= profile.patienceSeconds;
                bool opportunity = context.PreyIsolated || !profile.needsIsolatedPrey;
                if (ready && opportunity && context.PreyVisible)
                {
                    return BotState.Hunt;
                }

                return context.PreyDistance > profile.followDistance + 1.5f ? BotState.Follow : BotState.Imitate;
            }

            // Undisguised: a lone Seeker up close is worth taking right away.
            if (context.PreyVisible && context.PreyIsolated && context.PreyDistance < 5f)
            {
                return BotState.Hunt;
            }

            bool watchedLongEnough = context.Current == BotState.Observe && context.SecondsInState > profile.observeSeconds + 4f;
            if (watchedLongEnough || context.Current == BotState.Ambush)
            {
                // The disguise never came (still on cooldown), so use another approach.
                bool ambush = profile.prefersAmbush && context.SecondsInState < 12f;
                return ambush ? BotState.Ambush : BotState.Hunt;
            }

            return BotState.Observe;
        }
    }
}
