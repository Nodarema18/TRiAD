namespace Triad.Core
{
    public enum AttackOutcome
    {
        Missed = 0,
        Damaged = 1,
        Eliminated = 2,
        CombatDisabled = 3,
        AttackerUnavailable = 4,
        TargetUnavailable = 5,
        SelfHit = 6,
        FriendlyFire = 7,
        WrongFaction = 8,
        OnCooldown = 9,
        OutOfRange = 10,
        SpawnProtected = 11
    }

    /// <summary>What the server decided about one swing.</summary>
    public readonly struct AttackResult
    {
        public AttackResult(AttackOutcome outcome, float damage)
        {
            Outcome = outcome;
            Damage = damage;
        }

        public AttackOutcome Outcome { get; }
        public float Damage { get; }

        public bool Landed
        {
            get { return Outcome == AttackOutcome.Damaged || Outcome == AttackOutcome.Eliminated; }
        }

        /// <summary>
        /// Text for the attacker. Friendly fire and wrong-faction hits read exactly the
        /// same: a different message would tell a Seeker that an "ally" is a Mimic.
        /// </summary>
        public string FeedbackText
        {
            get
            {
                switch (Outcome)
                {
                    case AttackOutcome.Eliminated: return "PREY ELIMINATED";
                    case AttackOutcome.Damaged: return "HIT";
                    case AttackOutcome.FriendlyFire:
                    case AttackOutcome.WrongFaction:
                    case AttackOutcome.SpawnProtected: return "NO EFFECT";
                    case AttackOutcome.CombatDisabled: return "COMBAT IS LOCKED";
                    default: return string.Empty;
                }
            }
        }
    }
}
