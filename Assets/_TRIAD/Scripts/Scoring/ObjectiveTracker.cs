using System.Collections.Generic;

namespace Triad.Core
{
    /// <summary>Each team may complete each data station once, so no team can block another.</summary>
    public sealed class ObjectiveTracker
    {
        private readonly HashSet<int> available = new HashSet<int>();
        private readonly HashSet<int> completed = new HashSet<int>();

        public void Reveal(int stationId)
        {
            available.Add(stationId);
        }

        public bool IsAvailableTo(int stationId, Faction faction)
        {
            return available.Contains(stationId) && !completed.Contains(KeyOf(stationId, faction));
        }

        public bool TryComplete(int stationId, Faction faction)
        {
            if (faction == Faction.None || !IsAvailableTo(stationId, faction))
            {
                return false;
            }

            completed.Add(KeyOf(stationId, faction));
            return true;
        }

        public int RemainingFor(Faction faction)
        {
            int remaining = 0;
            foreach (int stationId in available)
            {
                if (IsAvailableTo(stationId, faction))
                {
                    remaining++;
                }
            }

            return remaining;
        }

        private static int KeyOf(int stationId, Faction faction)
        {
            return stationId * 10 + (int)faction;
        }
    }
}
