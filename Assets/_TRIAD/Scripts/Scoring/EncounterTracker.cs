using System;
using System.Collections.Generic;

namespace Triad.Core
{
    public enum EncounterOutcome
    {
        None = 0,
        Survived = 1,
        Escaped = 2
    }

    /// <summary>
    /// Watches each prey-predator pair. An encounter opens when they see each other in
    /// range and pays once when contact stays broken. Close calls count as escapes.
    /// </summary>
    public sealed class EncounterTracker
    {
        private readonly ScoringConfig config;
        private readonly Dictionary<long, Encounter> open = new Dictionary<long, Encounter>();
        private readonly Dictionary<long, float> closedAt = new Dictionary<long, float>();
        private int nextSerial = 1;

        public EncounterTracker(ScoringConfig config)
        {
            this.config = config;
        }

        public EncounterOutcome Observe(int preyId, int predatorId, float distance, bool inSight, float now, out int serial)
        {
            serial = 0;
            long key = KeyOf(preyId, predatorId);
            bool contact = inSight && distance <= config.encounterDistance;

            if (!open.TryGetValue(key, out Encounter encounter))
            {
                bool resting = closedAt.TryGetValue(key, out float closed) && now - closed < config.encounterRepeatSeconds;
                if (contact && !resting)
                {
                    open.Add(key, new Encounter(nextSerial, now, distance));
                    nextSerial++;
                }

                return EncounterOutcome.None;
            }

            if (contact)
            {
                encounter.LastContact = now;
                encounter.Closest = Math.Min(encounter.Closest, distance);
                return EncounterOutcome.None;
            }

            if (now - encounter.LastContact < config.encounterBreakSeconds)
            {
                return EncounterOutcome.None;
            }

            open.Remove(key);
            closedAt[key] = now;
            serial = encounter.Serial;
            return encounter.Closest <= config.dangerDistance ? EncounterOutcome.Escaped : EncounterOutcome.Survived;
        }

        public bool IsOpen(int preyId, int predatorId)
        {
            return open.ContainsKey(KeyOf(preyId, predatorId));
        }

        /// <summary>Ends an encounter without paying anything.</summary>
        public void Cancel(int preyId, int predatorId)
        {
            open.Remove(KeyOf(preyId, predatorId));
        }

        /// <summary>Drops every open encounter that involves this player.</summary>
        public void Forget(int id)
        {
            List<long> stale = new List<long>();
            foreach (long key in open.Keys)
            {
                if ((int)(key / Stride) == id || (int)(key % Stride) == id)
                {
                    stale.Add(key);
                }
            }

            foreach (long key in stale)
            {
                open.Remove(key);
            }
        }

        private const long Stride = 1000000L;

        private static long KeyOf(int preyId, int predatorId)
        {
            return preyId * Stride + predatorId;
        }

        private sealed class Encounter
        {
            public Encounter(int serial, float now, float distance)
            {
                Serial = serial;
                LastContact = now;
                Closest = distance;
            }

            public int Serial { get; }
            public float LastContact { get; set; }
            public float Closest { get; set; }
        }
    }
}
