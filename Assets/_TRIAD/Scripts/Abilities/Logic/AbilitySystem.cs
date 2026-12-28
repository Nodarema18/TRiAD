using System;
using System.Collections.Generic;

namespace Triad.Core
{
    public enum AbilityId
    {
        None = 0,
        MimicDetector = 1,
        Decoy = 2,
        SearchPulse = 3,
        SprintBoost = 4,
        Disguise = 5,
        VoiceLine = 6
    }

    /// <summary>Owns ability cooldowns, so a client cannot fire an ability early.</summary>
    public sealed class AbilitySystem
    {
        private readonly AbilityConfig config;
        private readonly Dictionary<int, Cooldown> cooldowns = new Dictionary<int, Cooldown>();

        public AbilitySystem(AbilityConfig config)
        {
            this.config = config;
        }

        public event Action<Combatant, AbilityId> Activated;

        /// <summary>The ability on Q.</summary>
        public static AbilityId PrimaryOf(Faction faction)
        {
            switch (faction)
            {
                case Faction.Hiders: return AbilityId.MimicDetector;
                case Faction.Seekers: return AbilityId.SearchPulse;
                case Faction.Mimics: return AbilityId.Disguise;
                default: return AbilityId.None;
            }
        }

        /// <summary>The ability on F.</summary>
        public static AbilityId SecondaryOf(Faction faction)
        {
            switch (faction)
            {
                case Faction.Hiders: return AbilityId.Decoy;
                case Faction.Seekers: return AbilityId.SprintBoost;
                case Faction.Mimics: return AbilityId.VoiceLine;
                default: return AbilityId.None;
            }
        }

        public static string NameOf(AbilityId ability)
        {
            switch (ability)
            {
                case AbilityId.MimicDetector: return "MIMIC DETECTOR";
                case AbilityId.Decoy: return "DECOY";
                case AbilityId.SearchPulse: return "SEARCH PULSE";
                case AbilityId.SprintBoost: return "SPRINT BOOST";
                case AbilityId.Disguise: return "COPY IDENTITY";
                case AbilityId.VoiceLine: return "FALSE VOICE";
                default: return string.Empty;
            }
        }

        public bool TryActivate(Combatant user, AbilityId ability, float now)
        {
            if (user == null || !user.IsAlive || !Owns(user.Faction, ability))
            {
                return false;
            }

            Cooldown cooldown = CooldownOf(user.Id, ability);
            if (!cooldown.IsReady(now))
            {
                return false;
            }

            cooldown.Start(now, SecondsFor(ability));
            if (Activated != null)
            {
                Activated(user, ability);
            }

            return true;
        }

        public float Remaining(int id, AbilityId ability, float now)
        {
            return CooldownOf(id, ability).Remaining(now);
        }

        public float SecondsFor(AbilityId ability)
        {
            switch (ability)
            {
                case AbilityId.MimicDetector: return config.detectorCooldown;
                case AbilityId.Decoy: return config.decoyCooldown;
                case AbilityId.SearchPulse: return config.pulseCooldown;
                case AbilityId.SprintBoost: return config.sprintBoostCooldown;
                case AbilityId.Disguise: return config.disguiseCooldown;
                case AbilityId.VoiceLine: return config.voiceCooldown;
                default: return 0f;
            }
        }

        public void Forget(int id)
        {
            for (int ability = 1; ability <= 6; ability++)
            {
                cooldowns.Remove(id * 10 + ability);
            }
        }

        private static bool Owns(Faction faction, AbilityId ability)
        {
            return ability != AbilityId.None && (PrimaryOf(faction) == ability || SecondaryOf(faction) == ability);
        }

        private Cooldown CooldownOf(int id, AbilityId ability)
        {
            int key = id * 10 + (int)ability;
            if (!cooldowns.TryGetValue(key, out Cooldown cooldown))
            {
                cooldown = new Cooldown();
                cooldowns.Add(key, cooldown);
            }

            return cooldown;
        }
    }
}
