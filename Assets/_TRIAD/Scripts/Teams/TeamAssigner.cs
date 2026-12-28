using System;
using System.Collections.Generic;

namespace Triad.Core
{
    /// <summary>Fills three equal teams, honouring preferences while there is room.</summary>
    public static class TeamAssigner
    {
        /// <param name="preferences">One entry per player; Faction.None means "any".</param>
        public static Faction[] Assign(IList<Faction> preferences, int playersPerTeam, Random random)
        {
            int capacity = playersPerTeam * FactionRelations.PlayableCount;
            if (preferences.Count > capacity)
            {
                throw new ArgumentException("More players than team slots");
            }

            Faction[] result = new Faction[preferences.Count];
            int[] used = new int[FactionRelations.PlayableCount + 1];

            for (int i = 0; i < preferences.Count; i++)
            {
                int wanted = (int)preferences[i];
                if (wanted != 0 && used[wanted] < playersPerTeam)
                {
                    result[i] = preferences[i];
                    used[wanted]++;
                }
            }

            for (int i = 0; i < result.Length; i++)
            {
                if (result[i] == Faction.None)
                {
                    Faction smallest = SmallestTeam(used, random);
                    result[i] = smallest;
                    used[(int)smallest]++;
                }
            }

            return result;
        }

        private static Faction SmallestTeam(int[] used, Random random)
        {
            int start = random.Next(FactionRelations.PlayableCount);
            Faction best = Faction.None;
            for (int i = 0; i < FactionRelations.PlayableCount; i++)
            {
                Faction candidate = FactionRelations.PlayableAt((start + i) % FactionRelations.PlayableCount);
                if (best == Faction.None || used[(int)candidate] < used[(int)best])
                {
                    best = candidate;
                }
            }

            return best;
        }
    }
}
