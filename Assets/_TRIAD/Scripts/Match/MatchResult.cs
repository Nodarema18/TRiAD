namespace Triad.Core
{
    public sealed class MatchResult
    {
        public MatchResult(Faction winner, int hiders, int seekers, int mimics)
        {
            Winner = winner;
            HiderScore = hiders;
            SeekerScore = seekers;
            MimicScore = mimics;
        }

        /// <summary>Faction.None means a draw.</summary>
        public Faction Winner { get; }
        public int HiderScore { get; }
        public int SeekerScore { get; }
        public int MimicScore { get; }
    }
}
