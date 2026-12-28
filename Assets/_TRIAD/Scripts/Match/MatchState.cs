namespace Triad.Core
{
    public enum MatchState
    {
        WaitingForPlayers = 0,
        TeamAssignment = 1,
        Preparation = 2,
        ActiveMatch = 3,
        FinalMinute = 4,
        MatchFinished = 5,
        Results = 6
    }
}
