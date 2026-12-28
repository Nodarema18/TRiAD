using System;
using System.Collections.Generic;

namespace Triad.Core
{
    /// <summary>
    /// Server-owned score ledger. Each award carries a unique key, so a repeated
    /// event (a resent packet, a double callback) can never pay out twice.
    /// </summary>
    public sealed class ScoreSystem
    {
        private readonly ScoringConfig config;
        private readonly HashSet<string> paid = new HashSet<string>();
        private readonly int[] teamScores = new int[FactionRelations.PlayableCount + 1];
        private readonly int[] teamEliminations = new int[FactionRelations.PlayableCount + 1];
        private bool locked;

        public ScoreSystem(ScoringConfig config)
        {
            this.config = config;
        }

        /// <summary>Who scored, why, and how many points.</summary>
        public event Action<Combatant, ScoreReason, int> Awarded;

        public int TeamScore(Faction faction)
        {
            return teamScores[(int)faction];
        }

        public bool TryAward(string eventKey, ScoreReason reason, Combatant scorer)
        {
            if (locked || scorer == null || !paid.Add(eventKey))
            {
                return false;
            }

            int points = PointsFor(reason);
            teamScores[(int)scorer.Faction] += points;
            scorer.Stats.Points += points;
            if (reason == ScoreReason.Elimination)
            {
                teamEliminations[(int)scorer.Faction]++;
            }

            if (Awarded != null)
            {
                Awarded(scorer, reason, points);
            }

            return true;
        }

        /// <summary>No points after the final whistle.</summary>
        public void Lock()
        {
            locked = true;
        }

        /// <summary>Highest score wins; ties go to eliminations, then it is a draw.</summary>
        public MatchResult BuildResult()
        {
            Faction best = Faction.None;
            bool tied = false;
            for (int i = 0; i < FactionRelations.PlayableCount; i++)
            {
                Faction faction = FactionRelations.PlayableAt(i);
                int comparison = best == Faction.None ? 1 : Compare(faction, best);
                if (comparison > 0)
                {
                    best = faction;
                    tied = false;
                }
                else if (comparison == 0)
                {
                    tied = true;
                }
            }

            return new MatchResult(
                tied ? Faction.None : best,
                TeamScore(Faction.Hiders),
                TeamScore(Faction.Seekers),
                TeamScore(Faction.Mimics));
        }

        public int PointsFor(ScoreReason reason)
        {
            switch (reason)
            {
                case ScoreReason.Elimination: return config.elimination;
                case ScoreReason.SurviveEncounter: return config.surviveEncounter;
                case ScoreReason.EscapePredator: return config.escapePredator;
                case ScoreReason.Objective: return config.objective;
                case ScoreReason.MimicDetection: return config.mimicDetection;
                case ScoreReason.Assist: return config.assist;
                case ScoreReason.RoundSurvival: return config.roundSurvival;
                default: throw new ArgumentOutOfRangeException(nameof(reason));
            }
        }

        private int Compare(Faction a, Faction b)
        {
            int byScore = teamScores[(int)a].CompareTo(teamScores[(int)b]);
            return byScore != 0 ? byScore : teamEliminations[(int)a].CompareTo(teamEliminations[(int)b]);
        }
    }
}
