using System;

namespace Triad.Core
{
    /// <summary>
    /// The one place the predator-prey circle is defined. Everything else asks here.
    ///   Hiders hunt Mimics, Seekers hunt Hiders, Mimics hunt Seekers.
    /// </summary>
    public static class FactionRelations
    {
        private static readonly Faction[] Playable = { Faction.Hiders, Faction.Seekers, Faction.Mimics };

        public static int PlayableCount
        {
            get { return Playable.Length; }
        }

        public static Faction PlayableAt(int index)
        {
            return Playable[index];
        }

        public static Faction PreyOf(Faction hunter)
        {
            switch (hunter)
            {
                case Faction.Hiders: return Faction.Mimics;
                case Faction.Seekers: return Faction.Hiders;
                case Faction.Mimics: return Faction.Seekers;
                default: return Faction.None;
            }
        }

        /// <summary>Derived from PreyOf, so the two directions can never disagree.</summary>
        public static Faction PredatorOf(Faction hunted)
        {
            if (hunted == Faction.None)
            {
                return Faction.None;
            }

            foreach (Faction candidate in Playable)
            {
                if (PreyOf(candidate) == hunted)
                {
                    return candidate;
                }
            }

            throw new ArgumentOutOfRangeException(nameof(hunted));
        }

        public static bool CanEliminate(Faction attacker, Faction target)
        {
            return attacker != Faction.None && target != Faction.None && PreyOf(attacker) == target;
        }

        public static FactionRelation RelationTo(Faction self, Faction other)
        {
            if (self == Faction.None || other == Faction.None)
            {
                return FactionRelation.Unrelated;
            }

            if (self == other)
            {
                return FactionRelation.Ally;
            }

            return PreyOf(self) == other ? FactionRelation.Prey : FactionRelation.Predator;
        }
    }
}
