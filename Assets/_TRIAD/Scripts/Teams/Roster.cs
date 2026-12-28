using System;
using System.Collections.Generic;

namespace Triad.Core
{
    /// <summary>Everyone currently in the match.</summary>
    public sealed class Roster
    {
        private readonly List<Combatant> all = new List<Combatant>();
        private readonly Dictionary<int, Combatant> byId = new Dictionary<int, Combatant>();

        public int Count
        {
            get { return all.Count; }
        }

        public Combatant At(int index)
        {
            return all[index];
        }

        public void Add(Combatant combatant)
        {
            if (byId.ContainsKey(combatant.Id))
            {
                throw new ArgumentException("Duplicate combatant id " + combatant.Id);
            }

            byId.Add(combatant.Id, combatant);
            all.Add(combatant);
        }

        public bool Remove(int id)
        {
            Combatant combatant = Find(id);
            if (combatant == null)
            {
                return false;
            }

            byId.Remove(id);
            all.Remove(combatant);
            return true;
        }

        /// <summary>Returns null for unknown or disconnected ids.</summary>
        public Combatant Find(int id)
        {
            return byId.TryGetValue(id, out Combatant found) ? found : null;
        }

        public int CountIn(Faction faction)
        {
            int count = 0;
            foreach (Combatant combatant in all)
            {
                if (combatant.Faction == faction)
                {
                    count++;
                }
            }

            return count;
        }

        public int CountAlive(Faction faction)
        {
            int count = 0;
            foreach (Combatant combatant in all)
            {
                if (combatant.Faction == faction && combatant.IsAlive)
                {
                    count++;
                }
            }

            return count;
        }
    }
}
