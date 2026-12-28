namespace Triad.Core
{
    /// <summary>Authoritative state of one participant, human or bot.</summary>
    public sealed class Combatant
    {
        public Combatant(int id, string name, Faction faction, bool isBot, float maxHealth)
        {
            Id = id;
            Name = name;
            Faction = faction;
            IsBot = isBot;
            MaxHealth = maxHealth;
            Health = maxHealth;
            IsAlive = true;
            Life = 1;
            Disguise = new DisguiseState();
            Stats = new PlayerStats();
        }

        public int Id { get; }
        public string Name { get; }

        /// <summary>
        /// The true faction. There is no setter, so no disguise can ever change it.
        /// </summary>
        public Faction Faction { get; }

        public bool IsBot { get; }
        public float MaxHealth { get; }
        public float Health { get; internal set; }
        public bool IsAlive { get; internal set; }

        /// <summary>Counts up on every respawn. Used to keep score events unique.</summary>
        public int Life { get; internal set; }

        public float SpawnProtectedUntil { get; internal set; }
        public float RespawnAt { get; internal set; }
        public float NextAttackAt { get; internal set; }
        public float LastDamagedAt { get; internal set; }
        public DisguiseState Disguise { get; }
        public PlayerStats Stats { get; }

        /// <summary>Until then, Seekers have good reason to know this Mimic is one.</summary>
        public float ExposedUntil { get; internal set; }

        /// <summary>
        /// The faction this viewer sees, through the Dual Reality rules. Always the true
        /// one, except for a Seeker looking at a Mimic.
        /// </summary>
        public Faction FactionSeenBy(Faction viewer)
        {
            return PerceptionResolver.ResolveFaction(viewer, Faction);
        }

        /// <summary>The name this viewer sees.</summary>
        public string NameSeenBy(Faction viewer)
        {
            bool disguised = PerceptionResolver.ResolveAppearance(viewer, Faction) == PerceivedAppearance.SeekerDisguise;
            return disguised && Disguise.IsActive ? Disguise.CopiedName : Name;
        }
    }

    public sealed class PlayerStats
    {
        public int Eliminations { get; internal set; }
        public int TimesEliminated { get; internal set; }
        public int Assists { get; internal set; }
        public int Escapes { get; internal set; }
        public int Detections { get; internal set; }
        public int Objectives { get; internal set; }
        public int Points { get; internal set; }
        public float SecondsAlive { get; internal set; }
    }
}
