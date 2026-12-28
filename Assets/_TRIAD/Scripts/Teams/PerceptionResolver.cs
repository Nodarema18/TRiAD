namespace Triad.Core
{
    /// <summary>How one character looks to one observer.</summary>
    public enum PerceivedAppearance
    {
        Normal = 0,
        TrueMimic = 1,
        SeekerDisguise = 2,
        FriendlyMimic = 3
    }

    /// <summary>
    /// The Dual Reality rules. The only place that decides what an observer sees; the
    /// renderer, the HUD, captions and the bots all ask here. It returns an appearance
    /// and nothing else: faction, combat and hitboxes are never involved.
    /// </summary>
    public static class PerceptionResolver
    {
        public static PerceivedAppearance ResolveAppearance(Faction observerFaction, Faction targetFaction)
        {
            if (targetFaction != Faction.Mimics)
            {
                return PerceivedAppearance.Normal;
            }

            switch (observerFaction)
            {
                case Faction.Hiders: return PerceivedAppearance.TrueMimic;
                case Faction.Seekers: return PerceivedAppearance.SeekerDisguise;
                case Faction.Mimics: return PerceivedAppearance.FriendlyMimic;
                default: return PerceivedAppearance.Normal;
            }
        }

        /// <summary>The faction a target appears to belong to.</summary>
        public static Faction ResolveFaction(Faction observerFaction, Faction targetFaction)
        {
            return ResolveAppearance(observerFaction, targetFaction) == PerceivedAppearance.SeekerDisguise
                ? Faction.Seekers
                : targetFaction;
        }
    }
}
