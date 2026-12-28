using System.Collections.Generic;

namespace Triad.Core
{
    /// <summary>Someone a bot can currently see, labelled with what the bot believes.</summary>
    public readonly struct Sighting
    {
        public Sighting(int id, Faction believed, float distance, bool isolated)
        {
            Id = id;
            Believed = believed;
            Distance = distance;
            Isolated = isolated;
        }

        public int Id { get; }
        public Faction Believed { get; }
        public float Distance { get; }

        /// <summary>No teammate of theirs is close by.</summary>
        public bool Isolated { get; }
    }

    public static class TargetSelector
    {
        public const int None = -1;

        /// <summary>
        /// Best prey in view: nearest first, with a bonus for isolated targets and for
        /// the current one, so bots do not flip between two similar choices.
        /// </summary>
        public static int SelectPrey(Faction self, IList<Sighting> sightings, int currentTarget)
        {
            int best = None;
            float bestCost = float.MaxValue;
            for (int i = 0; i < sightings.Count; i++)
            {
                Sighting sighting = sightings[i];
                if (!FactionRelations.CanEliminate(self, sighting.Believed))
                {
                    continue;
                }

                float cost = sighting.Distance;
                if (sighting.Isolated)
                {
                    cost -= 4f;
                }

                if (sighting.Id == currentTarget)
                {
                    cost -= 3f;
                }

                if (cost < bestCost)
                {
                    bestCost = cost;
                    best = sighting.Id;
                }
            }

            return best;
        }

        /// <summary>Nearest visible predator, or None.</summary>
        public static int SelectThreat(Faction self, IList<Sighting> sightings)
        {
            int best = None;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < sightings.Count; i++)
            {
                Sighting sighting = sightings[i];
                bool threat = FactionRelations.RelationTo(self, sighting.Believed) == FactionRelation.Predator;
                if (threat && sighting.Distance < bestDistance)
                {
                    bestDistance = sighting.Distance;
                    best = sighting.Id;
                }
            }

            return best;
        }
    }
}
