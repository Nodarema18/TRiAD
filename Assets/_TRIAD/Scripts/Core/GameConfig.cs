using System;

namespace Triad.Core
{
    /// <summary>
    /// Every balance value in the game. Plain serializable data so the rules can be
    /// tested without Unity; edited in the Inspector through GameConfigAsset.
    /// </summary>
    [Serializable]
    public sealed class GameConfig
    {
        public MatchConfig match = new MatchConfig();
        public CombatConfig combat = new CombatConfig();
        public MovementConfig movement = new MovementConfig();
        public ScoringConfig scoring = new ScoringConfig();
        public AbilityConfig abilities = new AbilityConfig();
        public DisguiseConfig disguise = new DisguiseConfig();
        public AiConfig ai = new AiConfig();
        public PacingConfig pacing = new PacingConfig();
    }

    [Serializable]
    public sealed class MatchConfig
    {
        public int playersPerTeam = 4;
        public float teamAssignmentSeconds = 3f;
        public float preparationSeconds = 15f;
        /// <summary>Total hunting time. Includes the final minute.</summary>
        public float matchSeconds = 600f;
        public float finalMinuteSeconds = 60f;
        /// <summary>Pause between the final whistle and the results screen.</summary>
        public float finishedSeconds = 3f;
        public float respawnSeconds = 12f;
        /// <summary>Used instead of respawnSeconds when a whole team is down.</summary>
        public float teamWipeRespawnSeconds = 5f;
        public float spawnProtectionSeconds = 4f;
    }

    [Serializable]
    public sealed class CombatConfig
    {
        public float maxHealth = 100f;
        public float frontDamage = 50f;
        /// <summary>Damage when the attacker strikes from behind.</summary>
        public float ambushDamage = 100f;
        public float attackRange = 2.3f;
        /// <summary>Full width of the swing, in degrees.</summary>
        public float attackAngle = 80f;
        public float attackCooldown = 1.1f;
        /// <summary>Extra reach the server allows for latency and moving targets.</summary>
        public float rangeTolerance = 0.4f;
        public float assistWindowSeconds = 10f;
        public float healthRegenDelay = 8f;
        public float healthRegenPerSecond = 6f;
    }

    [Serializable]
    public sealed class MovementConfig
    {
        public float walkSpeed = 3.8f;
        public float sprintSpeed = 6.2f;
        public float crouchSpeed = 1.9f;
        public float acceleration = 45f;
        public float airControl = 0.35f;
        public float jumpHeight = 1.05f;
        public float gravity = -22f;
        public float standingHeight = 1.8f;
        public float crouchingHeight = 1.1f;
        public float sprintSeconds = 5f;
        public float staminaRecoverSeconds = 7f;
        public float staminaRecoverDelay = 1f;
        public float walkNoiseRadius = 7f;
        public float sprintNoiseRadius = 14f;
        public float crouchNoiseRadius = 1.5f;
    }

    [Serializable]
    public sealed class ScoringConfig
    {
        public int elimination = 100;
        public int surviveEncounter = 25;
        public int escapePredator = 30;
        public int objective = 50;
        public int mimicDetection = 40;
        public int assist = 20;
        public int roundSurvival = 100;
        /// <summary>A predator this close, in sight, starts an encounter.</summary>
        public float encounterDistance = 12f;
        /// <summary>Getting this close upgrades "survived" to "escaped".</summary>
        public float dangerDistance = 6f;
        /// <summary>Time out of sight or range before the encounter counts as over.</summary>
        public float encounterBreakSeconds = 5f;
        /// <summary>Stops the same pair farming encounter points.</summary>
        public float encounterRepeatSeconds = 30f;
    }

    [Serializable]
    public sealed class AbilityConfig
    {
        public float detectorRadius = 12f;
        public float detectorCooldown = 35f;
        /// <summary>Chance that a scan reports weak activity when nothing is there.</summary>
        public float detectorFalsePositive = 0.2f;
        public float decoySeconds = 8f;
        public float decoyCooldown = 30f;
        public float pulseRadius = 10f;
        public float pulseRevealSeconds = 2f;
        public float pulseCooldown = 45f;
        public float sprintBoostSeconds = 4f;
        public float sprintBoostMultiplier = 1.35f;
        public float sprintBoostCooldown = 30f;
        public float disguiseCooldown = 20f;
        public float disguiseRange = 25f;
        public float voiceCooldown = 6f;
    }

    [Serializable]
    public sealed class DisguiseConfig
    {
        /// <summary>After striking a Seeker, how long the Mimic counts as exposed.</summary>
        public float exposedSeconds = 12f;
        /// <summary>Identity Crisis starts after this long in one disguise.</summary>
        public float crisisOnsetSeconds = 30f;
        /// <summary>Identity Crisis is at full strength after this long.</summary>
        public float crisisFullSeconds = 80f;
        /// <summary>Average time between tells for a fresh, stable disguise.</summary>
        public float calmTellInterval = 16f;
        /// <summary>Average time between tells at full Identity Crisis.</summary>
        public float crisisTellInterval = 5f;
        public float tellSeconds = 0.6f;
    }

    [Serializable]
    public sealed class AiConfig
    {
        public float sightRange = 22f;
        public float sightAngle = 120f;
        /// <summary>Anyone this close is noticed regardless of facing.</summary>
        public float awarenessRadius = 2.5f;
        public float crouchVisibility = 0.6f;
        public float reactionSeconds = 0.35f;
        public float senseInterval = 0.2f;
        public float fleeDistance = 14f;
        /// <summary>
        /// A Mimic playing a role runs later than this share of fleeDistance: Hiders see
        /// through it, but bolting in front of Seekers would ruin the act.
        /// </summary>
        public float inRoleFleeShare = 0.55f;
        public float loseTargetSeconds = 5f;
        public float escapeMemorySeconds = 4f;
        public float recoverSeconds = 3f;
        public float isolationRadius = 9f;
        /// <summary>Suspicion at which a bot treats a disguised Mimic as a Mimic.</summary>
        public float suspicionThreshold = 1f;
        public float suspicionPerTell = 0.4f;
        public float suspicionDecayPerSecond = 0.015f;
        public float tellNoticeDistance = 14f;
        public MimicPersonalityProfile[] personalities = MimicPersonalityProfile.CreateDefaults();
    }

    [Serializable]
    public sealed class PacingConfig
    {
        /// <summary>Anti-camping: staying inside this radius for campSeconds makes noise.</summary>
        public float campRadius = 5f;
        public float campSeconds = 40f;
        public float campNoiseRadius = 25f;
        /// <summary>Anti-stalemate: no elimination for this long gives away positions.</summary>
        public float stalemateSeconds = 75f;
        public int baseObjectives = 6;
        public int finalMinuteObjectives = 3;
        public float objectiveHoldSeconds = 3f;
    }
}
