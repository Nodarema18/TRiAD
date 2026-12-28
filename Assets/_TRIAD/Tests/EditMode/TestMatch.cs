using Triad.Core;

namespace Triad.Tests
{
    /// <summary>A small match with two players per team and known ids.</summary>
    public static class TestMatch
    {
        public const int HiderA = 1;
        public const int HiderB = 2;
        public const int SeekerA = 3;
        public const int SeekerB = 4;
        public const int MimicA = 5;
        public const int MimicB = 6;

        public static MatchSimulation Create()
        {
            MatchSimulation game = new MatchSimulation(new GameConfig(), 7);
            game.Join(HiderA, "Hider A", Faction.Hiders, false);
            game.Join(HiderB, "Hider B", Faction.Hiders, true);
            game.Join(SeekerA, "Seeker A", Faction.Seekers, true);
            game.Join(SeekerB, "Seeker B", Faction.Seekers, true);
            game.Join(MimicA, "Mimic A", Faction.Mimics, true);
            game.Join(MimicB, "Mimic B", Faction.Mimics, true);
            return game;
        }

        public static MatchSimulation CreateActive()
        {
            MatchSimulation game = Create();
            game.Match.Begin();
            Advance(game, 18.1f);
            return game;
        }

        /// <summary>Steps at 20 ticks a second, as a server would.</summary>
        public static void Advance(MatchSimulation game, float seconds)
        {
            int ticks = (int)(seconds * 20f + 0.5f);
            for (int i = 0; i < ticks; i++)
            {
                game.Tick(0.05f);
            }
        }
    }
}
