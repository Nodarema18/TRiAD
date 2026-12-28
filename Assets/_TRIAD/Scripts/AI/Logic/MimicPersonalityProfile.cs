using System;

namespace Triad.Core
{
    public enum MimicPersonality
    {
        SilentStalker = 0,
        FriendlyImpostor = 1,
        AggressiveHunter = 2,
        PatientObserver = 3,
        GroupInfiltrator = 4
    }

    /// <summary>Tunable behaviour for one Mimic personality.</summary>
    [Serializable]
    public sealed class MimicPersonalityProfile
    {
        public MimicPersonality personality;
        /// <summary>How long it watches a Seeker before stealing an identity.</summary>
        public float observeSeconds = 4f;
        public float observeDistance = 11f;
        /// <summary>How long it plays along before it will strike.</summary>
        public float patienceSeconds = 15f;
        public float followDistance = 3.5f;
        /// <summary>Only strike a Seeker with no other Seeker nearby.</summary>
        public bool needsIsolatedPrey = true;
        public bool prefersAmbush;
        /// <summary>Moves crouched while stalking.</summary>
        public bool movesQuietly;
        /// <summary>Average seconds between voice lines; 0 means silent.</summary>
        public float voiceInterval = 14f;

        public static MimicPersonalityProfile[] CreateDefaults()
        {
            return new MimicPersonalityProfile[]
            {
                new MimicPersonalityProfile
                {
                    personality = MimicPersonality.SilentStalker,
                    observeSeconds = 5f, observeDistance = 15f, patienceSeconds = 10f, followDistance = 8f,
                    needsIsolatedPrey = true, prefersAmbush = true, movesQuietly = true, voiceInterval = 0f
                },
                new MimicPersonalityProfile
                {
                    personality = MimicPersonality.FriendlyImpostor,
                    observeSeconds = 3f, observeDistance = 11f, patienceSeconds = 14f, followDistance = 2.8f,
                    needsIsolatedPrey = false, prefersAmbush = false, movesQuietly = false, voiceInterval = 9f
                },
                new MimicPersonalityProfile
                {
                    personality = MimicPersonality.AggressiveHunter,
                    observeSeconds = 1f, observeDistance = 9f, patienceSeconds = 2f, followDistance = 2.5f,
                    needsIsolatedPrey = false, prefersAmbush = true, movesQuietly = false, voiceInterval = 25f
                },
                new MimicPersonalityProfile
                {
                    personality = MimicPersonality.PatientObserver,
                    observeSeconds = 8f, observeDistance = 14f, patienceSeconds = 30f, followDistance = 5f,
                    needsIsolatedPrey = true, prefersAmbush = false, movesQuietly = false, voiceInterval = 20f
                },
                new MimicPersonalityProfile
                {
                    personality = MimicPersonality.GroupInfiltrator,
                    observeSeconds = 3f, observeDistance = 12f, patienceSeconds = 18f, followDistance = 3.2f,
                    needsIsolatedPrey = true, prefersAmbush = false, movesQuietly = false, voiceInterval = 14f
                }
            };
        }
    }
}
