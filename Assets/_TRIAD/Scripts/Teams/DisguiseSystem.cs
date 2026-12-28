using System;
using System.Collections.Generic;

namespace Triad.Core
{
    public enum TellKind
    {
        HeadTwitch = 0,
        Freeze = 1,
        VisorFailure = 2,
        WrongVoiceLine = 3
    }

    /// <summary>
    /// The False Ally system. Every living Mimic always has a Seeker identity to show to
    /// Seekers; this class assigns it, changes it, and decides when it slips.
    /// </summary>
    public sealed class DisguiseSystem
    {
        private readonly DisguiseConfig config;
        private readonly Roster roster;
        private readonly Random random;
        private readonly Dictionary<int, float> nextTellAt = new Dictionary<int, float>();

        public DisguiseSystem(DisguiseConfig config, Roster roster, Random random)
        {
            this.config = config;
            this.roster = roster;
            this.random = random;
        }

        public event Action<Combatant> DisguiseChanged;
        public event Action<Combatant, TellKind> TellShown;

        /// <summary>Copies a specific Seeker. This also resets Identity Crisis.</summary>
        public bool TryBegin(int mimicId, int seekerId, float now)
        {
            Combatant mimic = roster.Find(mimicId);
            Combatant seeker = roster.Find(seekerId);
            if (mimic == null || seeker == null || !mimic.IsAlive)
            {
                return false;
            }

            if (mimic.Faction != Faction.Mimics || seeker.Faction != Faction.Seekers)
            {
                return false;
            }

            Assign(mimic, seeker, true, now);
            return true;
        }

        /// <summary>Gives a random Seeker identity to any living Mimic without one.</summary>
        public void EnsureIdentities(float now)
        {
            for (int i = 0; i < roster.Count; i++)
            {
                Combatant mimic = roster.At(i);
                if (mimic.Faction != Faction.Mimics || !mimic.IsAlive || mimic.Disguise.IsActive)
                {
                    continue;
                }

                Combatant model = PickSeeker();
                if (model != null)
                {
                    Assign(mimic, model, false, now);
                }
            }
        }

        /// <summary>
        /// Violence spoils an act. Seekers still see a Seeker, but the identity falls into
        /// full Identity Crisis until the Mimic copies someone again.
        /// </summary>
        public void Crack(Combatant mimic, float now)
        {
            if (!mimic.Disguise.IsActive)
            {
                return;
            }

            mimic.Disguise.Crack(now, config);
            nextTellAt[mimic.Id] = now + NextInterval(1f);
        }

        public void Drop(Combatant mimic)
        {
            if (!mimic.Disguise.IsActive)
            {
                return;
            }

            mimic.Disguise.End();
            nextTellAt.Remove(mimic.Id);
            Notify(mimic);
        }

        public void Tick(float now)
        {
            EnsureIdentities(now);
            for (int i = 0; i < roster.Count; i++)
            {
                Combatant mimic = roster.At(i);
                if (!mimic.IsAlive || !mimic.Disguise.IsActive)
                {
                    continue;
                }

                if (nextTellAt.TryGetValue(mimic.Id, out float due) && now >= due)
                {
                    nextTellAt[mimic.Id] = now + NextInterval(mimic.Disguise.Instability(now, config));
                    TellKind kind = (TellKind)random.Next(4);
                    if (TellShown != null)
                    {
                        TellShown(mimic, kind);
                    }
                }
            }
        }

        private void Assign(Combatant mimic, Combatant seeker, bool chosen, float now)
        {
            mimic.Disguise.Begin(seeker.Id, seeker.Name, chosen, now);
            nextTellAt[mimic.Id] = now + NextInterval(0f);
            Notify(mimic);
        }

        private Combatant PickSeeker()
        {
            int count = roster.CountIn(Faction.Seekers);
            if (count == 0)
            {
                return null;
            }

            int skip = random.Next(count);
            for (int i = 0; i < roster.Count; i++)
            {
                if (roster.At(i).Faction != Faction.Seekers)
                {
                    continue;
                }

                if (skip == 0)
                {
                    return roster.At(i);
                }

                skip--;
            }

            return null;
        }

        /// <summary>Tells come faster as Identity Crisis builds, with 40% jitter either way.</summary>
        private float NextInterval(float instability)
        {
            float mean = config.calmTellInterval + (config.crisisTellInterval - config.calmTellInterval) * instability;
            float jitter = 0.6f + 0.8f * (float)random.NextDouble();
            return mean * jitter;
        }

        private void Notify(Combatant mimic)
        {
            if (DisguiseChanged != null)
            {
                DisguiseChanged(mimic);
            }
        }
    }
}
