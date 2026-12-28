namespace Triad.Core
{
    public enum Faction
    {
        None = 0,
        Hiders = 1,
        Seekers = 2,
        Mimics = 3
    }

    /// <summary>How one faction sees another.</summary>
    public enum FactionRelation
    {
        Unrelated = 0,
        Ally = 1,
        Prey = 2,
        Predator = 3
    }
}
